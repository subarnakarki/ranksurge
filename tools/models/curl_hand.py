#!/usr/bin/env python3
"""Close a hand round the weapon it holds.

The rigs stop at the wrist, so no clip can bend a finger: a generated hand stays flat and the
handle just lies on it. This bends the fingers in the mesh itself, round the handle the grip
table (author_clips.GRIP) puts in that hand, and lays the thumb over them.

  python curl_hand.py <id> <in.fbx> <out.fbx> [--pads]
Works in the hand's own axes (finger, thumb, palm) as fractions of height, the handle's centre
at author_clips.SEAT. Bones, weights and clips are untouched. --pads only prints how much
"pad" the handle needs so that it rests on the palm instead of inside it.
Run it on an open hand only; a second run would bend the bent fingers again.
"""

import os
import sys

import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import author_clips as A  # noqa: E402

Q = A.Q
F = Q.F
CLOSED = {"rin", "diego", "yuna"}                     # generated as fists
SUPPORT = {"great", "hammer", "staff", "spear", "gun", "launcher"}  # styles whose other hand is on the shaft too


def hands(h):
    """[(side, prop, how far to close)]"""
    base = "kai" if h.startswith("kai") else h
    name = A.prop_file(h)
    if base in CLOSED or not name or A.GRIP.get(name, {}) is None or A.GRIP.get(name, {}).get("wrist"):
        return []
    side = "Left" if base in A.LEFT else "Right"
    other = "Right" if side == "Left" else "Left"
    out = [(side, name, 1.0)]
    if base in A.BOTH:
        out.append((other, name, 1.0))
    elif A.ROSTER[base]["s"] in SUPPORT:
        out.append((other, name, 0.8))
    return out


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def curl(f, rig, s, name, amount, pads=False):
    H, M = rig.H, np.stack(rig.hand_axes(s), 1)
    P = f.world()[0] if isinstance(f.world(), tuple) else f.world()
    o = rig.p0[s + "Hand"]
    X = (P - o) @ M / H
    hand = f.W[:, f.bones.index(s + "Hand")] > 0.4
    g = A.GRIP.get(name) or {}
    r = A.radius(name)
    # palm surface: the half away from the thumb, between wrist and knuckles
    mid = hand & (X[:, 0] > 0.02) & (X[:, 0] < 0.05) & (np.abs(X[:, 2]) < 0.03)
    low = mid & (X[:, 1] < np.median(X[mid, 1]))
    palm = np.percentile(X[low, 2], 92)
    if pads:
        return s, palm, r, (palm + r - 0.014) * 3.3
    c = np.array([0.045, 0, 0.014 + max(g.get("pad", 0) / 3.3, r)])
    # the fingers bend round the handle's own line, as far as a hand can slant
    way = (rig.R0[s + "Hand"] @ rig.shaft[s]) @ M if s in rig.shaft else np.array([0, 1.0, 0])
    slant = np.arctan2(way[0], way[1]) if abs(way[1]) > 0.3 else 0.0
    slant = np.clip(slant, -np.radians(22), np.radians(22))
    u, v = np.array([np.sin(slant), np.cos(slant)]), np.array([np.cos(slant), -np.sin(slant)])
    a, t = (X[:, :2] - c[:2]) @ v, (X[:, :2] - c[:2]) @ u
    # the parts beyond the handle: fingers, thumb, or something hanging by the hand
    w = np.unique(P.round(3), axis=0, return_inverse=True)[1].ravel()
    past = hand & (a > 0.002)
    e = np.stack([f.vi[f.start], f.vi[f.start + 1]], 1)
    e = np.concatenate([np.stack([f.vi, f.vi[np.where(np.r_[np.diff(f.poly_of), 1] > 0, f.start[f.poly_of], np.arange(len(f.vi)) + 1)]], 1), e])
    e = e[past[e].all(1)]
    comp = connected_components(coo_matrix((np.ones(len(e)), (w[e[:, 0]], w[e[:, 1]])), (w.max() + 1,) * 2), False)[1][w]
    ids, n = np.unique(comp[past], return_counts=True)
    fingers, thumb = np.zeros(len(P), bool), np.zeros(len(P), bool)
    big = ids[np.argmax([k * (abs(np.median(X[past & (comp == i), 2])) < 0.03) for i, k in zip(ids, n)])]
    top = np.median(X[past & (comp == big), 2])
    for i in ids:
        q = past & (comp == i)
        m = np.median(X[q], 0)
        if i != big and m[2] > top + 0.008 and m[1] > -0.005 and q.sum() > 8:
            thumb |= q
        elif abs(m[2]) < 0.03 and abs(m[1]) < 0.045:
            fingers |= q
    if os.environ.get("SHOW"):
        print(s, "r %.4f top %.4f" % (r, top))
        for i in ids:
            q = past & (comp == i)
            print("   ", q.sum(), X[q].min(0).round(3), X[q].max(0).round(3), "thumb" if thumb[q].any() else "finger" if fingers[q].any() else "-")
    tip = np.percentile(a[fingers], 98)
    # inner surface of the straight fingers along their length
    bins = np.linspace(0, tip, 9)
    inner, back = [], []
    for b0, b1 in zip(bins[:-1], bins[1:]):
        q = fingers & (a >= b0 - 0.003) & (a <= b1 + 0.003)
        inner.append(np.percentile(X[q, 2], 93) if q.sum() > 3 else np.nan)
        back.append(np.percentile(X[q, 2], 7) if q.sum() > 3 else np.nan)
    at = (bins[1:] + bins[:-1]) / 2
    ok = np.isfinite(inner)
    front = inner
    inner = np.interp(a, at[ok], np.array(front)[ok])
    thick = np.nanmedian(np.array(back)[ok])
    half = np.clip((np.nanmedian(np.array(front)[ok]) - thick) / 2, 0.004, 0.010)
    turn = min(np.radians(200), tip / (r + half)) * amount
    th = np.clip(a / tip, 0, 1.05) * turn
    start = c[2] - palm
    rim = start + (r + 0.0015 - start) * smooth(th / np.radians(80))
    depth = np.clip(inner - X[:, 2], -0.004, 2.6 * half)       # how deep in the finger
    depth = depth + (palm - inner) * (1 - smooth(a / 0.012))  # joins the palm without a step
    q = rim + depth
    na, nz = q * np.sin(th), c[2] - q * np.cos(th)
    Y = X.copy()
    Y[fingers, :2] = c[:2] + na[fingers, None] * v + t[fingers, None] * u
    Y[fingers, 2] = nz[fingers]
    if thumb.any():
        # over the front of the fingers, tip towards the little finger; eases in from its root
        front = c[2] + 0.7 * r + half
        root = np.array([np.min(X[thumb, 0]), np.median(X[thumb & (X[:, 0] < np.percentile(X[thumb, 0], 30)), 1])])
        long = np.ptp(X[thumb, 0])
        near = hand & ~fingers & (X[:, 2] > palm) & (X[:, 1] > root[1] - 0.012)
        k = np.where(thumb, 1.0, 0.0)
        k = np.where(near & ~thumb, smooth((X[:, 0] - (root[0] - 0.02)) / 0.02), k) * 1.0
        along = np.clip((X[:, 0] - root[0]) / long, 0, 1)
        ang = np.radians(48) * smooth(along * 1.6) * amount * k
        d = X[:, :2] - root
        R = np.stack([d[:, 0] * np.cos(ang) + d[:, 1] * np.sin(ang), -d[:, 0] * np.sin(ang) + d[:, 1] * np.cos(ang)], 1)
        go = (thumb | near) & (k > 0)
        Y[go, :2] = (root + R)[go]
        lo = np.percentile(X[thumb & (along > 0.5), 2], 10)
        Y[go, 2] += (max(0.0, front - lo) * smooth(along * 1.4) * k * amount)[go]
    # what lies between (the web of the thumb, the knuckles) follows both sides evenly
    core = fingers & (a > 0.006)
    if thumb.any():
        core |= thumb & (along > 0.45)
    free = hand & ~core & (X[:, 0] > 0.018)
    k = w.max() + 1
    cnt = np.maximum(np.bincount(w, minlength=k), 1)
    D = np.stack([np.bincount(w, (Y - X)[:, i], k) for i in range(3)], 1) / cnt[:, None]
    fr = np.bincount(w, free, k) == cnt
    ed = np.unique(np.sort(w[f.edges()], 1), axis=0)
    ed = ed[ed[:, 0] != ed[:, 1]]
    ln = np.ones(len(ed))
    G = coo_matrix((np.r_[ln, ln], (np.r_[ed[:, 0], ed[:, 1]], np.r_[ed[:, 1], ed[:, 0]])), (k, k)).tocsr()
    deg = np.asarray(G.sum(1)).ravel() + 1e-9
    for _ in range(150):
        D[fr] = (G @ D / deg[:, None])[fr]
    Y = X + D[w]
    f.move_verts(f.V + (Y - X) @ M.T * H @ np.linalg.inv(MESH(f)))
    return np.linalg.norm(Y - X, axis=1) > 1e-5


