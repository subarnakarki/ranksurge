#!/usr/bin/env python3
"""Makes dark round item icons readable at small size, without redrawing them.

Usage: python3 lift_icons.py [--black 12] [--gamma 0.62] [--sheet out.png] icon.png...

Each picture keeps its shape, size and hues: near-black goes to the black point, dark metal and leather come up
(gamma below 1), and bright parts stay. Run it once per picture; a second run lifts it again.
--sheet draws before and after side by side at the sizes the game uses. With --sheet nothing is saved unless --save.
"""
import argparse
import numpy as np
from PIL import Image

p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument('icons', nargs='+')
p.add_argument('--black', type=float, default=12)
p.add_argument('--gamma', type=float, default=0.62)
p.add_argument('--sheet')
p.add_argument('--save', action='store_true')
a = p.parse_args()

pairs = []
for path in a.icons:
    was = Image.open(path).convert('RGBA')
    px = np.asarray(was).astype(float)
    rgb = px[..., :3]
    light = rgb @ np.array([0.299, 0.587, 0.114])
    up = 255 * (np.clip((light - a.black) / (255 - a.black), 0, 1) ** a.gamma)
    # One factor for all three colours, so hues stay; held back where a colour would run over.
    k = np.minimum(up / np.maximum(light, 1), 255 / np.maximum(rgb.max(axis=2), 1))
    out = px.copy()
    out[..., :3] = np.clip(rgb * k[..., None], 0, 255)
    now = Image.fromarray(out.round().astype('uint8'), 'RGBA')
    pairs.append((was, now))
    if a.save or not a.sheet:
        now.save(path, optimize=True)

if a.sheet:
    sheet = Image.new('RGB', (len(pairs) * 180 + 20, 440), '#1E1C28')
    for i, pair in enumerate(pairs):
        for row, im in enumerate(pair):
            for size, x, y in ((130, 20, 10), (70, 50, 145)):
                s = im.resize((size, size), Image.LANCZOS)
                sheet.paste(s, (i * 180 + x, row * 220 + y), s)
    sheet.save(a.sheet)
