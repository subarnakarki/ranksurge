#!/usr/bin/env python3
"""Give skirts, coats and trains their own bones, so they stop following the legs.

The auto-rigger only knows body bones, so cloth over the legs is skinned to the
thighs and shins: it sticks to boots and stretches between them. This finds the
cloth below the hips, hangs a ring of bone chains on the pelvis (cloth_<chain>_
<joint>, five joints from waist to hem) and skins the cloth to those alone.
At runtime HunterCloth.cs swings the chains and keeps them outside the legs;
without it the cloth simply rides on the hips.

  python skirt_bones.py <in.fbx> <out.fbx> [cloth=<rule>;..] [leg=<rule>;..] [hem=0.2] [min=0.07] [cut=0.25]
  python skirt_bones.py --plot <out.jpg> <in.fbx>...    cloth red, leg blue, joints yellow
Rules as in unglue_cloth.py: boxes are fractions of height (x left, y up, z forward).
hem: nothing below this height is cloth. cut: cloth modelled onto a leg is cut loose from
this far below the hips (fraction of height); above it the seam is blended, which keeps a
skirt whole where it lies on the thigh. pins: also hang scraps skinned to the hips.
shin: skin this close to a shin is boot, not cloth. Running it again starts from the mesh, not from old chains. Needs numpy, scipy.
"""

import copy
import json
import os
import sys

import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components, dijkstra
from scipy.spatial import cKDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F  # noqa: E402
from fill_holes import holes, is_hole  # noqa: E402
from unglue_cloth import Model, triangulate  # noqa: E402

CHAINS, JOINTS = 12, 5
LEG = ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")


def tubes(m):
    """Leg surface: per slice and side of each leg, the innermost outward-facing skin."""
    P, h, H = m.P, m.head, m.H
    leg, inside, rad = np.zeros(len(P), bool), np.zeros(len(P), bool), {}
    bare = np.zeros(len(P), bool)
    seen = {}
    for s in ("Left", "Right"):
        col = [i for i, b in enumerate(m.f.bones) if b.startswith(s) and any(k in b for k in LEG)]
        w = m.f.W[:, col].sum(1)
        a, k, f = (h[s + b] for b in ("UpLeg", "Leg", "Foot"))
        for j, (p, q) in enumerate(((a, k), (k, f))):
            d = q - p
            t = (P - p) @ d / (d @ d)
            v = P - p - t[:, None] * d
            r = np.linalg.norm(v, axis=1)
            out = (m.N * v).sum(1) / (r + 1e-9)
            ang = np.arctan2(v[:, 0], v[:, 2])
            n = 8
            R = np.full((n, 12), np.nan)
            sec = ((ang / (2 * np.pi) + 0.5) * 12).astype(int) % 12
            sl = np.floor(t * n).astype(int)
            for i in range(n):
                on = (sl == i) & (out > 0.45) & (r < 0.085 * H) & (r > 0.012 * H)
                for c in range(12):
                    g = on & (sec == c)
                    if g.sum() > 2:
                        R[i, c] = np.percentile(r[g], 15)
            med = np.nanmedian(R, 1)
            med = np.where(np.isnan(med), np.nanmedian(med), med)
            typ = np.array([np.nanmin(med[max(0, i - 1):i + 2]) for i in range(n)])
            typ = np.clip(typ, 0.022 * H, 0.06 * H)
            R = np.where(np.isnan(R), typ[:, None], R)
            R = np.clip(R, 0.6 * typ[:, None], 1.45 * typ[:, None])
            ok = (t > -0.05) & (t < 1.03)
            i = np.clip(sl, 0, n - 1)
            lim = R[i, sec]
            leg |= ok & (r < 1.18 * lim + 0.006 * H) & (out > 0.1)
            inside |= ok & (r < 1.02 * lim)
            rad[s, j] = typ
            # a slice is covered only if enough of it stands well clear of the leg
            mine = (t > 0) & (t < 1) & (w > 0.3) & (r < 0.3 * H)
            far = np.zeros(n)
            for c in range(n):
                g = mine & (i == c)
                far[c] = (r[g] > np.maximum(2.3 * np.nanmedian(med[max(0, c - 1):c + 2]), 0.05 * H)).mean() if g.any() else 0
            seen[s, j] = far, mine, i, r
        # the boot: everything low and near the ankle
        foot = (P[:, 1] < f[1] + 0.015 * H) & (np.hypot(P[:, 0] - f[0], P[:, 2] - f[2] - 0.02 * H) < 0.085 * H) & (w > 0.25)
        leg |= foot
        # below the lowest covered slice nothing is cloth
        low = [c + 8 * j for j in (0, 1) for c in range(8) if seen[s, j][0][c] >= 0.06]
        for j in (0, 1):
            _, mine, i, r = seen[s, j]
            bare |= mine & (i + 8 * j > max(low, default=-1)) & (r < 0.085 * H)
    return leg | bare, bare, rad


