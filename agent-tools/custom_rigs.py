"""Joint positions, weight rules and clips for the creatures Meshy's rigger refused (plans/2026-12-22-custom-rigged-monsters.md).

Library used by rig_custom_monster.py. Positions are in the source GLB's own units (about 1.9 tall, centred on the origin).
To add a creature: subclass Creature, give it a rig, weight rules and a pose, and list it in CREATURES.
"""
import numpy as np
from creature_rig import Rig, Pose, X, Y, Z, axis_rot, keys

pi2 = 2 * np.pi
LENGTH = dict(Idle=90, Idle1=75, Idle2=105, CombatIdle=45, Attack=60, DoubleCombo=75, TripleCombo=105, Skill1=60, Skill2=75,
              HitReaction=36, Dead=70, Victory=120, Walking=36, Running=22, RegularJump=45)
LOOPS = ("Idle", "Idle1", "Idle2", "CombatIdle", "Walking", "Running")
# (start, impact, end, power, side). First impacts are MonsterModels.ImpactDelay at 30 fps: 32, 19 and 23.
STRIKES = dict(Attack=[(0, 32, 58, 1, 1)], DoubleCombo=[(0, 19, 34, .9, -1), (34, 50, 73, 1, 1)],
               TripleCombo=[(0, 23, 36, .85, 1), (36, 50, 62, .9, -1), (62, 82, 103, 1.2, 0)],
               Skill1=[(0, 28, 58, 1.15, 0)], Skill2=[(0, 20, 38, 1, 1), (38, 54, 73, 1.05, -1)])


class Drive:
    """What a clip asks of the body at one frame, as numbers that are all 0 at rest."""

    def __init__(self, clip, f):
        n = LENGTH[clip]
        self.clip, self.f, self.n, self.phase = clip, f, n, pi2 * f / n
        loop = clip in LOOPS
        self.breath = dict(Idle=1, Idle1=1.25, Idle2=.8, CombatIdle=.8).get(clip, 0)
        self.look = dict(Idle1=1, Idle2=-.6).get(clip, 0) * np.sin(self.phase)
        self.combat = float(clip == "CombatIdle")
        self.walk = dict(Walking=1.0, Running=1.6).get(clip, 0)
        self.wind = self.hit = self.side = 0.0
        self.last = 0
        for i, (a, h, b, p, s) in enumerate(STRIKES.get(clip, [])):
            if a <= f <= b:
                m = a + (h - a) * .55
                self.wind = p * keys(f, [(a, 0), (m, 1), (h, 0)])
                self.hit = p * keys(f, [(m, 0), (h, 1), (h + 3, 1), (b, 0)])
                self.side, self.last = s, i
        self.flinch = keys(f, [(0, 0), (5, 1), (14, .4), (32, 0)]) if clip == "HitReaction" else 0
        self.dead = keys(f, [(8, 0), (40, 1)]) if clip == "Dead" else 0
        self.reel = keys(f, [(0, 0), (8, 1), (30, 0)]) if clip == "Dead" else 0
        self.cheer = keys(f, [(0, 0), (22, 1), (95, 1), (118, 0)]) if clip == "Victory" else 0
        self.shake = self.cheer * np.sin(pi2 * f / 24)
        self.crouch = keys(f, [(0, 0), (10, 1), (17, 0), (29, 0), (34, .8), (44, 0)]) if clip == "RegularJump" else 0
        self.air = keys(f, [(12, 0), (22, 1), (32, 0)]) if clip == "RegularJump" else 0

    def wave(self, lag=0.0, times=1):
        if self.clip not in LOOPS:
            return 0.0
        # Idle starts from the plain stance, so every one-shot can begin and end on its first frame
        return np.sin(times * self.phase - lag) + (np.sin(lag) if self.clip == "Idle" else 0)

    def flap(self, lag=0.0, period=24):
        return np.sin(pi2 * self.f / period - lag)


class Creature:
    floats = False
    smooth, soft, rigid, radius = 14, (), (), {}

    def only(self):
        return {}

    def frame(self, clip, f):
        P = Pose(self.rig)
        self.pose(P, Drive(clip, f))
        return P.solve()


def mirrored(pts):
    return [(-x, y, z) for x, y, z in pts]


