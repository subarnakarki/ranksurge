#!/usr/bin/env python3
"""Normalize a hunter pack's stored (bind) pose to its rest pose (Rank Surge model repair).

Unity's prefab bind is the FBX's *stored pose* — the bone ``Model`` nodes'
``Lcl Translation/Rotation`` — not the armature rest pose. Blender's FBX
exporter writes the skin clusters and the ``BindPose`` element from the bones'
rest matrices, but the bone ``Model`` transforms from the evaluated pose at
data-gather time, which the animation bake leaves at the first baked take's
opening frame. Every merged pack therefore binds at its first take's first
frame. For most of the roster that frame is a near-rest stance; Haru's is a
deep crouch (stored percentile span -11.7% vs her rest pose, gate body
fraction 0.8295 vs the 0.967 roster median) and Ezra's is a lunge that plants
a toe 0.076 below his idle ground (gate grounding residual +0.0316 of height
against the +-0.030 band) — the two stored-pose irregularities flagged by the
model QA gate reconciliation (plans/2026-12-15-model-qa-gate.md).

Re-exporting cannot fix this: with the armature in POSE position the bind
comes out as the first-take pose no matter how the pose bones are set, with
it in REST position every clip bakes as the rest pose, and a no-bake export
drops every take. So this tool patches the shipped binary in place:

  1. Import the pack, reset the pose bones to rest, export a throwaway
     no-bake FBX — its bone ``Model`` nodes carry the rest-pose ``Lcl``
     values in FBX convention.
  2. Parse both binaries; for every bone (``LimbNode``) ``Model``, copy the
     rest ``Lcl Translation``/``Lcl Rotation`` float64 payloads from the
     throwaway export into the shipped file at their recorded offsets.

Geometry, skin clusters, the BindPose element and every animation take stay
byte-identical; the file length is unchanged. ``Lcl Scaling`` is left as
shipped (it differs from a rest export only at float-noise level and carries
no pose). The tool is idempotent: a normalized file's stored pose is rest,
so a second run rewrites the same values. A full re-merge through
merge_hunter.py reintroduces a first-take bind — re-run this on the merged
file afterwards.

Usage:
  blender -b --factory-startup -noaudio --python normalize_stored_pose.py -- \
      <in.fbx> <out.fbx>
"""

import bpy
import json
import os
import struct
import sys
import tempfile

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx = argv[0], argv[1]

# ---------------------------------------------------------------------------
# Minimal FBX binary parser (records property payload offsets for patching).
# ---------------------------------------------------------------------------

class Prop:
    __slots__ = ("type", "value", "offset")

    def __init__(self, t, v, off):
        self.type, self.value, self.offset = t, v, off


class Node:
    __slots__ = ("name", "props", "children", "offset")

    def __init__(self, name, props, children, offset):
        self.name, self.props, self.children, self.offset = name, props, children, offset


def parse_fbx(data):
    ver = struct.unpack("<I", data[23:27])[0]
    wide = ver >= 7500

    def read_node(pos):
        start = pos
        if wide:
            end_off, nprops, _plen = struct.unpack("<QQQ", data[pos:pos + 24])
            pos += 24
        else:
            end_off, nprops, _plen = struct.unpack("<III", data[pos:pos + 12])
            pos += 12
        if end_off == 0:
            return None
        nlen = data[pos]
        pos += 1
        name = data[pos:pos + nlen].decode("utf-8", "replace")
        pos += nlen
        props = []
        for _ in range(nprops):
            t = chr(data[pos])
            poff = pos
            pos += 1
            if t == "Y":
                v = struct.unpack("<h", data[pos:pos + 2])[0]; pos += 2
            elif t == "C":
                v = data[pos] != 0; pos += 1
            elif t == "I":
                v = struct.unpack("<i", data[pos:pos + 4])[0]; pos += 4
            elif t == "D":
                v = struct.unpack("<d", data[pos:pos + 8])[0]; pos += 8
            elif t == "L":
                v = struct.unpack("<q", data[pos:pos + 8])[0]; pos += 8
            elif t == "F":
                v = struct.unpack("<f", data[pos:pos + 4])[0]; pos += 4
            elif t in "SR":
                n = struct.unpack("<I", data[pos:pos + 4])[0]; pos += 4
                v = data[pos:pos + n]; pos += n
                if t == "S":
                    try:
                        v = v.decode("utf-8")
                    except Exception:
                        pass
            elif t in "fdlib":
                n, enc, clen = struct.unpack("<III", data[pos:pos + 12]); pos += 12
                esz = {"f": 4, "d": 8, "l": 8, "i": 4, "b": 1}[t]
                v = ("array", t, n)
                pos += clen if enc else n * esz
            else:
                raise ValueError("bad prop type %r at %d" % (t, poff))
            props.append(Prop(t, v, poff))
        children = []
        sentinel = 25 if wide else 13
        while pos < end_off - sentinel:
            child = read_node(pos)
            if child is None:
                break
            children.append(child)
            pos = struct.unpack("<Q" if wide else "<I", data[child.offset:child.offset + (8 if wide else 4)])[0]
        node = Node(name, props, children, start)
        node_end[0] = end_off
        return node

    node_end = [0]
    roots = []
    pos = 27
    while pos < len(data):
        node = read_node(pos)
        if node is None:
            break
        roots.append(node)
        pos = node_end[0]
        if len(roots) > 12:
            break
    return roots


