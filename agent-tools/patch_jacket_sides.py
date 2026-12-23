"""Close the painted holes in a jacket's sides: where the arms were cut free of the hips, the shirt and belt show through in
square steps. Paints the jacket's own cloth over them by position on the body, and gives it one straight hem.

usage: python patch_jacket_sides.py <hunter id> [out.jpg]      without out.jpg the model's texture is rewritten

Only colours change, never the mesh. A hunter needs a row in JACKETS: how the cloth, the hem and the open front are found.
Run it on the texture as it came with the model (git show), not twice. Look at the result with hunter_stills.py.
"""
import os
import sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fbx_actor
import measure_models as M

# hem and top: heights in a body 1.9 tall. sides: degrees from the front where the jacket's side starts and ends, (its right, its left).
# cloth: is a colour the jacket's?  under: is it what hangs below the hem?
JACKETS = {
    "bao": dict(hem=.920, top=1.30, sides=((70, 160), (64, 145)), cloth=lambda r, g, b: (r > .45) & (r - b > .22) & (g > .3),
                under=lambda r, g, b: np.maximum(np.maximum(r, g), b) < .22),
    "toma": dict(hem=1.000, top=1.33, sides=((76, 155), (76, 155)), cloth=lambda r, g, b: ((r > .6) & (r - b > .4)) | (np.minimum(np.minimum(r, g), b) > .6),
                 under=lambda r, g, b: np.maximum(np.maximum(r, g), b) < .3),
}
ARMS = ("Arm", "Hand", "Shoulder", "Head", "Neck")


def texels(T, UV, P, size):
    """For each triangle: the pixels it covers and their places on the body."""
    ys, xs, at = [], [], []
    for t, uv in zip(T, UV):
        p = np.c_[uv[:, 0] * size - .5, (1 - uv[:, 1]) * size - .5]
        lo, hi = np.floor(p.min(0) - 1).astype(int), np.ceil(p.max(0) + 1).astype(int)
        if (hi - lo).max() > size // 2:
            continue
        X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        e = np.array([p[1] - p[0], p[2] - p[0]]).T
        d = np.linalg.det(e)
        if abs(d) < 1e-6:
            continue
        w = np.linalg.solve(e, np.c_[X.ravel() - p[0, 0], Y.ravel() - p[0, 1]].T)
        s = 1.5 / max(np.sqrt(abs(d)), 1e-3)                          # a little past the edge, so no seam is left
        ok = (w[0] > -s) & (w[1] > -s) & (w.sum(0) < 1 + s)
        w = np.clip(w[:, ok], 0, 1)
        ys.append(Y.ravel()[ok]); xs.append(X.ravel()[ok])
        at.append(P[t[0]] + w.T @ np.array([P[t[1]] - P[t[0]], P[t[2]] - P[t[0]]]))
    return np.concatenate(ys) % size, np.concatenate(xs) % size, np.concatenate(at)


def main(hunter, out=None):
    J, base = JACKETS[hunter], os.path.join(M.MODELS, "Hunters", hunter, hunter)
    m, a = M.Model(base + ".fbx"), fbx_actor.Actor(base + ".fbx")
    S = m.skin(m.stored)
    k = 1.9 / np.ptp(S[:, 1])
    P = np.c_[S[:, 0], S[:, 1] - S[:, 1].min(), S[:, 2]] * k          # x to its left, y up, z to its front
    art = Image.open(base + "-base.jpg").convert("RGB")
    img = np.asarray(art).astype(float) / 255
    size = img.shape[0]
    dom = np.array(a.names)[a.W.argmax(1)]
    limb = np.array([any(s in d for s in ARMS) for d in dom])
    body = ~limb[a.T].all(1)
    mid = P[a.T].mean(1)
    near = body & (mid[:, 1] > J["hem"] - .16) & (mid[:, 1] < J["top"] + .05)
    Y, X, Q = texels(a.T[near], a.UV[near] % 1, P, size)
    c = img[Y, X]
    r, g, b = c.T
    cloth = J["cloth"](r, g, b)
    core = (Q[:, 1] > J["hem"] + .05) & (Q[:, 1] < J["top"])
    centre = np.array([np.median(Q[core, 0]), np.median(Q[core, 2])])
    turn = np.degrees(np.arctan2(Q[:, 0] - centre[0], Q[:, 2] - centre[1]))      # 0 front, + its left, 180 back
    h = Q[:, 1]
    left, right = J["sides"][1], J["sides"][0]
    side = ((turn > left[0]) & (turn < left[1])) | ((-turn > right[0]) & (-turn < right[1]))
    # the back panel tells how the cloth looks at each height, bands and all
    back, bins = np.abs(turn) > 160, np.linspace(J["hem"], J["top"], 60)
    look, seen = np.zeros((len(bins), 3)), []
    for i, z in enumerate(bins):
        q = back & cloth & (np.abs(h - z) < .006)
        if q.sum() > 30:
            look[i] = np.median(c[q], 0); seen.append(i)
    for j in range(3):
        look[:, j] = np.interp(np.arange(len(bins)), seen, look[seen, j])
    jacket = np.stack([np.interp(h, bins, look[:, j]) for j in range(3)], 1)
    folds = 1 + .05 * np.sin(np.radians(turn) * 17 + h * 9) + .035 * np.sin(np.radians(turn) * 41 - h * 23)
    jacket *= folds[:, None]
    dark = c[J["under"](r, g, b) & (h < J["hem"])]
    below = np.median(dark, 0) * (1 + .25 * np.sin(np.radians(turn) * 23) * .5)[:, None]
    paint = side & (h >= J["hem"]) & (h < J["top"]) & (~cloth | (np.abs(c - jacket).max(1) > (.34 if hunter == "toma" else 9)))
    drop = (side | back) & (h < J["hem"]) & ~J["under"](r, g, b) & (h > J["hem"] - .13)
    if hunter == "toma":                                              # his pouches and straps hang below the hem and stay
        drop &= (r - b > .12) & (r > .2) | (np.minimum(np.minimum(r, g), b) > .5)
        drop &= side
    else:
        drop &= side
    edge = side & (np.abs(h - J["hem"] - .004) < .004)                 # one line of shade along the hem
    new = np.where(paint[:, None], jacket, np.where(drop[:, None], below, c))
    new = np.where(edge[:, None], new * .55, new)
    changed = paint | drop | edge
    img[Y[changed], X[changed]] = np.clip(new[changed], 0, 1)
    Image.fromarray((img * 255).round().astype(np.uint8)).save(out or base + "-base.jpg", quality=95, subsampling=0)
    print("%s: %d texels made jacket, %d below the hem cleared" % (hunter, paint.sum(), drop.sum()))


if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[1] not in JACKETS:
        raise SystemExit(__doc__)
    main(*sys.argv[1:3])
