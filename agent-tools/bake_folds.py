"""Bake three maps from a detailed model for repainting its texture: ao (shadow in folds), edge (raised or creased) and pos.

usage: python bake_folds.py <in.glb|in.fbx> <out folder> <ao|edge|pos> [size=2048]

Run the three kinds at the same time; each takes about a minute on 1.5 million triangles. Use the full generation, before
reduce_glb.py, because the folds are in its shape. Needs bpy 4.2 (pip).
"""
import os
import sys

import bpy
import numpy as np

src, out, kind = sys.argv[1:4]
size = int(sys.argv[4]) if len(sys.argv) > 4 else 2048
bpy.ops.wm.read_factory_settings(use_empty=True)
(bpy.ops.import_scene.fbx if src.lower().endswith(".fbx") else bpy.ops.import_scene.gltf)(filepath=src)
sc = bpy.context.scene
for o in bpy.data.objects:
    if o.type == "ARMATURE":
        o.data.pose_position = "REST"
o = max((x for x in bpy.data.objects if x.type == "MESH"), key=lambda x: len(x.data.polygons))
bpy.ops.object.select_all(action="DESELECT")
bpy.context.view_layer.objects.active = o
o.select_set(True)
sc.render.engine = "CYCLES"
try:
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"
    p.get_devices()
    for d in p.devices:
        d.use = True
    sc.cycles.device = "GPU"
except Exception:
    pass                                  # not a Mac: the processor does it, slower
sc.cycles.samples = 48 if kind == "ao" else 4
sc.world = bpy.data.worlds.new("w")
sc.world.light_settings.distance = .12
im = bpy.data.images.new("bake", size, size, float_buffer=True)
im.colorspace_settings.name = "Non-Color"
if not o.data.materials or not o.data.materials[0]:     # most shipped FBX files carry no material
    o.data.materials.clear()
    o.data.materials.append(bpy.data.materials.new("bake"))
o.data.materials[0].use_nodes = True
nt = o.data.materials[0].node_tree
n = nt.nodes.new("ShaderNodeTexImage")
n.image = im
nt.nodes.active = n
if kind != "ao":
    g, e = nt.nodes.new("ShaderNodeNewGeometry"), nt.nodes.new("ShaderNodeEmission")
    nt.links.new(g.outputs["Pointiness" if kind == "edge" else "Position"], e.inputs[0])
    nt.links.new(e.outputs[0], next(x for x in nt.nodes if x.type == "OUTPUT_MATERIAL").inputs[0])
bpy.ops.object.bake(type="AO" if kind == "ao" else "EMIT", margin=6)
a = np.empty(size * size * 4, np.float32)
im.pixels.foreach_get(a)
os.makedirs(out, exist_ok=True)
np.save(os.path.join(out, kind + ".npy"), a.reshape(size, size, 4)[::-1, :, :3])
print("baked", kind)