# ------------------------------------------------------------------------------------------------------- worms
class Serpent(Creature):
    height = 1.9
    smooth = 45

    def __init__(self):
        r = self.rig = Rig()
        r.bone("Root", None, (0, 0, -.95), (0, .2, -.95))
        r.bone("Hips", "Root", (.08, .12, -.72), (-.12, -.1, -.6))
        pts = [(-.12, -.1, -.6), (-.16, -.16, -.4), (-.14, -.12, -.2), (-.05, .0, .0), (.04, .17, .18), (.1, .28, .38),
               (.1, .27, .58), (.07, .17, .74), (.03, .03, .78), (0, -.1, .74)]
        self.spine = ["Spine%d" % i for i in range(1, 9)] + ["Neck"]
        r.chain(self.spine, "Hips", pts)
        r.bone("Head", "Neck", (0, -.1, .74), (0, -.44, .7))
        r.bone("Jaw", "Head", (0, -.13, .66), (0, -.42, .62))
        r.chain(["Tail1", "Tail2"], "Hips", [(.12, .2, -.75), (.27, .34, -.55), (.02, .28, -.32)])
        r.bone("TailTip", "Root", (-.13, -.376, -.55), (-.13, -.376, -.89))
        self.radius = {"Hips": .12, "Jaw": -.015}
        self.rigid = ("TailTip",)       # the generated tail ends in a closed hoop resting on the ground; it stays put

    def only(self):
        ring = lambda V: (V[:, 1] < -.318) & (V[:, 2] < -.45)
        d = {n: (lambda V: ~ring(V)) for n in self.rig.names}
        d["TailTip"] = ring
        d["Jaw"] = lambda V: (V[:, 1] < -.13) & (V[:, 2] < .655 + .1 * (V[:, 1] + .45)) & (V[:, 2] > .5)
        # the raised neck and the coil behind it are close in space: keep each on its own side
        coil = lambda V: (V[:, 2] < -.2) & (V[:, 0] + .8 * V[:, 1] > .06 - .4 * (V[:, 2] + .5))
        for n in ("Tail1", "Tail2"):
            d[n] = lambda V: coil(V) & ~ring(V)
        for n in self.spine:
            d[n] = lambda V: ~ring(V) & ~(coil(V) & (V[:, 2] < -.25))
        return d

    def pose(self, P, d):
        br = d.breath
        spit = d.clip in ("DoubleCombo", "Skill1")
        for i, b in enumerate(self.spine):
            low, high = i < 4, i >= 5
            P.rot(b, Y, (1.3 * br + 5.5 * d.walk) * d.wave(.75 * i) * (1 if i else .5) + 2.5 * d.shake * np.cos(.8 * i))
            P.rot(b, X, 1.0 * br * d.wave(.5 * i + 1))
            P.rot(b, X, (-8 if low else 6) * d.wind + (15 if low else -9 if high else 0) * d.hit * (.7 if spit else 1))
            P.rot(b, Z, 2.2 * d.look + 3 * d.side * (d.wind - d.hit))
            P.rot(b, X, (3 if low else -4) * d.combat - 6 * d.flinch - 5 * d.reel + (-2 if low else -4) * d.cheer)
            P.rot(b, X, 5 * d.crouch * (1 if low else -1) - 4 * d.air * (1 if i < 7 else 0))
            if d.dead:
                P.rot(b, Y, d.dead * [58, 42, 6, -4, -4, 0, 0, 0, 0][i])
        P.hold("Head", .75 * (1 - d.dead))
        P.rot("Head", X, -10 * d.wind - 4 * d.hit - 14 * d.cheer - 12 * d.flinch + 1.5 * br * d.wave())
        P.rot("Head", Z, 12 * d.look)
        P.rot("Jaw", X, 6 * d.wind + 24 * min(d.hit, 1) + 12 * d.flinch + 14 * d.cheer + 14 * d.dead)
        P.rot("Hips", Z, 2 * d.walk * d.wave())
        P.rot("Tail1", Z, 2 * (br + d.walk) * d.wave(1.5))
        P.rot("Tail2", Y, 3 * (br + d.walk) * d.wave(2.2) + 5 * d.shake)
        P.move("Root", (0, 0, .1 * d.air))


class Maw(Creature):
    height = 1.8
    smooth = 40
    rigid = ("Rock",)

    def __init__(self):
        r = self.rig = Rig()
        r.bone("Root", None, (0, 0, -.95), (0, .2, -.95))
        r.bone("Rock", "Root", (0, 0, -.9), (0, 0, -.5))
        r.bone("Hips", "Root", (-.05, .14, -.42), (.1, -.06, -.36))
        self.spine = ["Spine1", "Spine2", "Spine3", "Spine4", "Neck"]
        r.chain(self.spine, "Hips", [(.1, -.06, -.36), (.14, -.16, -.18), (.13, -.16, 0), (.07, -.08, .16), (.02, .02, .32), (.02, .06, .5)])
        r.bone("Head", "Neck", (.02, .06, .5), (.05, -.2, .67))
        r.bone("Jaw", "Head", (.05, -.14, .5), (.05, -.37, .42))
        r.bone("UpperJaw", "Head", (.05, -.14, .86), (.05, -.37, .92))
        self.radius = {"Hips": .1, "Head": .1, "Neck": .06}

    def only(self):
        d = {n: (lambda V: V[:, 2] > -.5) for n in self.rig.names}
        d["Rock"] = lambda V: V[:, 2] < -.44
        d["Jaw"] = lambda V: (V[:, 1] < -.2) & (V[:, 2] < .6)
        d["UpperJaw"] = lambda V: (V[:, 1] < -.2) & (V[:, 2] > .74)
        d["Hips"] = lambda V: (V[:, 2] > -.5) & (V[:, 2] < -.12)
        return d

    def pose(self, P, d):
        br = d.breath
        spit = d.clip in ("DoubleCombo", "Skill1")
        for i, b in enumerate(self.spine):
            low = i < 3
            P.rot(b, Y, (2.4 * br + 5.5 * d.walk) * d.wave(.7 * i) * (1 if i else .5) + 4 * d.shake * np.cos(.9 * i))
            P.rot(b, X, 1.6 * br * d.wave(.5 * i + 1) + 2.5 * d.walk * d.wave(.6 * i, 2))
            P.rot(b, X, (-8 if low else 5) * d.wind + (15 if low else -6) * d.hit * (.65 if spit else 1))
            P.rot(b, Z, 3 * d.look + 5 * d.side * (d.wind - d.hit))
            P.rot(b, X, (4 if low else -5) * d.combat - 8 * d.flinch - 6 * d.reel - 3 * d.cheer)
            P.rot(b, X, 6 * d.crouch * (1 if low else -1) - 5 * d.air)
            P.rot(b, X, d.dead * [30, 32, 28, 18, 6][i])
        P.hold("Head", .6 * (1 - d.dead))
        P.rot("Head", X, -14 * d.wind + 8 * d.hit - 24 * d.cheer - 10 * d.flinch + 2 * br * d.wave(2))
        P.rot("Head", Z, 14 * d.look)
        gape = 9 * d.wind - 17 * d.hit * (0 if spit else 1) + (12 * d.hit if spit else 0) + 1.5 * br * d.wave(0, 2) \
            - 6 * d.flinch + 7 * d.cheer + 2 * d.combat - 8 * d.dead
        P.rot("Jaw", X, gape)
        P.rot("UpperJaw", X, -gape)


