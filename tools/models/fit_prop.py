#!/usr/bin/env python3
"""Fits a Meshy weapon generation to the game's prop convention (Rank Surge model pipeline).

Used for the boss props that replaced the low-poly make_boss_props.py builds
(plans/2026-12-19-meshy-models-new-art.md, v1.2). The prop convention (Hunter3D.WeaponProp,
MonsterModel3D.AttachProps) is: grip at the origin, length along +Y in Unity (Blender +Z), sized so
its farthest point along +Y is the registered tip at u = 1.

Steps: import the GLB with its UV seams welded, decimate to a triangle budget, turn the longest axis
upright, put the narrower end (the haft) at the bottom, set the grip a fraction of the length above
that end, scale so the tip lands exactly on the registered reach, and export FBX (up = Y) plus the
base colour map as <name>-base.jpg (1024).

  blender -b --factory-startup -noaudio --python fit_prop.py -- \
      <in.glb> <out_dir> <name> <tip> [--tris 6000] [--grip 0.10]
"""

import bpy
import bmesh  # noqa: F401  (bmesh is importable once bpy has loaded)
import json
import math
import os
import sys
from mathutils import Matrix, Vector


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out_dir, name, tip = argv[0], argv[1], argv[2], float(argv[3])
    tris = int(argv[argv.index("--tris") + 1]) if "--tris" in argv else 6000
    grip = float(argv[argv.index("--grip") + 1]) if "--grip" in argv else 0.10
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src, merge_vertices=True)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in list(bpy.context.scene.objects):
        if o is not obj:
            bpy.data.objects.remove(o, do_unlink=True)

    n = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if n > tris:
        m = obj.modifiers.new("d", 'DECIMATE')
        m.ratio = tris / n
        m.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier="d")

    # Longest axis upright.
    vs = [v.co.copy() for v in obj.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    span = hi - lo
    axis = max(range(3), key=lambda i: span[i])
    if axis == 0:
        obj.data.transform(Matrix.Rotation(math.radians(90), 4, 'Y'))
    elif axis == 1:
        obj.data.transform(Matrix.Rotation(math.radians(-90), 4, 'X'))
    vs = [v.co.copy() for v in obj.data.vertices]
    zmin, zmax = min(v.z for v in vs), max(v.z for v in vs)
    L = zmax - zmin

    def width(z0, z1):
        sl = [v for v in vs if z0 <= v.z <= z1]
        if not sl:
            return 0.0
        return max(max(v.x for v in sl) - min(v.x for v in sl), max(v.y for v in sl) - min(v.y for v in sl))

    # The haft is the narrower end: compare the end fifths, ignoring the pommel tip itself.
    bottom = width(zmin + 0.05 * L, zmin + 0.25 * L)
    top = width(zmax - 0.25 * L, zmax - 0.05 * L)
    if bottom > top:
        obj.data.transform(Matrix.Rotation(math.radians(180), 4, 'X'))
        vs = [v.co.copy() for v in obj.data.vertices]
        zmin, zmax = min(v.z for v in vs), max(v.z for v in vs)

    # Grip a fraction of the length above the haft end, centred on the haft's cross-section there.
    gz = zmin + grip * L
    ring = [v for v in vs if abs(v.z - gz) < 0.03 * L] or vs
    gc = Vector((sum(v.x for v in ring) / len(ring), sum(v.y for v in ring) / len(ring), gz))
    obj.data.transform(Matrix.Translation(-gc))
    s = tip / max(v.co.z for v in obj.data.vertices)
    obj.data.transform(Matrix.Diagonal((s, s, s, 1)))
    obj.data.update()

    # Base colour map next to the FBX.
    tex = None
    mat = obj.data.materials[0] if obj.data.materials else None
    if mat and mat.use_nodes:
        bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is not None:
            for link in bsdf.inputs["Base Color"].links:
                if link.from_node.type == 'TEX_IMAGE':
                    tex = link.from_node.image
    tex_out = None
    if tex is not None:
        tex.scale(1024, 1024)
        tex_out = os.path.join(out_dir, name + "-base.jpg")
        tex.filepath_raw = tex_out
        tex.file_format = 'JPEG'
        tex.save()

    obj.name = name
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out_dir, name + ".fbx"), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
                             path_mode='STRIP')
    vz = [v.co.z for v in obj.data.vertices]
    print("PROP " + json.dumps({
        "name": name, "tip": round(max(vz), 3), "butt": round(min(vz), 3),
        "tris": sum(len(p.vertices) - 2 for p in obj.data.polygons), "texture": tex_out}))


if __name__ == "__main__":
    main()
