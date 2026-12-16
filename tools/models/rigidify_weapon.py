#!/usr/bin/env python3
"""Rigidify an in-mesh weapon that was split-weighted across bones
(Rank Surge model repair, plans/2026-12-16-device-fix-bossorc-kai.md).

Meshy auto-skinning weights rigid props by proximity, so blades and shafts
end up blended onto whatever bones are near them at bind — a face bone
(sera's greatsword: 19% average weight on `headfront`), a leg (ines's and
suki's staffs), the spine (jax's mace). The weapon then flexes and bends in
every pose: a best-fit-rigid (Kabsch) test on sera's sword island measured
9.0% internal deformation in CombatIdle. A rigid weapon must be carried by
ONE bone.

Modes:
  island <bone> <r> <u> <f>
      Find the connected island containing the vert nearest the registered
      ModeledWeapon tip (fractions of height, measure_tip2 convention) and
      set every vert on it to <bone> at weight 1.0.
  island-idx-move <target> <index> <wrong1,wrong2,...>
      On the island with the given size-rank index (0 = largest), fold the
      listed bones' weights into <target> (the repair_weapon_weights.py
      pattern, for islands fused with body geometry where only the foreign
      bones' share is wrong — e.g. a staff whose lower shaft was glued to
      the leg it passes).
  subset <bone> <handbone>
      For weapons fused into the body island: every vert DOMINANT-weighted
      to <bone> and farther than 0.15 * height from <handbone>'s head (i.e.
      the blade/shaft beyond the fist, not the hand itself) is set to
      <bone> at 1.0, clearing secondary bleeds (silas's scythe: 24% average
      weight on Head).

Weights-only edit: bind pose, topology, UVs, textures and clips are
untouched. Export mirrors repair_weapon_weights.py (POSE position before
export, an Idle action selected, bake all actions, simplify 1.0).

Usage:
  blender -b --factory-startup -noaudio --python rigidify_weapon.py -- \
      <in.fbx> <out.fbx> island <bone> <r> <u> <f>
  blender -b --factory-startup -noaudio --python rigidify_weapon.py -- \
      <in.fbx> <out.fbx> island-idx-move <target> <index> <wrong1,wrong2>
  blender -b --factory-startup -noaudio --python rigidify_weapon.py -- \
      <in.fbx> <out.fbx> subset <bone> <handbone>
"""
import bpy
import json
import sys
from collections import Counter, defaultdict

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx, mode = argv[0], argv[1], argv[2]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
me = mesh.data
gname = {g.index: g.name for g in mesh.vertex_groups}


def dominant(v):
    best, bw = None, 0.0
    for g in v.groups:
        if g.weight > bw:
            bw, best = g.weight, gname[g.group]
    return best


# connected components via polygon union-find (repair_weapon_weights.py)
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
islands = sorted(comps.values(), key=len, reverse=True)

world = [mesh.matrix_world @ v.co for v in me.vertices]
H = max(p.z for p in world) - min(p.z for p in world)

target_verts = []
if mode == "island":
    BONE = argv[3]
    tip = tuple(float(x) for x in argv[4:7])
    best, bd = None, 1e9
    for i, p in enumerate(world):
        d = ((-p.x / H) - tip[0]) ** 2 + ((p.z / H) - tip[1]) ** 2 + ((-p.y / H) - tip[2]) ** 2
        if d < bd:
            bd, best = d, i
    isl = next(c for c in islands if best in c)
    print(f"ISLAND {len(isl)} verts, dominant: {Counter(dominant(me.vertices[i]) for i in isl).most_common(5)}")
    target_verts = isl
    for i in target_verts:
        v = me.vertices[i]
        for g in list(v.groups):
            if gname[g.group] != BONE:
                mesh.vertex_groups[gname[g.group]].add([i], 0.0, "REPLACE")
        mesh.vertex_groups[BONE].add([i], 1.0, "REPLACE")
    print(f"RIGIDIFIED {len(target_verts)} verts -> {BONE} 1.0")
elif mode == "island-idx-move":
    TARGET, idx = argv[3], int(argv[4])
    WRONG = argv[5].split(",")
    isl = islands[idx]
    print(f"ISLAND[{idx}] {len(isl)} verts, dominant: {Counter(dominant(me.vertices[i]) for i in isl).most_common(5)}")
    target_g = mesh.vertex_groups[TARGET]
    for wname in WRONG:
        wg = mesh.vertex_groups[wname]
        moved, mw = 0, 0.0
        for i in isl:
            v = me.vertices[i]
            w = {gname[g.group]: g.weight for g in v.groups if g.group in gname}
            cur = w.get(wname, 0.0)
            if cur <= 0.0:
                continue
            wg.add([i], 0.0, "REPLACE")
            target_g.add([i], w.get(TARGET, 0.0) + cur, "REPLACE")
            moved += 1
            mw += cur
        print(f"MOVED {moved} verts, {mw:.1f} weight {wname} -> {TARGET}")
    target_verts = isl
elif mode == "subset":
    BONE, HAND = argv[3], argv[4]
    head = arm.matrix_world @ arm.data.bones[HAND].head_local
    thr = 0.15 * H
    target_verts = [i for i in range(len(me.vertices))
                    if dominant(me.vertices[i]) == BONE and (world[i] - head).length > thr]
    print(f"SUBSET {len(target_verts)} verts dominant {BONE} beyond {thr:.2f} of {HAND}")
    for i in target_verts:
        v = me.vertices[i]
        for g in list(v.groups):
            if gname[g.group] != BONE:
                mesh.vertex_groups[gname[g.group]].add([i], 0.0, "REPLACE")
        mesh.vertex_groups[BONE].add([i], 1.0, "REPLACE")
    print(f"RIGIDIFIED {len(target_verts)} verts -> {BONE} 1.0")
else:
    raise SystemExit(f"unknown mode {mode}")

# Export (repair_weapon_weights.py settings): POSE so the bake does not
# flatten every clip into the rest pose; an Idle action selected.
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