def smooth(m, mark, free, small):
    """Give stray islands of either kind to what surrounds them."""
    for _ in range(3):
        for want in (True, False):
            k = np.zeros(m.nw, bool)
            k[m.wl[free & (mark == want)]] = True
            e = m.E[k[m.E].all(1)]
            _, c = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (m.nw, m.nw)), False)
            n = np.bincount(c, k, m.nw)
            isl = k & (n[c] < small)
            touch = np.zeros(m.nw, bool)   # only where it borders the other kind
            o = np.zeros(m.nw, bool)
            o[m.wl[mark != want]] = True
            b = m.E[(isl[m.E[:, 0]] & o[m.E[:, 1]]) | (isl[m.E[:, 1]] & o[m.E[:, 0]])]
            touch[np.unique(c[b[isl[b]]])] = True
            mark = np.where((isl & touch[c])[m.wl], not want, mark)
    return mark


def find(m, cloth_rules=(), leg_rules=(), hem=0.0):
    f, P, H = m.f, m.P, m.H
    leg, bare, rad = tubes(m)
    hip = (m.head["LeftUpLeg"] + m.head["RightUpLeg"]) / 2
    arm = [i for i, b in enumerate(f.bones) if "Arm" in b or "Hand" in b or "Head" in b]
    low = (P[:, 1] < hip[1] - 0.005 * H) & (f.W[:, arm].sum(1) < 0.4)
    low &= P[:, 1] > hem * H
    cloth = low & ~leg
    # certain cloth is well clear of both legs; what lies between goes with the nearer kind along the mesh
    clear, away = np.full(len(P), 9e9), np.full(len(P), 9e9)
    for s in ("Left", "Right"):
        for j, (a, b) in enumerate((("UpLeg", "Leg"), ("Leg", "Foot"))):
            p, q = m.head[s + a], m.head[s + b]
            t = np.clip((P - p) @ (q - p) / ((q - p) @ (q - p)), 0, 1)
            d = np.linalg.norm(P - p - t[:, None] * (q - p), axis=1)
            away = np.minimum(away, d)
            clear = np.minimum(clear, d / np.interp(t, (np.arange(8) + 0.5) / 8, rad[s, j]))
    sure = cloth & (clear > 1.75)
    g = m.graph(m.len)
    if sure.any() and leg.any():
        dl = dijkstra(g, indices=np.unique(m.wl[leg]), min_only=True)
        dc = dijkstra(g, indices=np.unique(m.wl[sure]), min_only=True)
        cloth &= (dc <= dl)[m.wl] | sure
    if cloth_rules:
        cloth |= m.marked(cloth_rules) & low
    if leg_rules:
        cloth &= ~m.marked(leg_rules)
    cloth = smooth(m, cloth & ~bare, low, 150) & ~bare
    far = low & (clear > 2.2) & (away > 0.055 * H)   # a corner of the hem is cloth however small
    cloth |= far & ~m.marked(leg_rules) if leg_rules else far
    # loose pieces wholly on the leg (straps, pouches) and shoes stay with the leg
    ank = min(m.head["LeftFoot"][1], m.head["RightFoot"][1])
    _, comp = connected_components(g, False)
    comp = comp[m.wl]
    for c in np.unique(comp[cloth]):
        k = comp == c
        if k.sum() < 400 and np.median(clear[k]) < 1.75:
            cloth[k] = False
    # a train that reaches the floor is one piece with cloth above the ankle; a heel is not
    k = np.zeros(m.nw, bool)
    k[m.wl[cloth]] = True
    e = m.E[k[m.E].all(1)]
    _, c = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (m.nw, m.nw)), False)
    top = np.full(m.nw, -9e9)
    np.maximum.at(top, c[m.wl[cloth]], P[cloth, 1])
    cloth &= ~(top[c[m.wl]] < ank + 0.06 * H)
    return cloth, hip, rad


