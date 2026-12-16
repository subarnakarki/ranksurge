"""boss-orc banner cloth gradient (plans/2026-12-16-device-fix-bossorc-kai.md).

Weight-only edit on the shipped game FBX. The qa-fix-all item-3 fix
(plans/2026-12-15-qa-fix-all-monsters.md) re-weighted the whole 1,245-vert
banner assembly rigidly to UpperChest to cure the arm-fling; on device the
587-vert cloth sheet then reads as one stiff slab rotating with the chest.
This tool keeps the pole, crossbar and hardware rigid on UpperChest (they
are rigid objects) and blends the CLOTH island down the spine chain by rest
height — top UpperChest 1.0, hem Spine/Hips — so the cloth articulates with
his back. No arm bones are touched, so the item-3 fling cannot return.
Bind pose, topology and clips are untouched; export mirrors
repair_cloth_weights.py (armature left in POSE position on the Idle action
so clips do not bake as the rest pose).

Usage:
  blender -b --factory-startup -noaudio --python repair_bossorc_banner.py -- \
      <in.fbx> <out.fbx> [export]
Without "export" the tool only reports the island classification (diagnosis).
"""

import bpy
import sys
from collections import defaultdict

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx = argv[0], argv[1]
do_export = len(argv) > 2 and argv[2] == "export"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH")

gname = {g.index: g.name for g in mesh.vertex_groups}


def weights_of(v):
    return {gname[g.group]: g.weight for g in v.groups if g.group in gname}


# --- banner assembly: verts carried ~fully by UpperChest (the item-3 fix) ---
assembly = [v.index for v in mesh.data.vertices if weights_of(v).get("UpperChest", 0.0) >= 0.9]
aset = set(assembly)
print(f"ASSEMBLY verts (UpperChest>=0.9): {len(assembly)}")

# --- islands (connected components over mesh edges, assembly verts only) ---
adj = defaultdict(list)
for e in mesh.data.edges:
    a, b = e.vertices
    if a in aset and b in aset:
        adj[a].append(b)
        adj[b].append(a)
seen = set()
islands = []
for s in assembly:
    if s in seen:
        continue
    stack, comp = [s], []
    seen.add(s)
    while stack:
        x = stack.pop()
        comp.append(x)
        for y in adj[x]:
            if y not in seen:
                seen.add(y)
                stack.append(y)
    islands.append(comp)
islands.sort(key=len, reverse=True)

dg = bpy.context.evaluated_depsgraph_get()
eo = mesh.evaluated_get(dg)
em = eo.to_mesh()
world = {v.index: eo.matrix_world @ v.co for v in em.vertices}
eo.to_mesh_clear()


def bbox_of(comp):
    xs = [world[i].x for i in comp]
    ys = [world[i].y for i in comp]
    zs = [world[i].z for i in comp]
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))


for i, comp in enumerate(islands):
    b = bbox_of(comp)
    area = (b[1] - b[0]) * (b[5] - b[4])
    print(f"ISLAND {i}: n={len(comp)} x {b[0]:.2f}..{b[1]:.2f} y {b[2]:.2f}..{b[3]:.2f} "
          f"z {b[4]:.2f}..{b[5]:.2f} footprint={area:.3f}")

# cloth = large island with the biggest x/z footprint (the hanging sheet);
# pole is thin in x, crossbar thin in z, hardware is tiny.
cloth = None
best = -1.0
for comp in islands:
    if len(comp) < 100:
        continue
    b = bbox_of(comp)
    area = (b[1] - b[0]) * (b[5] - b[4])
    if area > best:
        best, cloth = area, comp
assert cloth is not None, "no cloth island found"
cb = bbox_of(cloth)
print(f"CLOTH island: n={len(cloth)} z {cb[4]:.3f}..{cb[5]:.3f}")

# --- gradient anchors: t = 1 at cloth top, 0 at the hem ---
ANCHORS = [
    (1.00, {"UpperChest": 1.00}),
    (0.70, {"UpperChest": 0.60, "Chest": 0.40}),
    (0.45, {"Chest": 0.55, "Spine": 0.45}),
    (0.20, {"Spine": 0.60, "Hips": 0.40}),
    (0.00, {"Spine": 0.45, "Hips": 0.55}),
]


def gradient(t):
    for (t1, w1), (t0, w0) in zip(ANCHORS, ANCHORS[1:]):
        if t >= t0:
            k = 0.0 if t1 == t0 else (t - t0) / (t1 - t0)
            keys = set(w1) | set(w0)
            return {g: w0.get(g, 0.0) + (w1.get(g, 0.0) - w0.get(g, 0.0)) * k for g in keys}
    return dict(ANCHORS[-1][1])


zlo, zhi = cb[4], cb[5]
groups = {g.name: g for g in mesh.vertex_groups}
for name in ("UpperChest", "Chest", "Spine", "Hips"):
    assert name in groups, f"missing vertex group {name}"

changed = 0
for idx in cloth:
    v = mesh.data.vertices[idx]
    t = 0.0 if zhi == zlo else (world[idx].z - zlo) / (zhi - zlo)
    new = gradient(t)
    for g in list(v.groups):
        mesh.vertex_groups[gname[g.group]].remove([idx])
    for name, w in new.items():
        if w > 0.001:
            groups[name].add([idx], w, "REPLACE")
    changed += 1
print(f"CLOTH verts re-weighted: {changed}")

if do_export:
    arm.data.pose_position = "POSE"
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0
    if arm.animation_data is None:
        arm.animation_data_create()
    idle = next((a for a in bpy.data.actions if a.name.split("|")[-1] == "Idle"), None)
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
