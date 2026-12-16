#!/usr/bin/env python3
"""Remove the in-mesh weapon remnants from Kai rank models (kai-s, kai-a, kai-b).

Written for plans/2026-12-15-kai-battle-weapon.md. Every Kai rank model was
generated holding a dagger, and the rank prop system (PR #129) was layered on
top of those in-mesh weapons instead of replacing them, so Kai carried two
daggers. Where the remnant is a detached island and the body island keeps its
own complete hand, this tool deletes the remnant islands:

  kai-s: a 618-vert in-mesh dagger island (plus a 132-vert fragment) that
         Meshy's rigger weighted to RightUpLeg — it does not even follow the
         hand; in poses it smears across the thigh. Both islands are 100%
         RightUpLeg-weighted, detached, in the fist zone. (The "glowing
         yellow block" in the owner's screenshot turned out to be a separate
         thing — the code-built surge wrist wraps in Hunter3D, slimmed in the
         same PR; this island was a real second defect, not that block.)
  kai-a: the curved in-mesh dagger assembly (740 + 285 + 267 + 152 + 102
         verts, RightHand-dominated detached islands on the weapon side).
  kai-b: the in-mesh machete (621 verts, RightHand-dominated, detached).

NOT stripped (fused to the body/arm islands — deleting by island would take
the forearm or hand with them; they need a dedicated face-level pass):
kai-c (hand lives in the dagger island), kai-d (sword fused to the body
island), kai-e (forearm + hand + dagger are one island). Baked chain-link
islands are costume at every rank and are kept everywhere.

Export follows merge_hunter.py's protocol (materials/images stripped, all
actions baked, simplify 1.0, -Z/Y axes). One trap it handles: Blender's FBX
importer prefixes action names with the armature name, and the exporter
writes take names back with a prefix of its own, so a naive round trip gains
"Armature|" levels and Unity's clip lookup breaks. The tool first renames
each action to its bare clip name (after the last "|"), which makes the
exported takes identical to the ones the file already carries — verified by
re-importing the result and diffing action names, frame ranges, bone count,
bounds and the jiggle mask counts against the source.

Usage:
  blender -b --factory-startup -noaudio --python strip_kai_remnants.py -- \
      <kai-x.fbx> <out.fbx> <s|a|b>
"""

import bmesh
import bpy
import sys
from collections import Counter, defaultdict


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out, mode = argv[0], argv[1], argv[2]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    for a in bpy.data.actions:
        if "|" in a.name:
            a.name = a.name.rsplit("|", 1)[-1]
    mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
    me = mesh.data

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
    body_root = max(islands, key=lambda r: len(islands[r]))
    gnames = {g.index: g.name.replace("mixamorig:", "") for g in mesh.vertex_groups}
    mw = mesh.matrix_world

    def maxgroup(i):
        gs = me.vertices[i].groups
        return gnames[max(gs, key=lambda g: g.weight).group] if gs else None

    def select(idxs):
        pts = [mw @ me.vertices[i].co for i in idxs]
        cx = sum(p.x for p in pts) / len(pts)
        cz = sum(p.z for p in pts) / len(pts)
        share = Counter(maxgroup(i) for i in idxs)
        if mode == "s":
            return (
                len(idxs) >= 100
                and all(maxgroup(i) == "RightUpLeg" for i in idxs)
                and -0.45 < cx < -0.15
                and 0.6 < cz < 1.0
            )
        if mode == "a":
            return (
                len(idxs) >= 100
                and cx < -0.15
                and share["RightHand"] > 0.5 * len(idxs)
                and 0.55 < cz < 1.2
            )
        if mode == "b":
            return len(idxs) == 621 and share["RightHand"] > 0.5 * len(idxs)
        return False

    dels = set()
    chosen = []
    for root, idxs in islands.items():
        if root == body_root:
            continue
        if select(idxs):
            chosen.append(len(idxs))
            dels.update(idxs)
    print("CHOSEN islands:", sorted(chosen), "total verts:", len(dels))
    assert dels, "nothing selected - aborting"

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    del_faces = [f for f in bm.faces if all(v.index in dels for v in f.verts)]
    bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    orphans = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=orphans, context="VERTS")
    bm.to_mesh(me)
    bm.free()
    print("POST verts:", len(me.vertices))

    me.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)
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