def chains(m, cloth, hip):
    """Joint positions (chain, joint) and each cloth vertex's chain angle and depth."""
    P, H = m.P / m.H, m.H
    q = P[cloth]
    cx = hip / H
    # the ring's centre sits inside the cloth's own top, not on the hip joints
    ang = np.arctan2(q[:, 0] - cx[0], q[:, 2] - cx[2])
    r = np.hypot(q[:, 0] - cx[0], q[:, 2] - cx[2])
    top = cx[1] - 0.005
    out = {}
    d = (top - q[:, 1]) + 0.6 * np.maximum(0, r - 0.06)
    step = 2 * np.pi / CHAINS
    for k in range(CHAINS):
        a = -np.pi + (k + 0.5) * step
        off = np.abs((ang - a + np.pi) % (2 * np.pi) - np.pi)
        s = off < step * 0.6
        if s.sum() < 25:
            continue
        lo, hi = np.percentile(d[s], [3, 97])
        if hi - lo < 0.05:
            continue
        J = []
        for j in range(JOINTS):
            t = lo + (hi - lo) * j / (JOINTS - 1)
            w = np.exp(-((d[s] - t) / (0.13 * (hi - lo))) ** 2) * np.exp(-(off[s] / (0.5 * step)) ** 2)
            J.append((q[s] * w[:, None]).sum(0) / w.sum())
        out[k] = np.array(J), lo, hi
    return out, ang, d


def weights(m, cloth, ch, ang, d):
    """Four bones per cloth vertex: two chains by angle, two joints by depth."""
    step = 2 * np.pi / CHAINS
    keys = sorted(ch)
    mid = {k: -np.pi + (k + 0.5) * step for k in keys}
    W = np.zeros((cloth.sum(), len(keys) * JOINTS))
    gap = np.array([[np.abs((ang - mid[k] + np.pi) % (2 * np.pi) - np.pi)] for k in keys])[:, 0]
    order = np.argsort(gap, 0)
    a = order[0]
    b = order[1] if len(keys) > 1 else a
    ga, gb = gap[a, np.arange(len(a))], gap[b, np.arange(len(a))]
    share = np.where(ga + gb < 1.3 * step, ga / (ga + gb + 1e-9), 0)
    share = np.clip(share, 0, 1)
    for idx, w in ((a, 1 - share), (b, share)):
        lo = np.array([ch[k][1] for k in keys])[idx]
        hi = np.array([ch[k][2] for k in keys])[idx]
        t = np.clip((d - lo) / (hi - lo), 0, 1) * (JOINTS - 1)
        j = np.minimum(t.astype(int), JOINTS - 2)
        fr = t - j
        r = np.arange(len(a))
        np.add.at(W, (r, idx * JOINTS + j), w * (1 - fr))
        np.add.at(W, (r, idx * JOINTS + j + 1), w * fr)
    return keys, W


def soften(m, cloth, Wc, reach=0.03):
    """Blur the cloth's weights along its surface (reach: fraction of height), so points
    side by side never hang from chains that have no share in common."""
    at = np.full(m.nw, -1)
    ids = np.unique(m.wl[cloth])
    at[ids] = np.arange(len(ids))
    W = np.zeros((len(ids), Wc.shape[1]))
    W[at[m.wl[cloth]]] = Wc
    e = at[m.E]
    k = (e >= 0).all(1) & (e[:, 0] != e[:, 1])
    e, n = e[k], len(ids)
    step = np.median(m.len[k]) / m.H
    A = coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr()
    d = np.maximum(np.asarray(A.sum(1)).ravel(), 1)[:, None]
    for _ in range(int(np.clip((reach / step) ** 2, 2, 60))):
        W = 0.5 * W + 0.5 * (A @ W) / d
    W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    return W[at[m.wl[cloth]]]


