#!/usr/bin/env python3
"""Normalize a hunter pack's stored (bind) pose to its rest pose (Rank Surge model repair).

What Unity binds from (established by the stored-pose probe, PR #154 — see
plans/2026-12-15-stored-pose-normalization.md): the imported prefab's bone
transforms are the FBX's **first AnimationStack evaluated at t=0**. They are
NOT the bone ``Model`` nodes' ``Lcl`` transforms and NOT the ``BindPose``
element — PR #153's first version patched only the ``Lcl`` payloads and CI
proved the gate readings byte-identical before and after (the probe dumps of
the patched and unpatched files are identical in Unity, every bone). Blender's
exporter writes the clusters/``BindPose`` from rest, but it bakes the first
take from the evaluated pose, and for Haru that take's opening frame is a deep
crouch (gate body fraction 0.8295 vs the 0.967 roster median) and for Ezra a
lunge planting a toe 0.076 below his idle ground (gate grounding +0.0316
against the +-0.030 band). Every other roster pack's first frame is a
near-rest stance (-1.4..-4.0 points of span), which is why only these two
packs read irregular.

Re-exporting cannot fix this (measured in PR #153): with the armature in POSE
position the bind comes out as the first-take pose no matter how the pose
bones are set, with it in REST position every clip bakes as the rest pose,
and a no-bake export drops every take. So this tool patches the shipped
binary in two phases:

  1. Rest ``Lcl`` values (from a throwaway no-bake export) overwrite the bone
     ``Model`` nodes' ``Lcl Translation``/``Lcl Rotation`` payloads in place —
     geometry, skin clusters, the ``BindPose`` element and every animation
     take stay byte-identical. (PR #153 shipped this phase alone; in Unity it
     changes nothing by itself, because the bind does not come from ``Lcl``.
     It is still required: it is the pose the evaluation falls back to in
     phase 2.)
  2. An empty ``Armature|BindPose`` AnimationStack (plus its AnimationLayer,
     a layer->stack connection, a Takes entry, and bumped Definitions
     counts) is inserted as the file's FIRST stack, via a byte-exact FBX
     re-writer (property payloads copied verbatim; only absolute node end
     offsets are recomputed — round-tripping an untouched file reproduces it
     byte for byte). With no curve nodes anywhere in the first stack, the
     t=0 evaluation falls back to the nodes' static ``Lcl`` transforms for
     every bone — the rest pose written by phase 1. Unity then binds both
     packs at rest: Haru's gate body fraction reads 0.9365 (-3.3% vs the
     roster median, band +-8%) and Ezra's bind minimum is 0.0011 with his
     grounding residual at -0.0093 (band +-0.030), both verified in CI
     (probe PR #154, run 3). The 15 real takes are untouched; the empty
     stack imports as an empty extra clip that no controller references.

Both phases are idempotent (a normalized file's ``Lcl`` already holds the
rest values, and phase 2 skips a file that already has a BindPose stack).
A full re-merge through ``merge_hunter.py`` reintroduces a first-take bind —
re-run this tool on the merged file afterwards.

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
# Phase 2 machinery: a byte-exact FBX re-writer (property payloads are kept
# as raw bytes; only absolute node end offsets are recomputed on emit), used
# to insert the empty BindPose stack. Round-tripping an unmodified file
# reproduces it byte for byte.
# ---------------------------------------------------------------------------

class RwNode:
    __slots__ = ("name", "props_raw", "nprops", "children", "length", "sentinel")

    def __init__(self, name, props_raw, nprops, children, length, sentinel):
        self.name = name
        self.props_raw = props_raw
        self.nprops = nprops
        self.children = children
        self.length = length
        self.sentinel = sentinel  # record ends with the null-record bytes


def _rw_prop_size(data, pos):
    t = chr(data[pos])
    pos += 1
    if t == "Y":
        return pos + 2
    if t == "C":
        return pos + 1
    if t == "I" or t == "F":
        return pos + 4
    if t == "D" or t == "L":
        return pos + 8
    if t in "SR":
        n = struct.unpack("<I", data[pos:pos + 4])[0]
        return pos + 4 + n
    if t in "fdlib":
        n, enc, clen = struct.unpack("<III", data[pos:pos + 12])
        esz = {"f": 4, "d": 8, "l": 8, "i": 4, "b": 1}[t]
        return pos + 12 + (clen if enc else n * esz)
    raise ValueError("bad prop type %r at %d" % (t, pos - 1))


def _rw_parse_node(data, pos, wide):
    start = pos
    if wide:
        end_off, nprops, plen = struct.unpack("<QQQ", data[pos:pos + 24])
        pos += 24
        sentinel_len = 25
    else:
        end_off, nprops, plen = struct.unpack("<III", data[pos:pos + 12])
        pos += 12
        sentinel_len = 13
    if end_off == 0:
        return None, pos
    nlen = data[pos]
    pos += 1
    name = data[pos:pos + nlen].decode("utf-8", "replace")
    pos += nlen
    props_start = pos
    for _ in range(nprops):
        pos = _rw_prop_size(data, pos)
    props_raw = data[props_start:pos]
    if pos - props_start != plen:
        raise ValueError("prop list length mismatch at %d" % start)
    children = []
    sentinel = False
    hdr = 24 if wide else 12
    while pos < end_off:
        if pos + hdr + 1 <= end_off and data[pos:pos + hdr + 1] == b"\x00" * (hdr + 1):
            sentinel = True
            pos += sentinel_len
            break
        child, pos = _rw_parse_node(data, pos, wide)
        if child is None:
            sentinel = True
            break
        children.append(child)
    if pos != end_off:
        raise ValueError("node %s at %d: consumed to %d, end_off %d" % (name, start, pos, end_off))
    return RwNode(name, props_raw, nprops, children, end_off - start, sentinel), end_off


def rw_parse(data):
    ver = struct.unpack("<I", data[23:27])[0]
    wide = ver >= 7500
    roots = []
    pos = 27
    while pos < len(data):
        node, pos = _rw_parse_node(data, pos, wide)
        if node is None:
            return data[:27], roots, data[pos - (24 if wide else 12):], ver
        roots.append(node)
    return data[:27], roots, b"", ver


def _rw_emit(node, pos, wide):
    hdr = 24 if wide else 12
    end = pos + node.length
    if wide:
        head = struct.pack("<QQQ", end, node.nprops, len(node.props_raw))
    else:
        head = struct.pack("<III", end, node.nprops, len(node.props_raw))
    name_b = node.name.encode("utf-8")
    out = [head, bytes([len(name_b)]), name_b, node.props_raw]
    cur = pos + hdr + 1 + len(name_b) + len(node.props_raw)
    for ch in node.children:
        out.append(_rw_emit(ch, cur, wide))
        cur += ch.length
    if node.sentinel:
        out.append(b"\x00" * (25 if wide else 13))
        cur += 25 if wide else 13
    blob = b"".join(out)
    if len(blob) != node.length or cur != end:
        raise ValueError("node %s length %d != declared %d" % (node.name, len(blob), node.length))
    return blob


def rw_serialize(header, roots, tail, ver):
    wide = ver >= 7500
    out = [header]
    pos = 27
    for r in roots:
        out.append(_rw_emit(r, pos, wide))
        pos += r.length
    out.append(tail)
    return b"".join(out)


def _rw_compute_length(node, wide):
    hdr = 24 if wide else 12
    total = hdr + 1 + len(node.name.encode("utf-8")) + len(node.props_raw)
    for ch in node.children:
        total += _rw_compute_length(ch, wide)
    if node.sentinel:
        total += 25 if wide else 13
    node.length = total
    return total


def _enc_s(s):
    b = s.encode("utf-8")
    return b"S" + struct.pack("<I", len(b)) + b


def _enc_l(v):
    return b"L" + struct.pack("<q", v)


def _enc_i(v):
    return b"I" + struct.pack("<i", v)


def _rw_clone(node):
    return RwNode(node.name, node.props_raw, node.nprops,
                  [_rw_clone(c) for c in node.children], node.length, node.sentinel)


def _collect_ids(roots):
    ids = set()
    for r in roots:
        if r.name == "Objects":
            for c in r.children:
                if c.props_raw[:1] == b"L":
                    ids.add(struct.unpack("<q", c.props_raw[1:9])[0])
        if r.name == "Connections":
            for c in r.children:
                raw = c.props_raw
                if raw[:1] == b"S":
                    n = struct.unpack("<I", raw[1:5])[0]
                    raw = raw[5 + n:]
                while raw[:1] == b"L":
                    ids.add(struct.unpack("<q", raw[1:9])[0])
                    raw = raw[9:]
    return ids


BINDPOSE_TAKE = "Armature|BindPose"


def insert_bindpose_stack(data):
    """Insert an empty BindPose AnimationStack as the file's first stack.
    Returns (new_bytes, inserted?). No-op if the stack is already present."""
    header, roots, tail, ver = rw_parse(data)
    wide = ver >= 7500
    if wide:
        raise ValueError("phase 2 is validated for FBX 7.4 (32-bit offsets) only")
    objs = next(r for r in roots if r.name == "Objects")
    for c in objs.children:
        if c.name == "AnimationStack" and BINDPOSE_TAKE.encode() in c.props_raw:
            return data, False

    ids = _collect_ids(roots)
    stack_id = 0x5EED0001
    layer_id = 0x5EED0002
    while stack_id in ids:
        stack_id += 2
    while layer_id in ids:
        layer_id += 2

    stack_idx = next(i for i, c in enumerate(objs.children) if c.name == "AnimationStack")
    layer_idx = next(i for i, c in enumerate(objs.children) if c.name == "AnimationLayer")

    # New stack: clone the first stack's shape; new id/name; zero its KTime stops.
    new_stack = _rw_clone(objs.children[stack_idx])
    new_stack.props_raw = _enc_l(stack_id) + _enc_s(BINDPOSE_TAKE + "\x00\x01AnimStack") + _enc_s("")
    new_stack.nprops = 3
    for ch in new_stack.children:
        if ch.name == "Properties70":
            for p in ch.children:
                if p.name != "P":
                    continue
                raw = p.props_raw
                q = 0
                for _ in range(4):  # walk the four S props to the L value
                    ln = struct.unpack("<I", raw[q + 1:q + 5])[0]
                    q += 5 + ln
                p.props_raw = raw[:q] + _enc_l(0)
    # New layer: clone shape, new id/name, no children of its own in these files.
    new_layer = _rw_clone(objs.children[layer_idx])
    new_layer.props_raw = _enc_l(layer_id) + _enc_s(BINDPOSE_TAKE + "\x00\x01AnimLayer") + _enc_s("")
    new_layer.nprops = 3
    new_layer.children = []

    objs.children.insert(stack_idx, new_stack)
    layer_idx = next(i for i, c in enumerate(objs.children) if c.name == "AnimationLayer")
    objs.children.insert(layer_idx, new_layer)

    # Connections: layer -> stack (OO), appended like every other connection.
    conns = next(r for r in roots if r.name == "Connections")
    conns.children.append(RwNode("C", _enc_s("OO") + _enc_l(layer_id) + _enc_l(stack_id), 3, [], 0, False))

    # Takes: a zero-length Take entry right after Current.
    takes = next(r for r in roots if r.name == "Takes")
    take_tpl = next(c for c in takes.children if c.name == "Take")
    new_take = _rw_clone(take_tpl)
    new_take.props_raw = _enc_s(BINDPOSE_TAKE)
    new_take.nprops = 1
    for ch in new_take.children:
        if ch.name == "FileName":
            ch.props_raw = _enc_s(BINDPOSE_TAKE + ".tak")
            ch.nprops = 1
        elif ch.name in ("LocalTime", "ReferenceTime"):
            ch.props_raw = _enc_l(0) + _enc_l(0)
            ch.nprops = 2
    cur_idx = next(i for i, c in enumerate(takes.children) if c.name == "Current")
    takes.children.insert(cur_idx + 1, new_take)

    # Definitions: bump the AnimationStack / AnimationLayer counts.
    defs = next(r for r in roots if r.name == "Definitions")
    for c in defs.children:
        if c.name != "ObjectType":
            continue
        nm = c.props_raw[5:5 + struct.unpack("<I", c.props_raw[1:5])[0]]
        if nm in (b"AnimationStack", b"AnimationLayer"):
            for g in c.children:
                if g.name == "Count":
                    v = struct.unpack("<i", g.props_raw[1:5])[0]
                    g.props_raw = _enc_i(v + 1)

    for r in roots:
        _rw_compute_length(r, wide)
    return rw_serialize(header, roots, tail, ver), True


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
# 2. Byte-patch the shipped file's bone Model Lcl Translation/Rotation,
#    then insert the empty BindPose stack as the first take (phase 2).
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

final, inserted = insert_bindpose_stack(bytes(orig))

with open(out_fbx, "wb") as f:
    f.write(final)

print("SUMMARY " + json.dumps({
    "in": in_fbx,
    "out": out_fbx,
    "bones_patched": len(patched),
    "bones": sorted(patched),
    "bindpose_stack_inserted": inserted,
    "bytes": len(final),
}))
