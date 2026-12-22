#!/usr/bin/env python3
"""Hang a skirt or train from the hips and thighs by position.

The auto-rigger gives each loose panel or feather the leg bone it happens to be
nearest, so neighbours part when the legs do and a hem breaks into shards. This
finds the cloth around the legs (leg-weighted, but not leg surface) and gives
it one smooth field: hips at the waist, easing to a share of both thighs
at the hem, left and right blended across the middle.

Edits the FBX in place through fbx_mesh.py: clips, bind pose and takes are
copied byte for byte. Needs numpy and scipy, not Blender.

  python drape.py <in.fbx> <out.fbx> [legs=0.6] [side=0.1] [top=0.0] [near=2.0]
      [front=0.0] [Left=<box>] [Right=<box>] [feet=LeftFoot,RightFoot] [cut_below=0.0] [rules=<rule>;...] [skip=<rule>;...]
legs: share of the thighs at the hem. side: half width (of height) of the
left/right blend. top: extra height above the hip joints that is still cloth.
near: beyond this many leg radii it is certainly cloth. front: also leg, anything this
far (of height) in front of a leg bone; for skirts open at the front. cut_below: under this height, faces fusing a leg
to the cloth are deleted. Left/Right: box holding that lower leg, for a boot hidden in the
cloth. feet: foot bones to trust; leave one out when the rigger put it in the
cloth, and that boot follows the shin. rules/skip: as body in
unglue_cloth.py, always cloth / never cloth.
"""

import os
import sys

import numpy as np
from scipy.sparse.csgraph import dijkstra

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbx_mesh import Fbx  # noqa: E402
from unglue_cloth import Model  # noqa: E402


def legs_of(m, near=2.0, front=0.0, slim=0.028):
    """Vertices on the surface of a leg or foot."""
    P, h, H = m.P, m.head, m.H
    bones = lambda s: [i for i, b in enumerate(m.f.bones) if b.startswith(s) and ("Leg" in b or "Foot" in b or "Toe" in b)]  # noqa: E731
    seg, R = [], {}
    for s in ("Left", "Right"):
        w = m.f.W[:, bones(s)].sum(1)
        # the rigger sometimes points a hidden foot sideways, so the toe is ours
        toe = h[s + "Foot"] * [1, 0, 1] + [0, 0, 0.05 * H]
        for j, (a, b) in enumerate(((h[s + "UpLeg"], h[s + "Leg"]), (h[s + "Leg"], h[s + "Foot"]), (h[s + "Foot"], toe))):
            d = b - a
            t = np.clip((P - a) @ d / (d @ d + 1e-9), 0, 1)
            v = P - a - t[:, None] * d
            r = np.linalg.norm(v, axis=1)
            out = (m.N * v).sum(1) / (r + 1e-9)
            seg.append((j, t, v, r, out, w))
            for k in range(8):   # the slimmer leg sets the radius: cloth only ever adds
                q = (t >= k / 8) & (t <= (k + 1) / 8) & (w > 0.6) & (out > 0.7) & (r < 0.09 * H)
                if q.sum() > 6:
                    R[j, k] = min(R.get((j, k), 9e9), np.percentile(r[q], 25))
    leg, cloth = np.zeros(len(P), bool), np.zeros(len(P), bool)
    ratio = np.full(len(P), 9e9)
    for j, t, v, r, out, w in seg:
        ks = [k for k in range(8) if (j, k) in R]
        if ks:
            rad = np.interp(t, [(k + 0.5) / 8 for k in ks], [max(R[j, k], slim * H) for k in ks])
            leg |= (r < 1.35 * rad) & (out > 0.5) & (w > 0.3)
            leg |= (r < front * H) & (v[:, 2] > 0.3 * r) & (out > 0.1) & (w > 0.3)
            ratio = np.minimum(ratio, r / rad)
    cloth = (ratio > near) & ~leg
    # everything between the two joins the side it is nearer to along the mesh
    g = m.graph(m.len)
    dl = dijkstra(g, indices=np.unique(m.wl[leg]), min_only=True)
    dc = dijkstra(g, indices=np.unique(m.wl[cloth]), min_only=True)
    return (dl < dc)[m.wl]


