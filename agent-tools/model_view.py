"""Look at a hunter or monster from any side, close up, with any texture; and find where a spot on it sits in the texture.

usage: python model_view.py <Hunters|Monsters>/<id> <out.png> <yaw>[,<yaw>...] [moment=Idle@0] [size=900] [span=2.2] [cz=1.0] [cx=0] [tex=<file.jpg>]
       python model_view.py <Hunters|Monsters>/<id> <out.png> pick <x>,<height>,<radius> [...]

Heights count in a body 1.9 tall; yaw 0 is the front, span how much of it the picture shows. pick prints the texture boxes
under that spot of the front view and draws them. Plain light, no weapon: for finding and checking texture flaws.
"""
import os
import sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import creature_stills as cs
import fbx_actor
import measure_models as M
Z = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)


def load(which, moment="Idle@0"):
    """(file stem, actor, stored pose, the pose at that moment), both 1.9 tall with the height on z."""
    f = os.path.join(M.MODELS, which, os.path.basename(which))
    m, a = M.Model(f + ".fbx"), fbx_actor.Actor(f + ".fbx")
    st = m.skin(m.stored)
    k, clip, at = 1.9 / np.ptp(st[:, 1]), *moment.split("@")
    lift = np.array([0, 0, st[:, 1].min() * k])
    return f, a, st @ Z.T * k - lift, m.skin(m.hang(m.pose(clip, [float(at)]))) @ Z.T * k - lift


def views(which, yaws, moment="Idle@0", size=900, span=2.2, cz=1.0, cx=0.0, tex=None):
    f, a, _, P = load(which, moment)
    tx, out = np.asarray(Image.open(tex or f + "-base.jpg").convert("RGB"))[::-1] / 255., []
    for y in np.radians(yaws):
        R = np.array([[np.cos(y), -np.sin(y), 0], [np.sin(y), np.cos(y), 0], [0, 0, 1]])
        i = np.asarray(cs.draw(P @ R.T, a.T, a.UV % 1, tx, "front", int(size), (cx, 0, cz), span))
        out.append((i * 255 if i.max() <= 1.01 else i).astype(np.uint8)[..., :3])
    return np.concatenate(out, 1)


def pick(which, out, spots):
    import cv2
    from patch_jacket_sides import texels
    f, a, _, P = load(which)
    im, mid, tiles = Image.open(f + "-base.jpg").convert("RGB"), P[a.T].mean(1), []
    for x, z, r in spots:
        d = np.hypot(mid[:, 0] - x, mid[:, 2] - z)
        if not (d < r + .02).any():
            continue
        c = (d < r + .03) & (mid[:, 1] < mid[d < r + .02, 1].min() + .09)
        Y, X, Q = texels(a.T[c], a.UV[c] % 1, P, im.width)
        at = np.hypot(Q[:, 0] - x, Q[:, 2] - z) < r
        lab = np.zeros((im.height, im.width), np.uint8)
        lab[Y[at], X[at]] = 1
        n, _, st, _ = cv2.connectedComponentsWithStats(cv2.dilate(lab, np.ones((5, 5))))
        for i in sorted(range(1, n), key=lambda i: -st[i][4])[:4]:
            x0, y0, w, h = map(int, st[i][:4])
            print("spot %.3f,%.3f: texture box x %d y %d, %d x %d" % (x, z, x0, y0, w, h))
            s = max(w, h) + 16
            tiles.append(im.crop((x0 + w // 2 - s // 2, y0 + h // 2 - s // 2, x0 + w // 2 + s // 2, y0 + h // 2 + s // 2)).resize((300, 300)))
    page = Image.new("RGB", (300 * max(1, len(tiles)), 300))
    for i, t in enumerate(tiles):
        page.paste(t, (300 * i, 0))
    page.save(out)


if __name__ == "__main__":
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    which, out, how = sys.argv[1:4]
    if how == "pick":
        pick(which, out, [tuple(map(float, s.split(","))) for s in sys.argv[4:]])
    else:
        kw = dict(s.split("=", 1) for s in sys.argv[4:])
        kw = {k: v if k in ("moment", "tex") else float(v) for k, v in kw.items()}
        Image.fromarray(views(which, [float(v) for v in how.split(",")], **kw)).save(out)
