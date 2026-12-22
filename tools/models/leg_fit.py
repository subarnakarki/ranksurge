#!/usr/bin/env python3
"""Check that the leg bones run through the legs, and move them there when they don't.

The auto-rigger sometimes puts a knee or ankle in the clothes (Odette's right shin ran
back into her train), and then no weights can make that leg bend cleanly. The check cuts
the mesh at several heights and compares each bone with the closed loop around it.

  python leg_fit.py --check <a.fbx> [<b.fbx> ...]
  python leg_fit.py <in.fbx> <out.fbx> Right knee=x,y,z ankle=x,y,z [toe=x,y,z]
Positions are fractions of height (x left, y up, z forward). Moving a joint turns its bone's
bind frame with it, so every clip still points the limb where it did. The leg is then
skinned afresh along the new bones; clips that plant the feet need author_clips.py again.
Needs numpy, scipy.
"""

import os
import sys

import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components, dijkstra

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F  # noqa: E402
from skirt_bones import strip  # noqa: E402
from unglue_cloth import Model  # noqa: E402


def loops(m, y):
    """Closed outlines at height y (fraction): [(centre xz, radius, number of points)]."""
    pw = np.zeros((m.nw, 3))
    pw[m.wl] = m.P / m.H
    tri = m.wl[m.tris]
    h = pw[tri][:, :, 1] - y
    s = h > 0
    cut = tri[(s.any(1)) & (~s.all(1))]
    ids, out = {}, []
    a, b = [], []
    pts = []
    for t in cut:
        got = []
        for i, j in ((0, 1), (1, 2), (2, 0)):
            u, v = sorted((t[i], t[j]))
            hu, hv = pw[u, 1] - y, pw[v, 1] - y
            if (hu > 0) != (hv > 0):
                if (u, v) not in ids:
                    ids[u, v] = len(pts)
                    pts.append(pw[u] + (pw[v] - pw[u]) * hu / (hu - hv))
                got.append(ids[u, v])
        if len(got) == 2:
            a.append(got[0])
            b.append(got[1])
    if not pts:
        return []
    pts = np.array(pts)[:, [0, 2]]
    _, c = connected_components(coo_matrix((np.ones(len(a)), (a, b)), (len(pts),) * 2), False)
    for k in np.unique(c):
        q = pts[c == k]
        if len(q) < 8:
            continue
        mid = (q.min(0) + q.max(0)) / 2
        out.append((mid, np.linalg.norm(q - mid, axis=1).mean(), len(q)))
    return out


def check(path):
    f = F.Fbx(path)
    strip(f)
    m = Model(f)
    if not hasattr(m, "tris"):
        m.tris = triangles(f)
    bad = []
    for s in ("Left", "Right"):
        for a, b in (("UpLeg", "Leg"), ("Leg", "Foot")):
            p, q = m.head[s + a] / m.H, m.head[s + b] / m.H
            for t in (0.35, 0.65, 0.95) if a == "Leg" else (0.6, 0.95):
                c = p + (q - p) * t
                legs = [(np.linalg.norm(o - c[[0, 2]]), r, o) for o, r, n in loops(m, c[1]) if 0.012 < r < 0.075]
                if legs:
                    d, r, o = min(legs, key=lambda v: v[0])
                    if d > 0.8 * r:
                        bad.append("%s%s@%.2f off %.1f radii to (%.3f,%.3f)" % (s, a, c[1], d / r, *o))
    print(os.path.basename(path)[:-4], "; ".join(bad) or "ok")


def triangles(f):
    pv = f.pvi if hasattr(f, "pvi") else F.props(F.kid(f.geo, "PolygonVertexIndex"))[0]
    out, poly = [], []
    for i in pv:
        poly.append(i if i >= 0 else ~i)
        if i < 0:
            out += [(poly[0], poly[k], poly[k + 1]) for k in range(1, len(poly) - 1)]
            poly = []
    return np.array(out)


def turn(a, b):
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    v, c = np.cross(a, b), a @ b
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def euler(R):
    """XYZ order, degrees (FBX default: Rz Ry Rx)."""
    return np.degrees([np.arctan2(R[2, 1], R[2, 2]), -np.arcsin(np.clip(R[2, 0], -1, 1)), np.arctan2(R[1, 0], R[0, 0])])


