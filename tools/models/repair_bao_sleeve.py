#!/usr/bin/env python3
"""Slim Bao's right sleeve sack toward his left sleeve's profile (Rank Surge model repair).

Written for plans/2026-12-16-blender-session-fixes.md §2. The shipped pack's
right sleeve is modelled geometry, not a weight defect (PR #160 finding):
at bind the RightForeArm-dominant cloth reaches radius 0.162 from the
forearm axis where the left sleeve caps at 0.108, and the cuff-region
(t 0.75-1.0) p90 radius is 0.136 against the left's 0.098 (+39%). Posed
radii do not inflate beyond bind (Idle1 p90 0.145 vs 0.098; Attack f47 p90
0.144 vs 0.114), so the sleeve is a modelled sack that presents broadside
in the Attack elbow flexion and swallows the hand — the battle-capture
read that kept it on the remaining list.

The repair is a radial cap, not a re-model: every cloth vert around the
right arm chain (Arm + ForeArm segments) whose radius exceeds the LEFT
sleeve's measured p90 profile at the same axial t (x1.06 tolerance) is
pulled toward the axis, keeping 25% of its excess so the fold variance
survives instead of a lathe cut. The pull feathers in over radius
0.070-0.090 (flesh stays untouched below the cloth shell) and over chain
weight (full at >= 0.5). Hand-dominant verts — the hand and the in-mesh
rope dart — are excluded by construction. Weights, topology, bind pose
and all 15 takes are untouched; only vertex positions move.

Export follows repair_silas_hem.py / fix_dead_pose.py discipline: actions
renamed to bare clip names, armature in POSE position, merge_hunter FBX
settings, fps 30. The export drops the pack's stored-pose normalization,
so normalize_stored_pose.py must be run on the output (the caller does
this; the tool prints a reminder).

Usage:
  blender -b --factory-startup -noaudio --python repair_bao_sleeve.py -- \
      <in.fbx> <out.fbx>
"""

import bpy
import json
import sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx = argv[0], argv[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
me = mesh.data
groups = [g.name for g in mesh.vertex_groups]


def weights_of(vi):
    return {groups[g.group]: g.weight for g in me.vertices[vi].groups}


def seg_pr(p, a, b):
    """(radius, t, point_on_segment) of p wrt segment a-b."""
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    q = a + ab * t
    return (p - q).length, t, q


def chain_segments(side):
    out = {}
    for bn in ("Arm", "ForeArm"):
        bone = arm.data.bones["mixamorig:%s%s" % (side, bn)]
        out[bn] = (Vector(bone.head_local), Vector(bone.tail_local))
    return out


def cloth_rows(side):
    """Verts belonging to the side's sleeve: chain weight >= 0.25, not
    Hand-dominant. Returns {vi: (segment, radius, t, q)} using the nearer
    of the Arm/ForeArm segments."""
    segs = chain_segments(side)
    chain = ["mixamorig:%s%s" % (side, x) for x in ("Arm", "ForeArm", "Hand")]
    rows = {}
    for i in range(len(me.vertices)):
        w = weights_of(i)
        if sum(w.get(c, 0.0) for c in chain) < 0.25:
            continue
        if max(w.items(), key=lambda kv: kv[1])[0] == chain[2]:
            continue
        p = Vector(me.vertices[i].co)
        best = None
        for bn, (a, b) in segs.items():
            r, t, q = seg_pr(p, a, b)
            if best is None or r < best[1]:
                best = (bn, r, t, q)
        rows[i] = best
    return rows


def profile(rows):
    """p90 radius per (segment, t-bin of 0.1), linearly interpolated.
    Built from DOMINANT verts only (chain-bone weight >= 0.5): the wider
    cloth_rows set includes robe panels passing near the arm, whose radii
    polluted the wrist bins (the first run's cap at t=1.0 was ~0.19 and
    let the 0.162 cuff vert through)."""
    import numpy as np
    bins = {}
    for vi, (bn, r, t, q) in rows.items():
        w = weights_of(vi)
        if max(w.items(), key=lambda kv: kv[1])[1] < 0.5:
            continue
        bins.setdefault((bn, int(t * 10)), []).append(r)
    prof = {}
    for bn in ("Arm", "ForeArm"):
        pts = []
        for k in range(11):
            vals = bins.get((bn, k)) or bins.get((bn, k - 1)) or bins.get((bn, k + 1))
            if vals:
                pts.append((k / 10.0 + 0.05, float(np.percentile(vals, 90))))
        prof[bn] = pts

    def cap(bn, t):
        pts = prof[bn]
        if not pts:
            return 1e9
        if t <= pts[0][0]:
            return pts[0][1]
        if t >= pts[-1][0]:
            return pts[-1][1]
        for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
            if t0 <= t <= t1:
                return v0 + (v1 - v0) * (t - t0) / (t1 - t0)
        return pts[-1][1]

    return cap


left_cap = profile(cloth_rows("Left"))
right_rows = cloth_rows("Right")

moved = 0
max_disp = 0.0
total_disp = 0.0
for i, (bn, r, t, q) in right_rows.items():
    if r <= 0.070:
        continue
    cap = left_cap(bn, t) * 1.06
    if r <= cap:
        continue
    w = weights_of(i)
    chain_w = sum(w.get("mixamorig:Right%s" % x, 0.0) for x in ("Arm", "ForeArm", "Hand"))
    feather_r = min(1.0, max(0.0, (r - 0.070) / 0.020))
    feather_r = feather_r * feather_r * (3 - 2 * feather_r)
    feather_w = min(1.0, chain_w / 0.5)
    pull = feather_r * feather_w
    if pull <= 0:
        continue
    new_r = cap + (r - cap) * 0.25
    target_r = r + (new_r - r) * pull
    p = Vector(me.vertices[i].co)
    newp = q + (p - q) * (target_r / r)
    disp = (newp - p).length
    if disp > 1e-6:
        me.vertices[i].co = newp
        moved += 1
        total_disp += disp
        max_disp = max(max_disp, disp)

print("REPORT " + json.dumps({
    "verts_moved": moved,
    "max_disp": round(max_disp, 4),
    "mean_disp": round(total_disp / moved, 4) if moved else 0.0,
}))

# ---- Export (repair_silas_hem / fix_dead_pose discipline) ----
for a in bpy.data.actions:
    if "|" in a.name:
        a.name = a.name.rsplit("|", 1)[-1]
arm.data.pose_position = "POSE"
bpy.context.view_layer.update()
scene = bpy.context.scene
scene.render.fps = 30
scene.render.fps_base = 1.0
if arm.animation_data is None:
    arm.animation_data_create()
idle = next((a for a in bpy.data.actions if a.name.endswith("Idle")), None)
if idle is not None:
    arm.animation_data.action = idle
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=out_fbx,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=1.0,
    axis_forward="-Z",
    axis_up="Y",
    apply_unit_scale=True,
)
print("EXPORTED", out_fbx)
print("REMINDER: run normalize_stored_pose.py on the output to restore the BindPose stack")
