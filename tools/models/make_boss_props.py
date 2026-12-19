#!/usr/bin/env python3
"""Builds the Goblin Warlord's cleaver and the Crimson Warlord's mace and banner as weapon props.

Why (plans/2026-12-19-meshy-models-new-art.md): Meshy's A-pose generation dropped both bosses'
weapons and the orc's banner. A prop on one bone cannot bend or stretch, unlike a weapon skinned
into the mesh (the Haru, Kai and Kofi failures in CLAUDE.md rules 6 and 12), so these are built as
props, the way the hunters' props are.

Authoring convention (HunterModels.WeaponProps / Hunter3D.WeaponProp): sized for a standard 3.3-unit
character (u = 1), grip at the origin, length along +Y in Unity (Blender +Z, exported with up = Y).
Each prop gets a small painted texture atlas (rusted iron, dark wood and leather, crimson cloth)
as <name>-base.jpg, which WeaponPropSetup turns into a material.

  blender -b --factory-startup -noaudio --python make_boss_props.py -- <out_dir>

Writes goblin-cleaver.fbx, orc-mace.fbx, orc-banner.fbx and their -base.jpg textures, and prints
each prop's measured tip (its farthest point along +Y), which MonsterModels registers.
"""

import bpy
import bmesh  # after bpy: bmesh is only importable once bpy has loaded
import json
import math
import os
import random
import sys
from mathutils import Matrix, Vector

# Atlas regions (u0, v0, u1, v1) on a 512 texture.
IRON, EDGE, WOOD, LEATHER, CLOTH, GOLD = (0, 0, .5, .5), (.5, 0, 1, .25), (.5, .25, 1, .5), (0, .5, .5, .75), (.5, .5, 1, 1), (0, .75, .5, 1)
COLOURS = {IRON: (88, 70, 58), EDGE: (150, 140, 128), WOOD: (74, 50, 32), LEATHER: (52, 36, 26), CLOTH: (128, 18, 22), GOLD: (150, 112, 52)}


def paint_atlas(path):
    random.seed(7)
    img = bpy.data.images.new("atlas", 512, 512)
    px = [0.0] * (512 * 512 * 4)
    for (u0, v0, u1, v1), (r, g, b) in COLOURS.items():
        for y in range(int(v0 * 512), int(v1 * 512)):
            for x in range(int(u0 * 512), int(u1 * 512)):
                n = random.uniform(-0.12, 0.12)
                rust = 0.18 if ((x * 7 + y * 13) % 97 < 9 and (r, g, b) in (COLOURS[IRON], COLOURS[EDGE])) else 0.0
                i = (y * 512 + x) * 4
                px[i] = min(1, max(0, r / 255 * (1 + n) + rust * 0.6))
                px[i + 1] = min(1, max(0, g / 255 * (1 + n) + rust * 0.2))
                px[i + 2] = min(1, max(0, b / 255 * (1 + n)))
                px[i + 3] = 1.0
    img.pixels = px
    img.filepath_raw = path
    img.file_format = 'JPEG'
    img.save()


def add_part(bm, geom_fn, region):
    """Run geom_fn(bm) -> new faces, then box-map those faces' UVs into the atlas region."""
    faces = geom_fn(bm)
    uv = bm.loops.layers.uv.verify()
    u0, v0, u1, v1 = region
    pts = [v.co for f in faces for v in f.verts]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    span = hi - lo
    for f in faces:
        n = f.normal
        a, b = (1, 2) if abs(n.x) >= max(abs(n.y), abs(n.z)) else ((0, 2) if abs(n.y) >= abs(n.z) else (0, 1))
        for l in f.loops:
            s = (l.vert.co[a] - lo[a]) / max(span[a], 1e-6)
            t = (l.vert.co[b] - lo[b]) / max(span[b], 1e-6)
            l[uv].uv = (u0 + 0.02 + s * (u1 - u0 - 0.04), v0 + 0.02 + t * (v1 - v0 - 0.04))


def cyl(r, z0, z1, seg=10, r1=None):
    def fn(bm):
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r1 is None else r1,
                                    depth=z1 - z0, matrix=Matrix.Translation((0, 0, (z0 + z1) / 2)))
        return list({f for v in res["verts"] for f in v.link_faces})
    return fn


def box(cx, cy, cz, sx, sy, sz, rot=None):
    def fn(bm):
        m = Matrix.Translation((cx, cy, cz)) @ (rot or Matrix.Identity(4)) @ Matrix.Diagonal((sx, sy, sz, 1))
        res = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
        return list({f for v in res["verts"] for f in v.link_faces})
    return fn


