#!/usr/bin/env python3
"""Weld and reduce a generated GLB before Meshy rigs it, and clean skin colour off its hair tips.

  python reduce_glb.py <in.glb> <out.glb> [triangles=35000] [--hair-tips]

Generations have 1 to 3 million triangles with every UV seam split; Meshy's rigger takes 300k and reducing
unwelded seams opens gaps (plans/2026-12-19-meshy-models-new-art.md). --hair-tips finds small skin-coloured
patches on the head that are cut off from the face by hair, and paints them with the hair beside them (pale skin and dark hair only). It
works on the full mesh, so the reduced one keeps its UVs. Needs bpy 4.2, scipy, pillow.
"""
import sys

import bpy
import numpy as np

src, out = sys.argv[1:3]
rest = sys.argv[3:]
target = int(next((a for a in rest if a.isdigit()), 35000))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
ob = [o for o in bpy.context.scene.objects if o.type == "MESH"]
assert len(ob) == 1, "expected one mesh"
ob = ob[0]
bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.remove_doubles(threshold=1e-6)
bpy.ops.object.mode_set(mode="OBJECT")
me = ob.data


def base_image():
    for n in ob.material_slots[0].material.node_tree.nodes:
        if n.type == "BSDF_PRINCIPLED":
            return n.inputs["Base Color"].links[0].from_node.image


def hair_tips():
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    from scipy.spatial import cKDTree
    img = base_image()
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    nl, nv = len(me.loops), len(me.vertices)
    co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co)
    co = np.array(ob.matrix_world)[:3, :3] @ co.reshape(-1, 3).T
    co = (co.T + np.array(ob.matrix_world)[:3, 3])
    lv = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", lv)
    uv = np.empty(nl * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    tri, tuv = lv.reshape(-1, 3), uv.reshape(-1, 3, 2)
    c = tuv.mean(1)
    col = px[np.clip((c[:, 1] * h).astype(int), 0, h - 1), np.clip((c[:, 0] * w).astype(int), 0, w - 1), :3]
    H, top = np.ptp(co[:, 2]), co[:, 2].max()
    at = co[tri].mean(1)
    head = at[:, 2] > top - .125 * H
    skin = head & (col[:, 0] > .55) & (col[:, 0] > col[:, 2] * 1.08) & (col[:, 2] > .38)
    hair = head & (col.max(1) < .28)
    ids = np.flatnonzero(skin)
    t = tri[ids]
    g = coo_matrix((np.ones(3 * len(t)), (np.repeat(np.arange(len(t)), 3), t.ravel())), (len(t), nv)).tocsr()
    n, lab = connected_components(g @ g.T, directed=False)
    size = np.bincount(lab)
    # the face is the big piece; ears are kept by their size
    small = size[lab] < max(600, .01 * size.max())
    tree = cKDTree(at[hair])
    near, who = tree.query(at[ids], k=8)
    pick = small & (near[:, 0] < .012 * H)
    hc = np.median(col[hair][who[pick]], 1)
    print("skin pieces", np.sort(size)[::-1][:12], "of", n, "repainted triangles", pick.sum())
    for tr, colr in zip(tuv[ids[pick]], hc):
        p = tr * (w, h)
        a, b = np.floor(p.min(0) - 1).astype(int), np.ceil(p.max(0) + 1).astype(int)
        px[max(a[1], 0):b[1] + 1, max(a[0], 0):b[0] + 1, :3] = colr
    img.pixels.foreach_set(px.ravel())
    img.update()
    img.pack()


if "--hair-tips" in rest:
    hair_tips()
m = ob.modifiers.new("reduce", "DECIMATE")
m.ratio = target / len(me.polygons)
bpy.ops.object.modifier_apply(modifier="reduce")
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", use_selection=True)
print("triangles", len(ob.data.polygons), "vertices", len(ob.data.vertices))
