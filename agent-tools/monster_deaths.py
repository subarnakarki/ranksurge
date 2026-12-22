"""Library: one hand-choreographed death per monster and boss, for any rig fbx_actor.py can read. Used by author_deaths.py.

A death is a list of (frame, ease, {control: value}) keys at 30 fps, starting from Idle frame 1. Eases describe the segment
arriving at the key: s smooth, in accelerating (a fall), out decelerating (a blow), lin.
Controls (degrees unless noted; every one is 0 at rest):
  pitch +forward  roll +to its left  yaw +turns left  twist about its own length   tip (forward, left, turn): the whole body, legs too
  x y air: metres / model height   slide (x, y): the same, legs too   scale: 1 = full size
  spine neck tail (x, y, z) shared over the chain
  arm leg wing (forward, out, bend, end) for each limb; armL / legR / leg2 ... add to one limb
  tremble, twitch: amplitudes of a fast body shiver and of slow leg kicks     burst (metres / height), crumble 0..1: loose shards
  swell: how much bigger the abdomen gets, 0 = its own size, 1 = double
  devour 0..1: the body is drawn into one point (DEVOURED), whatever is furthest away first, until nothing is left
  drape_arm drape_leg drape_wing drape_tail drape_neck 0..1: how far that limb hangs until it rests on the floor
The body is set down on the floor every frame, so contact never has to be keyed; limbs that would go under it are lifted.
"""
import re
import numpy as np
from creature_rig import Pose, X, Y, Z, axis_rot, unit

FRAMES = 90
FALL_ENDS = 67      # UnitView starts the dissolve 1.4 s in, at 1.6x speed

ARM = [("%sShoulder", "%sUpperArm", "%sLowerArm", "%sHand"), ("%sShoulder", "%sArm", "%sForeArm", "%sHand")]
LEG = [("%sUpperLeg", "%sLowerLeg", "%sFoot"), ("%sUpLeg", "%sLeg", "%sFoot")]


class Limb:
    def __init__(self, rig, group, tag, chain, knee, radial=False):
        self.group, self.tag, self.chain, self.knee, self.radial = group, tag, chain, knee, radial
        out = rig.head[chain[0]] * [1, 1 if radial else 0, 0]
        side = 1 if tag.startswith("L") else -1 if tag.startswith("R") else 0
        self.out = unit(out) if radial else X * (side or (1 if out[0] >= 0 else -1))


class Body:
    """Which bones play which part."""

    def __init__(self, rig, key):
        self.rig, names = rig, set(rig.names)
        have = lambda *l: [n for n in l if n in names]
        self.pelvis = have("Shell", "Hips", "hips")[0]
        if self.pelvis == "hips":           # Meshy's own four-legged rig
            self.pelvis = "root"
        self.spine = (have("Spine", "Chest", "UpperChest") if "Spine02" not in names else ["Spine02", "Spine01", "Spine"]) if "Spine" in names else \
            have("spine_02", "spine2", "spine_04", "spine_05", "spine_03", "chest")
        if key in ("serpent", "breachmaw"):
            self.spine = [n for n in rig.names if re.fullmatch(r"Spine\d", n)]
        if key == "hive-soldier":
            self.spine = ["Chest"]
        self.neck = have("Neck", "neck", "neck_01", "neck1", "neck2", "Head", "head")
        self.tail = [n for n in rig.names if re.fullmatch(r"(Tail|Abdomen)\d", n)] + have("tail1", "tail3", "tail_03")
        self.debris = [n for n in rig.names if re.fullmatch(r"Shard\d", n)]
        self.limbs = []
        add = lambda *a, **k: self.limbs.append(Limb(rig, *a, **k))
        if key == "drake":      # a humanoid skeleton laid along a four-legged body: an arm is the neck, a foot holds the tail tip
            self.spine, self.neck, self.tail = [], ["RightArm", "RightForeArm", "RightHand"], []
        self.hang = ["Spine2", "Spine5", "Neck"] if key == "serpent" else self.neck[:1] + self.neck[-1:] if len(self.neck) > 1 else self.neck
        for s in ("Left", "Right"):
            for pat in ARM:
                c = have(*[p % s for p in pat[1:]])
                if len(c) == 3 and key not in ("drake", "wolf"):
                    add("arm", s[0], c, -1)
            for pat in LEG:
                c = have(*[p % s for p in pat])
                if len(c) == 3 and key != "drake":
                    add("leg", s[0], c, 1)
            for group, c in (("wing", have(*["%sWing%d" % (s, i) for i in (1, 2, 3)]) or have(*["Wing%s%d" % (s[0], i) for i in (1, 2, 3)])),
                             ("blade", have(s + "BladeUpper", s + "BladeLower", s + "Blade")), ("feeler", have(s + "Antenna1", s + "Antenna2")),
                             ("arm", have("Claw%s_Up" % s[0], "Claw%s_Low" % s[0], "Claw%s_Hand" % s[0]))):
                if len(c) > 1:
                    add(group, s[0], c, -1)
        many = [n for n in rig.names if re.fullmatch(r"Leg\w+_Up", n)]
        for n in many:
            c = have(n.replace("_Up", "_Coxa"), n, n.replace("_Up", "_Low"), n.replace("_Up", "_Foot"))
            s = "L" if rig.head[n][0] > 0 else "R"
            add("leg", s + n[3:-3], c[-2:] if len(c) == 3 and "Coxa" in c[0] else c, 1, radial=len(many) > 4)
        for s in ("L", "R"):
            for c in (have("frontLeg.%s_01" % s, "frontLwr.%s" % s, "frontHorselink.%s" % s) if key == "dockfang"
                      else have("clavicle." + s, "frontLwr." + s, "frontHorselink." + s),
                      have("rearUpr." + s, "rearLeg.%s_01" % s, "rearLwr." + s, "rearHorselink." + s)):
                if len(c) == 3:
                    add("leg", s + ("F" if "front" in c[1] else "B"), c, 1)

    def below(self, bone):
        out = {bone}
        for n in self.rig.names:
            if self.rig.parent[n] in out:
                out.add(n)
        return out