# -------------------------------------------------------------------------------------------- many-legged walkers
class Walker(Creature):
    """legs: name -> (upper bone, lower bone, group 0/1). Planted feet, tripod or tetrapod gait."""
    stride, lift = .13, .1

    def step(self, P, d, legs, spread=0.0, sink=0.0):
        for n, (up, lo, grp) in legs.items():
            c = self.rig.tail[lo]
            off = np.zeros(3)
            if d.walk:
                t = ((d.f / d.n) + .5 * grp + (.06 if c[1] > .1 else 0)) % 1
                a = self.stride * (1.25 if d.walk > 1 else 1)
                if t < .55:
                    off[1] = -a + 2 * a * t / .55
                else:
                    u = (t - .55) / .45
                    off[1] = a * np.cos(np.pi * u)
                    off[2] = self.lift * np.sin(np.pi * u)
            out = np.array([np.sign(c[0]), .6 * np.sign(c[1] - .1), 0])
            off += out * (spread * d.dead + .03 * d.combat)
            off[2] += d.air * .22 + d.dead * sink
            P.plant(up, lo, None, off)


class Crab(Walker):
    height = 1.6
    smooth = 9
    rigid = ("Shell",)
    radius = {"Shell": .13}

    def __init__(self):
        r = self.rig = Rig()
        r.bone("Root", None, (0, 0, -.95), (0, .2, -.95))
        r.bone("Shell", "Root", (0, .15, -.5), (0, .15, -.2))
        legs = dict(L1=[(.33, -.03, -.57), (.63, -.13, -.5), (.65, -.13, -.93)], L2=[(.36, .08, -.54), (.66, .04, -.45), (.83, .02, -.88)],
                    L3=[(.33, .23, -.57), (.62, .33, -.52), (.62, .48, -.92)], L4=[(.27, .26, -.57), (.42, .37, -.62), (.37, .49, -.93)])
        self.legs = {}
        for s, flip in (("L", 1), ("R", -1)):
            for i in range(1, 5):
                k = "Leg%s%d" % (s, i)
                r.chain([k + "_Up", k + "_Low"], "Shell", [(flip * x, y, z) for x, y, z in legs["L%d" % i]])
                self.legs[k] = (k + "_Up", k + "_Low", (i + (flip < 0)) % 2)
        r.chain(["ClawL_Up", "ClawL_Low", "ClawL_Hand"], "Shell", [(.27, -.09, -.51), (.44, -.24, -.44), (.46, -.35, -.53), (.33, -.54, -.82)])
        r.bone("ClawL_Finger", "ClawL_Hand", (.33, -.47, -.67), (.23, -.57, -.76))
        r.chain(["ClawR_Up", "ClawR_Hand"], "Shell", [(-.27, -.09, -.5), (-.5, -.22, -.33), (-.6, -.17, -.02)])
        for k in ("ClawL_Up", "ClawL_Low"):
            self.radius[k] = .03
        self.radius["ClawR_Hand"] = .1

    def only(self):
        d = {}
        for n in self.rig.names:
            if n.startswith("Leg"):
                s = 1 if n[3] == "L" else -1
                d[n] = lambda V, s=s, up=n.endswith("Up"): (s * V[:, 0] > .3 - .03 * up) & (V[:, 2] < -.36)
        front = lambda V: V[:, 1] < -.03
        for n in ("ClawL_Up", "ClawL_Low"):
            d[n] = lambda V: (V[:, 0] > .24) & (V[:, 1] < -.08) & (V[:, 2] > -.62) & (V[:, 2] < -.3)
        for n in ("ClawL_Hand", "ClawL_Finger"):
            d[n] = lambda V: (V[:, 0] > .15) & (V[:, 1] < -.3) & (V[:, 2] < -.4)
        d["ClawR_Up"] = lambda V: (V[:, 0] < -.24) & (V[:, 1] < -.06) & (V[:, 2] < -.2)
        d["ClawR_Hand"] = lambda V: (V[:, 0] < -.36) & (V[:, 1] < .04) & (V[:, 2] > -.4) & (V[:, 2] < .06)
        return d

    def pose(self, P, d):
        br = d.breath
        right = d.side > 0 or (d.side == 0 and d.hit + d.wind > 0)
        left = d.side <= 0
        P.move("Shell", (.02 * d.walk * d.wave(), -.12 * d.hit + .06 * d.wind + .07 * d.flinch,
                         .012 * br * d.wave() + .012 * d.walk * d.wave(0, 2) - .03 * d.combat - .02 * d.wind - .03 * d.hit
                         - .2 * d.dead - .07 * d.crouch + .22 * d.air + .03 * d.cheer))
        P.rot("Shell", X, 9 * d.hit - 9 * d.wind - 9 * d.flinch - 6 * d.reel + .8 * br * d.wave(1) - 6 * d.cheer + 4 * d.dead)
        P.rot("Shell", Y, 2 * d.walk * d.wave(1) - 25 * d.dead + 2.5 * d.shake)
        P.rot("Shell", Z, -4 * d.side * d.hit + 2 * d.look)
        self.step(P, d, self.legs, .1, .02)
        w, h = d.wind, d.hit
        P.rot("ClawR_Up", X, right * (-22 * w + 38 * h) - 14 * d.cheer + 4 * d.dead + 1.5 * br * d.wave(.5))
        P.rot("ClawR_Hand", X, right * (-18 * w + 58 * h) + 3 * br * d.wave(1) - 10 * d.combat - 14 * d.shake + 14 * d.dead)
        P.rot("ClawR_Hand", Z, right * 14 * h)
        P.rot("ClawL_Up", X, left * (6 * w - 26 * h) - 6 * d.combat - 22 * d.cheer + 1.5 * br * d.wave(1))
        P.rot("ClawL_Low", X, left * (14 * w - 38 * h) - 34 * d.cheer - 8 * d.combat)
        P.rot("ClawL_Hand", X, left * (12 * w - 22 * h) - 14 * d.shake - 6 * d.cheer + 2 * br * d.wave(1.4))
        P.rot("ClawL_Finger", Z, -(left * (26 * w - 10 * h) + 8 * br * max(d.wave(2, 2), 0) + 16 * abs(d.shake) + 8 * d.combat))