def drape(f, legs=0.6, side=0.1, top=0.0, near=2.0, front=0.0, rules=(), skip=(), shins=None, feet=("LeftFoot", "RightFoot"), cut_below=0.0):
    m = Model(f)
    shins = {s: m.boxed(b) for s, b in (shins or {}).items()}
    leg = legs_of(m, near, front)
    if len(shins) == 2:   # both lower legs are named, so nothing else down there is leg
        boxes = shins["Left"] | shins["Right"]
        leg = np.where(m.P[:, 1] < m.P[boxes, 1].max(), boxes, leg)
    cols = [i for i, b in enumerate(f.bones) if "Leg" in b or "Foot" in b or "Toe" in b]
    hip = (m.head["LeftUpLeg"] + m.head["RightUpLeg"]) / 2
    y, x = m.P[:, 1], (m.P[:, 0] - hip[0]) / m.H
    cloth = (f.W[:, cols].sum(1) > 0.02) & ~leg & (y < hip[1] + top * m.H)
    if rules:
        cloth |= m.marked(rules)
    if skip:
        cloth &= ~m.marked(skip)
    knee = (m.head["LeftLeg"][1] + m.head["RightLeg"][1]) / 2
    t = np.clip((hip[1] + top * m.H - y) / (hip[1] + top * m.H - knee), 0, 1)
    t = t * t * (3 - 2 * t) * legs
    s = np.clip(x / side / 2 + 0.5, 0, 1)
    s = s * s * (3 - 2 * s)
    W = f.W.copy()
    W[cloth] = 0
    W[cloth, f.bones.index("Hips")] = 1 - t[cloth]
    W[cloth, f.bones.index("LeftUpLeg")] = (t * s)[cloth]
    W[cloth, f.bones.index("RightUpLeg")] = (t * (1 - s))[cloth]
    if len(shins) == 2:   # thighs that touch share weight: each belongs to the boot it runs down to
        g = m.graph(m.len)
        ok = np.zeros(m.nw, bool)
        ok[m.wl[leg & (y < hip[1] - 0.04 * m.H)]] = True
        g = g[ok][:, ok]
        idx = np.cumsum(ok) - 1
        dist = {s: dijkstra(g, indices=np.unique(idx[m.wl[k & ok[m.wl]]]), min_only=True) for s, k in shins.items()}
        for s, o in (("Left", "Right"), ("Right", "Left")):
            k = ok[m.wl]
            k[k] = (dist[s] < dist[o])[idx[m.wl[k]]]
            wrong = [i for i in cols if f.bones[i].startswith(o)]
            much = np.clip((hip[1] / m.H - 0.12 - y[k] / m.H) / 0.08, 0, 1)[:, None]   # none at the crotch
            move = W[np.ix_(k, wrong)] * much
            W[np.ix_(k, wrong)] -= move
            for c, b in enumerate(wrong):
                W[k, f.bones.index(s + ("UpLeg" if "UpLeg" in f.bones[b] else "Leg"))] += move[:, c]
    for s, k in shins.items():   # a named lower leg follows its own knee, whatever bone was nearest
        up, low = f.bones.index(s + "UpLeg"), f.bones.index(s + "Leg")
        own = [i for i in cols if f.bones[i].startswith(s) and i not in (up, low)]
        keep = W[np.ix_(k, own)] if s + "Foot" in feet else 0 * W[np.ix_(k, own)]
        u = np.clip((y[k] - m.head[s + "Leg"][1]) / (0.09 * m.H) + 0.5, 0, 1)
        W[k] = 0
        W[np.ix_(k, own)] = keep
        rest = 1 - keep.sum(1)
        W[k, up], W[k, low] = rest * u, rest * (1 - u)
    f.set_weights(W)
    if cut_below:   # faces fusing a leg to the cloth can't follow both
        L = np.zeros(len(leg), int)
        L[cloth] = 1
        both = np.minimum.reduceat(L[f.vi], f.start) != np.maximum.reduceat(L[f.vi], f.start)
        low = np.maximum.reduceat(y[f.vi], f.start) < cut_below * m.H
        gone = both & low
        f.delete_polys(gone)
        print("cut %d faces fusing leg to cloth" % gone.sum())
    print("draped %d vertices, legs %d" % (cloth.sum(), leg.sum()))
    return cloth, leg


if __name__ == "__main__":
    o = dict(a.split("=", 1) for a in sys.argv[3:])
    fbx = Fbx(sys.argv[1])
    lists = {k: [r for r in o.pop(k, "").split(";") if r] for k in ("rules", "skip")}
    shins = {k: [float(v) for v in o.pop(k).split(",")] for k in ("Left", "Right") if k in o}
    feet = o.pop("feet", "LeftFoot,RightFoot").split(",")
    drape(fbx, shins=shins, feet=feet, **{k: float(v) for k, v in o.items()}, **lists)
    fbx.save(sys.argv[2])
