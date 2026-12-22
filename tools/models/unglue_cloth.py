#!/usr/bin/env python3
"""Free cloth and hair that the auto-rigger skinned to an arm.

Meshy binds in an A-pose, so a coat tail, sash, vest edge or long hair hanging
beside an arm picks up that arm's weight. Raise the arm (Victory, Idle2) and
the panel lifts with it like a wing.

  1. Arm surface: vertices close to the arm bones whose normal points away
     from them. Body surface: vertices with no weight on that arm.
  2. Every other vertex joins the side it is nearer to ALONG THE MESH, so a
     wide sleeve or held weapon stays with the arm and a panel stays with the
     coat even where the two nearly touch.
  3. Body vertices lose that arm's weight and take a smooth fill (harmonic,
     over the mesh) from the body around them. The shoulder blend is kept.
     Arm vertices past the elbow lose leg and torso weight the same way, so a
     sleeve resting on a skirt stops dragging it.
  4. Faces fusing arm to body below the upper arm are deleted, since they
     can't follow both. The count is printed and capped. A closed hole this
     leaves in the body side is patched with a flat tone from its rim.

Edits the FBX in place through fbx_mesh.py: clips, bind pose and takes are
copied byte for byte. Needs numpy and scipy, not Blender.

  python unglue_cloth.py <in.fbx> <out.fbx> [sides=Left,Right] [cut-from=1.0]
      [cut-cap=400] [shoulder=0.13] [arm-min=0.5] [box=<x0,x1,y0,y1,z0,z1>]
      [body=<rule>;<rule>...] [strip=<rule>;<rule>...] [blend=5]
Boxes are fractions of height: x to the model's left, y up, z forward.
box limits the edit. body marks vertices that are cloth whatever the geometry
says; a rule is a box, a colour range h0,h1,s0,s1,v0,v1 (0..1, read from the
model's -base.jpg next to in.fbx), or colour@box. Pieces that are almost all
hand weight (held weapons) are never marked. strip marks long hair on the back:
it hangs from the head and spine by height and ignores the arms altogether.
cut-from: 0 shoulder, 1 elbow, 2 wrist; faces nearer the shoulder are kept.
"""

import os
import sys

import numpy as np
from scipy.sparse import coo_matrix, diags
from scipy.sparse.csgraph import connected_components, dijkstra
from scipy.sparse.linalg import spsolve
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbx_mesh import Fbx, kid, props  # noqa: E402


def weld(P, tol):
    """Group vertices that share a position (UV or hard-edge splits)."""
    pr = cKDTree(P).query_pairs(tol, output_type="ndarray")
    n = len(P)
    return connected_components(coo_matrix((np.ones(len(pr)), (pr[:, 0], pr[:, 1])), (n, n)), False)


def welded_normals(f, P, wl, nw):
    N = np.zeros((nw, 3))
    for j in range(1, f.count.max() - 1):
        s = f.start[f.count > j + 1]
        a, b, c = f.vi[s], f.vi[s + j], f.vi[s + j + 1]
        n = np.cross(P[b] - P[a], P[c] - P[a])
        for v in (a, b, c):
            np.add.at(N, wl[v], n)
    N = N[wl]
    return N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-12)