class Hive(Walker):
    height = 1.3
    smooth = 8
    stride, lift = .12, .09
    radius = {"Abdomen1": .2, "Abdomen2": .1, "Chest": .13, "Hips": .1, "Head": .12}

    def __init__(self):
        r = self.rig = Rig()
        r.bone("Root", None, (0, 0, -.6), (0, .2, -.6))
        r.bone("Hips", "Root", (0, -.05, .06), (0, -.24, .1))
        r.bone("Chest", "Hips", (0, -.24, .1), (0, -.48, .16))
        r.bone("Head", "Chest", (0, -.5, .15), (0, -.84, .05))
        r.chain(["Abdomen1", "Abdomen2"], "Hips", [(0, .03, .05), (0, .48, .08), (0, .92, -.2)])
        self.legs = {}
        L = dict(F=[(.12, -.27, -.1), (.33, -.38, .02), (.39, -.46, -.29), (.47, -.6, -.58)],
                 M=[(.14, -.1, -.1), (.39, -.075, .02), (.54, -.095, -.3), (.64, -.1, -.58)],
                 B=[(.14, .03, -.12), (.36, .19, .01), (.45, .32, -.31), (.54, .53, -.58)])
        for s, f in (("L", 1), ("R", -1)):
            for i, row in enumerate("FMB"):
                k = "Leg%s%s" % (row, s)
                p = [(f * x, y, z) for x, y, z in L[row]]
                r.bone(k + "_Coxa", "Chest" if row == "F" else "Hips", p[0], p[1])
                r.chain([k + "_Up", k + "_Low"], k + "_Coxa", p[1:])
                self.legs[k] = (k + "_Up", k + "_Low", (i + (f < 0)) % 2)
        for s, f in (("L", 1), ("R", -1)):
            r.bone("Mandible" + s, "Head", (f * .06, -.8, -.03), (f * .03, -.87, -.13))
            r.chain(["Antenna%s1" % s, "Antenna%s2" % s], "Head", [(f * .1, -.82, .18), (f * .17, -.84, .33), (f * .32, -.94, .59)])

    def only(self):
        d = {}
        for n in self.rig.names:
            if n.startswith("Leg"):
                s = 1 if n[4] == "L" else -1
                coxa = n.endswith("Coxa")
                d[n] = lambda V, s=s, c=coxa: (s * V[:, 0] > (.1 if c else .28)) & ((V[:, 2] < -.02) | (s * V[:, 0] > .2)) & (V[:, 2] < .08)
            if n.startswith("Antenna"):
                s = 1 if n[7] == "L" else -1
                d[n] = lambda V, s=s: (V[:, 1] < -.79) & (V[:, 2] > .17) & (s * V[:, 0] > .05)
            if n.startswith("Mandible"):
                s = 1 if n[8] == "L" else -1
                d[n] = lambda V, s=s: (V[:, 1] < -.78) & (V[:, 2] < -.045) & (s * V[:, 0] > 0)
            if n.startswith("Abdomen"):
                d[n] = lambda V: V[:, 1] > .02
        return d

    def pose(self, P, d):
        br, w, h = d.breath, d.wind, d.hit
        spit = d.clip in ("DoubleCombo", "Skill1")
        P.move("Hips", (.015 * d.walk * d.wave(), .05 * w - .1 * h + .06 * d.flinch,
                        .012 * br * d.wave() + .01 * d.walk * d.wave(0, 2) - .03 * d.combat - .03 * w - .02 * h - .36 * d.dead
                        - .08 * d.crouch + .22 * d.air + .03 * d.cheer))
        P.rot("Hips", X, -7 * w + 6 * h - 6 * d.flinch - 8 * d.reel - 11 * d.cheer + .6 * br * d.wave(1))
        P.rot("Hips", Y, 1.5 * d.walk * d.wave(1) + 10 * d.dead)
        P.rot("Hips", Z, -5 * d.side * h)
        P.rot("Chest", X, -5 * w + 5 * h - 3 * d.cheer)
        P.rot("Head", X, -12 * w + (4 if spit else 14) * h - 8 * d.flinch - 9 * d.cheer + 2 * br * d.wave(1.5) + 10 * d.dead + 4 * d.combat)
        P.rot("Head", Z, 14 * d.look - 8 * d.side * h + 5 * d.shake)
        ab = 2 * br * d.wave(2) + 3 * d.walk * d.wave(1, 2) + 10 * w - 4 * h + 8 * d.flinch + 5 * d.combat + 12 * d.cheer
        P.rot("Abdomen1", X, ab * .6 + 4 * d.dead)
        P.rot("Abdomen2", X, ab * .6 - (12 * h if spit else 0) + 8 * d.dead)
        P.rot("Abdomen1", Z, 2.5 * d.walk * d.wave(.5) + 2 * d.shake)
        self.step(P, d, self.legs, .12)
        gape = 22 * w - 10 * h + 6 * br * max(d.wave(1, 3), 0) + 16 * abs(d.shake) + 12 * d.combat + 12 * d.flinch
        for s, f in (("L", 1), ("R", -1)):
            P.rot("Mandible" + s, Y, -f * gape)
            sway = 4 * (br + d.walk) * d.wave(.8 * f, 2)
            P.rot("Antenna%s1" % s, X, sway - 14 * w + 10 * h - 14 * d.flinch + 24 * d.dead)
            P.rot("Antenna%s2" % s, X, 1.3 * sway - 8 * w + 12 * h + 14 * d.dead)
            P.rot("Antenna%s1" % s, Y, f * (3 * br * d.wave(1.3 * f) + 6 * d.shake))


