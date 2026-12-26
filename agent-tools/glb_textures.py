"""Write the game's three textures from a generated GLB: base 2048, normal 1024, metallic (red) and smoothness (alpha) 1024.

usage: python glb_textures.py <in.glb> <out folder>/<model id> [shine 0-255]

shine lifts dull parts to about that smoothness and leaves shinier ones alone. Generations can come out far more
matte than the rest of the cast (Kai E: 13, his other ranks 85 to 103). Needs bpy 4.2 (pip) and pillow.
"""
import sys

import bpy
import numpy as np
from PIL import Image

src, out = sys.argv[1:3]
shine = float(sys.argv[3]) if len(sys.argv) > 3 else 0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
b = next(n for n in bpy.data.materials[0].node_tree.nodes if n.type == "BSDF_PRINCIPLED")


def pixels(name):
    n = b.inputs[name].links[0].from_node
    while n.type != "TEX_IMAGE":
        n = n.inputs["Color" if n.type == "NORMAL_MAP" else 0].links[0].from_node
    a = np.empty(n.image.size[0] * n.image.size[1] * 4, np.float32)
    n.image.pixels.foreach_get(a)
    return a.reshape(n.image.size[1], n.image.size[0], 4)[::-1]


def picture(a, size):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((size, size), Image.LANCZOS)


picture(pixels("Base Color")[..., :3], 2048).save(out + "-base.jpg", quality=88)
picture(pixels("Normal")[..., :3], 1024).save(out + "-normal.png", optimize=True)
mr = pixels("Metallic")                      # glTF: green is roughness, blue is metallic
smooth = 1 - mr[..., 1]
if shine:
    smooth = np.maximum(smooth, (shine / 255) * (.95 + .25 * smooth))
picture(np.dstack([mr[..., 2]] * 3 + [smooth]), 1024).save(out + "-metallic-smoothness.png", optimize=True)
print("median smoothness", round(float(np.median(smooth)) * 255))