def refit(f, side, knee, ankle, toe=None):
    strip(f)
    m = Model(f)
    names = [side + b for b in ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")]
    # the toe's tip, not the hand's, which is an "...End" bone too
    names[4] = next((b for b in f.bones if b.startswith(side + "Toe") and "End" in b), None)
    chain = [n for n in names if n and n in f.bones]
    old = {n: f.link[f.bones.index(n)].T.copy() for n in chain}
    p0 = {n: old[n][:3, 3] for n in chain}
    p1 = dict(p0)
    p1[side + "Leg"], p1[side + "Foot"] = np.array(knee) * m.H, np.array(ankle) * m.H
    other = "Left" if side == "Right" else "Right"
    if toe is not None:
        p1[side + "ToeBase"] = np.array(toe) * m.H
    else:
        d = m.head[other + "ToeBase"] - m.head[other + "Foot"]
        p1[side + "ToeBase"] = p1[side + "Foot"] + d * (-1, 1, 1)
    if chain[-1] not in (side + "ToeBase",):
        # the rigger's toe pointed wherever its foot did: mirror the good one
        tip = chain[-1].replace(side, other)
        p1[chain[-1]] = p1[side + "ToeBase"] + (m.head[tip] - m.head[other + "ToeBase"]) * (-1, 1, 1)
    new = {}
    for i, n in enumerate(chain):
        M = old[n].copy()
        if i < len(chain) - 1:
            M[:3, :3] = turn(p0[chain[i + 1]] - p0[n], p1[chain[i + 1]] - p1[n]) @ M[:3, :3]
        M[:3, 3] = p1[n]
        new[n] = M
    root = {r.name: r for r in f.roots}
    objs = root["Objects"].children
    model = {F.label(F.props(o)[1]): o for o in objs if o.name == "Model"}
    ids = {F.props(model[n])[0]: n for n in chain}
    parent = dict(zip(chain[1:], chain))
    world = {n: new[n] for n in chain}
    world[chain[0] + "^"] = f.link[f.bones.index("Hips")].T
    local = {}
    for n in chain:
        up = world[parent[n]] if n in parent else world[chain[0] + "^"]
        local[n] = np.linalg.inv(up) @ new[n]
        i = f.bones.index(n)
        f.link[i] = new[n].T
        F.set_array(F.kid(f.clusters[i], "TransformLink"), f.link[i].reshape(-1))
        F.set_array(F.kid(f.clusters[i], "Transform"), (f.mesh_bind @ np.linalg.inv(f.link[i])).reshape(-1))
        R = local[n][:3, :3] / np.linalg.norm(local[n][:3, :3], axis=0)
        for q in F.kid(model[n], "Properties70").children:
            v = F.props(q)
            if v[0] == b"Lcl Translation":
                v[4:7] = [float(x) for x in local[n][:3, 3]]
            elif v[0] == b"Lcl Rotation":
                v[4:7] = [float(x) for x in euler(R)]
            F.set_props(q, v)
    for o in objs:
        if o.name == "Pose":
            for q in o.children:
                if q.name == "PoseNode" and F.props(F.kid(q, "Node"))[0] in ids:
                    F.set_array(F.kid(q, "Matrix"), new[ids[F.props(F.kid(q, "Node"))[0]]].T.reshape(-1))
    # clips store each bone's offset as constant curves: give them the new lengths
    by = {F.props(o)[0]: o for o in objs}
    curve_of = {}
    for c in root["Connections"].children:
        v = F.props(c)
        if v[0] == b"OP" and v[2] in ids and v[3] == b"Lcl Translation":
            curve_of[v[1]] = ids[v[2]], local[ids[v[2]]][:3, 3]
        elif v[0] == b"OP" and v[2] in ids and v[3] == b"Lcl Rotation" and ids[v[2]] == side + "ToeBase":
            # and lay the toes flat: their stored bend was measured from the old foot
            R = local[side + "ToeBase"][:3, :3]
            curve_of[v[1]] = ids[v[2]], euler(R / np.linalg.norm(R, axis=0))
    for c in root["Connections"].children:
        v = F.props(c)
        if v[0] == b"OP" and v[2] in curve_of and v[1] in by and by[v[1]].name == "AnimationCurve":
            val = F.kid(by[v[1]], "KeyValueFloat")
            k = F.props(val)[0]
            F.set_array(val, np.full(len(k), curve_of[v[2]][1][{b"X": 0, b"Y": 1, b"Z": 2}[v[3][-1:]]]))
    return m, chain, {n: new[n][:3, 3] for n in chain}


def reskin(f, side, joints, inside):
    """Weights along the new bones for the leg's own surface; blends into the old ones at the hip."""
    P, H = f.world()[0], np.ptp(f.world()[0][:, 1])
    a, k, t, b = (joints[side + n] for n in ("UpLeg", "Leg", "Foot", "ToeBase"))
    ease = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))  # noqa: E731
    n = (t - k) / np.linalg.norm(t - k) + (k - a) / np.linalg.norm(k - a)
    knee = ease(((P - k) @ (n / np.linalg.norm(n))) / (0.07 * H) + 0.5)
    ank = ease((t[1] + 0.012 * H - P[:, 1]) / (0.035 * H) + 0.3)
    toe = ease(((P - b) @ ((b - t) * (1, 0, 1) / np.linalg.norm((b - t) * (1, 0, 1)))) / (0.03 * H) + 0.5) * ank
    W = np.zeros_like(f.W)
    c = [f.bones.index(side + x) for x in ("UpLeg", "Leg", "Foot", "ToeBase")]
    W[:, c[0]], W[:, c[1]] = 1 - knee, knee * (1 - ank)
    W[:, c[2]], W[:, c[3]] = knee * ank * (1 - toe), knee * ank * toe
    top = ease((a[1] - 0.02 * H - P[:, 1]) / (0.06 * H))[:, None]
    f.W[inside] = (W * top + f.W * (1 - top))[inside]


