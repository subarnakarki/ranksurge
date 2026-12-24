"""Clear the flat grey left inside a cut-out card (between legs, under arms) and turn a painted grey ground patch into a soft shadow.

usage: python clear_card_grey.py [--check] <card.png>...      rewrites each card in place; --check only reports
Grey counts when it is flat, colourless and as bright as the old background, or a flat patch touching the outside near the feet.
Look at the result: smoke and pale stone can look like background. Needs numpy, opencv and pillow.
"""
import sys
import cv2
import numpy as np
from PIL import Image


# Where the painted ground starts, as a share of the card's height, when it reaches higher than usual.
FOOT = {"lurker": 0.74, "stallskulk": 0.84, "wraith": 1.0, "golem": 1.0, "broodling": 1.0}


# The darkest grey that is still shadow, where the legs themselves are smooth and grey.
DARK = {"lurker": 84}


def clear(im, name=""):
    a = np.asarray(im.convert("RGBA")).astype(np.float32)
    rgb, al = a[..., :3], a[..., 3]
    v, spread = rgb.mean(2), rgb.max(2) - rgb.min(2)
    m = cv2.blur(v, (5, 5))
    std = np.sqrt(np.maximum(0, cv2.blur(v * v, (5, 5)) - m * m))
    h, w = v.shape
    near = (al > 0) & (spread < 16) & (v > 160) & (std < 11)
    bg = float(np.median(v[near])) if near.sum() >= 40 else 195.0
    near &= np.abs(v - bg) < 22
    keep = np.zeros(v.shape, bool)
    # enclosed background: grey as bright as the old background, grown over the flat grey joined to it
    flat = (al > 0) & (spread < 20) & (v > 120) & (std < 13)
    n, lab, st, _ = cv2.connectedComponentsWithStats((flat | near).astype(np.uint8), connectivity=4)
    for i in range(1, n):
        c = lab == i
        if (c & near).sum() >= 10:
            keep |= c
    # the painted shadow: smooth grey round the feet that reaches the outside of the cut-out or the grey above
    foot = float(FOOT.get(name, 0.86))
    low = (np.arange(h)[:, None] > h * foot) & (al > 0) & (spread < 34) & (v > DARK.get(name, 50)) & (std < 9)
    n, lab, st, _ = cv2.connectedComponentsWithStats(low.astype(np.uint8), connectivity=4)
    outside = cv2.dilate(((al < 20) | keep).astype(np.uint8), np.ones((17, 17))) > 0
    for i in range(1, n):
        c = lab == i
        if st[i][4] > 60 and (c & outside).sum() > 8:
            keep |= c
    # the soft edge between the grey and the painting: colourless pixels right beside it
    edge = cv2.dilate(keep.astype(np.uint8), np.ones((5, 5))) > 0
    keep |= edge & (al > 0) & (spread < 30) & (v > 85)
    rim = cv2.dilate((keep & (np.arange(h)[:, None] > h * foot)).astype(np.uint8), np.ones((9, 9))) > 0
    keep |= rim & (al > 0) & (spread < 30) & (v > 75) & (np.arange(h)[:, None] > h * foot)
    # what is left of the grey is light lost to the shadow: black, as strong as the light is weak
    shade = np.clip(1 - v / (bg * 0.93), 0, 1) * 255
    out = a.copy()
    out[..., 3] = np.where(keep, np.minimum(al, shade), al)
    out[..., :3] = np.where(keep[..., None], rgb * np.clip(shade / 255, 0, 1)[..., None] * 0.35, rgb)
    return Image.fromarray(out.round().astype(np.uint8)), int(keep.sum())


if __name__ == "__main__":
    files = [f for f in sys.argv[1:] if f != "--check"]
    if not files:
        raise SystemExit(__doc__)
    for f in files:
        im, n = clear(Image.open(f), f.split("monster-")[-1][:-4])
        print("%-28s %6d grey pixels" % (f.split("/")[-1], n))
        if n and "--check" not in sys.argv:
            im.save(f, optimize=True)
