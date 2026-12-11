"""Draws the Ranksurge app icon: a gold surge crystal split by a blue rift, on a night-sky field.
Original art made for this game. Renders at 2048px and saves 1024px.
Usage: python3 tools/icons/app_icon.py <output folder>"""
import sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 2048
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / S

def rgba(arr):
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")

# Background: deep indigo with a warm glow behind the crystal and faint rays.
cx, cy = 0.5, 0.52
d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
top = np.array([14, 16, 40]); bot = np.array([34, 18, 58])
bg = top * (1 - yy[..., None]) + bot * yy[..., None]
glow = np.exp(-(d / 0.30) ** 2)[..., None]
bg = bg * (1 - glow * 0.6) + np.array([255, 170, 60]) * glow * 0.55
ang = np.arctan2(yy - cy, xx - cx)
rays = (0.5 + 0.5 * np.cos(ang * 12)) ** 6 * np.exp(-(d / 0.55) ** 2)
bg = bg + np.array([255, 200, 110]) * rays[..., None] * 0.18
vign = np.clip(1 - (d / 0.75) ** 2.2, 0, 1)[..., None]
bg = bg * (0.55 + 0.45 * vign)
bgimg = rgba(np.dstack([bg, np.full((S, S), 255)]))
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))  # the crystal, drawn on its own layer

def tint(mask, color):
    layer = Image.new("RGBA", (S, S), color)
    layer.putalpha(mask)
    img.alpha_composite(layer)

def poly(points):
    return [(x * S, y * S) for x, y in points]

def fill_gradient(mask_pts, c0, c1, angle=90):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).polygon(poly(mask_pts), fill=255)
    a = math.radians(angle)
    t = (xx * math.cos(a) + yy * math.sin(a))
    t = (t - t.min()) / (t.max() - t.min())
    col = np.array(c0) * (1 - t[..., None]) + np.array(c1) * t[..., None]
    layer = rgba(np.dstack([col, np.array(m, dtype=np.float32)]))
    return layer, m

# Crystal: an elongated diamond with facets.
T, B, L, R, M = (0.5, 0.13), (0.5, 0.91), (0.24, 0.50), (0.76, 0.50), (0.5, 0.50)
outline = [T, R, B, L]

# Drop shadow
sh = Image.new("L", (S, S), 0)
ImageDraw.Draw(sh).polygon(poly([(x + 0.012, y + 0.02) for x, y in outline]), fill=200)
sh = sh.filter(ImageFilter.GaussianBlur(S * 0.02))
tint(sh, (0, 0, 0, 255))

# Outer glow
og = Image.new("L", (S, S), 0)
ImageDraw.Draw(og).polygon(poly(outline), fill=255)
og = og.filter(ImageFilter.GaussianBlur(S * 0.035))
tint(og.point(lambda v: int(v * 0.7)), (255, 205, 90, 255))

# Dark rim, then facets
rim = [(0.5, 0.105), (0.785, 0.50), (0.5, 0.935), (0.215, 0.50)]
layer, _ = fill_gradient(rim, (70, 36, 10), (40, 18, 6))
img.alpha_composite(layer)
facets = [
    ([T, M, L], (255, 236, 150), (240, 170, 40), 60),
    ([T, R, M], (255, 214, 100), (200, 120, 20), 120),
    ([L, M, B], (230, 150, 30), (150, 80, 10), 60),
    ([M, R, B], (190, 110, 15), (110, 55, 8), 120),
]
for pts, c0, c1, a in facets:
    layer, _ = fill_gradient(pts, c0, c1, a)
    img.alpha_composite(layer)

# The rift: a jagged blue-white bolt cutting up through the crystal.
bolt = [(0.625, 0.16), (0.565, 0.43), (0.645, 0.455), (0.405, 0.885), (0.47, 0.615), (0.385, 0.59), (0.53, 0.26)]
bglow = Image.new("L", (S, S), 0)
ImageDraw.Draw(bglow).polygon(poly(bolt), fill=255)
bglow = bglow.filter(ImageFilter.GaussianBlur(S * 0.025))
tint(bglow, (90, 200, 255, 255))
layer, _ = fill_gradient(bolt, (230, 250, 255), (80, 190, 255), 90)
img.alpha_composite(layer)
edge = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(edge).line(poly(bolt + bolt[:1]), fill=(20, 60, 120, 255), width=int(S * 0.006), joint="curve")
img.alpha_composite(edge)

# Highlights: a sharp glint on the top-left facet and small sparks.
hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
dr = ImageDraw.Draw(hl)
dr.polygon(poly([(0.5, 0.15), (0.44, 0.30), (0.47, 0.30)]), fill=(255, 255, 240, 200))
for (sx, sy, r) in [(0.30, 0.26, 0.035), (0.76, 0.76, 0.025), (0.80, 0.30, 0.02)]:
    for k in range(4):
        a = k * math.pi / 2
        dr.polygon(poly([(sx, sy), (sx + math.cos(a + 0.18) * r * 0.25, sy + math.sin(a + 0.18) * r * 0.25),
                         (sx + math.cos(a) * r, sy + math.sin(a) * r),
                         (sx + math.cos(a - 0.18) * r * 0.25, sy + math.sin(a - 0.18) * r * 0.25)]), fill=(255, 240, 200, 255))
img.alpha_composite(hl)

# Full icon, plus the two Android adaptive layers (the crystal shrunk into the launcher's safe zone).
outdir = sys.argv[1]
full = bgimg.copy(); full.alpha_composite(img)
full.convert("RGB").resize((1024, 1024), Image.LANCZOS).save(outdir + "/app-icon.png")
bgimg.convert("RGB").resize((432, 432), Image.LANCZOS).save(outdir + "/app-icon-back.png")
fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
k = 0.68
small = img.resize((int(S * k), int(S * k)), Image.LANCZOS)
fg.alpha_composite(small, (int(S * (1 - k) / 2), int(S * (1 - k) / 2 - S * 0.01)))
fg.resize((432, 432), Image.LANCZOS).save(outdir + "/app-icon-fore.png")
