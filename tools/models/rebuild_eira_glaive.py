#!/usr/bin/env python3
"""Rebuild Eira's glaive prop to match her portrait and spec
(plans/2026-12-20-eira-odette-rerig.md, plans/hunters/eira.md "Signature Weapon").

The shipped Meshy prop had a short wrapped grip and a wide blue scimitar blade
about half the weapon's length. Her portrait and spec show a long polearm,
slightly taller than she is: a white lacquered pole with two leather grip
wraps, a fluted gold collar with curls clamping a thin, pale, faceted crystal
crescent about forearm-and-hand long, and a gold butt cap with a blunt spike.

What this keeps and what it builds (stored coordinates: grip at the origin,
length on +Z, the importer maps Z to the prefab's Y):
  * keeps the Meshy gold collar and curls (z 0.17..1.45), slimmed in X/Y by
    COLLAR_SLIM and shortened by COLLAR_SQUASH, and drops the old blade;
  * builds the pole (white, r POLE_R) from the collar down to BUTT_Z, with two
    leather wraps (at the hand, and one lower for the second hand), and a gold
    butt cap with a short spike;
  * builds a slim faceted crystal crescent (diamond cross-section, ridge on
    both faces) from inside the collar to the tip at exactly TIP_Z = +2.03,
    the reach ModelQaTests.PropTips registers, curving back like the portrait.
The new parts sample a swatch strip added to the bottom quarter of the base
texture (the old texture is kept, squeezed into the top three quarters, and
the old UVs are remapped to it), so the prop keeps one material.

Usage (Blender's Python, pip bpy 4.2):
  python rebuild_eira_glaive.py -- <in.fbx> <in-base.jpg> <out.fbx> <out-base.jpg>
"""
import math
import sys

import bpy  # noqa: I001 (bpy must load before bmesh)
import bmesh
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
in_fbx, in_tex, out_fbx, out_tex = argv[:4]

TIP_Z = 2.03          # registered tip (ModelQaTests.PropTips["eira-glaive"])
COLLAR_LO, COLLAR_HI = 0.17, 1.45
COLLAR_SLIM = 0.72    # the Meshy curls framed a blade twice as wide
COLLAR_Z0, COLLAR_SQUASH = 0.30, 0.76  # shorter collar: the blade gets the length back
POLE_R = 0.040
WRAP_R = 0.046
BUTT_Z = -1.30        # pole below the hand; total length ~3.33 stored, ~1.9 m in game
BLADE_BASE = 0.70
BLADE_W = 0.135       # half-width at the widest point
BLADE_T = 0.016       # half-thickness at the ridge
BLADE_SWEEP = -0.07   # tip offset along X (curves back like the portrait)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
obj = next(o for o in bpy.context.scene.objects if o.type == "MESH")
me = obj.data
img = bpy.data.images.load(in_tex)
TW, TH = img.size
px = np.array(img.pixels[:]).reshape(TH, TW, 4)
uvl = me.uv_layers.active

# ---- 1. keep the collar, drop blade and old grip ------------------------
bm = bmesh.new()
bm.from_mesh(me)
uv = bm.loops.layers.uv.active
cx = 0.035  # the Meshy pole's axis sits at x +0.035
drop = []
for f in bm.faces:
    z = sum(v.co.z for v in f.verts) / len(f.verts)
    u = [sum(l[uv].uv[i] for l in f.loops) / len(f.loops) for i in (0, 1)]
    r, g, b = px[min(TH - 1, int(u[1] * TH)), min(TW - 1, int(u[0] * TW))][:3]
    blue = b > r + 0.08 and b >= g
    warm = r > b + 0.02  # gold and its shading; the old blade's facets read cool
    if z < COLLAR_LO or z > COLLAR_HI or (blue and z > 0.75) or (not warm and z > 0.95):
        drop.append(f)