def track(keys):
    """control -> [(frame, ease, value)], each starting at rest."""
    out, before = {}, 0
    for f, ease, vals in keys:
        for c, v in vals.items():
            if c.startswith("drape"):       # hanging starts with the key that asks for it, not at the last mention
                out.setdefault(c, [(0, "s", np.array(0.0))])
                out[c].append((before, "s", out[c][-1][2]))
            out.setdefault(c, [(0, "s", np.zeros_like(np.array(v, float)) + (c == "scale"))]).append((f, ease, np.array(v, float)))
        before = f
    return out


def at(points, f):
    for (a, _, va), (b, ease, vb) in zip(points, points[1:]):
        if f <= b:
            t = np.clip((f - a) / max(b - a, 1), 0, 1)
            t = {"s": .5 - .5 * np.cos(np.pi * t), "in": t ** 2.2, "out": 1 - (1 - t) ** 2.2, "lin": t}[ease]
            return va + (vb - va) * t
    return points[-1][2]


def animate(actor, rig, key, facing=0.0):
    """90 frames of bone name -> (R, t, scale) for an fbx_actor.Actor and its rig()."""
    B, V, W, H = Body(rig, key), actor.V, actor.W, np.ptp(actor.V[:, 2])
    stance = V[:, 2].min()
    tr = track(DEATHS[key])
    names = rig.names[1:]
    dom = np.array(names)[W.argmax(1)]
    group = np.full(len(V), "body", dtype=object)
    chains = [(l.group, l.chain) for l in B.limbs] + ([("tail", B.tail)] if B.tail else [])
    if "drape_neck" in tr:
        chains.append(("neck", B.hang))
    for g, c in chains:
        group[np.isin(dom, list(B.below(c[0])))] = g
    for d in B.debris:
        group[dom == d] = "debris"
    frames, last = [], {}
    if key in DEVOURED:
        reach = max(np.linalg.norm(V[dom == n].mean(0) - DEVOURED[key][1]) for n in names if (dom == n).any())
    turn = axis_rot(Z, facing)
    top = next(n for n in names if rig.parent[n] == rig.names[0])
    for f in range(FRAMES):
        v = {c: at(p, f) for c, p in tr.items()}
        g = lambda c, n=0: v.get(c, np.zeros(n) if n else 0.0)
        P = Pose(rig)
        rot = lambda b, axis, deg: P.rot(b, turn @ axis, deg)
        for axis, c in ((Z, "twist"), (X, "pitch"), (Y, "roll"), (Z, "yaw")):
            rot(B.pelvis, axis, g(c))
        if "tip" in v:
            c = rig.head[B.pelvis] - rig.head[top]
            for axis, d in zip((X, Y, Z), v["tip"]):
                rot(top, axis, d)
            P.move(top, c - P.R[top] @ c)
        if "slide" in v:
            P.move(top, turn @ np.array([*v["slide"], 0]) * H)
        P.move(B.pelvis, turn @ np.array([g("x"), g("y"), 0]) * H)
        shiver = lambda k: g("tremble") * np.sin(f * 1.7 + k * 2.1)
        for c, chain in (("spine", B.spine), ("neck", B.neck), ("tail", B.tail)):
            for i, b in enumerate(chain):
                for axis, d in zip((X, Y, Z), g(c, 3) / len(chain)):
                    rot(b, axis, d)
                rot(b, X, shiver(i) * .3)
                rot(b, Z, shiver(i + 5) * .3)
        for i, l in enumerate(B.limbs):
            fwd, out, bend, end = g(l.group, 4) + g(l.group + l.tag[0], 4) + g(l.group + str(i), 4)
            kick = g("twitch") * max(0, np.sin(f * .75 + i * 2.4)) if l.group in ("leg", "blade") else 0
            side = np.cross(-Z, l.out)
            if l.radial:
                rot(l.chain[0], Z, fwd * l.out[0])
                rot(l.chain[1], side, -(bend + kick))
            else:
                rot(l.chain[0], X, -fwd - kick * .5)
                rot(l.chain[1], X, l.knee * (bend + kick))
            rot(l.chain[0], side, out + shiver(i + 9) * .6)
            if len(l.chain) > 2:
                rot(l.chain[2], side if l.radial else X, end)
        G = P.solve()
        for i, b in enumerate(B.debris):
            h = unit((rig.head[b] - rig.head[B.pelvis]) * [1, 1, 0] + 1e-6)
            G[b] = (G[b][0], G[b][1] + (h * g("burst") * (1 + .35 * np.sin(i * 1.9)) + Z * g("burst") * .5 * np.sin(np.pi * min(1, g("crumble") * 1.1))) * H)
        if "swell" in v:
            k = (1 + float(v["swell"])) ** (1 / 3)      # in three steps along the chain, so the skin at its root is not torn
            for i, a in enumerate(B.tail[:3]):
                joint = G[a][0] @ rig.head[a] + G[a][1]
                for b in B.tail[i:]:
                    G[b] = (G[b][0] * k, joint + k * (G[b][1] - joint))
        S = actor.posed(G)
        ease = min(1.0, f / 10)         # the first frame is Idle's, whatever its feet or tail do there
        floor = stance + (actor.floor - stance) * ease

        def shift(bones, vec, q):
            for b in bones:
                G[b] = (G[b][0], G[b][1] + vec)
            S[q] += vec
        z0 = S[group == "body", 2].min()
        base = z0
        for name in set(group) - {"body", "debris"}:
            z = S[group == name, 2].min()
            loose = 1.0 if name in ("arm", "wing", "tail", "blade", "feeler") and not v.get("prop_" + name) else g("drape_" + name)
            if z < z0:
                base = min(base, z + (z0 - z) * loose)
        if B.debris:
            base = min(base, base + (S[group == "debris", 2].min() - base) * max(0, 1 - 2 * g("burst") / .3)) if S[group == "debris", 2].min() < base else base
        shift(names, Z * (floor + g("air") * H - base), slice(None))

        def swing(chain, amount):
            """Lets each bone of a limb down until it touches the floor, or lifts it out of it."""
            for b in chain:
                sub = B.below(b)
                q = np.isin(dom, list(sub))
                if not q.any():
                    continue
                p = G[b][0] @ rig.head[b] + G[b][1]
                D = S[q] - p
                far = np.linalg.norm(D, axis=1) > .1 * H        # skin at the joint itself cannot be swung clear
                if far.any():
                    D, q = D[far], np.nonzero(q)[0][far]
                h = D.mean(0) * [1, 1, 0]
                side = (rig.head[b] - rig.head[B.pelvis]) * [1, 1, 0]
                h = unit(h + unit(G[B.pelvis][0] @ side * [1, 1, 0]) * .05 * H)
                a = np.radians(np.arange(-120, 121, 4.0))
                low = np.min(p[2] + np.cos(a)[:, None] * D[:, 2] + np.sin(a)[:, None] * (D @ h), axis=1) - floor
                now = low[30]
                if now < -1e-4:
                    ok = 15 + np.nonzero(low[15:46] >= 0)[0]
                    if not len(ok):
                        ok = [15 + int(low[15:46].argmax())]
                    k = min(ok, key=lambda i: abs(i - 30))
                    n = k + (1 if k < 30 else -1)
                    t = np.clip(low[k] / max(low[k] - low[n], 1e-9), 0, 1) if low[k] >= 0 else 0
                    deg = np.degrees(a[k] + (a[n] - a[k]) * t) * ease
                elif amount > 0:
                    under = np.nonzero(low[:30] < 0)[0]
                    if len(under):
                        i = under[-1] + 1
                        deg = np.degrees(a[i] - np.radians(4) * low[i] / (low[i] - low[i - 1]))
                    else:
                        deg = np.degrees(a[low[:31].argmin()])
                    deg *= amount
                else:
                    deg = 0
                last[b] = deg = np.clip(deg, last.get(b, 0) - 12, last.get(b, 0) + 12)      # contact can jump; limbs cannot
                A = axis_rot(np.cross(h, Z), deg)
                for n in sub:
                    R, t = G[n]
                    G[n] = (A @ R, A @ (t - p) + p)
                q = np.isin(dom, list(sub))
                S[q] = (S[q] - p) @ A.T + p
        for name, chain in chains:
            swing(chain, g("drape_" + name))
        for d in B.debris:
            q = dom == d
            if q.any():
                k = np.clip(g("crumble"), 0, 1)
                z = S[q, 2].min() - floor
                shift([d], Z * (-z * k if z > 0 else -z), q)
        low = actor.posed(G)[:, 2].min() - floor
        lift = max(0, -low)
        s = float(v.get("scale", 1))
        c = G[B.pelvis][0] @ rig.head[B.pelvis] + G[B.pelvis][1]
        if s > 1:
            lift = max(0, floor - (c[2] + s * (floor + low - c[2])))
        size = {n: np.linalg.norm(G[n][0][:, 0]) for n in names}
        out = {n: (G[n][0] / size[n], c + s * (G[n][1] - c) + Z * lift, s * size[n]) for n in names}
        if key in DEVOURED:
            bone, point, spread = DEVOURED[key]
            C = out[bone][0] @ point * out[bone][2] + out[bone][1]
            for n in names:
                q = dom == n
                d = np.linalg.norm((V[q].mean(0) if q.any() else rig.head[n]) - point) / reach
                k = np.clip((float(v["devour"]) * (1 + spread) - (1 - d)) / spread, 0, 1)
                k = max(.015, 1 - k * k * (3 - 2 * k))
                out[n] = (out[n][0], C + k * (out[n][1] - C), out[n][2] * k)
        frames.append(out)
    return frames


