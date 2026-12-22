#!/usr/bin/env python3
"""Repaint rivetling-base.jpg from plain grey to the blue steel of its approved art.

Meshy generated the Rivetling's armour plates neutral grey (R, G and B within a few levels of each
other), while its card art (Resources/Art/monster-rivetling.png) is dark blue steel with one bright
blue eye. The layout, rivets and seams are right, only the colour is missing, so this maps each
texel's luminance through a blue-steel ramp taken from the art and leaves the UVs and mesh alone.
The two eye lenses are the only strongly blue texels in the source: they are masked out of the ramp
and lit up to the art's electric blue.

Run it once, on the original grey texture (it refuses one that is already blue):
  python3 repaint_rivetling.py <grey-base.jpg> <out-base.jpg>
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

# luminance -> colour, sampled from the art's shadows, plates and edge highlights
STOPS = [0.00, 0.16, 0.32, 0.46, 0.58, 0.75, 1.00]
STEEL = [(5, 7, 13), (15, 20, 36), (33, 43, 74), (56, 73, 120), (92, 116, 176), (150, 180, 232), (215, 232, 255)]
EYE = [(8, 30, 80), (10, 70, 170), (20, 125, 240), (60, 175, 255), (120, 215, 255), (190, 240, 255), (235, 252, 255)]


def ramp(lum, colours):
    return np.stack([np.interp(lum, STOPS, [c[i] for c in colours]) for i in range(3)], -1)


def main():
    src, out = sys.argv[1:3]
    img = np.asarray(Image.open(src).convert("RGB")).astype(float)
    if img[..., 2].mean() - img[..., 0].mean() > 12:
        sys.exit("already repainted: " + src)
    lum = (img @ [0.299, 0.587, 0.114]) / 255
    blue = (img[..., 2] - img[..., 0] > 32).astype(np.uint8) * 255
    # drop stray texels, then close the white-hot middle of each lens
    mask = Image.fromarray(blue).filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.MaxFilter(21)).filter(ImageFilter.MinFilter(17))
    m = np.asarray(mask.filter(ImageFilter.GaussianBlur(2))).astype(float)[..., None] / 255
    painted = ramp(lum, STEEL) * (1 - m) + ramp(np.clip(lum * 1.35, 0, 1), EYE) * m
    Image.fromarray(painted.clip(0, 255).astype(np.uint8)).save(out, quality=92)
    print("eye texels %d, mean RGB %s -> %s" % ((m > 0.5).sum(), img.mean((0, 1)).round(), painted.mean((0, 1)).round()))


if __name__ == "__main__":
    main()
