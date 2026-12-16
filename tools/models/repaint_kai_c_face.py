#!/usr/bin/env python3
"""Deepen kai-c's washed-out facial feature paint in kai-c-base.jpg.

Written for plans/2026-12-15-qa-fix-all-kai-remnants.md. Diagnosis: kai-c's
face texture is not blank and its UVs are not mis-mapped — textured renders
show painted eyes/brows/mouth, and the metallic map is ~0 on the face like
the other ranks. The defect is contrast: sampling texels around the skin
faces on the front of the head, kai-c's darkest-15% feature texels averaged
luminance 0.356, the faintest of all six ranks (d 0.297, s 0.299, a 0.308,
e 0.319, b 0.342), so on his very pale skin the features vanish in game
light.

Fix: build a mask from the mesh's own loop-UV triangles for the
front-of-head faces (centroid z 1.50-1.76, front surface, |x - head centre|
< 0.11), feather it, and deepen only feature-range texels inside it
(luminance 0.17-0.64 multiplied by 0.36 + 0.64*(lum-0.17)/0.47). Skin
(lum > 0.64), near-black hair and everything outside the mask are unchanged
(~31k of 4.19M texels change). After the repaint the same feature statistic
reads 0.242 (same-method, vs 0.292 before), inside the roster's range.

Usage:
  blender -b --factory-startup -noaudio --python repaint_kai_c_face.py -- \
      <kai-c.fbx> <kai-c-base.jpg> <out-base.jpg>
"""

import bpy
import sys

import numpy as np


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, texpath, out = argv[0], argv[1], argv[2]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    me = mesh.data
    mw = mesh.matrix_world

    head = [mw @ p.center for p in me.polygons if (mw @ p.center).z > 1.55]
    cx = sum(c.x for c in head) / len(head)
    cy = sum(c.y for c in head) / len(head)
    print("head centre:", round(cx, 3), round(cy, 3))

    img = bpy.data.images.load(texpath)
    W, H = img.size
    px = np.empty(W * H * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    tex = px.reshape(H, W, 4)[:, :, :3].copy()

    # Rasterise the selected faces' UV triangles into a mask.
    mask = np.zeros((H, W), dtype=np.float32)
    uvl = me.uv_layers.active
    n = 0
    for p in me.polygons:
        c = mw @ p.center
        if not (1.50 < c.z < 1.76 and c.y < cy - 0.03 and abs(c.x - cx) < 0.11):
            continue
        uvs = [(uvl.data[li].uv.x * W, uvl.data[li].uv.y * H) for li in p.loop_indices]
        for i in range(1, len(uvs) - 1):
            tri = [uvs[0], uvs[i], uvs[i + 1]]
            xs = [t[0] for t in tri]
            ys = [t[1] for t in tri]
            x0, x1 = max(0, int(min(xs))), min(W - 1, int(max(xs)) + 1)
            y0, y1 = max(0, int(min(ys))), min(H - 1, int(max(ys)) + 1)
            if x1 - x0 > 400 or y1 - y0 > 400:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            (ax, ay), (bx, by), (dx, dy) = tri
            den = (by - dy) * (ax - dx) + (dx - bx) * (ay - dy)
            if abs(den) < 1e-9:
                continue
            w0 = ((by - dy) * (gx - dx) + (dx - bx) * (gy - dy)) / den
            w1 = ((dy - ay) * (gx - dx) + (ax - dx) * (gy - dy)) / den
            w2 = 1 - w0 - w1
            inside = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
            mask[y0:y1 + 1, x0:x1 + 1][inside] = 1.0
            n += 1
    print("mask triangles:", n)

    # Feather: 3x3 box blur, two passes.
    for _ in range(2):
        padded = np.pad(mask, 1, mode="edge")
        mask = sum(
            padded[1 + i:1 + i + H, 1 + j:1 + j + W]
            for i in (-1, 0, 1) for j in (-1, 0, 1)
        ) / 9.0

    lum = tex.mean(2)
    lo, hi = 0.17, 0.64
    factor = np.ones_like(lum)
    sel = (lum >= lo) & (lum <= hi)
    factor[sel] = 0.36 + 0.64 * (lum[sel] - lo) / (hi - lo)
    eff = 1 - (1 - factor) * mask
    out_tex = np.clip(tex * eff[:, :, None], 0, 1)
    changed = int((np.abs(out_tex - tex).sum(2) > 0.01).sum())
    print("changed texels:", changed)

    img_out = bpy.data.images.new("out", W, H)
    flat = np.empty((H, W, 4), dtype=np.float32)
    flat[:, :, :3] = out_tex
    flat[:, :, 3] = 1.0
    img_out.pixels.foreach_set(flat.ravel())
    img_out.filepath_raw = out
    img_out.file_format = "JPEG"
    img_out.save()
    print("EXPORTED", out)


if __name__ == "__main__":
    main()