def blade_profile(bm, pts, thick):
    """Extrude a 2D outline (x, z) into a slab of the given thickness along Y."""
    vs_f = [bm.verts.new((x, -thick / 2, z)) for x, z in pts]
    vs_b = [bm.verts.new((x, thick / 2, z)) for x, z in pts]
    faces = [bm.faces.new(vs_f), bm.faces.new(list(reversed(vs_b)))]
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((vs_f[i], vs_f[j], vs_b[j], vs_b[i])))
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return faces


def build(name, parts, out_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    for fn, region in parts:
        add_part(bm, fn, region)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    tex = os.path.join(out_dir, name + "-base.jpg")
    paint_atlas(tex)
    mat = bpy.data.materials.new(name + "-mat")
    mat.use_nodes = True
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(tex)
    mat.node_tree.links.new(node.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    me.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=os.path.join(out_dir, name + ".fbx"), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
                             path_mode='STRIP')
    zs = [v.co.z for v in me.vertices]
    return {"name": name, "tip": round(max(zs), 3), "butt": round(min(zs), 3),
            "width": round(max(v.co.x for v in me.vertices) - min(v.co.x for v in me.vertices), 3),
            "tris": sum(len(p.vertices) - 2 for p in me.polygons)}


def main():
    out_dir = sys.argv[sys.argv.index("--") + 1]
    os.makedirs(out_dir, exist_ok=True)
    report = []

    # Goblin Warlord's cleaver: a huge rusty notched cleaver-blade on a short wrapped haft.
    def cleaver_blade(bm):
        pts = [(-0.06, 0.34), (0.40, 0.30), (0.46, 0.55), (0.42, 0.62), (0.47, 0.70), (0.44, 1.05), (0.48, 1.12),
               (0.40, 1.62), (0.10, 1.74), (-0.08, 1.70), (-0.10, 0.34)]
        return blade_profile(bm, pts, 0.05)
    report.append(build("goblin-cleaver", [
        (cyl(0.045, -0.30, 0.36), LEATHER),
        (cyl(0.06, -0.36, -0.28), IRON),
        (box(0.0, 0, 0.36, 0.16, 0.10, 0.07), IRON),
        (cleaver_blade, IRON),
        (box(0.44, 0, 1.0, 0.03, 0.055, 1.1), EDGE),
    ], out_dir))

    # Crimson Warlord's mace: an iron-banded haft and a spiked crimson-lacquered head.
    def spikes(bm):
        faces = []
        for i in range(8):
            a = i * math.pi / 4
            for z in (1.32, 1.52):
                d = Vector((math.cos(a + (0.4 if z > 1.4 else 0)), math.sin(a + (0.4 if z > 1.4 else 0)), 0))
                m = Matrix.Translation(d * 0.24 + Vector((0, 0, z))) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
                res = bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=0.05, radius2=0.0, depth=0.16, matrix=m)
                faces += list({f for v in res["verts"] for f in v.link_faces})
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=0.06, radius2=0.0, depth=0.2,
                                    matrix=Matrix.Translation((0, 0, 1.78)))
        faces += list({f for v in res["verts"] for f in v.link_faces})
        return faces
    report.append(build("orc-mace", [
        (cyl(0.05, -0.30, 1.20), WOOD),
        (cyl(0.065, -0.10, 0.10), LEATHER),
        (cyl(0.07, 0.60, 0.68), IRON),
        (cyl(0.22, 1.18, 1.68, 10, 0.17), CLOTH),
        (cyl(0.235, 1.30, 1.36), IRON),
        (cyl(0.215, 1.52, 1.58), IRON),
        (spikes, EDGE),
    ], out_dir))

    # Crimson Warlord's banner, worn on his back: a tall pole and a tattered red flag with a crossbar.
    def flag(bm):
        pts = [(0.05, 2.55), (0.75, 2.55), (0.75, 1.70), (0.62, 1.58), (0.52, 1.76), (0.40, 1.52), (0.28, 1.72),
               (0.16, 1.55), (0.05, 1.66)]
        return blade_profile(bm, pts, 0.015)
    report.append(build("orc-banner", [
        (cyl(0.035, 0.0, 2.75), WOOD),
        (box(0.40, 0, 2.58, 0.80, 0.05, 0.05), WOOD),
        (cyl(0.06, 2.75, 2.92, 6, 0.0), GOLD),
        (flag, CLOTH),
    ], out_dir))

    print("PROPS " + json.dumps(report))


if __name__ == "__main__":
    main()