def add_bones(f, names, pos):
    """New limb nodes under the hips, turned like the hips, with empty clusters."""
    root = {r.name: r for r in f.roots}
    objs, conns = root["Objects"], root["Connections"]
    P = lambda o: F.props(o)  # noqa: E731
    model = {F.label(P(o)[1]): o for o in objs.children if o.name == "Model"}
    attr = [o for o in objs.children if o.name == "NodeAttribute" and P(o)[2] == b"LimbNode"][0]
    skin = [P(o)[0] for o in objs.children if o.name == "Deformer" and P(o)[2] == b"Skin"][0]
    hips = model["Hips"]
    hid = P(hips)[0]
    pose = [o for o in objs.children if o.name == "Pose"][0]
    oo = [c for c in conns.children if P(c)[0] == b"OO"][0]
    used = {P(o)[0] for o in objs.children}
    nid = [max(i for i in used if isinstance(i, int)) + 1]
    L = f.link[f.bones.index("Hips")]
    inv = np.linalg.inv(L)
    late = copy.deepcopy(f.clusters[0])

    def fresh(node, name, kind):
        n = copy.deepcopy(node)
        raw = P(n)
        raw[0], raw[1] = nid[0], name.encode() + b"\x00\x01" + kind
        F.set_props(n, raw)
        nid[0] += 1
        return n, raw[0]

    def join(a, b):
        c = copy.deepcopy(oo)
        F.set_props(c, [b"OO", a, b])
        conns.children.append(c)

    for name, p in zip(names, pos):
        M = L.copy()
        M[3, :3] = p
        local = (np.r_[p, 1] @ inv)[:3]
        n, i = fresh(hips, name, b"Model")
        for q in F.kid(n, "Properties70").children:
            v = P(q)
            if v[0] == b"Lcl Translation":
                v[4:7] = [float(x) for x in local]
            elif v[0] == b"Lcl Rotation":
                v[4:7] = [0.0, 0.0, 0.0]
            elif v[0] == b"Lcl Scaling":
                v[4:7] = [1.0, 1.0, 1.0]
            F.set_props(q, v)
        a, ai = fresh(attr, name, b"NodeAttribute")
        c, ci = fresh(late, name, b"SubDeformer")
        F.set_array(F.kid(c, "TransformLink"), M.reshape(-1))
        F.set_array(F.kid(c, "Transform"), (f.mesh_bind @ np.linalg.inv(M)).reshape(-1))
        if F.kid(c, "Indexes") is None:
            raise SystemExit("template cluster has no weights")
        objs.children += [n, a, c]
        join(i, hid)
        join(ai, i)
        join(ci, skin)
        join(i, ci)
        pn = copy.deepcopy([q for q in pose.children if q.name == "PoseNode"][0])
        F.set_props(F.kid(pn, "Node"), [i])
        F.set_array(F.kid(pn, "Matrix"), M.reshape(-1))
        pose.children.append(pn)
        f.bones.append(name)
        f.clusters.append(c)
        f.link = np.concatenate([f.link, M[None]])
    k = len(names)
    F.set_props(F.kid(pose, "NbPoseNodes"), [P(F.kid(pose, "NbPoseNodes"))[0] + k])
    d = root["Definitions"]
    F.set_props(F.kid(d, "Count"), [P(F.kid(d, "Count"))[0] + 3 * k])
    for t in d.children:
        if t.name == "ObjectType" and P(t)[0] in (b"Model", b"NodeAttribute", b"Deformer"):
            F.set_props(F.kid(t, "Count"), [P(F.kid(t, "Count"))[0] + k])
    f.W = np.c_[f.W, np.zeros((len(f.W), k))]


def strip(f):
    """Undo an earlier run: chains go, their weight returns to the hips until it is found again."""
    old = [b for b in f.bones if b.startswith("cloth_")]
    if not old:
        return
    root = {r.name: r for r in f.roots}
    P = lambda o: F.props(o)  # noqa: E731
    gone = {P(o)[0] for o in root["Objects"].children if o.name in ("Model", "NodeAttribute", "Deformer")
            and F.label(P(o)[1]).startswith("cloth_")}
    root["Objects"].children = [o for o in root["Objects"].children if P(o)[0] not in gone]
    root["Connections"].children = [c for c in root["Connections"].children if not gone & set(P(c)[1:3])]
    pose = [o for o in root["Objects"].children if o.name == "Pose"][0]
    pose.children = [q for q in pose.children if q.name != "PoseNode" or P(F.kid(q, "Node"))[0] not in gone]
    F.set_props(F.kid(pose, "NbPoseNodes"), [P(F.kid(pose, "NbPoseNodes"))[0] - len(old)])
    d = root["Definitions"]
    F.set_props(F.kid(d, "Count"), [P(F.kid(d, "Count"))[0] - 3 * len(old)])
    for t in d.children:
        if t.name == "ObjectType" and P(t)[0] in (b"Model", b"NodeAttribute", b"Deformer"):
            F.set_props(F.kid(t, "Count"), [P(F.kid(t, "Count"))[0] - len(old)])
    keep = [i for i, b in enumerate(f.bones) if b not in old]
    W = f.W[:, keep]
    f.bones = [f.bones[i] for i in keep]
    f.clusters = [f.clusters[i] for i in keep]
    f.link = f.link[keep]
    W[:, f.bones.index("Hips")] += 1 - W.sum(1)
    f.W = W


