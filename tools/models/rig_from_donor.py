#!/usr/bin/env python3
"""Rig a generated model without Meshy: another hunter's 24-bone skeleton and clip library, fitted to the new body.

  python rig_from_donor.py <reduced.glb> <donor pack> <joints.json> <out pack>

The donor pack is a Meshy one (rigged.fbx, walking.fbx, running.fbx, anim-*.fbx). joints.json gives the new body's joints
as shares of its height, {"LeftArm": [x, y, z], ...}, left side only: the right is mirrored unless named. Bones not named
keep the donor's place. Both bodies must stand in an A-pose; the new arms are turned to the donor's rest angle, so the
clips fit unchanged. Skin weights are Blender's bone heat on a watertight copy, carried over to the model.
Then run merge_hunter.py on the out pack as usual. Needs bpy 4.2 (pip), numpy and scipy.
"""
import json
import os
import shutil
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector
from scipy.spatial import cKDTree

glb, donor, joints, out = sys.argv[1:5]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(donor, "rigged.fbx"))
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
old = next(o for o in bpy.data.objects if o.type == "MESH")
arm.data.pose_position = "REST"
bpy.context.view_layer.update()
ov = np.array([old.matrix_world @ v.co for v in old.data.vertices])
H0, z0 = np.ptp(ov[:, 2]), ov[:, 2].min()
have = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=glb)
new = next(o for o in bpy.data.objects if o not in have and o.type == "MESH")
nv = np.array([new.matrix_world @ v.co for v in new.data.vertices])
nv = (nv - [0, 0, nv[:, 2].min()]) * (H0 / np.ptp(nv[:, 2]))

# --- joints, in metres
kai = {b.name: np.array(arm.matrix_world @ b.head_local) - [0, 0, z0] for b in arm.data.bones}
J = {k: v.copy() for k, v in kai.items()}
given = json.load(open(joints))
for k, p in given.items():
    J[k] = np.array(p) * H0
    r = k.replace("Left", "Right")
    if r != k and r not in given:
        J[r] = J[k] * [-1, 1, 1]
kids = {b.name: [c.name for c in b.children] for b in arm.data.bones}
parent = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
TIPS = {"head_end", "headfront"}


def tail(n, P):
    for side in ("Left", "Right"):
        if n == side + "Hand":                  # on along the forearm
            d = P[n] - P[side + "ForeArm"]
            return P[n] + d / np.linalg.norm(d) * .075 * H0
        if n == side + "ToeBase":
            return P[n] + np.array([0, -.05, 0]) * H0
    if n == "Head":
        return P["head_end"]
    if n == "Hips":
        return P["Spine02"]
    if n == "Spine":
        return P["neck"]
    return P[kids[n][0]]


# --- skin weights: bone heat on a watertight copy
me = bpy.data.meshes.new("proxy")
me.from_pydata([tuple(p) for p in nv], [], [tuple(p.vertices) for p in new.data.polygons])
proxy = bpy.data.objects.new("proxy", me)
bpy.context.collection.objects.link(proxy)


