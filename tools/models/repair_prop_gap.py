#!/usr/bin/env python3
"""Close a detachment gap in a weapon prop FBX by translating one side of it
(Rank Surge prop repair, plans/2026-12-15-qa-fix-all-props.md).

Two props shipped with a floating piece:
- kai-blade-s: the grip island (all verts z < +0.17) ends at z +0.149 while
  the blade/guard islands start at +0.193 — a 0.044 air gap. Moving the grip
  +0.055 z overlaps the blade base by 0.008 and keeps the tip at exactly
  +0.926 (the PR #158 registration).
- eira-glaive: the pommel island (all verts z < -0.55) spans -0.87...-0.606
  while the next shaft segment starts at -0.49 — a 0.116 air gap. Moving it
  +0.13 z overlaps the shaft by 0.014; the tip (+2.03) is untouched.

The selection is a plain z threshold because each floating piece is the
only geometry in its z band (verified by welded loose-part analysis).
Translation only: UVs, texture, topology and every other vertex are
bit-identical. Export uses process_prop.py's FBX settings, the same ones
the shipped props were authored with.

Usage:
  blender -b --factory-startup -noaudio --python repair_prop_gap.py -- \
      <in.fbx> <out.fbx> <z_threshold> <dz> <below|above>
"""
import bpy
import sys

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, out_fbx = argv[0], argv[1]
threshold, dz = float(argv[2]), float(argv[3])
side = argv[4] if len(argv) > 4 else "below"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
obj = next(o for o in bpy.context.scene.objects if o.type == "MESH")

moved = 0
lo_before = min(v.co.z for v in obj.data.vertices)
hi_before = max(v.co.z for v in obj.data.vertices)
for v in obj.data.vertices:
    hit = v.co.z < threshold if side == "below" else v.co.z > threshold
    if hit:
        v.co.z += dz
        moved += 1
print(f"MOVED {moved} verts by {dz:+.3f} z ({side} {threshold:+.3f}); "
      f"span z {lo_before:+.3f}..{hi_before:+.3f} -> "
      f"{min(v.co.z for v in obj.data.vertices):+.3f}..{max(v.co.z for v in obj.data.vertices):+.3f}")

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, apply_unit_scale=True,
                         bake_space_transform=False, path_mode="ABSOLUTE", embed_textures=False)
print("EXPORTED", out_fbx)