bmesh.ops.delete(bm, geom=drop, context="FACES")
# (the Meshy prop is an unwelded triangle soup, so a connected-piece crumb
# test would see every face as a crumb: the colour rule above does the work)
for v in bm.verts:
    if v.co.z > 0.45:
        v.co.x = cx + (v.co.x - cx) * COLLAR_SLIM
        v.co.y *= COLLAR_SLIM
    if v.co.z > COLLAR_Z0:
        v.co.z = COLLAR_Z0 + (v.co.z - COLLAR_Z0) * COLLAR_SQUASH
# old UVs -> top three quarters of the new texture
for f in bm.faces:
    for l in f.loops:
        l[uv].uv.y = 0.25 + 0.75 * l[uv].uv.y
print("COLLAR kept faces %d, dropped %d" % (len(bm.faces), len(drop)))

# ---- swatches in the bottom quarter (u ranges) ---------------------------
SW = {"white": (0.02, 0.23), "leather": (0.27, 0.48), "gold": (0.52, 0.73), "ice": (0.77, 0.98)}


def ring(z, r, n, part, v_lo, v_hi, x0=cx):
    """A ring of n verts at height z; returns verts and their u/v targets."""
    out = []
    for i in range(n):
        a = 2 * math.pi * i / n
        out.append(bm.verts.new((x0 + r * math.cos(a), r * math.sin(a), z)))
    return out


def tube(profile, part, n=16):
    """profile: [(z, r)] top to bottom. Builds the side quads with swatch UVs."""
    u0, u1 = SW[part]
    rings = [ring(z, r, n, part, 0, 0) for z, r in profile]
    for k in range(len(rings) - 1):
        va = 0.02 + 0.20 * k / max(1, len(rings) - 1)
        vb = 0.02 + 0.20 * (k + 1) / max(1, len(rings) - 1)
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
            uu = [u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n]
            for l, (uu_, vv) in zip(f.loops, ((uu[0], va), (uu[1], va), (uu[1], vb), (uu[0], vb))):
                l[uv].uv = (uu_, vv)
    # caps
    for rr, top in ((rings[0], True), (rings[-1], False)):
        c = bm.verts.new((cx, 0.0, rr[0].co.z))
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((c, rr[j], rr[i]) if top else (c, rr[i], rr[j]))
            for l in f.loops:
                l[uv].uv = ((u0 + u1) / 2, 0.12)


# ---- 2. pole, wraps, butt cap -------------------------------------------
tube([(COLLAR_LO + 0.06, POLE_R), (BUTT_Z + 0.10, POLE_R)], "white")
tube([(0.16, WRAP_R), (-0.10, WRAP_R)], "leather")
tube([(-0.62, WRAP_R), (-0.86, WRAP_R)], "leather")
tube([(BUTT_Z + 0.14, POLE_R * 1.05), (BUTT_Z + 0.10, POLE_R * 1.45),
      (BUTT_Z + 0.02, POLE_R * 1.45), (BUTT_Z, POLE_R * 1.0)], "gold")
tube([(BUTT_Z + 0.005, POLE_R * 0.8), (BUTT_Z - 0.10, 0.004)], "gold", n=8)
tube([(COLLAR_LO + 0.07, POLE_R * 1.35), (COLLAR_LO - 0.01, POLE_R * 1.35)], "gold")

# ---- 3. the crystal crescent ---------------------------------------------
N = 28
u0, u1 = SW["ice"]
front, back, ridge_p, ridge_n = [], [], [], []
for k in range(N + 1):
    t = k / N
    z = BLADE_BASE + (TIP_Z - BLADE_BASE) * t
    x = cx + BLADE_SWEEP * t * t
    # widest a third of the way up, a long taper to the point
    if t < 0.34:
        w = BLADE_W * (0.45 + 0.55 * math.sin(math.pi * t / 0.34 / 2))
    else:
        w = BLADE_W * ((1 - t) / 0.66) ** 0.9
    w = max(w, 0.0)
    th = BLADE_T * (0.35 + 0.65 * (w / BLADE_W))
    lean = -0.25 * w  # the cutting edge leads, the back edge trails (crescent)
    front.append(bm.verts.new((x + w + lean, 0.0, z)))
    back.append(bm.verts.new((x - 0.55 * w + lean, 0.0, z)))
    ridge_p.append(bm.verts.new((x + 0.15 * w + lean, th, z)))
    ridge_n.append(bm.verts.new((x + 0.15 * w + lean, -th, z)))
