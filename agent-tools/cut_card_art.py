"""Cut a monster's card art out of its preview picture.

usage: python cut_card_art.py <out-dir> <name>=<preview.png> [...]      writes <out-dir>/monster-<name>.png, 420 px tall, transparent
A preview with an alpha channel is only cropped; on a plain background the background is removed from the edges inwards.
Needs numpy, scipy and pillow.
"""
import os
import sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd


def cut(path):
    im = Image.open(path)
    a = np.asarray(im.convert("RGBA")).copy()
    if im.mode != "RGBA":
        c = a[..., :3].astype(int)
        bg = np.median(np.r_[c[0], c[-1], c[:, 0], c[:, -1]], 0)
        n, _ = nd.label(np.abs(c - bg).max(2) < 14)
        m = nd.binary_opening(~np.isin(n, list(set(np.r_[n[0], n[-1], n[:, 0], n[:, -1]]) - {0})))
        lab, q = nd.label(m)
        size = nd.sum(m, lab, range(1, q + 1))
        m = np.isin(lab, 1 + np.nonzero(size > size.max() * .02)[0])
        a[..., 3] = np.asarray(Image.fromarray((m * 255).astype("uint8")).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.7)))
    out = Image.fromarray(a)
    out = out.crop(out.getchannel("A").point(lambda v: 255 * (v > 8)).getbbox())
    return out.resize((round(out.width * 420 / out.height), 420), Image.LANCZOS)


if __name__ == "__main__":
    if len(sys.argv) < 3 or any("=" not in a for a in sys.argv[2:]):
        raise SystemExit(__doc__)
    os.makedirs(sys.argv[1], exist_ok=True)
    for a in sys.argv[2:]:
        name, path = a.split("=", 1)
        cut(path).save(os.path.join(sys.argv[1], "monster-%s.png" % name))
        print("monster-%s.png" % name)