def arms(f, W):
    return W[:, [i for i, b in enumerate(f.bones) if "ForeArm" in b or "Hand" in b]].sum(1)


def part(f, m, cloth, W, top):
    """Cut cloth that is modelled onto a leg (below height top) or an arm loose from it.

    A face that joins the two would be pulled into a web. It goes whole to the side that
    holds most of it (its other corners get copies there), and the opening left in the
    leg or the lining is capped. Returns the weights with the copies added.
    """
    legs = [i for i, b in enumerate(f.bones) if any(b.endswith(k) for k in LEG)]
    a = np.zeros(m.nw, bool)
    a[m.wl[cloth]] = True
    on = a[m.wl]                                    # per vertex: moves with the cloth
    c = on[f.vi].astype(int)
    n = np.add.reduceat(c, f.start)
    y = np.add.reduceat(m.P[f.vi, 1], f.start) / f.count
    share = lambda v: np.add.reduceat(v[f.vi] * (1 - c), f.start) / np.maximum(f.count - n, 1)  # noqa: E731
    span = (n > 0) & (n < f.count)
    span &= ((y < top) & (share(W[:, legs].sum(1)) > 0.5)) | (share(arms(f, W)) > 0.4)
    if not span.any():
        return W, 0, 0
    mine = n * 2 > f.count                          # per face: the cloth keeps it
    odd = np.where(span[f.poly_of] & (on[f.vi] != mine[f.poly_of]))[0]
    side = mine[f.poly_of[odd]]
    # a copy moves as the corners it is joined to on its new side
    same = W[f.vi] * (on[f.vi] == mine[f.poly_of])[:, None]
    mean = np.add.reduceat(same, f.start) / np.maximum(np.where(mine, n, f.count - n), 1)[:, None]
    new, _ = f.split_corners(odd, side.astype(int))
    W = np.r_[W, np.zeros((len(new), W.shape[1]))]
    np.add.at(W, f.vi[odd], mean[f.poly_of[odd]])
    W[new] /= W[new].sum(1, keepdims=True)
    face = np.where(span, mine, n == f.count)       # which side each face is on now
    m2 = Model(f)
    s = np.zeros(len(f.V), int)
    s[f.vi] = face[f.poly_of]
    m2.wl = m2.wl * 2 + s
    fresh = np.zeros(len(f.V), bool)
    fresh[f.vi[span[f.poly_of]]] = True
    tri = []
    for r in holes(m2, 70):
        q = m2.P[f.vi[r]]
        if fresh[f.vi[r]].mean() > 0.4 and np.ptp(q, 0).max() < 0.16 * m.H and is_hole(m2, r):
            tri += [tuple(r[i] for i in t) for t in triangulate(q)]
    if tri:
        f.add_tris(tri)
    return W, int(span.sum()), len(tri)


