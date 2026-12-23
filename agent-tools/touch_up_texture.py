"""Paint out small flaws in a model's texture: spots, brand-like marks and stripes, stray white patches. The mesh never changes.

usage: python touch_up_texture.py <in.jpg> <out.jpg> <change> [<change> ...]
  spot:X,Y,R                       fill a round spot from what surrounds it
  line:WIDTH:X,Y:X,Y[:X,Y ...]     paint out a stripe, taking colour only from the dark cloth beside it
  band:LIGHT:GAP:X0,Y0,X1,Y1       join the light stripes in a box into one band (LIGHT 0-255: how light a stripe is; GAP: widest gap)
  shape:X,Y:X,Y:X,Y[:X,Y ...]      fill a polygon from what surrounds it

Always start from the texture as it is in git, not from an earlier result. model_view.py pick finds the places.
"""
import sys
import cv2
import numpy as np
from PIL import Image


def spots(a, mask, reach):
    return cv2.inpaint(a, mask, reach, cv2.INPAINT_TELEA)


def line(a, width, pts):
    m = np.zeros(a.shape[:2], np.uint8)
    cv2.polylines(m, [np.int32(pts)], False, 1, width)
    near, v = cv2.dilate(m, np.ones((45, 45))) > 0, a.astype(int)
    bad = near & ((v.min(2) > 78) | (v.max(2) - v.min(2) > 22) | (v.max(2) < 30))      # not dark cloth: never a source
    f = cv2.inpaint(a, cv2.dilate(((m > 0) | bad).astype(np.uint8), np.ones((3, 3))), 9, cv2.INPAINT_TELEA)
    grain = cv2.GaussianBlur(np.random.default_rng(1).normal(0, 14, m.shape).astype(np.float32), (0, 0), 1.1)[..., None]
    return np.where(m[..., None] > 0, np.clip(f + grain, 0, 255), a).astype(np.uint8)


def band(a, light, gap, box):
    x0, y0, x1, y1 = box
    s = a[y0:y1, x0:x1].astype(np.float32)
    lit = ((s.min(2) > light) & (s.max(2) - s.min(2) < 48)).astype(np.uint8)
    c = cv2.copyMakeBorder(lit, gap, gap, gap, gap, cv2.BORDER_REPLICATE)
    c = cv2.morphologyEx(c, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (gap, gap)))[gap:-gap, gap:-gap]
    c = cv2.morphologyEx(c, cv2.MORPH_OPEN, np.ones((5, 5)))
    core = cv2.erode(lit, np.ones((5, 5))).astype(np.float32)
    core = core if core.sum() > 50 else lit.astype(np.float32)
    fill = cv2.GaussianBlur(s * core[..., None], (0, 0), 16) / np.maximum(cv2.GaussianBlur(core, (0, 0), 16), 1e-4)[..., None]
    cloth = cv2.GaussianBlur(np.where(core[..., None] > 0, s, fill), (0, 0), 1.2)
    al = cv2.GaussianBlur(c.astype(np.float32), (0, 0), 1.0)[..., None]
    a[y0:y1, x0:x1] = np.clip(s * (1 - al) + cloth * al, 0, 255).astype(np.uint8)
    return a


def main(src, out, changes):
    a = np.asarray(Image.open(src).convert("RGB")).copy()
    for c in changes:
        kind, *rest = c.split(":")
        nums = [tuple(map(int, r.split(","))) for r in rest]
        if kind == "spot":
            m = np.zeros(a.shape[:2], np.uint8)
            cv2.circle(m, nums[0][:2], nums[0][2], 1, -1)
            a = spots(a, m, 8)
        elif kind == "shape":
            m = np.zeros(a.shape[:2], np.uint8)
            cv2.fillPoly(m, [np.int32(nums)], 1)
            a = spots(a, cv2.dilate(m, np.ones((5, 5))), 8)
        elif kind == "line":
            a = line(a, nums[0][0], nums[1:])
        elif kind == "band":
            a = band(a, nums[0][0], nums[1][0], nums[2])
        else:
            raise SystemExit(__doc__)
    Image.fromarray(a).save(out, quality=95, subsampling=0)


if __name__ == "__main__":
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2], sys.argv[3:])
