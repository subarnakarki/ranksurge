"""Repaint a hunter's texture closer to the portrait: fold shadow, worn edges, colour variation, and a shine for each material.

usage: python repaint_hunter.py <hunter> <texture folder> <maps folder from bake_folds.py> <out folder> [strength=1]

Reads <hunter>-base.jpg and <hunter>-metallic-smoothness.png from the texture folder. Always start from the unpainted textures
(git show <commit before the repaint>:<path>), never from a painted one. RECIPES below holds each hunter's materials. The first
rule a pixel passes wins. A rule can use R G B, L (mean), mx (brightest), sat and h (height, 0 feet to 1 top of the hair).
Each material: name, rule, colour to move its middle tone to (None keeps it), shine 0-255, wear colour (None for none),
and optionally a width in pixels that paints out light marks.
Needs numpy, scipy and pillow.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom

SKIN = "(R>.42)&(R>G*1.08)&(G>B*1.0)&(sat>.12)&(sat<.52)"
RECIPES = {
    "lucien": [
        ("hair", "(h>.86)&(L>.42)&(R-G<.075)", (190, 164, 120), 88, None),
        ("skin", SKIN + "&(sat<.42)&(R-B>.13)&((h>.72)|((h>.4)&(h<.66)))&(L>.35)", (204, 160, 136), 62, None),
        ("velvet", "(R>G*2.1)&(R>.05)", (60, 13, 21), 40, (104, 36, 42)),
        ("gold", "(R>B*1.5)&(L>.2)", (146, 106, 60), 120, (196, 160, 100)),
        ("black", "mx<.24", (30, 26, 29), 60, (72, 66, 68)),
    ],
    "nadia": [
        ("skin", SKIN + "&(R>.4)&((h>.84)|((h>.4)&(h<.62)))", (170, 124, 103), 62, None),
        ("hair", "(h>.88)&(mx<.4)", (32, 27, 27), 92, (66, 56, 54)),
        ("coat", "(B>R*1.22)", (23, 32, 62), 58, (62, 76, 112)),
        ("knit", "(L>.26)&(sat<.4)", (102, 86, 72), 22, (140, 122, 100)),
        ("leather", "(R>B*1.35)&(h<.3)|(R>B*1.7)", (45, 33, 26), 80, (92, 69, 52)),
        ("trousers", "(h<.62)", (44, 39, 33), 38, (84, 74, 62)),
        ("cloth", "L>=0", (42, 36, 33), 36, (84, 74, 64)),
    ],
    "corvin": [
        ("glow", "(G>R*1.5)&(G>.2)", None, 120, None),
        ("skin", SKIN + "&(h>.84)", (178, 140, 120), 62, None),
        ("hair", "(h>.9)&(mx<.3)", (24, 20, 20), 92, (56, 48, 46)),
        ("bone", "(L>.3)&(sat<.3)", (146, 134, 112), 60, (178, 166, 142)),
        ("apron", "(R>B*1.35)", (54, 39, 27), 78, (98, 74, 50)),
        ("coat", "L>=0", (32, 27, 25), 72, (76, 63, 52)),
    ],
    "tavita": [
        ("hair", "(h>.86)&(mx<.3)", (25, 21, 20), 88, (56, 48, 45)),
        ("skin and gold", "(R>B*1.22)&(L>.15)", (124, 88, 66), 72, None),
        ("light", "(L>.4)", None, 110, None),
        ("jacket", "(h>.5)", (29, 26, 28), 100, (78, 70, 68)),
        ("trousers", "(h>.1)", (31, 31, 37), 40, (70, 68, 72)),
        ("boots", "L>=0", (33, 28, 26), 88, (80, 68, 60)),
    ],
    "kofi": [
        ("skin", "(R>G*1.25)&(R>B*1.3)&(R>.14)", (92, 61, 48), 72, None),
        ("shoes", "(h<.09)", (38, 27, 56), 60, (78, 60, 106), 14),
        ("hair", "(h>.9)", (36, 24, 44), 84, (76, 56, 100)),
        ("white", "(L>.42)", (196, 194, 204), 40, None),
        ("purple", "(B>G*1.3)&(B>.1)", (54, 34, 84), 56, (92, 70, 126)),
        ("grey", "(L>.2)", None, 60, None),
        ("black", "L>=0", (25, 24, 31), 60, (60, 57, 72)),
    ],
    "dex": [
        ("skin", SKIN + "&(R>.42)&((h>.84)|((h>.38)&(h<.62)))", (182, 141, 120), 62, None),
        ("hair", "(h>.88)&(mx<.45)", (34, 26, 23), 90, (70, 55, 47)),
        ("cyan", "(B>R*1.5)&(B>.22)", (42, 108, 122), 90, (90, 164, 178)),
        ("jacket", "(h>.56)", (32, 36, 43), 90, (78, 82, 90)),
        ("trousers", "(h>.1)", (35, 35, 38), 44, (74, 72, 70)),
        ("boots", "L>=0", (36, 31, 29), 86, (80, 70, 62)),
    ],
    "haru": [
        ("hair", "(R>G*1.55)&(h>.8)", (98, 29, 31), 92, (142, 62, 56)),
        ("skin", SKIN + "&(R>.5)&(sat<.42)", (190, 151, 134), 60, None),
        ("lining", "(R>G*1.5)&(R>.08)", (58, 26, 40), 48, None),
        ("metal", "(L>.3)&(sat<.2)", (120, 114, 107), 130, (166, 160, 150)),
        ("coat", "(h>.52)", (31, 28, 29), 90, (84, 72, 65)),
        ("legs", "L>=0", (30, 28, 30), 74, (76, 67, 63)),
    ],
    "teo": [
        ("hair", "(h>.84)&(mx<.4)", None, 70, (70, 60, 52)),
        ("skin", SKIN + "&(R>.36)&(h>.56)&(sat<.46)", (156, 113, 90), 74, None),
        ("runes", "(R>G*1.7)&(R>.22)&(h>.4)&(h<.8)", (196, 88, 30), 120, None),
        ("metal", "(L>.34)&(sat<.3)", (124, 106, 88), 130, (168, 148, 118)),
        ("leather", "(R>B*1.25)", (56, 37, 27), 84, (114, 82, 56)),
        ("cloth", "L>=0", (32, 30, 30), 36, (72, 65, 60)),
    ],
    "bao": [
        ("hair", "(h>.86)&(sat<.22)", None, 84, (110, 108, 106)),
        ("skin", SKIN + "&(sat<.46)&(R-B>.12)&((h>.8)|((h>.36)&(h<.76)))&(L>.45)", (180, 139, 113), 62, None),
        ("gold", "(R>B*1.75)&(R>.3)", (158, 111, 42), 74, (200, 160, 88)),
        ("black", "(mx<.2)", (28, 25, 24), 46, (70, 62, 55)),
    ],
    "pip": [
        ("hair", "(R>B*2.0)&(R>.4)&(h>.8)", (152, 76, 42), 84, None),
        ("skin", SKIN + "&(h>.8)&(R>.5)", (214, 162, 140), 62, None),
        ("coat", "(B>R*1.35)&(mx>.2)", (43, 90, 126), 60, (98, 146, 176)),
        ("trousers", "(B>R*1.3)", (27, 29, 36), 34, (66, 66, 72)),
        ("leather", "(R>B*1.2)", (74, 57, 44), 78, (118, 94, 70)),
        ("shoes", "(h<.12)", (140, 140, 146), 44, None),
    ],
}


def load(path):
    a = np.load(path)
    return zoom(a, (2048 / a.shape[0], 2048 / a.shape[1], 1), order=0)


def main(who, src, maps, out, k=1.0):
    a = np.asarray(Image.open(f"{src}/{who}-base.jpg").convert("RGB").resize((2048, 2048)), np.float32) / 255
    metal = np.asarray(Image.open(f"{src}/{who}-metallic-smoothness.png").resize((2048, 2048)), np.float32)[..., 0]
    ao, edge, pos = (load(f"{maps}/{m}.npy") for m in ("ao", "edge", "pos"))
    used = np.abs(pos).sum(2) > 0
    lo, hi = np.percentile(ao[..., 0][used], [4, 85])
    ao = np.clip((gaussian_filter(ao[..., 0], 1.5) - lo) / (hi - lo), 0, 1)
    e = gaussian_filter(edge[..., 0], 1.0) - np.median(edge[..., 0][used])
    e /= np.percentile(np.abs(e[used]), 94)
    ridge, crease = np.clip(e, 0, 1), np.clip(-e, 0, 1)
    z = pos[..., 2]
    tall = z[used].max() - z[used].min()
    h = (z - z[used].min()) / tall
    grid = np.random.default_rng(3).random((64, 64, 64), np.float32)

    def noise(freq):                      # by position on the body, so it runs across texture seams
        q = (pos / tall * freq) % 63
        i = np.minimum(q.astype(int), 62)
        f = q - i
        f = f * f * (3 - 2 * f)
        return sum(grid[i[..., 0] + x, i[..., 1] + y, i[..., 2] + w] * np.abs(1 - x - f[..., 0]) * np.abs(1 - y - f[..., 1])
                   * np.abs(1 - w - f[..., 2]) for x in (0, 1) for y in (0, 1) for w in (0, 1)) - .5

    n = noise(9) * .6 + noise(26) * .4
    # the rules read a slightly blurred copy, so single pixels don't flip material
    s = gaussian_filter(a, (1.2, 1.2, 0))
    R, G, B = s[..., 0], s[..., 1], s[..., 2]
    mx, mn = s.max(2), s.min(2)
    names = {"R": R, "G": G, "B": B, "L": s.mean(2), "mx": mx, "sat": (mx - mn) / np.maximum(mx, 1e-3), "h": h}
    left, total, new, shine = used.copy(), 1e-4, 0, 0
    A, N, W, C = ao[..., None], n[..., None], ridge[..., None], crease[..., None]
    rules = RECIPES[who] + [("rest", "L>=0", None, 70, None)]
    for name, rule, to, gloss, wear, *flat in rules:
        mask = eval(rule, {"__builtins__": {}}, names) & left
        left &= ~mask
        if mask.sum() < 50:
            print(who, name, "0%")
            continue
        mid = np.maximum(np.median(a[mask], 0), .02)
        to = mid if to is None else np.array(to, np.float32) / 255
        dark = mid.mean() < .2
        src_px = a
        if flat:                          # paints out light marks, such as brand stripes: nothing brighter than its surroundings
            m = mask.astype(np.float32)[..., None]
            blur = (flat[0], flat[0], 0)
            around = np.median(src_px[mask], 0) * .5 + .5 * gaussian_filter(np.minimum(a, mid * 1.2) * m, blur) / np.maximum(gaussian_filter(m, blur), 1e-3)
            src_px = np.minimum(a, around)
        ratio = src_px / mid
        if dark:                          # near-black pixels carry coloured noise: follow their brightness, not their colour
            ratio = ratio * .25 + (src_px.mean(2) / mid.mean())[..., None] * .75
        b = to * np.clip(ratio, 0, 4) ** (.8 if dark else .95)
        if name == "skin":
            c = b + (b * np.array([.8, .6, .58]) - b) * np.clip((1 - A) + .3 * C, 0, 1) * .65
        elif name in ("glow", "rest"):
            c = b * (.75 + .3 * A)
        else:
            c = b * (.42 + .72 * A) * (1 + .3 * N) * (1 - .28 * C)
            if wear:
                c = c + (np.array(wear, np.float32) / 255 - c) * W * .34 * (.7 + .6 * np.clip(N + .4, 0, 1))
        w = gaussian_filter(mask.astype(np.float32), 1.2)
        total, new, shine = total + w, new + w[..., None] * c, shine + w * gloss
        print(who, name, f"{mask.sum() / used.sum():.0%}", "from", (mid * 255).astype(int), "to", (to * 255).astype(int))
    bare = total < .02
    new = np.where(bare[..., None], a, new / total[..., None] if np.ndim(total) else a)
    result = np.clip(a + (new - a) * k, 0, 1)
    shine = np.clip(np.where(bare, 60, shine / total) + n * 26 - crease * 14, 8, 190)
    os.makedirs(out, exist_ok=True)
    Image.fromarray((result * 255 + .5).astype(np.uint8)).save(f"{out}/{who}-base.jpg", quality=90)
    ms = np.dstack([metal, metal, metal, shine]).astype(np.uint8)
    Image.fromarray(ms, "RGBA").resize((1024, 1024), Image.LANCZOS).save(f"{out}/{who}-metallic-smoothness.png", optimize=True)


if __name__ == "__main__":
    if len(sys.argv) < 5:
        sys.exit(__doc__)
    main(*sys.argv[1:5], *(float(x) for x in sys.argv[5:6]))