# ------------------------------------------------------------------------------------------------------- upright
class Upright(Creature):
    """Hips to head, two arms, and two legs when the creature has them. All angles are for the left side."""
    legs = True
    arm_down, elbow, hunch, sink = 16, 18, 0, .03
    stride, lift, bounce, twist = .17, .11, .02, 7
    death = 82
    spits = ()
    casts = False       # throws with both hands instead of spitting

    def body(self, spine, arm, leg=None):
        r = self.rig = Rig()
        g = self.ground
        r.bone("Root", None, (0, 0, g), (0, .2, g))
        names = ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"]
        r.chain(names, "Root", spine)
        for s, m in (("Left", lambda p: p), ("Right", mirrored)):
            if leg:
                r.chain([s + k for k in ("UpperLeg", "LowerLeg", "Foot", "Toes")], "Hips", m(leg))
            r.chain([s + k for k in ("Shoulder", "UpperArm", "LowerArm", "Hand")], "UpperChest", m(arm))
        return r

    def only(self):
        d = {}
        for s, f in (("Left", 1), ("Right", -1)):
            for k in ("UpperLeg", "LowerLeg", "Foot", "Toes", "Shoulder", "UpperArm", "LowerArm", "Hand"):
                d[s + k] = lambda V, f=f: f * V[:, 0] > .015
        return d

    def pose(self, P, d):
        br, w, h = d.breath, d.wind, d.hit
        spit = d.clip in self.spits
        slam = d.side == 0 and not spit
        run = d.walk > 1
        up = self.bounce * d.walk * (abs(np.sin(d.phase)) if self.bounce > .03 else -.5 * np.cos(2 * d.phase) - .5)
        off = np.array([.02 * d.walk * d.wave(), .05 * w - .1 * h + .07 * d.flinch,
                        -self.sink + up + .008 * br * d.wave() - .035 * d.combat - .05 * w - .04 * h - .12 * d.crouch + .28 * d.air
                        - .02 * d.flinch])
        P.move("Hips", off)
        P.move("Root", (0, .5 * d.dead, 0))
        P.rot("Root", X, self.death * d.dead - 6 * d.reel)
        lean = self.hunch - 8 * w + (6 if spit else 13) * h - 9 * d.flinch - 6 * d.reel + 5 * d.combat + (9 if run else 3) * (d.walk > 0) \
            + 10 * d.crouch - 7 * d.cheer
        P.rot("Hips", X, .25 * lean)
        P.rot("Hips", Z, 5 * d.walk * d.wave(np.pi / 2))
        for b, k in (("Spine", .3), ("Chest", .3), ("UpperChest", .15)):
            P.rot(b, X, k * lean + .7 * br * d.wave(.5))
            P.rot(b, Z, (0 if slam or spit else self.twist) * d.side * (w - 1.2 * h) - 2.5 * d.walk * d.wave(np.pi / 2) + 1.5 * d.look)
        P.rot("Neck", X, -.4 * lean + (-12 * w + 10 * h if spit else 0) - 6 * d.cheer)
        P.rot("Head", X, -.45 * lean + (-14 * w + 8 * h if spit else 0) - 10 * d.cheer + 1.2 * br * d.wave(1.2) - 25 * d.dead)
        P.rot("Head", Z, 16 * d.look + 4 * d.shake)
        for s, f in (("Left", 1), ("Right", -1)):
            swing = f * d.walk * 16 * d.wave(np.pi / 2)
            strikes = 1.0 if slam or (spit and self.casts) else float(d.side == f) if not spit else 0
            other = 0 if strikes else (.6 if spit else .35)
            P.rot(s + "UpperArm", Y, f * (self.arm_down + 1.5 * br * d.wave(.7) - 8 * d.combat - 14 * d.flinch - 30 * d.air
                                          - 46 * d.cheer - 8 * d.shake - 50 * d.dead))
            P.rot(s + "UpperArm", X, swing - 14 * d.combat - 105 * strikes * w - 48 * strikes * h + other * (18 * w + 26 * h)
                  + 18 * d.flinch + 20 * d.crouch)
            P.rot(s + "UpperArm", Z, f * (12 * strikes * w - 30 * strikes * h))
            P.rot(s + "LowerArm", X, -self.elbow * (1 - d.dead) - 16 * d.combat - 38 * strikes * w + 6 * strikes * h - 20 * d.cheer
                  - (22 if run else 6) * (d.walk > 0) - 14 * d.flinch - 1.5 * br * d.wave(1.2))
            P.rot(s + "Hand", X, -18 * strikes * w + 22 * strikes * h + 5 * br * d.wave(1.6))
            if self.legs:
                self.leg(P, d, s, f, off)
        self.extras(P, d)

    def leg(self, P, d, s, f, hips):
        o, pitch = np.zeros(3), 0.0
        if d.walk:
            t = (d.f / d.n + (.5 if f > 0 else 0)) % 1
            a = self.stride * (1.3 if d.walk > 1 else 1)
            stance = .5 if d.walk > 1 else .58
            if t < stance:
                o[1] = -a + 2 * a * t / stance
                pitch = 14 * max(0, t / stance - .75) * 4
            else:
                u = (t - stance) / (1 - stance)
                o[1] = a * np.cos(np.pi * u)
                o[2] = self.lift * (1.3 if d.walk > 1 else 1) * np.sin(np.pi * u)
                pitch = 14 * (1 - u) ** 2 + 26 * np.sin(np.pi * u) * (1 - u)
        o[2] += .26 * d.air
        pitch += 24 * d.air + 40 * d.dead
        o[1] += (.05 * f + 0) * d.combat - (.08 * d.hit if f > 0 else 0) * (d.side != 0)
        o[0] += .02 * f * d.combat
        o[2] += .03 * d.dead * (1 + f)
        # toe-off: the ankle rises as the heel does
        P.plant(s + "UpperLeg", s + "LowerLeg", s + "Foot", o + [0, 0, .0012 * abs(pitch)], pitch)
        P.rot(s + "Toes", X, -.7 * pitch * (1 - d.dead) * (1 - d.air))

    def extras(self, P, d):
        pass