def rig(f, cloth_rules=(), leg_rules=(), hem=0.0, least=0.07, cut=0.25, pins=False, shin=0.0):
    """Returns the runtime's numbers, or None when there is no cloth worth hanging."""
    strip(f)
    m = Model(f)
    cloth, hip, rad = find(m, cloth_rules, leg_rules, hem)
    if shin:     # boots and cuffs the shape test took for cloth: outward skin close to the shin
        for s in ("Left", "Right"):
            k, a = m.head[s + "Leg"], m.head[s + "Foot"]
            v = m.P - k - np.clip((m.P - k) @ (a - k) / ((a - k) @ (a - k)), 0, 1)[:, None] * (a - k)
            r = np.linalg.norm(v, axis=1)
            cloth &= ~((r < shin * m.H) & ((m.N * v).sum(1) > -0.2 * r) & (m.P[:, 1] < k[1] + 0.02 * m.H))
    # scraps an earlier repair pinned to the hips: coat hangs with the rest, and what is
    # below the hem is boot or strap and goes back to the leg beside it
    pinned = pins & ~cloth & (f.W[:, f.bones.index("Hips")] > 0.3) & (m.P[:, 1] < hip[1] - 0.12 * m.H)
    boot = pinned & (m.P[:, 1] < (hem or 0) * m.H + m.P[:, 1].min())
    cloth |= pinned & ~boot
    W0 = f.W.copy()
    if boot.any():
        legs = f.W[:, [i for i, b in enumerate(f.bones) if any(b.endswith(k) for k in LEG)]].sum(1)
        sure = np.where(~cloth & ~boot & (legs > 0.95))[0]
        W0[boot] = f.W[sure[cKDTree(m.P[sure]).query(m.P[boot])[1]]]
    if cloth.sum() < 150:
        return None, m, cloth, {}
    ch, ang, d = chains(m, cloth, hip)
    if len(ch) < 2 or max(hi - lo for _, lo, hi in ch.values()) < least:
        return None, m, cloth, ch
    keys, Wc = weights(m, cloth, ch, ang, d)
    Wc = soften(m, cloth, Wc)
    names = ["cloth_%d_%d" % (k, j) for k in keys for j in range(JOINTS)]
    add_bones(f, names, [ch[k][0][j] * m.H for k in keys for j in range(JOINTS)])
    n = len(f.bones) - len(names)
    W = np.c_[W0, np.zeros((len(W0), len(names)))]
    W[cloth] = 0
    W[cloth, n:] = Wc
    # ease the seam: cloth fused to the body or a leg blends over a hand's width on the cloth side
    a = np.zeros(m.nw, bool)
    a[m.wl[cloth]] = True
    # the coat above the chains hangs from the hips as well, not from a thigh
    up = ~cloth & (m.P[:, 1] >= hip[1] - 0.005 * m.H)
    if up.any():
        d = dijkstra(m.graph(m.len), indices=np.where(a)[0], min_only=True, limit=0.16 * m.H)[m.wl]
        s = np.where(up, np.clip(1.6 - d / (0.10 * m.H), 0, 1), 0)
        for b in ("LeftUpLeg", "RightUpLeg"):
            i = f.bones.index(b)
            W[:, f.bones.index("Hips")] += W[:, i] * s
            W[:, i] *= 1 - s
        # nor from a sleeve it was modelled against
        s = np.where((m.P[:, 1] < hip[1] + 0.12 * m.H) & (arms(f, W) < 0.5), s, 0)
        for i, b in enumerate(f.bones):
            if "ForeArm" in b or "Hand" in b:
                W[:, f.bones.index("Hips")] += W[:, i] * s
                W[:, i] *= 1 - s
        # and hands over smoothly to trousers, which keep their thighs
        band = up | (~cloth & (m.P[:, 1] > hip[1] - 0.045 * m.H))
        band &= (d < np.inf) & (m.P[:, 1] < hip[1] + 0.03 * m.H)
        if band.any():
            W = m.fill(W, band, ~band)
    y = np.zeros(m.nw)
    y[m.wl] = m.P[:, 1]
    top = hip[1] - cut * m.H                      # below this, fused cloth is cut loose
    ring = np.zeros(m.nw, bool)
    arm = np.zeros(m.nw, bool)
    arm[m.wl[~cloth & (arms(f, W) > 0.1)]] = True
    ring[np.unique(m.E[(a[m.E[:, 0]] != a[m.E[:, 1]]) & ~arm[m.E].any(1)])] = True
    ring &= y > top - 0.01 * m.H
    if ring.any():
        ring = dijkstra(m.graph(m.len), indices=np.where(ring)[0], min_only=True, limit=0.06 * m.H) < np.inf
    ring &= a
    if ring.any() and (a & ~ring).any():
        W = m.fill(W, ring[m.wl], ~(ring | arm)[m.wl])
    W, freed, capped = part(f, m, cloth, W, top)
    f.set_weights(W)
    link = []   # is there cloth between chain k and the next one round?
    for x, k in enumerate(keys):
        nxt = keys[(x + 1) % len(keys)]
        link.append(int((nxt - k) % CHAINS == 1))
    side = lambda j, i: float(max(rad["Left", j][i], rad["Right", j][i]) / m.H)  # noqa: E731
    return dict(freed=freed, capped=capped, chains=keys, link=link, r=[round(v, 4) for v in (side(0, 2), side(0, 7), side(1, 6))]), m, cloth, ch


