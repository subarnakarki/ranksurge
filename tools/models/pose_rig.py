#!/usr/bin/env python3
"""Pose a hunter's skeleton and write the result into the takes of its FBX.

Every hunter shipped with the same 13 library clips, whatever their build or
weapon. This module lets a clip be written once as a few key poses and solved
on each hunter's own skeleton: feet planted by leg IK, hands placed by arm IK,
the weapon's shaft pointed where the pose asks. author_clips.py holds the poses.

Coordinates: x to the model's left, y up, z forward. Only animation curves are
rewritten; mesh, skin and bind pose stay byte for byte. Needs numpy.
"""

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F  # noqa: E402

TICKS = 46186158000  # FBX time units per second
FPS = 30
SPINE = ("Spine", "Spine1", "Spine2")


def unit(v):
    v = np.asarray(v, float)
    return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)


def frame(a, b):
    """Right-handed axes: first along a, second towards b."""
    a = unit(a)
    b = unit(b - a * (a @ b))
    return np.stack([a, b, np.cross(a, b)], 1)


def rot(axis, deg):
    a, t = unit(axis), np.radians(deg)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K


def ypr(yaw, pitch, roll):
    """yaw + turns to the model's left, pitch + leans forward, roll + leans to its left."""
    return rot([0, 1, 0], yaw) @ rot([1, 0, 0], pitch) @ rot([0, 0, -1], roll)


def euler(R):
    """FBX XYZ order (R = Rz Ry Rx), degrees."""
    y = np.arcsin(np.clip(-R[2, 0], -1, 1))
    return np.degrees([np.arctan2(R[2, 1], R[2, 2]), y, np.arctan2(R[1, 0], R[0, 0])])


def from_euler(e):
    x, y, z = e
    return rot([0, 0, 1], z) @ rot([0, 1, 0], y) @ rot([1, 0, 0], x)


