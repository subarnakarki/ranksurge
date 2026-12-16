#!/usr/bin/env python3
"""Move a mis-weighted in-mesh weapon island onto its hand bone (Rank Surge
model repair, plans/2026-12-15-qa-fix-all-props.md).

Two API-batch hunters carry a weapon island skinned partly to an unrelated
leg/foot bone, so the weapon tears in animation (the kai-remnant disease):
- jax: the torch-mace island (1,319 verts) is LeftHand except a 219-vert
  chunk at his right thigh dominant-weighted to RightUpLeg. In Attack the
  chunk stays with the thigh and floats mid-frame, detached from the mace.
- hollis: the sledgehammer island (553 verts) is RightHand/RightForeArm
  except 343 verts dominant-weighted to RightToeBase. In Attack the hammer
  head flies with his foot.

The repair finds the connected island that carries BOTH the hand bone and
the wrong bone as dominant weights, and moves the wrong bone's weight on
that island's verts onto the hand bone, preserving each vert's total
weight and every other weight. Bind pose, topology, textures and all
clips are untouched (weights-only edit, merge_hunter.py's exporter
settings, armature flipped to POSE before export — see
repair_silas_hem.py for why). It also prints the ModeledWeapon tip for the
island: the farthest island vert carried by the hand bone from the hand
bone's head, as fractions of the model's vertex height in the
measure_tip2.py convention (right = -x/H, up = z/H, forward = -y/H).

Usage:
  blender -b --factory-startup -noaudio --python repair_weapon_weights.py -- \
      <in.fbx> <out.fbx> <hand_bone> <wrong_bone>
"""
import bpy
import json
import sys
from collections import Counter, defaultdict

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx, HAND, WRONG = argv[0], argv[1], argv[2], argv[3]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
me = mesh.data
arm.data.pose_position = "REST"
bpy.context.view_layer.update()

gname = {g.index: g.name for g in mesh.vertex_groups}


def dominant(v):
    best, bw = None, 0.0
    for g in v.groups:
        if g.weight > bw:
            bw, best = g.weight, gname[g.group]
    return best


parent = list(range(len(me.vertices)))


def find(x):
    while parent[x] != x:
        parent[x] = parent[parent[x]]
        x = parent[x]
    return x


def union(a, b):
    ra, rb = find(a), find(b)
    if ra != rb:
        parent[ra] = rb


for p in me.polygons:
    vs = list(p.vertices)
    for v in vs[1:]:
        union(vs[0], v)

comps = defaultdict(list)
for v in me.vertices:
    comps[find(v.index)].append(v.index)

target = None
for comp in comps.values():
    doms = Counter(dominant(me.vertices[i]) for i in comp)
    if doms.get(HAND, 0) > 0 and doms.get(WRONG, 0) > 0:
        target = comp
        print(f"ISLAND {len(comp)} verts, dominant groups: {doms.most_common(5)}")
        break
if target is None:
    raise SystemExit(f"no island carries both {HAND} and {WRONG}")

wrong_g = mesh.vertex_groups[WRONG]
hand_g = mesh.vertex_groups[HAND]
moved_verts, moved_weight = 0, 0.0
for i in target:
    v = me.vertices[i]
    w = {gname[g.group]: g.weight for g in v.groups if g.group in gname}
    cur = w.get(WRONG, 0.0)
    if cur <= 0.0:
        continue
    wrong_g.add([i], 0.0, "REPLACE")
    hand_g.add([i], w.get(HAND, 0.0) + cur, "REPLACE")
    moved_verts += 1
    moved_weight += cur
print(f"MOVED {moved_verts} verts, {moved_weight:.1f} total weight {WRONG} -> {HAND}")

# ModeledWeapon tip: farthest island vert carried (>0.5) by the hand bone,
# from the hand bone's head, in the gate's fraction convention.
allv = [mesh.matrix_world @ v.co for v in me.vertices]
H = max(p.z for p in allv) - min(p.z for p in allv)
z0 = min(p.z for p in allv)
head = arm.matrix_world @ arm.data.bones[HAND].head_local
gi = hand_g.index
best, bd = None, -1.0
for i in target:
    w = next((g.weight for g in me.vertices[i].groups if g.group == gi), 0.0)
    if w < 0.5:
        continue
    p = mesh.matrix_world @ me.vertices[i].co
    d = (p - head).length
    if d > bd:
        bd, best = d, p
print("TIP " + json.dumps({
    "bone": HAND, "world": [round(c, 3) for c in best], "dist": round(bd, 3),
    "right": round(-best.x / H, 4), "up": round((best.z - z0) / H, 4),
    "forward": round(-best.y / H, 4), "height": round(H, 3)}))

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