def bone_models(data):
    """{model name: {property name: [Prop, Prop, Prop]}} for LimbNode Models."""
    roots = parse_fbx(data)
    objs = next((r for r in roots if r.name == "Objects"), None)
    models = {}
    if objs is None:
        return models
    for m in objs.children:
        if m.name != "Model" or len(m.props) < 2:
            continue
        raw = m.props[1].value
        if not isinstance(raw, str):
            continue
        name = raw.partition("\x00\x01")[0]
        cls = m.props[2].value if len(m.props) > 2 else ""
        if cls != "LimbNode":
            continue
        p70 = next((c for c in m.children if c.name == "Properties70"), None)
        props = {}
        if p70 is not None:
            for p in p70.children:
                if p.name == "P" and len(p.props) >= 7:
                    props[p.props[0].value] = p.props[4:7]
        models[name] = props
    return models


# ---------------------------------------------------------------------------
# 1. Rest-Lcl source: import, reset pose bones, no-bake export.
# ---------------------------------------------------------------------------

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
arm.data.pose_position = "POSE"
for pb in arm.pose.bones:
    pb.location = (0, 0, 0)
    if pb.rotation_mode == "QUATERNION":
        pb.rotation_quaternion = (1, 0, 0, 0)
    elif pb.rotation_mode == "AXIS_ANGLE":
        pb.rotation_axis_angle = (0, 0, 1, 0)
    else:
        pb.rotation_euler = (0, 0, 0)
    pb.scale = (1, 1, 1)
if arm.animation_data:
    arm.animation_data.action = None

tmp = os.path.join(tempfile.mkdtemp(), "rest-bind.fbx")
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=tmp,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=False,
    axis_forward="-Z",
    axis_up="Y",
    apply_unit_scale=True,
)

# ---------------------------------------------------------------------------
# 2. Byte-patch the shipped file's bone Model Lcl Translation/Rotation.
# ---------------------------------------------------------------------------

orig = bytearray(open(in_fbx, "rb").read())
rest_models = bone_models(open(tmp, "rb").read())
orig_models = bone_models(bytes(orig))

patched = []
for name, props in orig_models.items():
    if name not in rest_models:
        raise SystemExit("bone %s missing from rest export" % name)
    for pname in ("Lcl Translation", "Lcl Rotation"):
        if pname not in props or pname not in rest_models[name]:
            continue
        src_props = rest_models[name][pname]
        for i, pr in enumerate(props[pname]):
            if pr.type != "D":
                raise SystemExit("%s %s prop %d is not float64" % (name, pname, i))
            struct.pack_into("<d", orig, pr.offset + 1, src_props[i].value)
    patched.append(name)

with open(out_fbx, "wb") as f:
    f.write(orig)

print("SUMMARY " + json.dumps({
    "in": in_fbx,
    "out": out_fbx,
    "bones_patched": len(patched),
    "bones": sorted(patched),
    "bytes": len(orig),
}))