kneel = dict(leg=(8, 6, 100, 45))
flat = dict(drape_arm=1, drape_leg=1)
DEATHS = {
    # ------------------------------------------------------------------------------------------------ the seven bosses
    # Goblin Warlord: one wild last swing. The cleaver drags him round, faster and faster, on one leg, until it flings him
    # spinning into the sky and he goes off like a firework.
    "boss-goblin": [
        (6, "out", dict(spine=(16, 0, 20), neck=(10, 0, 0), arm=(20, 10, 40, 0), leg=(6, 0, 14, 0))),
        (15, "s", dict(spine=(-12, 0, -34), neck=(-14, 0, 0), arm=(0, 40, 20, 0), armR=(0, 20, -10, 0), yaw=-40)),
        (44, "in", dict(yaw=760, spine=(6, 14, 0), neck=(-8, 0, 0), arm=(10, 78, 6, 0), armR=(0, 0, 0, 0), roll=10, leg=(0, 6, 8, 0), legL=(20, 14, 30, 0), air=0)),
        (62, "out", dict(yaw=1900, air=.85, roll=22, spine=(-8, 0, 0), arm=(20, 86, 0, 0), leg=(0, 26, 10, 20), scale=1)),
        (65, "lin", dict(yaw=2010, air=.88, scale=1.15)), (67, "lin", dict(scale=.02))],
    # Moonfang Alpha: staggers, howls once more, and leaps for the moon; it burns away in mid-air from the tail forward, like a
    # comet, and nothing comes down.
    "boss-wolf": [
        (7, "in", dict(tip=(9, 0, 0), neck=(24, 0, 0))), (18, "s", dict(tip=(-15, 0, 0), neck=(-33, 0, 0), tail=(-20, 0, 0))), (32, "s", dict(tip=(-18, 0, 0), neck=(-35, 0, 0), tremble=1.5, devour=0, slide=(0, .02), air=0)),
        (39, "s", dict(tip=(10, 0, 0), neck=(4, 0, 0), tremble=0, slide=(0, .1), air=0, devour=0)),
        (56, "out", dict(tip=(-38, 0, 0), slide=(0, -.5), air=.48, neck=(-12, 0, 0), tail=(10, 0, 0), devour=.4)), (67, "lin", dict(tip=(-30, 0, 0), slide=(0, -.72), air=.6, neck=(-20, 0, 0), devour=1))],
    # Hive Knight: rears up shrieking, comes down hard, and its abdomen swells in convulsion after convulsion until it bursts.
    "boss-ant": [
        (9, "out", dict(tip=(-34, 0, 0), neck=(-8, 0, 0), swell=0)), (14, "s", dict(tip=(-37, 4, 0), tremble=2)), (20, "in", dict(tip=(12, 0, 0), neck=(8, 0, 0), tremble=0, air=0)),
        (26, "out", dict(swell=.3, tip=(-4, -12, 10), air=.05)), (31, "in", dict(swell=.18, tip=(3, -4, 4), air=0)),
        (37, "out", dict(swell=.55, tip=(-9, 15, -16), air=.09, tremble=2)), (42, "in", dict(swell=.4, tip=(2, 6, -8), air=0)),
        (48, "out", dict(swell=.85, tip=(-16, -14, 14), air=.12, tremble=4)), (53, "in", dict(swell=.7, tip=(-6, -4, 4), air=0, scale=1)),
        (63, "s", dict(swell=1.3, tip=(-34, 0, 0), air=.16, tremble=9, scale=1.14)), (65, "lin", dict(scale=1.2)), (67, "lin", dict(scale=.02, tremble=0, swell=1.3))],
    # Iron Colossus: seizes up joint by joint, drops to one knee and powers down there, still upright, a statue.
    "boss-golem": [
        (8, "out", dict(spine=(0, 0, 22), arm=(35, 15, 30, 0), neck=(0, 0, -25))), (14, "s", dict(spine=(0, 0, 22))),
        (18, "out", dict(spine=(-10, 0, -16), armL=(40, 0, 40, 0), neck=(-20, 0, 20), tremble=2)), (26, "s", dict(spine=(-10, 0, -16), tremble=6)),
        (40, "in", dict(legL=(78, 6, 84, 0), legR=(-6, 4, 88, 40), spine=(20, 0, 0), arm=(0, 0, 0, 0), armL=(10, 0, 0, 0), armR=(26, 0, 0, 0), neck=(15, 0, 0), tremble=0)),
        (44, "out", dict(spine=(12, 0, 0), air=0)), (66, "s", dict(spine=(40, 0, 6), neck=(38, 0, 0), armL=(20, 0, -10, 0), armR=(30, 0, 0, 0), drape_arm=.8))],
    # Crimson Warlord: dies on his feet. Two blows rock him, he plants himself and roars, and then only his arms and head drop.
    "boss-orc": [
        (6, "out", dict(spine=(22, 0, 22), neck=(10, 0, 0), leg=(10, 6, 20, 0), arm=(20, 0, 40, 0))), (12, "s", dict(spine=(4, 0, 0))),
        (17, "out", dict(spine=(18, 0, -26), neck=(14, 0, 0), leg=(14, 9, 28, 0))),
        (30, "s", dict(spine=(-24, 0, 0), neck=(-26, 0, 0), arm=(10, 74, 24, 0), leg=(0, 13, 6, 0))), (46, "s", dict(spine=(-28, 0, 0), arm=(6, 82, 18, 0), tremble=6)),
        (58, "in", dict(spine=(20, 0, 0), neck=(26, 0, 0), arm=(14, 6, 14, 0), leg=(8, 14, 20, 0), tremble=0)), (63, "out", dict(spine=(15, 0, 0))), (70, "s", dict(spine=(19, 0, 4), neck=(34, 0, 0)))],
    # Rift Sovereign: torn off the ground, arms flung wide, whirling faster and faster until the rift folds him into nothing.
    "boss-demon": [
        (10, "out", dict(spine=(14, 0, 0), arm=(25, 5, 60, 0), leg=(6, 0, 14, 0))),
        (30, "s", dict(air=.2, spine=(-24, 0, 0), neck=(-28, 0, 0), arm=(-10, 78, 10, 0), leg=(-8, 4, 22, 35), yaw=30, tremble=4)),
        (52, "in", dict(yaw=460, air=.3, arm=(10, 55, 40, 0), scale=.86, tremble=8)),
        (66, "in", dict(yaw=1000, spine=(30, 0, 0), neck=(20, 0, 0), arm=(40, 0, 95, 0), leg=(50, 0, 95, 20), air=.36, scale=.05, tremble=0))],
    # Eclipse Wyrm: beats its way up into the sky, hangs there roaring while the black sun in its chest opens, and is dragged
    # into it: tail, wings and legs first, the head last.
    "boss-drake": [
        (6, "in", dict(tip=(8, 0, 0), wing=(0, 24, 0, 0), leg=(6, 0, 12, 0))), (13, "out", dict(tip=(-12, 0, 0), wing=(0, -36, 0, 0), air=.26, leg=(0, 0, 0, 0), neck=(-14, 0, 0))),
        (19, "s", dict(wing=(0, 26, 0, 0), air=.3)), (27, "out", dict(tip=(-20, 0, 0), wing=(0, -34, 0, 0), air=.55, neck=(-20, 0, 0), devour=0, tremble=0)),
        (40, "s", dict(tip=(-30, 0, 0), wing=(0, 16, 0, 0), air=.62, neck=(-42, 0, 0), tremble=6, tail=(-14, 0, 0), devour=.12)),
        (52, "s", dict(tip=(-22, 10, 20), neck=(-10, 0, 14), tremble=9, wing=(0, -10, 0, 0), devour=.45)), (67, "in", dict(devour=1, tip=(-16, 0, 70), air=.7, neck=(20, 0, 0)))],
    # -------------------------------------------------------------------------------------------------------- regulars
    # Goblin: knocked spinning, sits down hard, legs in the air.
    "goblin": [
        (24, "out", dict(yaw=690, arm=(15, 62, 10, 0), spine=(-8, 10, 0), leg=(6, 0, 12, 0), air=0)),
        (34, "s", dict(yaw=728, roll=9, spine=(6, -12, 0), neck=(0, 20, 0), arm=(10, 30, 20, 0))),
        (48, "in", dict(yaw=720, roll=0, pitch=-32, leg=(62, 14, 10, 0), spine=(12, 0, 0), neck=(10, 0, 0), arm=(-20, 25, 0, 0), y=-.04)),
        (60, "in", dict(pitch=-84, spine=(-34, 0, 0), leg=(68, 16, 30, 0), neck=(-24, 0, 0), arm=(60, 60, 10, 0))),
        (73, "s", dict(leg=(6, 16, 10, 0), arm=(20, 60, 10, 0), drape_arm=1, drape_leg=1, neck=(-24, 0, 26)))],
    # Breach Wolf: cut down mid-run, tumbles sideways right over and skids to a stop.
    "wolf": [
        (8, "out", dict(pitch=12, neck=(10, 0, 0), y=-.03)), (18, "out", dict(air=.14, roll=60, pitch=4)),
        (32, "in", dict(air=0, roll=180, x=.12)), (42, "s", dict(roll=235, x=.2, air=.02)), (58, "out", dict(roll=272, air=0, x=.28, neck=(12, 0, 0), leg=(10, 0, 14, 0))), (70, "s", dict(roll=268))],
    # Stallskulk: clutches its belly, folds up and curls into a ball on its side.
    "stallskulk": [
        (10, "out", dict(spine=(28, 0, 0), neck=(18, 0, 0), arm=(34, -10, 88, 0), leg=(16, 0, 30, 0))),
        (28, "s", dict(spine=(38, 0, 6), leg=(30, 0, 62, 0), yaw=16, tremble=3)),
        (40, "in", dict(kneel, leg=(30, 0, 112, 40), spine=(46, 0, 0), tremble=0)),
        (58, "in", dict(roll=-86, spine=(50, 0, 0), neck=(26, 0, 0), leg=(82, 0, 108, 20), arm=(45, -8, 100, 0))), (72, "s", dict(spine=(56, 0, 0), leg=(88, 0, 116, 20)))],
    # Canal Lurker: a landed fish. Drops on its side, flops twice, each time weaker, and lies still.
    "lurker": [
        (8, "out", dict(neck=(-20, 0, 0), pitch=-10)), (22, "in", dict(pitch=0, roll=84, neck=(6, 0, 0))),
        (29, "out", dict(air=.2, spine=(24, 0, 0), neck=(22, 0, 0), roll=70)), (37, "in", dict(air=0, spine=(-12, 0, 0), neck=(-22, 0, 0), roll=88)),
        (44, "out", dict(air=.1, spine=(18, 0, 0), neck=(16, 0, 0), roll=78)), (51, "in", dict(air=0, spine=(-6, 0, 0), neck=(-14, 0, 0), roll=87)),
        (58, "s", dict(spine=(6, 0, 0), neck=(4, 0, 0))), (66, "s", dict(spine=(0, 0, 0), neck=(-4, 0, 0)))],
    # Strongbox Brute: the chest pulls it over backwards; it rocks on the box like a turtle, then goes limp.
    "strongbox": [
        (10, "out", dict(spine=(-16, 0, 0), arm=(30, 55, 20, 0), leg=(20, 0, 10, 0))), (18, "s", dict(spine=(-8, 0, 10), arm=(60, 60, 10, 0), legR=(-14, 0, 10, 0))),
        (36, "in", dict(pitch=-82, spine=(0, 0, 0), arm=(80, 30, 25, 0), leg=(70, 14, 50, 0), y=.12, legR=(0, 0, 0, 0))),
        (43, "s", dict(roll=13, twitch=24)), (51, "s", dict(roll=-11)), (59, "s", dict(roll=5, twitch=10)),
        (68, "in", dict(roll=0, twitch=0, arm=(20, 60, 10, 0), leg=(20, 20, 24, 0), neck=(0, 0, 18), drape_arm=1, drape_leg=.8))],
    # Dockfang Hound: whirls round after the wound, staggers and drops on its side.
    "dockfang": [
        (30, "s", dict(yaw=400, spine=(0, 0, 40), neck=(0, 0, 34), tail=(0, 0, 40), leg=(0, 0, 14, 0))),
        (40, "s", dict(yaw=430, spine=(0, 0, 6), neck=(20, 0, 0), roll=-10, tail=(20, 0, 0))),
        (56, "in", dict(yaw=440, roll=84, neck=(4, 0, -10), leg=(8, 0, 18, 0), drape_leg=.5, drape_neck=.9, drape_tail=1)), (60, "out", dict(roll=77)), (66, "s", dict(roll=85, twitch=8)), (80, "s", dict(twitch=0, drape_leg=.8))],
    # Tower Golem: collapses straight down into a heap of rubble, head and fists last.
    "golem": [
        (12, "out", dict(tremble=5, spine=(-6, 0, 0), arm=(10, 18, 10, 0))), (28, "s", dict(tremble=8, spine=(4, 0, 0))),
        (44, "in", dict(tremble=0, leg=(12, 24, 44, 20), pitch=16, spine=(20, 0, 0), arm=(20, 34, 10, 0), neck=(10, 0, 0))), (48, "out", dict(air=.035, arm=(35, 44, 10, 0))),
        (60, "in", dict(air=0, pitch=74, leg=(6, 26, 40, 20), spine=(24, 0, 0), neck=(6, 0, 0), arm=(50, 26, 10, 0), drape_arm=1)), (70, "s", dict(spine=(28, 5, 0)))],
    # Red Orc: blown clean off its feet, lands on its back and bounces.
    "orc": [
        (5, "in", dict(spine=(16, 0, 0), leg=(10, 0, 20, 0))), (24, "out", dict(air=.3, pitch=-56, spine=(22, 0, 0), arm=(70, 26, 0, 0), leg=(44, 8, 14, 0), neck=(18, 0, 0), y=.06)),
        (38, "in", dict(air=0, pitch=-90, spine=(0, 0, 0), arm=(80, 40, 0, 0), leg=(34, 10, 20, 0), neck=(-8, 0, 0), y=.12)),
        (45, "out", dict(air=.07, leg=(46, 12, 26, 0))), (53, "in", dict(air=0, leg=(8, 14, 10, 0), y=.15)), (60, "s", dict(arm=(30, 64, 0, 0), drape_arm=1, drape_leg=1, neck=(0, 0, -24)))],
    # Rift Imp: convulses in mid-air as the rift lets go, then drops like a stone onto its face.
    "demon": [
        (18, "out", dict(air=.2, spine=(-20, 0, 0), neck=(-20, 0, 0), leg=(-6, 0, 24, 20), tremble=5)), (38, "s", dict(air=.24, spine=(-26, 0, 8), tremble=13, yaw=-40)),
        (50, "in", dict(air=0, spine=(16, 0, 0), leg=(6, 0, 88, 30), tremble=0, neck=(10, 0, 0))), (64, "in", dict(pitch=78, yaw=-50, spine=(6, 0, 0), neck=(-6, 0, 0), leg=(-4, 0, 14, 30), drape_arm=.5, drape_leg=.9, y=-.1)), (68, "out", dict(air=.02)), (72, "in", dict(air=0))],
    # Eclipse Wraith: unwinds upward in a spiral and thins away to nothing.
    "wraith": [
        (12, "out", dict(spine=(18, 0, 0), arm=(20, 0, 40, 0), neck=(16, 0, 0))), (34, "s", dict(spine=(-22, 0, 0), neck=(-25, 0, 0), arm=(110, 26, 0, 0), air=.12, yaw=90, tremble=3)),
        (67, "in", dict(yaw=760, air=.62, arm=(165, 6, 0, 0), leg=(-10, -6, 20, 30), scale=.1, tremble=7))],
    # Starfall Drake: throws itself skyward, rolls over in the air and comes down on its flank like a falling star.
    "drake": [
        (9, "s", dict(pitch=9, neck=(16, 0, 0))), (24, "out", dict(pitch=-30, neck=(-30, 0, 0), air=.42)), (32, "s", dict(air=.46, roll=150, pitch=-16)),
        (50, "in", dict(air=0, roll=440, pitch=2, neck=(8, 0, 0))), (56, "out", dict(air=.045)), (62, "in", dict(air=0, drape_neck=1)), (70, "s", dict(neck=(14, 0, 0)))],
    # Rivetling: short-circuits. Jerks between poses, its body whirls round on its hips, and it tips over stiff as a board.
    "rivetling": [
        (4, "out", dict(neck=(0, 0, 50), arm=(60, 0, 40, 0), tremble=6)), (9, "s", dict(neck=(0, 0, 50))), (12, "out", dict(neck=(0, 25, -40), arm=(0, 60, 40, 0))), (18, "s", dict(neck=(0, 25, -40), yaw=0)),
        (40, "lin", dict(yaw=720, arm=(20, 78, 0, 0), neck=(0, 0, 0), tremble=9)), (46, "out", dict(yaw=745, tremble=2)),
        (62, "in", dict(roll=86, arm=(20, 64, 0, 0), tremble=0, leg=(0, 0, 0, 0))), (65, "out", dict(roll=79)), (69, "in", dict(roll=87)), (76, "s", dict(drape_arm=.9, neck=(0, 0, 20), tremble=4)), (82, "s", dict(tremble=0))],
    # Orrery Sentinel: its clockwork winds down. Turns ever slower, sinks to both knees and bows its head.
    "orrery": [
        (34, "out", dict(yaw=360, arm=(20, 58, 10, 0), spine=(-6, 0, 0))), (52, "in", dict(kneel, arm=(10, 12, 10, 0), spine=(10, 0, 0))), (56, "out", dict(spine=(4, 0, 0))),
        (68, "s", dict(spine=(26, 0, 0), neck=(34, 0, 0), arm=(12, 4, 14, 0))), (80, "s", dict(spine=(31, 0, 0), neck=(42, 0, 0)))],
    # Bilge Serpent: thrashes, then winds itself down round its own coil.
    "serpent": [
        (8, "out", dict(spine=(-40, 0, 0), neck=(-24, 0, 0))), (18, "s", dict(spine=(10, 70, 20), neck=(10, 0, 30))), (28, "s", dict(spine=(0, -75, -20), neck=(0, 0, -34))),
        (40, "s", dict(spine=(-30, 30, 0), neck=(-20, 0, 0), drape_neck=0)), (62, "in", dict(spine=(10, 96, 36), neck=(0, 10, 20), drape_neck=1)), (74, "s", dict(spine=(10, 104, 60)))],
    # Anchorback Crab: its own anchor tips it over; it lies against the shaft with its legs folding in.
    "anchorback": [
        (9, "out", dict(roll=-9, arm=(20, 0, 10, 0))), (18, "s", dict(roll=13)), (27, "s", dict(roll=-16, arm=(30, 0, 0, 0))),
        (46, "in", dict(roll=104, leg=(0, 24, -10, 0), arm=(10, 0, 0, 0))), (50, "out", dict(roll=98, air=.02)), (54, "in", dict(roll=105, air=0, twitch=20)), (78, "s", dict(twitch=0, leg=(0, -18, 52, 0), arm=(-6, 0, 24, 0)))],
    # Tunnel Broodling: a puppet with its strings cut. Drops to a seat and folds over itself.
    "broodling": [
        (8, "out", dict(spine=(-24, 0, 0), arm=(20, 60, 0, 0), neck=(-20, 0, 0), feeler=(-20, 20, 0, 0))), (18, "s", dict(tremble=7)),
        (32, "in", dict(tremble=0, leg=(86, 22, 64, 0), spine=(8, 0, 0), arm=(0, 24, 0, 0), pitch=-8, blade=(0, 30, 0, 0))), (36, "out", dict(air=.04)), (40, "in", dict(air=0)),
        (58, "in", dict(spine=(70, 0, 0), neck=(30, 0, 0), arm=(50, 14, 10, 0), feeler=(50, 0, 30, 0), drape_arm=1, drape_leg=.6, drape_blade=.8)), (66, "s", dict(twitch=6)), (80, "s", dict(twitch=0))],
    # Hive Soldier: flips onto its back, legs pedalling, then curls up the way insects do.
    "hive-soldier": [
        (8, "in", dict(leg=(0, 0, 26, 0))), (20, "out", dict(air=.28, roll=80, leg=(0, 26, -14, 0))), (32, "in", dict(air=0, roll=180)), (37, "out", dict(air=.05, roll=186)), (42, "in", dict(air=0, roll=180, twitch=32)),
        (60, "s", dict(twitch=22, roll=174)), (78, "s", dict(twitch=0, roll=180, leg=(0, -34, 66, 0), tail=(16, 0, 0), neck=(16, 0, 0)))],
    # Spire Emberwing: tries to take off, one wing fails, and it corkscrews into the ground.
    "emberwing": [
        (7, "in", dict(leg=(30, 0, 60, 0), wing=(0, 26, 0, 0), spine=(14, 0, 0))), (18, "out", dict(leg=(0, 0, 20, 30), wing=(0, -34, 0, 0), air=.4, spine=(-8, 0, 0))),
        (28, "s", dict(air=.52, wing=(0, 20, 0, 0), wingR=(30, -50, -30, 0), roll=-24, yaw=-60, arm=(20, 40, 0, 0))),
        (50, "in", dict(air=0, yaw=-480, roll=-80, pitch=20, wing=(0, 0, 0, 0), wingR=(20, -20, 0, 0), spine=(8, 0, 0), leg=(16, 0, 34, 20), tail=(0, 0, 30))), (54, "out", dict(air=.04)), (60, "in", dict(air=0, drape_wing=.8, drape_tail=1, drape_arm=1, drape_leg=.6, neck=(0, 0, 16)))],
    # Rift Shardling: swells, bursts, and falls apart; the loose shards scatter round it.
    "shardling": [
        (16, "s", dict(air=.12, spine=(-20, 0, 0), neck=(-20, 0, 0), arm=(20, 70, 20, 0), tremble=7)), (26, "in", dict(spine=(26, 0, 0), arm=(30, 0, 80, 0), tremble=12, burst=0)),
        (36, "out", dict(spine=(-26, 0, 0), arm=(0, 90, 0, 0), burst=.34, tremble=0)), (56, "in", dict(air=0, crumble=1, burst=.42, pitch=-70, spine=(10, 0, 0), arm=(10, 70, 0, 0))), (66, "in", dict(pitch=-86, drape_arm=1, neck=(0, 0, 20)))],
    # Breach Maw: gags, heaves itself bolt upright, and hangs down over the edge of its rock.
    "breachmaw": [
        (8, "s", dict(spine=(30, 0, 0), neck=(20, 0, 0))), (15, "s", dict(spine=(-14, 0, 0), neck=(-24, 0, 0))), (22, "s", dict(spine=(32, 0, 0), neck=(24, 0, 0))),
        (36, "out", dict(spine=(-46, 0, 0), neck=(-46, 0, 0), tremble=9)), (62, "in", dict(spine=(74, 14, 18), neck=(46, 0, 0), tremble=0)), (67, "out", dict(spine=(66, 12, 18))), (74, "s", dict(spine=(76, 14, 18), neck=(52, 0, 0)))],
    # Starfall Whelp: sways, sits down, and curls up as if going to sleep.
    "whelp": [
        (10, "s", dict(spine=(0, 14, 0), neck=(0, 14, 0), wing=(0, -12, 0, 0))), (21, "s", dict(spine=(4, -16, 0), neck=(10, -14, 0))),
        (36, "in", dict(leg=(70, 16, 96, 0), spine=(14, 0, 0), neck=(20, 0, 0), wing=(0, -26, 0, 0), arm=(14, 6, 20, 0), tail=(0, 0, 40))),
        (60, "in", dict(roll=66, pitch=16, spine=(34, 0, 0), neck=(40, 0, 20), arm=(30, 0, 60, 0), leg=(78, 6, 112, 0), tail=(0, 0, 90), drape_neck=1, drape_tail=1, drape_wing=.7)), (72, "s", dict(neck=(52, 0, 26), spine=(38, 0, 0)))],
}
FACING = {"drake": -90.0}
# where a devoured body vanishes to: the bone that carries the point, the point in the resting model,
# and how gradually it goes: a low number eats it up bone by bone, a high one shrinks it nearly evenly
DEVOURED = {"boss-drake": ("Chest", np.array([-.01, -.45, .72]), 1.35), "boss-wolf": ("Head", np.array([.12, -.85, 1.33]), 2.6)}