class Rig:
    def __init__(self, fbx):
        self.f = fbx
        root = {r.name: r for r in fbx.roots}
        self.obj = root["Objects"].children
        self.takes = root["Takes"].children
        ids, self.node = {}, {}
        for o in self.obj:
            if o.name == "Model" and F.props(o)[2] == b"LimbNode":
                n = F.label(F.props(o)[1])
                ids[F.props(o)[0]] = n
                self.node[n] = o
        self.parent = {n: None for n in self.node}
        by_id = {F.props(o)[0]: o for o in self.obj if o.name.startswith("Animation")}
        layer_of, node_of, curves = {}, {}, {}
        for c in root["Connections"].children:
            p = F.props(c)
            a, b = p[1], p[2]
            if a in ids and b in ids:
                self.parent[ids[a]] = ids[b]
            elif a in by_id and b in by_id:
                k = by_id[a].name
                if k == "AnimationLayer":
                    layer_of[a] = b
                elif k == "AnimationCurveNode":
                    node_of.setdefault(a, {})["layer"] = b
                elif k == "AnimationCurve":
                    curves.setdefault(b, {})[p[3][-1:].decode()] = by_id[a]
            elif a in by_id and b in ids:
                node_of.setdefault(a, {})["bone"] = ids[b]
                node_of[a]["prop"] = p[3].decode()[4:5]  # Lcl T/R/S
        self.stack = {F.label(F.props(o)[1]).split("|")[-1]: o for o in self.obj if o.name == "AnimationStack"}
        name_of = {F.props(o)[0]: n for n, o in self.stack.items()}
        self.curve = {}
        for nid, d in node_of.items():
            if "bone" in d and "layer" in d and nid in curves:
                self.curve.setdefault(name_of[layer_of[d["layer"]]], {})[d["bone"], d["prop"]] = curves[nid]
        # bind pose, every bone
        G = {}
        for o in self.obj:
            if o.name == "Pose":
                for q in o.children:
                    if q.name == "PoseNode":
                        i = F.props(F.kid(q, "Node"))[0]
                        if i in ids:
                            G[ids[i]] = F.props(F.kid(q, "Matrix"))[0].reshape(4, 4).T
        for n, j in ((b, i) for i, b in enumerate(fbx.bones)):
            G[n] = fbx.link[j].T
        self.unit = np.linalg.norm(G["Hips"][:3, 0])
        self.order = []
        while len(self.order) < len(self.node):
            for n in self.node:
                if n not in self.order and (self.parent[n] is None or self.parent[n] in self.order):
                    self.order.append(n)
        self.R0 = {n: G[n][:3, :3] / np.linalg.norm(G[n][:3, :3], axis=0) for n in G}
        self.p0 = {n: G[n][:3, 3] for n in G}
        P = fbx.world()[0]
        used = np.unique(fbx.vi)
        self.floor = P[used, 1].min()
        self.H = np.ptp(P[used, 1])
        self.P = P
        # the armature above the hips: take its frame from the hips' bind matrix
        self.A = self._armature()
        self.lcl_t = {n: self._lcl(n, "T") for n in self.node}
        self.off = {n: self.R0[self.parent[n]].T @ (self.p0[n] - self.p0[self.parent[n]])
                    for n in self.node if self.parent[n]}
        self.legs = {s: (self._d(s + "UpLeg", s + "Leg"), self._d(s + "Leg", s + "Foot")) for s in ("Left", "Right")}
        self.arms = {s: (self._d(s + "Arm", s + "ForeArm"), self._d(s + "ForeArm", s + "Hand")) for s in ("Left", "Right")}
        self.leg = np.mean([sum(v) for v in self.legs.values()])
        self.arm = np.mean([sum(v) for v in self.arms.values()])
        self.shaft = {}
        self.face = set()

    def _d(self, a, b):
        return float(np.linalg.norm(self.p0[a] - self.p0[b]))

    def _lcl(self, n, k):
        name = {"T": b"Lcl Translation", "R": b"Lcl Rotation"}[k]
        for q in F.kid(self.node[n], "Properties70").children:
            x = F.props(q)
            if x[0] == name:
                return np.array(x[4:7], float)
        return np.zeros(3)

    def _armature(self):
        for o in self.obj:
            if o.name == "Model" and F.props(o)[2] == b"Null":
                d = {F.props(q)[0]: F.props(q)[4:7] for q in F.kid(o, "Properties70").children}
                s = float(d.get(b"Lcl Scaling", [1.0])[0])
                return from_euler(d.get(b"Lcl Rotation", [0, 0, 0])), s, np.array(d.get(b"Lcl Translation", [0, 0, 0]), float)
        return np.eye(3), 1.0, np.zeros(3)

    # ------------------------------------------------------------ grips --
    def hand_axes(self, side):
        """Finger, thumb and palm directions of a hand in the bind pose.

        The rest pose is an A-pose: fingers run on from the forearm, thumbs
        face forward and palms face the body.
        """
        h = self.p0[side + "Hand"]
        end = self.p0.get(side + "MiddleDistalEnd", self.p0.get(side + "HandMiddle4"))
        fing = unit(end - h) if end is not None else self.R0[side + "Hand"][:, 1]
        thumb = unit(np.array([0, 0, 1.0]) - fing * fing[2])
        palm = np.cross(fing, thumb) * (1 if side == "Left" else -1)
        return fing, thumb, palm

    # ------------------------------------------------------------- solve --
    def solve(self, k):
        """Global rotations and positions for one pose (see author_clips.POSE)."""
        R, p = {}, {}
        L = self.leg
        hipR = ypr(*k["hipr"])
        R["Hips"] = hipR @ self.R0["Hips"]
        base = 0.5 * (self.p0["LeftUpLeg"] + self.p0["RightUpLeg"])
        ankle = 0.5 * (self.p0["LeftFoot"][1] + self.p0["RightFoot"][1])
        stand = ankle + L * 0.985
        centre = np.array([0, stand, 0]) + np.array(k["hip"]) * L
        p["Hips"] = centre + hipR @ (self.p0["Hips"] - base)
        sp = np.array(k["spine"], float)
        # the bind torso already leans a little; author from upright
        lean = self.p0["Neck"] - self.p0["Spine"]
        lean = np.degrees(np.arctan2(lean[2], lean[1]))
        acc = hipR
        share = (0.3, 0.35, 0.35)
        for n, s in zip(SPINE, share):
            acc = acc @ ypr(sp[0] * s, (sp[1] - 0.6 * lean) * s, sp[2] * s)
            R[n] = acc @ self.R0[n]
        chest = acc
        hd = ypr(*k["head"])
        half = _slerp(chest, hd, 0.45)
        R["Neck"] = half @ self.R0["Neck"]
        R["Head"] = hd @ self.R0["Head"]
        self._place(R, p, ("Spine", "Spine1", "Spine2", "Neck", "Head"))
        for s, sg in (("Left", 1.0), ("Right", -1.0)):
            q = k[s]
            # leg
            up, lo, ft, toe = s + "UpLeg", s + "Leg", s + "Foot", s + "ToeBase"
            p[up] = p["Hips"] + R["Hips"] @ self.off[up]
            x, z, yaw, lift, pit = q["foot"]
            ank = np.array([sg * x * L, self.p0[ft][1] + lift * L, z * L])
            toe0 = self.p0[toe] - self.p0[ft]
            y0 = np.degrees(np.arctan2(toe0[0], toe0[2]))
            Rf = rot([0, 1, 0], sg * yaw - y0)
            Rf = rot(rot([0, 1, 0], sg * yaw) @ np.array([1.0, 0, 0]), pit) @ Rf
            R[ft] = Rf @ self.R0[ft]
            if toe in self.R0:
                R[toe] = rot(rot([0, 1, 0], sg * yaw) @ np.array([1.0, 0, 0]), -max(pit, 0) * 0.8) @ Rf @ self.R0[toe]
            if pit > 0:  # heel up: pivot on the ball of the foot
                ball = self.p0[toe] - self.p0[ft]
                flat = rot([0, 1, 0], sg * yaw - y0) @ ball
                ank = ank + flat - Rf @ ball
            kn = rot([0, 1, 0], sg * (yaw * 0.75 + q["knee"])) @ np.array([0, 0.0, 1.0])
            self._limb(R, p, up, lo, ft, ank, kn, np.array([0, 0, 1.0]))
            # arm
            sh, ar, fo, ha = s + "Shoulder", s + "Arm", s + "ForeArm", s + "Hand"
            y, fwd = q["clav"]
            cl = chest @ rot([0, 0, 1], sg * y) @ rot([0, 1, 0], -sg * fwd)
            R[sh] = cl @ self.R0[sh]
            p[sh] = p["Spine2"] + R["Spine2"] @ self.off[sh]
            p[ar] = p[sh] + R[sh] @ self.off[ar]
            q["_chest"], q["_sg"] = chest, sg
        for s in k["order"]:
            q, ar, fo, ha = k[s], s + "Arm", s + "ForeArm", s + "Hand"
            sg = q["_sg"]
            m = np.array([sg, 1, 1.0])
            space = chest if q["space"] == "c" else ypr(k["hipr"][0], 0, 0)
            tgt = p[ar] + space @ (np.array(q["hand"]) * m) * self.arm
            if q["on"] > 0:  # second hand on the first hand's shaft
                o = "Left" if s == "Right" else "Right"
                g = p[o + "Hand"] + R[o + "Hand"] @ self.grip(o)[0]
                d = R[o + "Hand"] @ self.shaft[o]
                want = g + d * q["at"] * self.arm
                tgt = tgt * (1 - q["on"]) + want * q["on"]
            pole = space @ (np.array(q["elbow"]) * m)
            self._limb(R, p, ar, fo, ha, tgt, pole, np.array([0.25 * sg, 0, -1.0]))
            shaft = None
            if q["on"] > 0.5:
                shaft = R[("Left" if s == "Right" else "Right") + "Hand"] @ self.shaft["Left" if s == "Right" else "Right"]
                own = self.R0[ha].T @ self.hand_axes(s)[1]
                if q["on"] > 0.5 and (R[ha] @ own) @ shaft < 0:
                    shaft = -shaft
            elif q["aim"] is not None:
                shaft = space @ (np.array(q["aim"]) * m)
                own = self.shaft.get(s, self.R0[ha].T @ self.hand_axes(s)[1])
            if shaft is not None and np.linalg.norm(shaft) > 1e-3:
                self._wrist(R, s, own, unit(shaft), q["roll"])
                if q["on"] > 0:  # palm, not wrist, on the shaft
                    g2 = R[ha] @ self.grip(s)[0]
                    self._limb(R, p, ar, fo, ha, tgt - g2 * q["on"], pole, np.array([0.25 * sg, 0, -1.0]))
                    self._wrist(R, s, own, unit(shaft), q["roll"])
        for n in self.order:
            if n not in R:
                q = self.parent[n]
                R[n] = R[q] @ self.R0[q].T @ self.R0[n]
            if n not in p:
                q = self.parent[n]
                p[n] = p[q] + R[q] @ self.off[n]
        return R, p

    def grip(self, side):
        """Palm centre in the hand bone's frame, and the shaft direction there."""
        f, t, pa = self.hand_axes(side)
        R = self.R0[side + "Hand"]
        return R.T @ (f * 0.045 * self.H + pa * 0.014 * self.H), self.shaft.get(side, R.T @ t)

    def _wrist(self, R, s, own, shaft, roll):
        """Turn the hand so its own shaft axis meets the target; the forearm takes half the twist."""
        ha, fo = s + "Hand", s + "ForeArm"
        if s in self.face:  # a shield only turns about the forearm it is strapped to
            ax = unit(R["_f" + s])
            n = R[ha] @ own
            n, w = unit(n - ax * (n @ ax)), unit(shaft - ax * (shaft @ ax))
            T = rot(ax, np.degrees(np.arctan2(np.cross(n, w) @ ax, n @ w)))
            R[fo], R[ha] = T @ R[fo], T @ R[ha]
            return
        fing = self.R0[ha].T @ self.hand_axes(s)[0]
        along = R["_f" + s]
        if abs(unit(along) @ shaft) > 0.97:
            along = along + 0.3 * R[ha] @ fing
        if abs(unit(own) @ fing) > 0.9:  # a gun runs on from the fingers: keep its top up
            up = [0, 1, 0] if abs(shaft[1]) < 0.9 else along
            T = frame(shaft, up) @ frame(own, self.R0[ha].T @ self.hand_axes(s)[1]).T
        else:
            T = frame(shaft, along) @ frame(own, fing).T
        T = rot(shaft, roll) @ T
        # the forearm rolls to meet the hand; what is left is wrist bend, about 75 degrees
        # at most. Past that the weapon gives way, not the wrist.
        ax = unit(R["_f" + s])
        rest = R[fo] @ self.R0[fo].T @ self.R0[ha]
        d = T @ rest.T
        # twist part of d about the forearm
        a, ang = _axis(d)
        tw = np.degrees(2 * np.arctan2(np.sin(np.radians(ang) / 2) * (a @ ax), np.cos(np.radians(ang) / 2)))
        tw = np.clip((tw + 180) % 360 - 180, -130, 130)
        T = _limit(rot(ax, tw) @ rest, T, 78)
        R[fo] = rot(ax, tw * 0.5) @ R[fo]
        R[ha] = T

    def _place(self, R, p, names):
        for n in names:
            q = self.parent[n]
            p[n] = p[q] + R[q] @ self.off[n]

    def _limb(self, R, p, a, b, c, tgt, pole, pole0):
        la, lb = self._d(a, b), self._d(b, c)
        d = tgt - p[a]
        n = np.linalg.norm(d)
        r = np.clip(n, abs(la - lb) * 1.05 + 1e-6, (la + lb) * 0.995)
        u = unit(d)
        pv = pole - u * (u @ pole)
        if np.linalg.norm(pv) < 1e-4:
            pv = pole0 - u * (u @ pole0)
        pv = unit(pv)
        x = (la * la - lb * lb + r * r) / (2 * r)
        h = np.sqrt(max(la * la - x * x, 0))
        p[b] = p[a] + u * x + pv * h
        p[c] = p[a] + u * r
        for m, q, e in ((a, b, p[b] - p[a]), (b, c, p[c] - p[b])):
            r0 = self.p0[q] - self.p0[m]
            R[m] = frame(e, pv) @ frame(r0, pole0).T @ self.R0[m]
        if c.endswith("Hand"):
            R[c] = R[b] @ self.R0[b].T @ self.R0[c]
            R["_f" + c[:-4]] = p[c] - p[b]

    # ------------------------------------------------------------- write --
    def write(self, take, poses):
        """Replace one take with a list of poses at 30 fps."""
        n = len(poses)
        t = (np.arange(n) * TICKS // FPS).astype(np.int64)
        RA, sA, tA = self.A
        E = {b: np.zeros((n, 3)) for b in self.order}
        T = np.zeros((n, 3))
        for i, k in enumerate(poses):
            R, p = self.solve(k)
            for b in self.order:
                q = self.parent[b]
                loc = (R[q] if q else RA).T @ R[b]
                e = euler(loc)
                if i:
                    alt = np.array([e[0] + 180, 180 - e[1], e[2] + 180])
                    c = [x + 360 * np.round((E[b][i - 1] - x) / 360) for x in (e, alt)]
                    e = min(c, key=lambda v: np.abs(v - E[b][i - 1]).max())
                E[b][i] = e
            T[i] = RA.T @ (p["Hips"] - tA) / sA
        for (b, k), cs in self.curve[take].items():
            if k == "T":
                v = T if b == "Hips" else np.repeat(self.lcl_t[b][None], 2, 0)
            elif k == "R":
                v = E[b]
            else:
                v = np.ones((2, 3))
            tt = t if len(v) == n else t[[0, -1]]
            for j, ax in enumerate("XYZ"):
                if ax in cs:
                    F.set_array(F.kid(cs[ax], "KeyTime"), tt)
                    F.set_array(F.kid(cs[ax], "KeyValueFloat"), v[:, j].astype(np.float32))
                    F.set_array(F.kid(cs[ax], "KeyAttrRefCount"), np.array([len(tt)], np.int32))
        self._length(take, int(t[-1]))

    def frames(self, take):
        """Length of a take in frames, from its longest curve."""
        last = max(F.props(F.kid(c, "KeyTime"))[0][-1] for cs in self.curve[take].values() for c in cs.values())
        return int(round(last * FPS / TICKS)) + 1

    def _length(self, take, stop):
        raw = F.props(self.stack[take])[1].split(b"\x00")[0]
        for q in F.kid(self.stack[take], "Properties70").children:
            if F.props(q)[0] in (b"LocalStop", b"ReferenceStop"):
                q.props_raw = q.props_raw[:-8] + np.int64(stop).tobytes()
        for o in self.takes:
            if o.name == "Take" and F.props(o)[0] == raw:
                for c in o.children:
                    if c.name in ("LocalTime", "ReferenceTime"):
                        c.props_raw = c.props_raw[:-8] + np.int64(stop).tobytes()


def _axis(R):
    t = np.arccos(np.clip((np.trace(R) - 1) / 2, -1, 1))
    a = np.array([R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]])
    return (unit(a) if np.linalg.norm(a) > 1e-9 else np.array([1.0, 0, 0])), np.degrees(t)


def _slerp(A, B, t):
    a, d = _axis(B @ A.T)
    return rot(a, d * t) @ A


def _limit(A, B, most):
    a, d = _axis(B @ A.T)
    return B if d <= most else rot(a, most) @ A