class Model:
    def __init__(self, f):
        self.f = f
        self.P, self.head = f.world()
        self.H = np.ptp(self.P[:, 1])
        self.nw, self.wl = weld(self.P, 1e-5 * self.H)
        self.N = welded_normals(f, self.P, self.wl, self.nw)
        e = f.edges()
        self.len = np.linalg.norm(self.P[e[:, 0]] - self.P[e[:, 1]], axis=1) + 1e-6 * self.H
        self.E = self.wl[e]

    def graph(self, w):
        i, j = self.E.T
        g = coo_matrix((np.r_[w, w], (np.r_[i, j], np.r_[j, i])), (self.nw, self.nw))
        return g.tocsr()

    def boxed(self, box):
        p, k = self.P / self.H, np.ones(len(self.P), bool)
        for i in range(3):
            k &= (p[:, i] >= box[2 * i]) & (p[:, i] <= box[2 * i + 1])
        return k

    def coloured(self, rng):
        from PIL import Image
        im = np.asarray(Image.open(self.f.path[:-4] + "-base.jpg").convert("HSV"), float) / 255
        lay = kid(self.f.geo, "LayerElementUV")
        uv = props(kid(lay, "UV"))[0].reshape(-1, 2)[props(kid(lay, "UVIndex"))[0]]
        n, hw = np.bincount(self.f.vi, minlength=len(self.P)), np.array(im.shape[:2])
        px = (np.stack([1 - uv[:, 1] % 1, uv[:, 0] % 1], 1) * (hw - 1)).astype(int)
        c = im[px[:, 0], px[:, 1]]
        ok = np.all([(c[:, i] >= rng[2 * i]) & (c[:, i] <= rng[2 * i + 1]) for i in range(3)], 0)
        return np.bincount(self.f.vi, ok, len(self.P)) / np.maximum(n, 1) > 0.5

    def marked(self, rules):
        k = np.zeros(len(self.P), bool)
        for r in rules:
            colour, _, box = r.partition("@") if "@" in r else (None, "", r)
            if colour is None and r.startswith("hsv"):
                colour, box = r, None
            m = self.boxed([float(v) for v in box.split(",")]) if box else np.ones(len(k), bool)
            if colour:
                m &= self.coloured([float(v) for v in colour.replace("hsv", "").split(",")])
            k |= m
        _, comp = connected_components(self.graph(self.len), False)
        comp = comp[self.wl]
        hand = self.f.W[:, [i for i, b in enumerate(self.f.bones) if "Hand" in b or "ForeArm" in b]].sum(1)
        held = np.bincount(comp, hand) / np.maximum(np.bincount(comp), 1) > 0.8
        return k & ~(held & (np.bincount(comp) > 300))[comp]

    def arm(self, side, arm_min=0.5, body=None):
        """(is_arm, t along the arm 0..3, arm weight, arm bone columns)"""
        P, h, H = self.P, self.head, self.H
        a, e, w = h[side + "Arm"], h[side + "ForeArm"], h[side + "Hand"]
        tip = w + (w - e) / np.linalg.norm(w - e) * 0.11 * H
        D, T, Q = [], [], []
        for k, (p, q) in enumerate(((a, e), (e, w), (w, tip))):
            d = q - p
            t = np.clip((P - p) @ d / (d @ d), 0, 1)
            c = p + t[:, None] * d
            D.append(np.linalg.norm(P - c, axis=1))
            T.append(t + k)
            Q.append(c)
        j, r = np.argmin(D, 0), np.arange(len(P))
        d, t, q = np.array(D)[j, r], np.array(T)[j, r], np.array(Q)[j, r]
        out = (self.N * (P - q)).sum(1) / (d + 1e-9)
        cols = [i for i, b in enumerate(self.f.bones)
                if b.startswith(side) and any(s in b for s in ("Arm", "Hand", "Middle"))]
        aw = self.f.W[:, cols].sum(1)
        edges, c, R = np.linspace(0, 3, 13), [], []
        for lo, hi in zip(edges, edges[1:]):
            m = (t >= lo) & (t <= hi) & (aw > 0.5) & (out > 0.5) & (d < 0.09 * H)
            if m.sum() > 8:
                c.append((lo + hi) / 2)
                R.append(np.percentile(d[m], 30))
        rad = np.interp(t, c, R)
        seed_arm = (d < 1.4 * rad) & (out > 0.2) & (aw > arm_min) & (t > 0.3)
        seed_body = aw < 0.05
        if body is not None:
            seed_arm &= ~body
            seed_body |= body
        g = self.graph(self.len)
        da = dijkstra(g, indices=np.unique(self.wl[seed_arm]), min_only=True)
        db = dijkstra(g, indices=np.unique(self.wl[seed_body]), min_only=True)
        is_arm = (da < db)[self.wl]
        # loose pieces touching neither seed: by their own weight
        lone = np.isinf(np.minimum(da, db))[self.wl]
        is_arm[lone] = aw[lone] > 0.5
        if body is not None:
            is_arm &= ~body
        return is_arm, t, aw, cols

    def fill(self, W, free, solid):
        """Harmonic fill of the weights of `free` from `solid` over the mesh."""
        fw = np.zeros(self.nw, bool)
        fw[self.wl[free]] = True
        sw = np.zeros(self.nw, bool)
        sw[self.wl[solid]] = True
        sw &= ~fw
        A = self.graph(1.0 / self.len)
        use = fw | sw
        A = diags(use.astype(float)) @ A @ diags(use.astype(float))
        _, comp = connected_components(A, False)
        ok = np.isin(comp, np.unique(comp[sw])) & fw
        Ww = np.zeros((self.nw, W.shape[1]))
        Ww[self.wl] = W
        i, s = np.where(ok)[0], np.where(sw)[0]
        L = diags(np.asarray(A.sum(1)).ravel()) - A
        Ww[i] = spsolve(L[i][:, i].tocsc(), -(L[i][:, s] @ Ww[s]))
        rest = np.where(fw & ~ok)[0]
        if len(rest):  # detached pieces: whole piece takes its nearest body point's weights
            pw = np.zeros((self.nw, 3))
            pw[self.wl] = self.P
            tree = cKDTree(pw[s])
            for c in np.unique(comp[rest]):
                m = rest[comp[rest] == c]
                d, k = tree.query(pw[m])
                Ww[m] = Ww[s[k[d.argmin()]]]
        out = W.copy()
        m = fw[self.wl]
        out[m] = np.maximum(Ww[self.wl][m], 0)
        return out


