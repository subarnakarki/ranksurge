"""Draw a GLB from several sides, whole body and head, before it is rigged. Needs bpy 4.2 (pip), no Blender install.

usage: python glb_views.py <in.glb> <out.jpg> [yaw,yaw,...]     yaw 0 = front, 90 = the model's left side

Also prints triangles, separate pieces and size. Plain light: a check of shape and texture, not the game's look.
"""
import math
import os
import sys
import tempfile

import bpy
import numpy as np
from mathutils import Vector
from PIL import Image

src, out = sys.argv[1:3]
yaws = [float(v) for v in (sys.argv[3] if len(sys.argv) > 3 else "0,45,90,180,270").split(",")]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
pts = np.concatenate([np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in meshes])
lo, hi = pts.min(0), pts.max(0)
H, mid = hi[2] - lo[2], (lo + hi) / 2
print("triangles", sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons), "size", np.round(hi - lo, 3))

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device, sc.cycles.samples, sc.cycles.use_denoising = "CPU", 16, False
sc.view_settings.view_transform = "Standard"
sc.world = bpy.data.worlds.new("w")
sc.world.use_nodes = True
sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.75, .75, .78, 1)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy = 1.5
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.type = "ORTHO"
for o in (sun, cam):
    sc.collection.objects.link(o)
sc.camera = cam


def shot(yaw, target, scale, w, h):
    a = math.radians(yaw)
    d = Vector((math.sin(a), -math.cos(a), .05))
    cam.location = Vector(target) + d * H * 3
    cam.rotation_euler = sun.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = scale
    sc.render.resolution_x, sc.render.resolution_y = w, h
    f = os.path.join(tempfile.mkdtemp(), "s.png")
    sc.render.filepath = f
    bpy.ops.render.render(write_still=True)
    return Image.open(f).convert("RGB")


body = [shot(y, mid, H * 1.06, 620, 760) for y in yaws]
head = [shot(y, (mid[0], mid[1], hi[2] - H * .1), H * .25, 620, 500) for y in yaws]
sheet = Image.new("RGB", (620 * len(yaws), 1260))
for i, (b, h) in enumerate(zip(body, head)):
    sheet.paste(b, (620 * i, 0))
    sheet.paste(h, (620 * i, 760))
sheet.save(out, quality=90)