if __name__ == "__main__":
    if sys.argv[1] == "--check":
        for p in sys.argv[2:]:
            check(p)
    else:
        fbx = F.Fbx(sys.argv[1])
        opt = {k: [float(x) for x in v.split(",")] for k, v in (a.split("=") for a in sys.argv[4:])}
        s = sys.argv[3]
        m, chain, J = refit(fbx, s, opt["knee"], opt["ankle"], opt.get("toe"))
        # the leg is what lies within reach of the new bones, on its own side
        P = m.P
        o = "Left" if s == "Right" else "Right"

        def reach(J):
            d = np.full(len(P), 9e9)
            for a, b, r in (("UpLeg", "Leg", 1), ("Leg", "Foot", 0.75), ("Foot", "ToeBase", 0.75), ("ToeBase", None, 0.75)):
                p = J(a)
                q = J(b) if b else p + (J("ToeBase") - J("Foot")) * (1, 0, 1)
                t = np.clip((P - p) @ (q - p) / ((q - p) @ (q - p)), 0, 1)
                d = np.minimum(d, np.linalg.norm(P - p - t[:, None] * (q - p), axis=1) / r)
            return d

        mine, his = reach(lambda n: J[s + n]), reach(lambda n: m.head[o + n])
        # which leg: follow the surface up from each foot, so touching thighs stay apart
        g = m.graph(m.len)
        foot = lambda d, x: (d < 0.045 * m.H) & (P[:, 1] < x[1] + 0.03 * m.H)  # noqa: E731
        near = [dijkstra(g, indices=np.unique(m.wl[k]), min_only=True)[m.wl] for k in
                (foot(mine, J[s + "Foot"]) & (mine < his), foot(his, m.head[o + "Foot"]) & (his < mine))]
        for d, e, i, j, S, K in ((mine, his, 0, 1, s, J), (his, mine, 1, 0, o, m.head)):
            reskin(fbx, S, K, (d < 0.075 * m.H) & (near[i] < near[j]) & (P[:, 1] < K[S + "UpLeg"][1]))
        fbx.W /= fbx.W.sum(1, keepdims=True)
        fbx.set_weights(fbx.W)
        fbx.save(sys.argv[2])