def plot(path, files):
    from PIL import Image, ImageDraw
    S, rows = 300, []
    for p in files:

        f = F.Fbx(p)
        strip(f)
        m = Model(f)
        o = RULES.get(os.path.basename(p)[:-4], {})
        cloth, hip, _ = find(m, o.get("cloth", ()), o.get("leg", ()), o.get("hem", 0.0))
        ch = chains(m, cloth, hip)[0] if cloth.sum() > 150 else {}
        q = m.P / m.H
        c = np.full((len(q), 3), 130.0)
        c[(q[:, 1] < hip[1] / m.H)] = (40, 80, 230)
        c[cloth] = (220, 40, 40)
        c *= 0.6 + 0.4 * np.clip(m.N[:, 2:3] * 0.5 + 0.5, 0, 1)
        im = np.full((S, S * 3, 3), 200, np.uint8)
        base = q[:, 1].min()
        view = lambda v: ((v[:, 0], v[:, 2]), (v[:, 2], -v[:, 0]), (-v[:, 0], -v[:, 2]))  # noqa: E731
        put = lambda u, k: (S * k + S / 2 + u * S * 1.6).astype(int)  # noqa: E731
        for k, (u, z) in enumerate(view(q)):
            i = np.argsort(z)
            x, y = put(u, k), (S * 0.98 - (q[:, 1] - base) * S * 1.6).astype(int)
            for dx in (0, 1):
                X, Y = x[i] + dx, y[i]
                ok = (X > S * k) & (X < S * k + S) & (Y > 0) & (Y < S)
                im[Y[ok], X[ok]] = c[i][ok]
        im = Image.fromarray(im)
        g = ImageDraw.Draw(im)
        for J, _, _ in ch.values():
            for k, (u, z) in enumerate(view(J)):
                if z.mean() < 0:
                    continue
                pts = list(zip(put(u, k).tolist(), (S * 0.98 - (J[:, 1] - base) * S * 1.6).tolist()))
                g.line(pts, fill=(250, 220, 0), width=2)
        g.text((5, 5), "%s cloth %d chains %d" % (os.path.basename(p), cloth.sum(), len(ch)), fill=(0, 0, 0))
        rows.append(im)
    sheet = Image.new("RGB", (S * 6, S * ((len(rows) + 1) // 2)))
    for i, r in enumerate(rows):
        sheet.paste(r, (S * 3 * (i % 2), S * (i // 2)))
    sheet.save(path, quality=85)


# hand marks where the shape alone misleads. Not worth it on Jax, Teo, Lio, Anton and Kai: their
# coats lie on the trousers and follow them well, and cutting them loose tears them.
RULES = {
    "mirelle": dict(leg=["0.16,1,0.345,1,-1,-0.05", "0,1,0.36,1,-1,-0.062"]),   # the tail
    "oren": dict(hem=0.205),
    "haru": dict(leg=["-0.125,0.125,0.2,0.3,-0.07,0.05"]),
    "malik": dict(hem=0.19, leg=["-0.13,0.13,0.17,0.27,-0.05,0.09"]), "nikolai": dict(hem=0.24), "nadia": dict(hem=0.26, cloth=["-0.2,0.2,0.26,0.5,-0.2,-0.06"]),
    "jola": dict(hem=0.195, leg=["-0.115,0.115,0.19,0.255,-0.07,0.05"]), "yuna": dict(hem=0.14, shin=0.06),
    "rin": dict(hem=0.11), "noelle": dict(hem=0.285), "anselm": dict(shin=0.09), "sera": dict(shin=0.08), "isolde": dict(shin=0.08),
}

if __name__ == "__main__":
    if sys.argv[1] == "--plot":
        plot(sys.argv[2], sys.argv[3:])
    else:
        opt = dict(a.split("=", 1) for a in sys.argv[3:])
        name = os.path.basename(sys.argv[1])[:-4]
        rule = RULES.get(name, {})
        fbx = F.Fbx(sys.argv[1])
        split = lambda k: [r for r in opt.get(k, "").split(";") if r] or rule.get(k, ())  # noqa: E731
        got, _, _, _ = rig(fbx, split("cloth"), split("leg"), float(opt.get("hem", rule.get("hem", 0))), float(opt.get("min", rule.get("min", 0.07))),
                         float(opt.get("cut", rule.get("cut", 0.25))), rule.get("pins", False), rule.get("shin", 0))
        fbx.save(sys.argv[2])
        print(name, json.dumps(got))