class Broodling(Upright):
    height, ground = 1.3, -.945
    smooth = 9
    arm_down, elbow, hunch = 14, 26, 4
    radius = {"Hips": .1, "Spine": .1, "Chest": .13, "UpperChest": .12, "Head": .17, "Abdomen1": .13, "Abdomen2": .17, "Neck": .125}

    def __init__(self):
        r = self.body([(0, .05, -.06), (0, .02, .06), (0, .02, .2), (0, .04, .34), (0, .03, .47), (0, -.02, .56), (0, -.14, .82)],
                      [(.1, .03, .42), (.24, .01, .39), (.41, .01, .16), (.65, -.09, -.05), (.8, -.16, -.2)],
                      [(.17, .05, -.16), (.25, 0, -.44), (.28, .14, -.8), (.33, .0, -.9), (.37, -.12, -.93)])
        r.chain(["Abdomen1", "Abdomen2"], "Hips", [(0, .12, .03), (0, .33, -.08), (0, .36, -.5)])
        for s, f in (("Left", 1), ("Right", -1)):
            r.chain([s + "BladeUpper", s + "BladeLower", s + "Blade"], "Hips",
                    [(f * .2, .17, -.13), (f * .37, .21, -.17), (f * .47, .22, -.45), (f * .47, .22, -.84)])
            r.bone(s + "Stub", "Spine", (f * .2, .1, .06), (f * .38, .11, .12))
        r.chain(["LeftAntenna1", "LeftAntenna2"], "Head", [(.09, -.27, .76), (.26, -.29, .91), (.36, -.44, .56)])
        r.chain(["RightAntenna1", "RightAntenna2"], "Head", [(-.13, -.3, .74), (-.17, -.44, .89), (-.43, -.5, .57)])

    def only(self):
        d = super().only()
        for s, f in (("Left", 1), ("Right", -1)):
            blade = lambda V, f=f: (V[:, 1] > .13) & (V[:, 2] < -.02) & (f * V[:, 0] > .3 - .1 * (V[:, 2] > -.24))
            for k in ("BladeUpper", "BladeLower", "Blade"):
                d[s + k] = blade
            d[s + "Stub"] = lambda V, f=f: (f * V[:, 0] > .19) & (V[:, 1] > .045) & (V[:, 2] > .0) & (V[:, 2] < .22) & (f * V[:, 0] < .42)
            for k in ("UpperLeg", "LowerLeg", "Foot", "Toes"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > .05) & (V[:, 2] < -.05) & (V[:, 2] < .0) & (V[:, 1] < .24)
            for k in ("UpperArm", "LowerArm", "Hand"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > .2)
            for k in ("Antenna1", "Antenna2"):
                d[s + k] = lambda V, f=f: ((V[:, 2] > .74) & (V[:, 1] < -.24) & (f * V[:, 0] > .06)) | ((f * V[:, 0] > .28) & (V[:, 1] < -.25) & (V[:, 2] > .45))
        for k in ("Abdomen1", "Abdomen2"):
            d[k] = lambda V: (V[:, 1] > .13) & (V[:, 2] < .16) & (abs(V[:, 0]) < .27)
        return d

    def extras(self, P, d):
        ab = 1.5 * d.breath * d.wave(1.5) + 2.5 * d.walk * d.wave(1, 2) + 9 * d.wind - 7 * d.hit + 10 * d.flinch + 6 * d.combat
        P.rot("Abdomen1", X, ab)
        P.rot("Abdomen2", X, .7 * ab - 8 * d.dead)
        for s, f in (("Left", 1), ("Right", -1)):
            P.rot(s + "BladeUpper", Y, -f * (4 * d.combat + 14 * d.wind - 4 * d.hit + 12 * d.cheer + 8 * d.air + 1.5 * d.breath * d.wave(2)))
            P.rot(s + "BladeUpper", X, -8 * d.combat - 14 * d.hit + 4 * d.walk * f * d.wave() + 14 * d.dead)
            P.rot(s + "BladeLower", X, -10 * d.combat + 14 * d.wind - 38 * d.hit - 14 * d.cheer - 5 * d.shake + 3 * d.walk * f * d.wave(.6))
            P.rot(s + "Blade", X, -6 * d.combat + 8 * d.wind - 22 * d.hit)
            P.rot(s + "Antenna1", X, 3 * (d.breath + d.walk) * d.wave(.9 * f, 2) - 8 * d.wind + 9 * d.hit - 9 * d.flinch)
            P.rot(s + "Antenna2", X, 4 * (d.breath + d.walk) * d.wave(.9 * f + .7, 2) + 7 * d.hit)


