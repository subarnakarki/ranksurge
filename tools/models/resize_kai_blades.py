#!/usr/bin/env python3
"""Re-author Kai's rank blade props to the reference proportions (in place).

Written for plans/2026-12-15-kai-battle-weapon.md. The six kai-blade-{e..s}
props shipped with the tip at +1.55 from the grip and a total span of ~1.9
units at u=1 — 47% of a hunter's height, a longsword where the design
reference (weapon-refs/kai-blade-s.png) shows a short broad dagger with the
blade about twice the grip. In the battle idle the over-long blade hung down
Kai's leg to the floor.

The fix compresses only the geometry above the guard plane (z = 0.25 in the
props' authored frame, grip at the origin, length along +Z) by 0.52 along the
length axis: tip +1.55 -> +0.926, pommels and grips untouched, UVs preserved.
The registered reach follows in Hunter3D.BuildKaiWeapon (_tip 0.92) and in
ModelQaTests (KaiBladeReach 0.92).

Usage:
  blender -b --factory-startup -noaudio --python resize_kai_blades.py -- \
      <prop.fbx> <out.fbx>
"""

import bpy
import sys

PLANE, K = 0.25, 0.52


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out = argv[0], argv[1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    me = mesh.data
    moved = 0
    for v in me.vertices:
        if v.co.z > PLANE:
            v.co.z = PLANE + (v.co.z - PLANE) * K
            moved += 1
    zs = [v.co.z for v in me.vertices]
    print(f"RESIZED {src} moved={moved} zmax={max(zs):.3f} zmin={min(zs):.3f}")
    # Match the weapon pipeline: no materials or images in the shipped FBX
    # (WeaponPropSetup builds the material from the separate base map).
    me.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.export_scene.fbx(
        filepath=out,
        object_types={"MESH"},
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
    )


if __name__ == "__main__":
    main()