def only(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[-1]


only(proxy)
m = proxy.modifiers.new("r", "REMESH")
m.mode, m.voxel_size = "VOXEL", .0065 * H0
bpy.ops.object.modifier_apply(modifier="r")
ta = bpy.data.armatures.new("fit")
fit = bpy.data.objects.new("fit", ta)
bpy.context.collection.objects.link(fit)
only(fit)
bpy.ops.object.mode_set(mode="EDIT")
for n in J:
    if n in TIPS:
        continue
    e = ta.edit_bones.new(n)
    e.head, e.tail = Vector(J[n]), Vector(tail(n, J))
bpy.ops.object.mode_set(mode="OBJECT")
only(proxy, fit)
bpy.ops.object.parent_set(type="ARMATURE_AUTO")
names = [g.name for g in proxy.vertex_groups]
PW = np.zeros((len(proxy.data.vertices), len(names)))
for v in proxy.data.vertices:
    for g in v.groups:
        PW[v.index, g.group] = g.weight
bare = PW.sum(1) < 1e-6
print("proxy", len(PW), "without weights", int(bare.sum()))
assert bare.mean() < .02, "bone heat failed"
pv = np.array([v.co for v in proxy.data.vertices])[~bare]
PW = PW[~bare] / PW[~bare].sum(1, keepdims=True)
d, i = cKDTree(pv).query(nv, k=6)
w = 1 / np.maximum(d, 1e-5) ** 2
W = (PW[i] * (w / w.sum(1, keepdims=True))[..., None]).sum(1)
# the head is one stiff piece: hair, bun and glasses follow the skull
hi = names.index("Head")
t = np.clip((nv[:, 2] - J["Head"][2] - .012 * H0) / (.03 * H0), 0, 1) * (np.hypot(nv[:, 0], 0) < .1 * H0)
W *= 1 - t[:, None]
W[:, hi] += t
keep = np.argsort(-W, 1)[:, :4]
mask = np.zeros_like(W)
np.put_along_axis(mask, keep, 1, 1)
W = W * mask
W[W < .01] = 0
W /= W.sum(1, keepdims=True)


# --- turn the arms to the donor's rest angle
def turn(a, b):
    a, b = Vector(a).normalized(), Vector(b).normalized()
    return np.array(a.rotation_difference(b).to_matrix())


X = {n: (np.eye(3), np.zeros(3)) for n in J}      # rest to turned: R p + t
for s in ("Left", "Right"):
    prev = None
    for n, c in ((s + "Arm", s + "ForeArm"), (s + "ForeArm", s + "Hand"), (s + "Hand", None)):
        R = turn(J[c] - J[n], kai[c] - kai[n]) if c else X[prev][0]
        at = J[n] if prev is None else X[prev][0] @ J[n] + X[prev][1]
        X[n] = (R, at - R @ J[n])
        prev = n
        print(n, "turned", round(float(np.degrees(np.arccos(np.clip((np.trace(R) - 1) / 2, -1, 1)))), 1))
P = sum(W[:, k:k + 1] * (nv @ X[n][0].T + X[n][1]) for k, n in enumerate(names))
Jn = {n: X[n][0] @ J[n] + X[n][1] for n in J}
print("lowest point", P[:, 2].min().round(4), {n: (Jn[n] / H0).round(3).tolist() for n in ("LeftHand", "RightHand")})

# --- the donor's skeleton with its joints moved, its bone directions as they were
only(arm)
bpy.ops.object.mode_set(mode="EDIT")
inv = arm.matrix_world.inverted()
for e in arm.data.edit_bones:
    e.use_connect = False
shift = {e.name: (inv @ Vector(Jn[e.name] + [0, 0, z0])) - e.head for e in arm.data.edit_bones}
for e in arm.data.edit_bones:
    h, tl = e.head + shift[e.name], e.tail + shift[e.name]
    e.head, e.tail = h, tl
bpy.ops.object.mode_set(mode="OBJECT")

mi = old.matrix_world.inverted()
md = new.data
md.vertices.foreach_set("co", np.array([mi @ Vector(p + [0, 0, z0]) for p in P], np.float32).ravel())
md.update()
old.vertex_groups.clear()
old.data = md
for n in names:
    old.vertex_groups.new(name=n)
for k, n in enumerate(names):
    g = old.vertex_groups[n]
    for v in np.nonzero(W[:, k])[0]:
        g.add([int(v)], float(W[v, k]), "REPLACE")
for o in list(bpy.data.objects):
    if o not in (arm, old):
        bpy.data.objects.remove(o, do_unlink=True)
arm.data.pose_position = "POSE"
only(old, arm)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "rigged.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                         bake_anim=False, axis_forward="-Z", axis_up="Y", path_mode="STRIP")
for f in os.listdir(donor):
    if f.endswith(".fbx") and f != "rigged.fbx":
        shutil.copy(os.path.join(donor, f), out)