class Winged(Upright):
    """Upright drake: adds two three-bone wings and a tail chain."""
    tail_flat, twist = 32, 3
    flutter = 1.0

    def wings(self, r, pts, tail):
        for s, m in (("Left", lambda p: p), ("Right", mirrored)):
            r.chain([s + "Wing%d" % i for i in (1, 2, 3)], "UpperChest", m(pts))
        self.tail = ["Tail%d" % i for i in range(1, len(tail))]
        r.chain(self.tail, "Hips", tail)

    def extras(self, P, d):
        fl = self.flutter
        if d.breath:
            amp = (5 + 6 * d.combat) * fl
            lag = lambda k: amp * d.wave(.8 * k, 2 if d.combat else 1)
        elif d.walk:
            lag = lambda k: 13 * fl * d.wave(.8 * k, 2)
        elif d.cheer:
            lag = lambda k: 20 * d.cheer * d.flap(.8 * k)
        else:
            lag = lambda k: 0.0
        for s, f in (("Left", 1), ("Right", -1)):
            up = 26 * d.wind - 27 * d.hit + 16 * d.flinch + 8 * d.cheer - 24 * d.air + 6 * d.combat - 16 * d.dead
            P.rot(s + "Wing1", Y, -f * (.7 * up + lag(0)))
            P.rot(s + "Wing2", Y, -f * (.35 * up + .8 * lag(1)))
            P.rot(s + "Wing3", Y, -f * (.4 * up + 1.1 * lag(2)))
            P.rot(s + "Wing1", Z, f * (10 * d.wind + 6 * d.hit + 8 * d.dead))
            P.rot(s + "Wing3", Z, f * (6 * d.wind + 4 * d.hit))
        for i, b in enumerate(self.tail):
            P.rot(b, Z, (1.6 * d.breath + 3 * d.walk) * d.wave(.6 * i + .5) + 2.5 * d.shake * np.cos(.6 * i) - 3 * d.side * d.hit)
            P.rot(b, X, 2.2 * d.wind - 1.2 * d.hit + 2 * d.flinch + 2 * d.air)
        # the tail trails on the floor whatever the body does, and lies flat behind a fallen body
        P.hold(self.tail[0], .8 + .2 * d.dead, axis_rot(X, self.tail_flat * d.dead))


class Emberwing(Winged):
    height, ground = 1.25, -.925
    smooth = 9
    arm_down, elbow, hunch, sink = 10, 22, 3, .03
    spits = ("DoubleCombo", "Skill1")
    radius = {"Hips": .1, "Spine": .12, "Chest": .13, "UpperChest": .1, "Neck": .08, "Head": .1, "LeftUpperLeg": .05, "RightUpperLeg": .05}
    soft = [(["%sWing%d" % (s, i) for s in ("Left", "Right") for i in (1, 2, 3)], 30)]

    def __init__(self):
        r = self.body([(0, -.33, -.3), (0, -.36, -.14), (0, -.37, .02), (0, -.36, .16), (0, -.32, .32), (0, -.32, .48), (0, -.45, .62)],
                      [(.07, -.3, .24), (.2, -.29, .16), (.38, -.24, .05), (.53, -.21, -.16), (.6, -.16, -.29)],
                      [(.11, -.34, -.38), (.18, -.36, -.55), (.18, -.25, -.71), (.2, -.36, -.87), (.25, -.45, -.91)])
        self.wings(r, [(.08, -.2, .26), (.26, -.1, .36), (.44, -.13, .77), (.9, .07, -.2)],
                   [(0, -.16, -.3), (-.02, .1, -.38), (-.13, .3, -.5), (-.36, .5, -.64), (-.68, .45, -.73), (-.75, .22, -.83),
                    (-.45, .03, -.83), (-.38, -.08, -.65), (-.66, .02, -.44)])

    def only(self):
        d = super().only()
        for s, f in (("Left", 1), ("Right", -1)):
            wing = lambda V, f=f: (f * V[:, 0] > .05) & (V[:, 1] > -.235 + .1 * (V[:, 2] < .1)) & (V[:, 2] > -.36) & \
                ((V[:, 2] > .2) | (f * V[:, 0] > .3)) | ((f * V[:, 0] > .22) & (V[:, 2] > .3))
            for i in (1, 2, 3):
                d[s + "Wing%d" % i] = wing
            for k in ("UpperArm", "LowerArm", "Hand"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > .13) & (V[:, 1] < -.1) & (V[:, 2] < .26)
            for k in ("UpperLeg", "LowerLeg", "Foot", "Toes"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > 0) & (V[:, 2] < -.3) & (V[:, 1] < -.12)
        for i, b in enumerate(self.tail):
            d[b] = lambda V, i=i: (V[:, 1] > (-.26 if i < 2 else -.2)) & (V[:, 2] < -.12) & ((V[:, 0] < .16) if i < 2 else (V[:, 0] < -.02)) & \
                ((V[:, 2] < -.36) | (V[:, 0] > -.3))
        return d

    def extras(self, P, d):
        super().extras(P, d)
        # Attack is a swoop: up on the wings during the wind-up, down on the target at impact
        if d.clip in ("Attack", "TripleCombo", "Skill2"):
            P.move("Root", (0, .05 * d.wind - .1 * d.hit, .24 * d.wind))
            P.rot("Hips", X, 10 * d.hit)


class Whelp(Winged):
    height, ground = 1.9, -.945
    smooth = 10
    arm_down, elbow, hunch, sink = 12, 26, 2, .04
    stride, lift, bounce, flutter = .14, .13, .07, 1.5
    spits = ("DoubleCombo", "Skill1")
    radius = {"Hips": .13, "Spine": .14, "Chest": .15, "UpperChest": .12, "Neck": .09, "Head": .1, "LeftUpperLeg": .06, "RightUpperLeg": .06}
    soft = [(["%sWing%d" % (s, i) for s in ("Left", "Right") for i in (1, 2, 3)], 30)]

    def __init__(self):
        r = self.body([(0, -.14, -.34), (0, -.2, -.17), (0, -.26, .0), (0, -.27, .17), (0, -.2, .36), (0, -.2, .58), (0, -.42, .7)],
                      [(.08, -.29, .2), (.21, -.31, .13), (.37, -.32, -.03), (.51, -.45, -.22), (.58, -.5, -.34)],
                      [(.12, -.11, -.42), (.18, -.14, -.57), (.17, -.04, -.74), (.17, -.12, -.88), (.21, -.22, -.92)])
        self.wings(r, [(.09, -.12, .2), (.26, .02, .32), (.42, .03, .7), (.88, .02, .27)],
                   [(0, .02, -.32), (-.01, .17, -.45), (-.02, .33, -.6), (-.08, .44, -.67), (-.24, .5, -.7), (-.39, .4, -.63), (-.42, .28, -.5)])

    def only(self):
        d = super().only()
        for s, f in (("Left", 1), ("Right", -1)):
            wing = lambda V, f=f: (f * V[:, 0] > .06) & (V[:, 1] > -.16) & (V[:, 2] > -.02) & ((V[:, 1] > -.09) | (f * V[:, 0] > .2)) & \
                ((f * V[:, 0] > .12) | (V[:, 1] > -.06))
            for i in (1, 2, 3):
                d[s + "Wing%d" % i] = wing
            for k in ("UpperArm", "LowerArm", "Hand"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > .14) & (V[:, 1] < -.15) & (V[:, 2] < .27)
            for k in ("UpperLeg", "LowerLeg", "Foot", "Toes"):
                d[s + k] = lambda V, f=f: (f * V[:, 0] > .02) & (V[:, 2] < -.32) & (V[:, 1] < .12)
        for i, b in enumerate(self.tail):
            d[b] = lambda V, i=i: (V[:, 1] > .0) & (V[:, 2] < -.1)
        return d


