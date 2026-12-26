#!/usr/bin/env python3
"""Spread the skin weights of the armpits, where a sleeve meets the side of a jacket.

  python smooth_armpits.py <in.fbx> <out.fbx> [passes=15] [radius=0.035]

Meshy's rigger goes from arm to spine within about a centimetre there, so a raised arm pulls single edges to
three times their length (tools/models/stretch_check.py). This averages each vertex's weights with its
neighbours', fully at the crease and fading to nothing at <radius> (a share of the height) from it. Weights
only: shape, bones and clips stay as they are. Run it once, from
the file before smoothing: each run smooths further, and too much makes the stretch worse. Needs numpy and scipy, not Blender.
"""
import os
import sys

import numpy as np
from scipy.sparse import coo_matrix, diags

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pose_rig as Q  # noqa: E402


def main(src, dst, passes=15, radius=0.035):
    rig = Q.Rig(Q.F.Fbx(src))
    f = rig.f
    P = f.world()
    P = P[0] if isinstance(P, tuple) else P
    names = [b.split(":")[-1] for b in f.bones]
    W = np.array(f.W, float)
    W /= W.sum(1, keepdims=True)
    # one row per place, so both sides of a texture seam keep the same weights
    w = np.unique(P.round(4), axis=0, return_inverse=True)[1].ravel()
    n = w.max() + 1
    cnt = np.bincount(w, minlength=n)
    X = np.stack([np.bincount(w, P[:, i], n) for i in range(3)], 1) / cnt[:, None]
    V = np.stack([np.bincount(w, W[:, i], n) for i in range(W.shape[1])], 1) / cnt[:, None]
    e = np.unique(np.sort(w[f.edges()], 1), axis=0)
    e = e[e[:, 0] != e[:, 1]]
    G = coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr()
    G = diags(1 / np.maximum(np.asarray(G.sum(1)).ravel(), 1)) @ G
    k = np.zeros(n)
    for s in ("Left", "Right"):
        # the crease: skin shared by the arm and the spine, below the shoulder joint
        arm = V[:, names.index(s + "Arm")] + V[:, names.index(s + "ForeArm")]
        trunk = sum(V[:, names.index(b)] for b in ("Hips", "Spine", "Spine1", "Spine2"))
        crease = (arm > 0.2) & (trunk > 0.1) & (X[:, 1] < rig.p0[s + "Arm"][1] - 0.015 * rig.H)
        c = X[crease]
        if not len(c):
            print(s, "no crease found, side left alone")
            continue
        d = np.min(np.linalg.norm(X[:, None] - c[None, ::3], axis=2), 1) / rig.H
        k = np.maximum(k, np.clip(1 - d / radius, 0, 1))
        print(s, "crease vertices", crease.sum())
    for _ in range(passes):
        V += 0.5 * k[:, None] * (G @ V - V)
    out = np.where(k[w, None] > 0, V[w], W)
    print("changed", int((np.abs(out - W).max(1) > 0.01).sum()), "of", len(W))
    f.set_weights(out)
    f.save(dst)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], *(t(v) for t, v in zip((int, float), sys.argv[3:])))
