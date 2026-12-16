#!/usr/bin/env python3
"""Face-level removal of Kai's fused in-mesh weapon remnants (kai-c, kai-d, kai-e).

Written for plans/2026-12-15-qa-fix-all-kai-remnants.md. PR #158's
strip_kai_remnants.py removed the detached remnant islands on kai-s/a/b but
had to leave three ranks whose remnants are fused to the hand/body:

  kai-c: forearm + gloved hand + dagger are one 1,393-vert island. The blade
         is the island's thin tail beyond the grip and is textured pale
         silver (low saturation, mid/high luminance) with pale-gold runes,
         while the glove is near-black and the fingers are peach — so a
         seed-and-flood over blade-coloured faces inside a spatial gate
         removes the blade and stops at the grip.
  kai-d: a full sword fused into the 8,354-vert body island. The blade is a
         distinct silver cluster down-left of the fist, joined by a sparse
         neck; the same seed-and-flood with a tighter gate removes it. The
         hip sheath and wrist chain links are costume and are kept.
  kai-e: the hanging blade turned out to be its own 407-vert island
         (RightUpLeg/RightHand weighted, in front of the legs); the
         forearm+hand island has no blade extension. The island is deleted
         whole, asserted by vert count, bbox and weight mix.

Export follows strip_kai_remnants.py's protocol exactly (bare clip names
before export, materials/images stripped, all actions baked, simplify 1.0,
-Z/Y axes) so take names and frame ranges survive the round trip.

Usage:
  blender -b --factory-startup -noaudio --python facelevel_kai_remnants.py -- \
      <kai-x.fbx> <kai-x-base.jpg> <out.fbx> <c|d|e>
"""

import bmesh
import bpy
import sys
from collections import Counter, defaultdict

import numpy as np

GATES = {
    # mode: seed x, gate box, grip->tip axis for the tan-face rule (kai-c's
    # blade has a tan-painted reverse side whose saturation defeats the
    # silver test; past t=0.06 along the axis only blade faces live there —
    # the hand/fingers sit at t <= 0.05)
    "c": dict(seed_x=-0.40, box=(-0.50, -0.16, -0.32, 0.16, 0.42, 0.80),
              axis=((-0.235, 0.06, 0.735), (-0.475, -0.20, 0.455))),
    "d": dict(seed_x=-0.40, box=(-0.50, -0.20, -0.30, 0.10, 0.44, 0.76),
              axis=None),
}