for k in range(N):
    va = 0.02 + 0.20 * k / N
    vb = 0.02 + 0.20 * (k + 1) / N
    for a, b_, ua, ub in ((front, ridge_p, u0, (u0 + u1) / 2), (ridge_p, back, (u0 + u1) / 2, u1),
                          (back, ridge_n, u1, (u0 + u1) / 2), (ridge_n, front, (u0 + u1) / 2, u0)):
        f = bm.faces.new((a[k], b_[k], b_[k + 1], a[k + 1]))
        for l, (uu, vv) in zip(f.loops, ((ua, va), (ub, va), (ub, vb), (ua, vb))):
            l[uv].uv = (uu, vv)
f = bm.faces.new((front[0], ridge_n[0], back[0], ridge_p[0]))
for l in f.loops:
    l[uv].uv = (u0 + 0.05, 0.03)
bm.normal_update()
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
bm.to_mesh(me)
bm.free()
zs = [v.co.z for v in me.vertices]
print("BOUNDS z %.3f .. %.3f  verts %d faces %d" % (min(zs), max(zs), len(me.vertices), len(me.polygons)))

# ---- 4. the texture: old map on top, swatches below ----------------------
new = np.zeros((TH, TW, 4))
new[:, :, 3] = 1.0
# Blender pixel rows run bottom-up: rows [TH/4, TH) take the old map squeezed
top = TH - TH // 4
idx = (np.arange(top) * TH / top).astype(int)
new[TH // 4:, :, :] = px[idx, :, :]


def fill(part, col_a, col_b=None, stripes=0):
    a, b = SW[part]
    x0, x1 = int((a - 0.02) * TW), int((b + 0.02) * TW)
    h = TH // 4
    for xx in range(x0, min(TW, x1)):
        s = (xx - x0) / max(1, x1 - x0)
        c = np.array(col_a) if col_b is None else np.array(col_a) * (1 - s) + np.array(col_b) * s
        col = np.tile(np.append(c, 1.0), (h, 1))
        if stripes:
            yy = np.arange(h)
            band = ((yy * stripes // h + xx * stripes // TW) % 2) == 0
            col[band, :3] *= 0.82
        new[:h, xx, :] = col


def srgb(hexs):
    # image pixels are stored sRGB-encoded, like the old map's: no conversion
    return [int(hexs[i:i + 2], 16) / 255 for i in (1, 3, 5)]


fill("white", srgb("#EEF0F2"), srgb("#D9DDE2"))
fill("leather", srgb("#6B4A33"), srgb("#4A3122"), stripes=24)
fill("gold", srgb("#E2C06A"), srgb("#A9842F"))
# ice: edge white, faceted pale blue core, edge white (u runs edge->ridge->edge)
a, b = SW["ice"]
x0, x1 = int((a - 0.02) * TW), int((b + 0.02) * TW)
edge, core = np.array(srgb("#F3FBFF")), np.array(srgb("#BAE6FD"))
for xx in range(x0, min(TW, x1)):
    s = (xx - x0) / max(1, x1 - x0)
    m = 1 - abs(2 * s - 1)  # 0 at the edges, 1 at the ridge
    facet = 0.85 + 0.15 * ((int(s * 6) % 2))
    c = (edge * (1 - m) + core * m) * facet
    new[:TH // 4, xx, :3] = c
out = bpy.data.images.new("out", TW, TH)
out.pixels[:] = new.ravel()
out.filepath_raw = out_tex
out.file_format = "JPEG"
bpy.context.scene.render.image_settings.quality = 92
out.save(filepath=out_tex, quality=92)
print("TEXTURE", out_tex)

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
me.materials.clear()
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, apply_unit_scale=True,
                         bake_space_transform=False, path_mode="ABSOLUTE", embed_textures=False)
print("EXPORTED", out_fbx)
