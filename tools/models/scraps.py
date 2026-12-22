#!/usr/bin/env python3
"""List, delete, move or re-weight the loose pieces of a hunter's skin.

Generated models carry crumbs: small pieces joined to nothing that float beside
a foot or ride on the wrong bone. Edits the FBX in place through fbx_mesh.py
(clips, bind pose and takes copied byte for byte). Needs numpy and scipy.

  python scraps.py <in.fbx> [max-verts=400]                    list the pieces
  python scraps.py <in.fbx> <out.fbx> drop=<n,n> move=<n,n:x,y,z> follow=<n,n>
      forearm=<Left|Right>:<n>
drop deletes pieces, move shifts them (fractions of height: x model's left, y
up, z forward), follow gives each piece the weights of the closest point of the
main body, after any move. forearm gives a piece that was skinned whole to the
hand bone back to the forearm, blending into the hand at the wrist.
"""

import os
import sys

import numpy as np
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbx_mesh import Fbx  # noqa: E402
from unglue_cloth import Model  # noqa: E402


def pieces(m):
    """Piece number per vertex, biggest first."""
    _, c = connected_components(m.graph(m.len), False)
    c = c[m.wl]
    order = np.argsort(-np.bincount(c), kind="stable")
    rank = np.empty(len(order), int)
    rank[order] = np.arange(len(order))
    return rank[c]


if __name__ == "__main__":
    fbx = Fbx(sys.argv[1])
    model = Model(fbx)
    c, P = pieces(model), model.P / model.H
    n = np.bincount(c)
    if len(sys.argv) < 4:
        top = int(sys.argv[2].split("=")[1]) if len(sys.argv) == 3 else 400
        for i in np.where(n <= top)[0]:
            k = c == i
            big = n[c] > max(n[i], 400)
            d = cKDTree(P[big]).query(P[k])[0].min() if big.any() else 0
            w = fbx.W[k].mean(0)
            print(i, n[i], "at", P[k].mean(0).round(3), "size", np.ptp(P[k], 0).round(3), "gap %.3f" % d,
                  fbx.bones[w.argmax()], round(float(w.max()), 2))
    else:
        o = dict(a.split("=", 1) for a in sys.argv[3:])
        ids = lambda s: np.isin(c, [int(v) for v in s.split(",") if v])  # noqa: E731
        if "move" in o:
            V = fbx.V.copy()
            who, by = o["move"].split(":")
            k = ids(who)
            A = np.c_[model.P, np.ones(len(V))]
            to_file = np.linalg.lstsq(A, V, rcond=None)[0]   # world -> stored coordinates
            model.P[k] += np.array([float(v) for v in by.split(",")]) * model.H
            V[k] = np.c_[model.P[k], np.ones(k.sum())] @ to_file
            fbx.move_verts(V)
        if "follow" in o:
            W, body = fbx.W.copy(), n[c] > 400
            body &= ~ids(o["follow"])
            tree = cKDTree(model.P[body])
            for i in o["follow"].split(","):
                k = c == int(i)
                d, j = tree.query(model.P[k])
                W[k] = fbx.W[np.where(body)[0][j[d.argmin()]]]
            fbx.set_weights(W)
        if "forearm" in o:
            side, i = o["forearm"].split(":")
            k, W = c == int(i), fbx.W.copy()
            a, e = model.head[side + "ForeArm"], model.head[side + "Hand"]
            t = (model.P[k] - a) @ (e - a) / ((e - a) @ (e - a))
            u = np.clip((t - 0.8) / 0.3, 0, 1)
            W[k] = 0
            W[k, fbx.bones.index(side + "ForeArm")] = 1 - u
            W[k, fbx.bones.index(side + "Hand")] = u
            fbx.set_weights(W)
        if "drop" in o:
            gone = ids(o["drop"])
            fbx.delete_polys(np.add.reduceat(gone[fbx.vi].astype(int), fbx.start) > 0)
            print("dropped %d vertices" % gone.sum())
        fbx.save(sys.argv[2])