def rims(m, cut, is_arm):
    """Closed loops of body-side corners around the faces about to be cut."""
    f = m.f
    nxt = np.arange(len(f.vi)) + 1
    nxt[f.start + f.count - 1] = f.start
    a, b, gone = m.wl[f.vi], m.wl[f.vi[nxt]], cut[f.poly_of]
    lost = set(zip(a[gone], b[gone]))
    step = {}
    for c in np.where(~gone & ~is_arm[f.vi] & ~is_arm[f.vi[nxt]])[0]:
        if (b[c], a[c]) in lost:
            step[b[c]] = (a[c], nxt[c])   # walk the hole against the kept face
    out, ends = [], {v for v, _ in step.values()}
    while step:
        first, loop = next((v for v in step if v not in ends), next(iter(step))), []
        v = first
        while v in step:
            v, c = step.pop(v)
            loop.append(c)
        p = m.P[f.vi[loop]]
        run = np.linalg.norm(np.diff(p, axis=0), axis=1).sum()
        # a rim that stops at an old seam still counts when its ends nearly meet
        if 3 <= len(loop) <= 60 and (v == first or np.linalg.norm(p[-1] - p[0]) < 0.4 * run):
            out.append(loop)
    return out


def triangulate(p):
    """Smallest-area triangles over a closed loop of points, as index triples."""
    n = len(p)
    cost, mid = np.zeros((n, n)), np.zeros((n, n), int)
    for d in range(2, n):
        for i in range(n - d):
            j, k = i + d, np.arange(i + 1, i + d)
            a = np.linalg.norm(np.cross(p[k] - p[i], p[j] - p[i]), axis=1) + cost[i, k] + cost[k, j]
            mid[i, j], cost[i, j] = k[a.argmin()], a.min()
    out, todo = [], [(0, n - 1)]
    while todo:
        i, j = todo.pop()
        if j - i > 1:
            k = mid[i, j]
            out.append((i, k, j))
            todo += [(i, k), (k, j)]
    return out


def settle(m, sides, tms, cut_from, ins):
    """Give single arm vertices sitting in the rim of a body hole to the body."""
    f = m.f
    nxt = np.arange(len(f.vi)) + 1
    nxt[f.start + f.count - 1] = f.start
    A, B = m.wl[f.vi], m.wl[f.vi[nxt]]
    for _ in range(6):
        cut = np.zeros(len(f.count), bool)
        for is_arm, tm in zip(sides, tms):
            n = np.add.reduceat(is_arm[f.vi].astype(int), f.start)
            cut |= (n > 0) & (n < f.count) & (tm > cut_from) & ins
        gone = cut[f.poly_of]
        lost = set(zip(A[gone], B[gone]))
        arm = np.any(sides, 0)
        a = arm[f.vi]
        bad = [c for c in np.where(~gone & (a != a[nxt]))[0] if (B[c], A[c]) in lost]
        w = np.zeros(m.nw, bool)
        w[[A[c] if a[c] else B[c] for c in bad]] = True
        w = w[m.wl]
        if not w.any():
            break
        for is_arm in sides:
            is_arm &= ~w
    return cut