def blade_coloured(rgb):
    r, g, b = float(rgb[0]), float(rgb[1]), float(rgb[2])
    lum = (r + g + b) / 3.0
    sat = (max(r, g, b) - min(r, g, b)) / max(max(r, g, b), 1e-5)
    silver = lum > 0.20 and sat < 0.25
    pale_gold = r > 0.38 and g > 0.24 and b < 0.22 and lum > 0.24
    return silver or pale_gold


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, texpath, out, mode = argv[0], argv[1], argv[2], argv[3]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    for a in bpy.data.actions:
        if "|" in a.name:
            a.name = a.name.rsplit("|", 1)[-1]
    mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
    me = mesh.data
    mw = mesh.matrix_world
    print("PRE verts:", len(me.vertices), "polys:", len(me.polygons))

    # ---- islands (vertex connectivity through faces) ----
    parent = list(range(len(me.vertices)))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[ra] = rb

    for p in me.polygons:
        vs = list(p.vertices)
        for i in range(1, len(vs)):
            union(vs[0], vs[i])
    islands = defaultdict(list)
    for v in me.vertices:
        islands[find(v.index)].append(v.index)
    gnames = {g.index: g.name.replace("mixamorig:", "") for g in mesh.vertex_groups}

    def maxgroup(i):
        gs = me.vertices[i].groups
        return gnames[max(gs, key=lambda g: g.weight).group] if gs else None

    def bbox(idxs):
        pts = [mw @ me.vertices[i].co for i in idxs]
        return (
            min(p.x for p in pts), max(p.x for p in pts),
            min(p.y for p in pts), max(p.y for p in pts),
            min(p.z for p in pts), max(p.z for p in pts),
        )

    del_faces_idx = set()

    if mode == "e":
        target = None
        for root, idxs in islands.items():
            if len(idxs) != 407:
                continue
            bb = bbox(idxs)
            share = Counter(maxgroup(i) for i in idxs)
            if (
                abs(bb[0] - -0.28) < 0.03 and abs(bb[3] - 0.0) < 0.03
                and abs(bb[4] - 0.50) < 0.03
                and share["RightUpLeg"] > 200 and share["RightHand"] > 100
            ):
                target = set(idxs)
        assert target is not None, "kai-e blade island not found - aborting"
        del_faces_idx = {
            p.index for p in me.polygons if all(v in target for v in p.vertices)
        }
        print("kai-e: deleting blade island, faces:", len(del_faces_idx))
    else:
        cfg = GATES[mode]
        x0, x1, y0, y1, z0, z1 = cfg["box"]
        if mode == "c":
            target_root = max(
                (r for r, idxs in islands.items() if len(idxs) == 1393),
                default=None,
            )
            assert target_root is not None, "kai-c hand island not found"
        else:
            target_root = max(islands, key=lambda r: len(islands[r]))
        target = set(islands[target_root])
        print(f"kai-{mode}: target island verts:", len(target))

        # ---- face texture colours (base map at UV centroid) ----
        img = bpy.data.images.load(texpath)
        W, H = img.size
        px = np.empty(W * H * 4, dtype=np.float32)
        img.pixels.foreach_get(px)
        px = px.reshape(H, W, 4)[:, :, :3]
        uvl = me.uv_layers.active

        def face_rgb(p):
            us = [uvl.data[li].uv.x for li in p.loop_indices]
            vs = [uvl.data[li].uv.y for li in p.loop_indices]
            u = sum(us) / len(us)
            v = sum(vs) / len(vs)
            x = min(W - 1, max(0, int(u * W)))
            y = min(H - 1, max(0, int(v * H)))
            return px[max(0, y - 2):y + 3, max(0, x - 2):x + 3].reshape(-1, 3).mean(0)

        # ---- seed-and-flood over blade-coloured faces in the gate ----
        polys = {p.index: p for p in me.polygons if all(v in target for v in p.vertices)}
        vert_faces = defaultdict(list)
        for pi, p in polys.items():
            for v in p.vertices:
                vert_faces[v].append(pi)

        def in_gate(p):
            c = mw @ p.center
            return x0 <= c.x <= x1 and y0 <= c.y <= y1 and z0 <= c.z <= z1

        axis = None
        grip = None
        if cfg["axis"] is not None:
            import mathutils

            grip = mathutils.Vector(cfg["axis"][0])
            tip = mathutils.Vector(cfg["axis"][1])
            axis = (tip - grip)
            axis.normalize()

        def tan_blade(p):
            if axis is None:
                return False
            rgb = face_rgb(p)
            r, g, b = float(rgb[0]), float(rgb[1]), float(rgb[2])
            lum = (r + g + b) / 3.0
            sat = (max(r, g, b) - min(r, g, b)) / max(max(r, g, b), 1e-5)
            t = ((mw @ p.center) - grip) @ axis
            return lum > 0.24 and sat < 0.45 and t > 0.045

        def removable(p):
            return blade_coloured(face_rgb(p)) or tan_blade(p)

        seeds = {
            pi for pi, p in polys.items()
            if (mw @ p.center).x < cfg["seed_x"] and removable(p)
        }
        assert seeds, "no blade seed faces - aborting"
        chosen = set(seeds)
        stack = list(seeds)
        while stack:
            cur = stack.pop()
            for v in polys[cur].vertices:
                for nb in vert_faces[v]:
                    if nb in chosen or nb not in polys:
                        continue
                    p = polys[nb]
                    if in_gate(p) and removable(p):
                        chosen.add(nb)
                        stack.append(nb)
        del_faces_idx = chosen
        skin_like = 0
        for pi in chosen:
            rgb = face_rgb(polys[pi])
            r, g, b = float(rgb[0]), float(rgb[1]), float(rgb[2])
            if r - b > 0.20 and 0.45 < (r + g + b) / 3.0 < 0.82:
                skin_like += 1
        print(f"kai-{mode}: skin-like faces among chosen: {skin_like}")
        cents = [mw @ polys[pi].center for pi in chosen]
        print(
            f"kai-{mode}: flood chose {len(chosen)} faces; centroid bbox "
            f"x[{min(c.x for c in cents):.2f},{max(c.x for c in cents):.2f}] "
            f"y[{min(c.y for c in cents):.2f},{max(c.y for c in cents):.2f}] "
            f"z[{min(c.z for c in cents):.2f},{max(c.z for c in cents):.2f}]"
        )

    assert del_faces_idx, "nothing selected - aborting"
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    del_faces = [bm.faces[i] for i in sorted(del_faces_idx)]
    bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    orphans = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=orphans, context="VERTS")
    bm.to_mesh(me)
    bm.free()
    print("POST verts:", len(me.vertices), "polys:", len(me.polygons))

    me.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img2 in list(bpy.data.images):
        bpy.data.images.remove(img2)
    if arm.animation_data is None:
        arm.animation_data_create()
    idle = next(
        (a for a in bpy.data.actions if a.name == "Idle"),
        bpy.data.actions[0] if bpy.data.actions else None,
    )
    if idle is not None:
        arm.animation_data.action = idle
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=out,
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
    print("EXPORTED", out)


if __name__ == "__main__":
    main()