class Shardling(Upright):
    height, ground = 1.3, -.93
    floats, legs, casts = True, False, True
    smooth = 7
    arm_down, elbow, sink = 0, 22, -.05
    death = 84
    spits = ("Attack", "DoubleCombo", "Skill1")
    radius = {"Hips": .1, "Spine": .1, "Chest": .12, "UpperChest": .1, "Neck": .11, "Head": .13}

    def __init__(self):
        r = self.body([(0, 0, -.12), (0, 0, .02), (0, 0, .15), (0, .01, .27), (0, .01, .39), (0, -.03, .5), (0, -.05, .75)],
                      [(.08, .03, .28), (.21, .04, .24), (.31, .08, .04), (.4, .03, -.16), (.42, -.01, -.4)])
        self.skirt = []
        for i in range(8):
            a = pi2 * i / 8
            x, y = np.sin(a), np.cos(a)
            n = "Skirt%d" % (i + 1)
            r.chain([n, n + "Tip"], "Hips", [(.13 * x, .09 * y, -.16), (.16 * x, .11 * y, -.45), (.2 * x, .13 * y, -.76)])
            self.skirt.append((n, x, y, i))
        # the loose crystals, each on its own bone, found in the mesh as separate pieces
        self.shards = [(-.24, -.04, -.72), (-.005, .085, -.87), (-.005, -.025, -.87), (.32, -.005, -.62), (.11, -.06, -.74), (.1, .125, -.74),
                       (-.1, .13, -.74), (-.09, -.06, -.76)]
        for i, (x, y, z) in enumerate(self.shards):
            r.bone("Shard%d" % (i + 1), "Hips", (x, y, z + .05), (x, y, z - .05))
        self.rigid = tuple("Shard%d" % (i + 1) for i in range(8))

    def weigh(self, V, E):
        N = len(V)
        from scipy.sparse import coo_matrix
        from scipy.sparse.csgraph import connected_components
        _, c = connected_components(coo_matrix((np.ones(len(E)), (E[:, 0], E[:, 1])), shape=(N, N)))
        big = np.bincount(c).argmax()
        self.piece = np.full(N, -1)
        for k in np.unique(c):
            if k != big:
                q = c == k
                self.piece[q] = np.argmin([np.linalg.norm(V[q].mean(0) - np.array(s)) for s in self.shards])

    def only(self):
        d = super().only()
        for n in self.rig.names:
            old = d.get(n, lambda V: np.ones(len(V), bool))
            d[n] = lambda V, old=old: old(V) & (self.piece < 0)
        for s, f in (("Left", 1), ("Right", -1)):
            for k in ("UpperArm", "LowerArm", "Hand"):
                d[s + k] = lambda V, f=f: (self.piece < 0) & (f * V[:, 0] > np.where(V[:, 2] > -.1, .16, .28)) & (V[:, 2] < .36)
        for n, x, y, i in self.skirt:
            for t in ("", "Tip"):
                d[n + t] = lambda V: (self.piece < 0) & (V[:, 2] < -.14) & (abs(V[:, 0]) < .31)
        for i in range(8):
            d["Shard%d" % (i + 1)] = lambda V, i=i: self.piece == i
        return d

    def extras(self, P, d):
        P.move("Root", (0, 0, .018 * (d.breath + d.walk) * d.wave(-.4) - .018 * d.air + .05 * d.cheer + .02 * d.shake))
        for n, x, y, i in self.skirt:
            sway = 2.2 * d.breath * d.wave(.8 * i) + 3 * d.walk * d.wave(.8 * i, 2) + 4 * d.shake
            flare = 5 * d.wind + 4 * d.cheer + 6 * d.air - 3 * d.dead
            drag = 6 * d.walk - 5 * d.hit + 8 * d.flinch + 4 * d.wind
            for b, k in ((n, 1), (n + "Tip", 1.4)):
                P.rot(b, X, k * (drag * .8 + sway * .5 + flare * y))
                P.rot(b, Y, k * (-flare * x + sway * .5))
        for i, (x, y, z) in enumerate(self.shards):
            n = "Shard%d" % (i + 1)
            live = (d.breath + d.walk) * d.wave(1.1 * i)
            P.move(n, (x * .25 * (d.wind + d.cheer + d.air), .06 * d.walk + .05 * d.flinch + .04 * d.wind - .05 * d.hit,
                       .014 * live + .03 * d.wind + .012 * d.shake))
            P.rot(n, Z, 8 * live + 25 * d.wind * (-1) ** i)


CREATURES = {"serpent": Serpent, "anchorback": Crab, "broodling": Broodling, "hive-soldier": Hive, "emberwing": Emberwing,
             "shardling": Shardling, "breachmaw": Maw, "whelp": Whelp}