def MESH(f):
    """Row-vector linear part of mesh space to world."""
    B = np.asarray(f.mesh_bind)
    return B[:3, :3]


def fresh_normals(f, moved):
    lay = next(c for c in f.geo.children if c.name == "LayerElementNormal")
    nn, idx = F.kid(lay, "Normals"), F.kid(lay, "NormalsIndex")
    N = F.props(nn)[0].reshape(-1, 3).copy()
    ix = F.props(idx)[0] if idx is not None else np.arange(len(N))
    a, b, c = (f.V[f.vi[f.start + i]] for i in range(3))
    fn = np.cross(b - a, c - a)[f.poly_of]
    w = np.unique(f.V.round(4), axis=0, return_inverse=True)[1].ravel()[f.vi]
    sm = np.stack([np.bincount(w, fn[:, i]) for i in range(3)], 1)[w]
    sm /= np.linalg.norm(sm, axis=1, keepdims=True) + 1e-12
    q = moved[f.vi]
    if len(ix) != len(f.vi):
        raise SystemExit("normals are not per corner")
    N = N[ix]
    N[q] = sm[q]
    F.set_array(nn, N.reshape(-1))
    if idx is not None:
        F.set_array(idx, np.arange(len(N)))


def main(h, src, dst=None):
    f = F.Fbx(src)
    rig = Q.Rig(f)
    A.set_shafts(rig, h)
    f = rig.f
    moved = np.zeros(len(f.V), bool)
    for s, name, amount in hands(h):
        r = curl(f, rig, s, name, amount, dst is None)
        if dst is None:
            print("%-8s %-5s %-18s palm %.4f radius %.4f pad %.3f" % (h, r[0], name, *r[1:]))
        else:
            moved |= r
    if dst:
        if moved.any():
            fresh_normals(f, moved)
        f.save(dst)


if __name__ == "__main__":
    if "--pads" in sys.argv:
        main(sys.argv[1], sys.argv[2])
    else:
        main(*sys.argv[1:4])
