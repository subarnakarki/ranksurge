#!/usr/bin/env python3
"""Re-weight Silas's coat-hem fringe off the shin/foot bones (Rank Surge model repair).

The shipped pack skinned the long coat's hem to the shin and foot bones, so
Idle1's leg pose swung the hem 0.175 below his grounded soles — the model QA
gate's grounding failure (plans/2026-12-15-hunter-qa-fixes.md §7), which no
GroundOffsets entry can fix because the feet metric's reference floor is the
hem itself.

The repair moves the below-knee weight (Leg/Foot/ToeBase of each side) of the
loose-cloth verts — leg-chain weight >= 0.5, more than 0.12 from the leg bone
capsules at bind, below the knee line — onto that side's thigh (UpLeg),
feathered by bind height (full at z <= 0.12, none at the knee). The coat
panels then drape over the thighs the way the garment actually hangs, while
pants and boots (which hug the capsules) keep their leg skinning.

Why the thigh and not the pelvis: a Hips-anchored variant was measured first
and rejected — the pelvis pitches in the shared Attack crouch, spearing a
pelvis-hung hem to -0.369 at the gate's own 55% dip sample and pushing the
dip ratio to 0.901 against the 0.92 band edge. Thigh anchoring passes every
gate metric with margin (residual +0.003, feet 8.5%/9.6%, dip 0.717); its
only residual penetration is a few deep-lunge frames of one-shot clips
(worst -0.174 at Attack 75%), where the panel over the lunging leg sweeps
the floor mid-motion instead of hanging through it in every idle.

Bind pose, topology, the jiggle sway layer and all 15 clips are untouched
(verified: max bind-vertex drift 0.000000, tris and jiggle identical); only
vertex weights change. Export uses merge_hunter.py's FBX settings, and a
no-op round-trip of the shipped file was verified transparent first
(gate numbers reproduce to <= 0.0004). NOTE: the bake samples the evaluated
pose — the armature must be in POSE position at export, or every clip bakes
as the rest pose.

Usage:
  blender -b --factory-startup -noaudio --python repair_silas_hem.py -- \
      <in.fbx> <out.fbx> <map: game|meshy> export thigh

The "meshy" map applies the same edit to the source pack's rigged.fbx
(~/workspace/api-models/silas/) so a future re-merge keeps the fix.
"""

import bpy
import json
import sys

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx, mapname = argv[0], argv[1], argv[2]
do_export = len(argv) > 3 and argv[3] == "export"
mode = argv[4] if len(argv) > 4 else "thigh"

if mapname == "game":
    HIPS = "mixamorig:Hips"
    LEG = {"L": ["mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
           "R": ["mixamorig:RightUpLeg", "mixamorig:RightLeg", "mixamorig:RightFoot", "mixamorig:RightToeBase"]}
    MOVE = ["mixamorig:LeftLeg", "mixamorig:RightLeg", "mixamorig:LeftFoot", "mixamorig:RightFoot",
            "mixamorig:LeftToeBase", "mixamorig:RightToeBase"]
    KNEE = ("mixamorig:LeftLeg", "mixamorig:RightLeg")
else:  # meshy source names (merge_hunter.py BONE_MAP)
    HIPS = "Hips"
    LEG = {"L": ["LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes"],
           "R": ["RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"]}
    MOVE = ["LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot", "LeftToes", "RightToes"]
    KNEE = ("LeftLowerLeg", "RightLowerLeg")
ALL_LEG = LEG["L"] + LEG["R"]


def seg_dist(p, a, b):
    ab = b - a
    d = ab.length_squared
    t = 0.0 if d == 0 else max(0.0, min(1.0, (p - a).dot(ab) / d))
    return (p - (a + ab * t)).length


def smoothstep(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3.0 - 2.0 * t)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
arm.data.pose_position = "REST"
bpy.context.view_layer.update()

dg = bpy.context.evaluated_depsgraph_get()
eo = mesh.evaluated_get(dg)
em = eo.to_mesh()
bind_z = [(eo.matrix_world @ v.co).z for v in em.vertices]
eo.to_mesh_clear()
height = max(bind_z) - min(bind_z)
s = height / 1.9  # thresholds were tuned in game units (height 1.9)


def bone_world(name):
    b = arm.data.bones.get(name)
    return (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) if b else None


chains = {}
for side, names in LEG.items():
    pts = [bone_world(n)[0] for n in names]
    pts.append(bone_world(names[-1])[1])
    chains[side] = [(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]
knee_z = 0.5 * (bone_world(KNEE[0])[0].z + bone_world(KNEE[1])[0].z)

DIST_MIN = 0.12 * s
Z_LO = 0.12 * s + min(bind_z)   # full transfer at/below this height
Z_HI = knee_z + 0.05 * s        # no transfer at/above the knee line

gname = {g.index: g.name for g in mesh.vertex_groups}
mw = mesh.matrix_world
selected = []
for v in mesh.data.vertices:
    w = {gname[g.group]: g.weight for g in v.groups if g.group in gname}
    if sum(w.get(n, 0.0) for n in ALL_LEG) < 0.5:
        continue
    p = mw @ v.co
    d = min(min(seg_dist(p, a, b) for a, b in chains[side]) for side in "LR")
    if d <= DIST_MIN or p.z >= Z_HI:
        continue
    t = 1.0 - smoothstep(Z_LO, Z_HI, p.z)
    if t > 0.0:
        selected.append((v.index, w, t))

print("SELECTED %d verts (height %.3f, knee_z %.3f)" % (len(selected), height, knee_z))

if do_export:
    moved_per_bone = {}
    move_gs = {n: mesh.vertex_groups[n] for n in MOVE if n in mesh.vertex_groups}
    if mode == "thigh":
        side_of = {}
        for names in LEG.values():
            for n in names[1:]:
                side_of[n] = names[0]
        for idx, w, t in selected:
            add = {}
            for n, g in move_gs.items():
                cur = w.get(n, 0.0)
                if cur <= 0.0:
                    continue
                mv = cur * t
                add[side_of[n]] = add.get(side_of[n], 0.0) + mv
                moved_per_bone[n] = moved_per_bone.get(n, 0.0) + mv
                g.add([idx], cur - mv, "REPLACE")
            for tgt, amt in add.items():
                if amt > 0.0:
                    mesh.vertex_groups[tgt].add([idx], w.get(tgt, 0.0) + amt, "REPLACE")
    else:  # hips (measured and rejected — kept for the record)
        hips_g = mesh.vertex_groups[HIPS]
        for idx, w, t in selected:
            add_hips = 0.0
            for n, g in move_gs.items():
                cur = w.get(n, 0.0)
                if cur <= 0.0:
                    continue
                mv = cur * t
                add_hips += mv
                moved_per_bone[n] = moved_per_bone.get(n, 0.0) + mv
                g.add([idx], cur - mv, "REPLACE")
            if add_hips > 0.0:
                hips_g.add([idx], w.get(HIPS, 0.0) + add_hips, "REPLACE")
    print("MOVED per bone:", json.dumps({k: round(v, 1) for k, v in sorted(moved_per_bone.items())}))

    # The bake samples the evaluated pose: exporting in REST pose position
    # would bake the rest pose into every clip.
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
