#!/usr/bin/env python3
"""Cloak and long-coat weight repair for Kai's boss-inherited rank models (plans/2026-12-19-meshy-models-new-art.md).

The stretch gate (tools/models/stretch_check.py) failed four of the regenerated Kai ranks: kai-b 6231
(was 153), kai-c 2697, kai-s 957, kai-a 834. Diagnosis on kai-b's worst Attack frame: the stretched edges
are cloak and coat vertices that Meshy's rigger weighted to the arm and thigh bones. The fur cloak hangs
beside the A-pose arms, and the coat skirts hang beside the thighs. When a limb swings, it drags those
panels out with it.

Weight-only edit on the shipped game FBX (mixamorig names); bind pose, topology and clips are untouched.
For every vertex carrying arm (Arm, ForeArm) or leg (UpLeg, Leg) weight, the distance to that limb's bone
segment at bind is measured. A vertex well clear of the limb is cloth, not limb. Its limb weight moves to
the spine bone at its height (Hips, Spine, Spine1 or Spine2), feathered by distance: none inside the
limb's radius, all of it past 1.6 times that radius. Hands, feet and the limbs themselves stay as they
were. Export settings match merge_hunter.py and repair_cloth_weights.py (armature left in POSE position).

  blender -b --factory-startup -noaudio --python repair_cloak_weights.py -- \
      <in.fbx> <out.fbx> [--arm 0.045] [--leg 0.07]

Radii are fractions of the model's bind height. Prints how many vertices and how much weight moved.
"""

import bpy
import sys
from mathutils import Vector

P = "mixamorig:"
LIMBS = {
    "arm": [P + s for s in ("LeftArm", "LeftForeArm", "RightArm", "RightForeArm")],
    "leg": [P + s for s in ("LeftUpLeg", "LeftLeg", "RightUpLeg", "RightLeg")],
}
SPINE = [P + s for s in ("Hips", "Spine", "Spine1", "Spine2")]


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


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    in_fbx, out_fbx = argv[0], argv[1]
    r_arm = float(argv[argv.index("--arm") + 1]) if "--arm" in argv else 0.045
    r_leg = float(argv[argv.index("--leg") + 1]) if "--leg" in argv else 0.07
    # --limbs arm,leg | leg | none: which limb weights may move to the spine.
    limbs = (argv[argv.index("--limbs") + 1] if "--limbs" in argv else "arm,leg").split(",")
    # --smooth N: then smooth every deform group N passes (Blender's vertex-group smooth), which softens the
    # sharp weight jumps between neighbouring vertices that tear edges in deep poses.
    smooth = int(argv[argv.index("--smooth") + 1]) if "--smooth" in argv else 0

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=in_fbx)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    dg = bpy.context.evaluated_depsgraph_get()
    eo = mesh.evaluated_get(dg)
    em = eo.to_mesh()
    bind = [eo.matrix_world @ v.co for v in em.vertices]
    eo.to_mesh_clear()
    zs = [p.z for p in bind]
    height = max(zs) - min(zs)

    def seg(name):
        b = arm.data.bones[name]
        return arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local

    segs = {n: seg(n) for key, grp in LIMBS.items() if key in limbs for n in grp if arm.data.bones.get(n)}
    radius = {n: (r_arm if n in LIMBS["arm"] else r_leg) * height for n in segs}
    spine = [(n, (arm.matrix_world @ arm.data.bones[n].head_local).z) for n in SPINE if arm.data.bones.get(n)]

    def spine_for(z):
        return min(spine, key=lambda s: abs(s[1] - z))[0]

    names = {g.index: g.name for g in mesh.vertex_groups}
    groups = {g.name: g for g in mesh.vertex_groups}
    for n, _ in spine:
        if n not in groups:
            groups[n] = mesh.vertex_groups.new(name=n)

    moved_verts, moved_total = 0, 0.0
    for v in mesh.data.vertices:
        ws = {names[g.group]: g.weight for g in v.groups}
        p = bind[v.index]
        take = 0.0
        new = dict(ws)
        for n, w in ws.items():
            if n not in segs or w <= 0:
                continue
            d = seg_dist(p, *segs[n])
            f = smoothstep(radius[n], 1.6 * radius[n], d)
            if f > 0:
                new[n] = w * (1 - f)
                take += w * f
        if take <= 1e-6:
            continue
        tgt = spine_for(p.z)
        new[tgt] = new.get(tgt, 0.0) + take
        for n, w in new.items():
            g = groups[n]
            if w <= 1e-6:
                g.remove([v.index])
            else:
                g.add([v.index], w, "REPLACE")
        moved_verts += 1
        moved_total += take
    if smooth > 0:
        bpy.ops.object.select_all(action="DESELECT")
        mesh.select_set(True)
        bpy.context.view_layer.objects.active = mesh
        bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
        bpy.ops.object.vertex_group_smooth(group_select_mode="ALL", factor=0.5, repeat=smooth, expand=0.0)
        bpy.ops.object.vertex_group_normalize_all(lock_active=False)
        bpy.ops.object.mode_set(mode="OBJECT")
    print("MOVED %d verts, total weight %.1f (arm r %.3f, leg r %.3f of height)" % (moved_verts, moved_total, r_arm, r_leg))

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


if __name__ == "__main__":
    main()