def unglue(f, sides=("Left", "Right"), cut_from=1.0, cut_cap=400, shoulder=0.13, arm_min=0.5, box=None,
           body=(), strip=(), blend=5):
    m = Model(f)
    W = f.W.copy()
    inside = m.boxed(box) if box else np.ones(len(f.V), bool)
    ins = np.add.reduceat(inside[f.vi].astype(int), f.start) == f.count
    forced = m.marked(list(body) + list(strip)) if body or strip else None
    parts = [m.arm(s, arm_min, forced) for s in sides]
    cut = settle(m, [p[0] for p in parts], [np.add.reduceat(p[1][f.vi], f.start) / f.count for p in parts],
                 cut_from, ins)
    any_arm = np.any([p[0] for p in parts], 0)
    free = np.zeros(len(f.V), bool)
    for side, (is_arm, t, aw, cols) in zip(sides, parts):
        far = np.linalg.norm(m.P - m.head[side + "Arm"], axis=1) > shoulder * m.H
        lower = W[:, [c for c in cols if not f.bones[c].endswith("Arm") or "Fore" in f.bones[c]]].sum(1)
        free |= ~any_arm & inside & ((lower > 0.02) | (far & (aw > 0.02)))
        print("%s: arm %d verts, freed %d" % (side, is_arm.sum(), (free & (aw > 0.02)).sum()))
    sleeve = np.zeros(len(f.V), bool)
    for is_arm, t, aw, _ in parts:
        sleeve |= is_arm & inside & (t > 0.9) & (aw < 0.98)
    hair = m.marked(strip) if strip else np.zeros(len(f.V), bool)
    any_arm &= ~hair
    free &= ~hair
    sleeve &= ~hair
    W = m.fill(W, free, ~any_arm & ~free & ~hair)
    W = m.fill(W, sleeve, any_arm & ~sleeve)
    if strip:
        spine = [b for b in ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head") if b in f.bones]
        y = np.array([m.head[b][1] for b in spine])
        mid = np.r_[(y[1:] + y[:-1]) / 2, y[-1]]   # each bone rules the span above its joint
        W[hair] = 0
        for k, b in enumerate(spine):
            W[hair, f.bones.index(b)] = np.interp(m.P[hair, 1], mid, np.eye(len(spine))[k])
        ring = np.zeros(m.nw, bool)   # blend the hair's border into what it grows from
        hw, aw_ = np.zeros(m.nw, bool), np.zeros(m.nw, bool)
        hw[m.wl[hair]], aw_[m.wl[any_arm]] = True, True
        near = m.graph(np.ones(len(m.E)))
        ring[np.unique(m.E[(hw[m.E[:, 0]] != hw[m.E[:, 1]]) & ~aw_[m.E].any(1)])] = True
        for _ in range(blend):
            ring |= np.asarray(near @ ring.astype(float)).ravel() > 0
        ring = ring[m.wl] & ~any_arm
        W = m.fill(W, ring, ~any_arm & ~ring)
        h, a = (np.add.reduceat(k[f.vi].astype(int), f.start) for k in (hair, any_arm))
        cut |= (h > 0) & (a > 0)
    if cut.sum() > cut_cap:
        raise SystemExit("cut %d faces is over cut-cap %d" % (cut.sum(), cut_cap))
    f.set_weights(W)
    n = 0
    if cut.any():
        rim = rims(m, cut, any_arm)
        keep = np.cumsum(~cut[f.poly_of]) - 1
        f.delete_polys(cut)
        fans = [tuple(keep[r[i]] for i in t) for r in rim for t in triangulate(m.P[f.vi[r]])]
        n = len(fans)
        if fans:
            f.add_tris(fans)
    print("cut %d fused faces, patched with %d" % (cut.sum(), n))
    return free, any_arm


if __name__ == "__main__":
    o = dict(a.split("=", 1) for a in sys.argv[3:])
    fbx = Fbx(sys.argv[1])
    unglue(fbx, sides=o.get("sides", "Left,Right").split(","), cut_from=float(o.get("cut-from", 1)),
           cut_cap=int(o.get("cut-cap", 400)), shoulder=float(o.get("shoulder", 0.13)),
           arm_min=float(o.get("arm-min", 0.5)),
           box=[float(v) for v in o["box"].split(",")] if "box" in o else None,
           body=[r for r in o.get("body", "").split(";") if r], strip=[r for r in o.get("strip", "").split(";") if r],
           blend=int(o.get("blend", 5)))
    fbx.save(sys.argv[2])
