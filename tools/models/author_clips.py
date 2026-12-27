#!/usr/bin/env python3
"""Write each hunter's own idles and attacks into their FBX.

  python author_clips.py <hunter> <in.fbx> <out.fbx> [only this clip]
  python author_clips.py --grips-cs        C# rows for HunterModels.Grips
  python author_clips.py --check           every hunter has an entry

A clip is a list of key poses at times in seconds (0 = the frame the hit
lands). pose_rig.py solves them on the hunter's own skeleton, so feet stay
planted and hands meet the weapon whatever the build.

Pose fields. hip: offset (left, up, forward) in leg lengths. hipr, spine, head:
yaw (+ left), pitch (+ forward), roll (+ left lean); the spine adds to the hips,
the head is absolute, so a turned body still looks at the enemy. Per side L_/R_:
foot (out, forward, toe-out, lift, heel-up), knee (out), clav (up, forward),
hand (out, up, forward from the shoulder, arm lengths, turning with the chest),
elbow (where it points), aim (where the weapon's shaft points), roll, on/at
(hand rides the other hand's shaft at that distance).
"""

import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pose_rig as Q  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(HERE, "../../unity/Assets/Ranksurge/Models/Hunters")

NONE = (0, 0, 0)
BASE = dict(hip=(0, -0.012, 0), hipr=NONE, spine=(0, 3, 0), head=NONE)
for _s in "LR":
    BASE.update({_s + "_foot": (0.17, 0, 14, 0, 0), _s + "_knee": 6, _s + "_clav": NONE[:2],
                 _s + "_hand": (0.2, -0.95, 0.08), _s + "_elbow": (0.35, 0, -1), _s + "_aim": NONE,
                 _s + "_roll": 0, _s + "_on": 0, _s + "_at": 0})
FIELDS = [(k, 1 if np.isscalar(v) else len(v)) for k, v in BASE.items()]


def P(base=None, **kw):
    d = dict(base or BASE)
    for k in kw:
        assert k in BASE, k
    d.update(kw)
    return d


def mirror(p):
    d = {}
    for k, v in p.items():
        if k[:2] in ("L_", "R_"):
            d[("R_" if k[0] == "L" else "L_") + k[2:]] = v
        elif k == "hip":
            d[k] = (-v[0], v[1], v[2])
        else:
            d[k] = (-v[0], v[1], -v[2])
    return d


def vec(p):
    return np.concatenate([np.atleast_1d(np.asarray(p[k], float)) for k, _ in FIELDS])


def unvec(v, order):
    d, i = {}, 0
    for k, n in FIELDS:
        d[k] = v[i] if n == 1 else v[i:i + n]
        i += n
    out = dict(hip=d["hip"], hipr=d["hipr"], spine=d["spine"], head=d["head"], order=order)
    for s, side in (("L", "Left"), ("R", "Right")):
        out[side] = dict(foot=d[s + "_foot"], knee=d[s + "_knee"], clav=d[s + "_clav"], hand=d[s + "_hand"],
                         elbow=d[s + "_elbow"], roll=d[s + "_roll"], on=float(np.clip(d[s + "_on"], 0, 1)),
                         at=d[s + "_at"], space="c",
                         aim=d[s + "_aim"] if np.linalg.norm(d[s + "_aim"]) > 0.05 else None)
    return out


def pchip(t, Y, x):
    """Monotone cubic through the keys: eases into holds, never overshoots a pose."""
    h, d = np.diff(t), np.diff(Y, axis=0) / np.diff(t)[:, None]
    m = np.zeros_like(Y)
    for i in range(1, len(t) - 1):
        w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
        same = d[i - 1] * d[i] > 0
        with np.errstate(divide="ignore", invalid="ignore"):
            m[i] = np.where(same, (w1 + w2) / (w1 / d[i - 1] + w2 / d[i]), 0)
    j = np.clip(np.searchsorted(t, x, "right") - 1, 0, len(t) - 2)
    s = np.clip((x - t[j]) / h[j], 0, 1)[:, None]
    H = h[j][:, None]
    return ((1 + 2 * s) * (1 - s) ** 2 * Y[j] + s * (1 - s) ** 2 * H * m[j]
            + s * s * (3 - 2 * s) * Y[j + 1] + s * s * (s - 1) * H * m[j + 1])


LAG = {"hip": -0.035, "hipr": -0.035, "head": 0.02}   # hips start a swing, hands finish it


def play(keys, times, order=("Right", "Left")):
    """Poses for each time from [(t, pose), ...]."""
    t = np.array([k[0] for k in keys], float)
    Y = np.array([vec(k[1]) for k in keys])
    out, i = np.zeros((len(times), Y.shape[1])), 0
    for k, n in FIELDS:
        lag = LAG.get(k, 0.0)
        out[:, i:i + n] = pchip(t, Y[:, i:i + n], np.asarray(times) - lag)
        i += n
    return out, order


# ================================================================ stances ==
# feet: left foot leads unless a stance is mirrored
FIGHT = dict(hip=(0, -0.055, 0), hipr=(-28, 0, 0), spine=(4, 7, 0),
             L_foot=(0.15, 0.24, 6, 0, 0), R_foot=(0.17, -0.22, 48, 0, 0), L_knee=2, R_knee=0)
RELAX = dict(hip=(0.03, -0.012, 0), hipr=(-10, 0, 2.5), spine=(4, 2, -4),
             L_foot=(0.13, 0.05, 12, 0, 0), R_foot=(0.18, -0.03, 26, 0, 0))
POISE = dict(hip=(-0.055, -0.014, 0), hipr=(-14, 0, -6), spine=(6, 0, 10), head=(4, 0, 3),
             L_foot=(0.12, 0.17, 12, 0, 0), R_foot=(0.10, -0.05, 24, 0, 0), L_knee=-4)
# an upright POISE: hips over the feet, hips and shoulders level (Odette, plans/2026-12-23-model-tests-and-odette-stance.md)
LEVEL = dict(hip=(0, -0.012, 0), hipr=(-6, 0, 0), spine=(3, 0, 0), head=(2, 0, 0),
             L_foot=(0.12, 0.06, 12, 0, 0), R_foot=(0.12, -0.03, 14, 0, 0), L_knee=0)
SQUARE = dict(hip=(0, -0.02, 0), spine=(0, 3, 0), L_foot=(0.23, 0.02, 18, 0, 0), R_foot=(0.23, -0.02, 18, 0, 0))
HANG = dict(hand=(0.22, -0.93, 0.12), elbow=(0.4, 0, -1))
ONHIP = dict(hand=(0.10, -0.60, 0.06), elbow=(1, 0, -0.55))
GUARD = dict(hand=(-0.12, -0.18, 0.55), elbow=(0.45, -1, 0))


def side(s, **kw):
    return {s + "_" + k: v for k, v in kw.items()}


def st(*parts):
    d = dict(BASE)
    for p in parts:
        d.update(p)
    return P(**d)


def second(at, elbow=(0.6, -0.8, -0.3)):
    """Left hand on the right hand's shaft."""
    return side("L", on=1, at=at, hand=(-0.2, -0.45, 0.45), elbow=elbow)


# style: (idle, guard stance). The guard is where attacks start and end.
STYLE = dict(
    sword=(st(RELAX, side("R", hand=(0.24, -0.86, 0.20), aim=(0.25, -0.55, 0.85)), side("L", **HANG)),
           st(FIGHT, side("R", hand=(0.02, -0.50, 0.50), aim=(-0.25, 0.75, 0.65), elbow=(0.8, -0.8, -0.3)), side("L", hand=(0.18, -0.70, 0.30), elbow=(0.7, -0.4, -1)))),
    katana=(st(RELAX, side("R", hand=(0.26, -0.88, 0.16), aim=(0.35, -0.62, 0.70)), side("L", hand=(0.12, -0.70, 0.20), elbow=(0.8, 0, -1))),
            st(FIGHT, side("R", hand=(0.02, -0.55, 0.52), aim=(-0.20, 0.62, 0.80), elbow=(0.6, -0.8, -0.3)), second(-0.22))),
    great=(st(RELAX, side("R", hand=(0.10, -0.30, 0.34), aim=(0.40, 0.80, -0.62), elbow=(0.7, -1, 0.1)), side("L", **HANG)),
           st(FIGHT, side("R", hand=(0.10, -0.42, 0.38), aim=(0.35, 0.95, -0.15), elbow=(0.9, -0.6, -0.2)), second(-0.24))),
    hammer=(st(SQUARE, dict(hipr=(-6, 0, 1.5)), side("R", hand=(0.10, -0.32, 0.36), aim=(0.42, 0.80, -0.60), elbow=(0.7, -1, 0.1)), side("L", **HANG)),
            st(FIGHT, side("R", hand=(0.10, -0.50, 0.38), aim=(0.30, 0.90, 0.25), elbow=(0.9, -0.6, -0.2)), second(-0.26))),
    staff=(st(RELAX, side("R", hand=(0.34, -0.55, 0.42), aim=(0.04, 1, 0.04), elbow=(0.8, -0.8, -0.4)), side("L", **HANG)),
           st(FIGHT, side("R", hand=(0.18, -0.34, 0.42), aim=(0.42, 0.86, 0.28), elbow=(0.9, -0.8, -0.3)), second(-0.55))),
    spear=(st(POISE, side("R", hand=(0.36, -0.52, 0.36), aim=(0.06, 1, 0.02), elbow=(0.8, -0.8, -0.4)), side("L", **ONHIP)),
           st(FIGHT, side("R", hand=(0.10, -0.62, 0.10), aim=(-0.36, 0.22, 0.95), elbow=(0.8, -0.2, -1)), second(0.62))),
    fists=(st(SQUARE, dict(hipr=(-12, 0, 0), hip=(0, -0.03, 0)), side("R", hand=(0.16, -0.78, 0.34), elbow=(0.9, -0.2, -0.8)), side("L", hand=(0.16, -0.78, 0.34), elbow=(0.9, -0.2, -0.8))),
           st(FIGHT, dict(spine=(4, 10, 0)), side("R", hand=(-0.16, -0.10, 0.42), elbow=(0.35, -1, 0)), side("L", hand=(-0.08, -0.05, 0.62), elbow=(0.35, -1, 0)))),
    dual=(st(RELAX, side("R", hand=(0.28, -0.84, 0.22), aim=(0.25, -0.35, 0.90)), side("L", hand=(0.28, -0.84, 0.22), aim=(0.25, -0.35, 0.90))),
          st(FIGHT, side("R", hand=(0.08, -0.42, 0.50), aim=(-0.30, 0.55, 0.75), elbow=(0.8, -0.7, -0.2)), side("L", hand=(0.02, -0.30, 0.62), aim=(-0.35, 0.60, 0.70), elbow=(0.8, -0.7, -0.2)))),
    gun=(st(RELAX, side("R", hand=(-0.02, -0.68, 0.34), aim=(-0.80, -0.38, 0.50), elbow=(0.8, -0.3, -0.8)), second(0.52)),
         st(FIGHT, side("R", hand=(-0.12, -0.28, 0.42), aim=(-0.42, -0.10, 0.92), elbow=(0.9, -0.6, -0.1)), second(0.55, (0.3, -1, 0)))),
    launcher=(st(SQUARE, dict(hipr=(-8, 0, 0)), side("R", hand=(0.10, -0.72, 0.26), aim=(-0.62, -0.12, 0.78), elbow=(0.9, -0.2, -0.8)), second(0.36)),
              st(FIGHT, side("R", hand=(0.05, -0.58, 0.30), aim=(-0.42, 0.02, 0.92), elbow=(0.9, -0.3, -0.6)), second(0.40))),
    pistols=(st(POISE, side("R", hand=(0.24, -0.90, 0.16), aim=(0.05, -0.75, 0.60)), side("L", **ONHIP)),
             st(FIGHT, side("R", hand=(0.0, -0.32, 0.62), aim=(-0.10, 0.10, 1), elbow=(0.6, -1, 0)), side("L", hand=(0.0, -0.28, 0.70), aim=(-0.10, 0.10, 1), elbow=(0.6, -1, 0)))),
    bow=(st(RELAX, side("L", hand=(0.30, -0.80, 0.28), aim=(0.20, 0.45, 0.85)), side("R", **HANG)),
         st(FIGHT, dict(hipr=(-58, 0, 0), spine=(-12, 3, 0)), side("L", hand=(0.66, -0.42, 0.40), aim=(0, 1, 0.1), elbow=(0.5, -0.8, -0.4)), side("R", hand=(-0.52, -0.42, 0.40), elbow=(1, 0.1, -0.2)))),
    shield=(st(SQUARE, dict(hipr=(-14, 0, 0)), side("L", hand=(0.02, -0.60, 0.44), elbow=(1, -0.2, -0.3), aim=(0.4, 0.1, 0.9)), side("R", **HANG)),
            st(FIGHT, dict(hip=(0, -0.08, 0)), side("L", hand=(-0.38, -0.26, 0.50), elbow=(1, -0.3, -0.1), aim=(0.4, 0.05, 0.92)), side("R", hand=(0.10, -0.58, 0.20), elbow=(0.8, -0.2, -1)))),
    lady=(st(POISE, side("R", hand=(0.26, -0.80, 0.24), elbow=(0.7, -0.2, -1)), side("L", **ONHIP)),
          st(FIGHT, dict(hip=(0, -0.03, 0), spine=(4, 2, 0)), side("R", hand=(0.10, -0.40, 0.55), elbow=(0.7, -1, -0.2)), side("L", hand=(0.16, -0.52, 0.42), elbow=(0.7, -1, -0.2)))),
    harp=(st(POISE, side("L", hand=(-0.05, -0.46, 0.42), aim=(0.12, 0.95, 0.15), elbow=(0.8, -1, -0.2)), side("R", hand=(-0.12, -0.42, 0.52), elbow=(1, -0.6, -0.2))),
          st(FIGHT, dict(hip=(0, -0.03, 0), spine=(4, 2, 0)), side("L", hand=(-0.02, -0.40, 0.48), aim=(0.12, 0.95, 0.15), elbow=(0.8, -1, -0.2)), side("R", hand=(-0.05, -0.34, 0.55), elbow=(1, -0.6, -0.2)))),
    fans=(st(POISE, side("R", hand=(-0.02, -0.40, 0.40), aim=(-0.45, 0.85, 0.25), elbow=(0.9, -1, -0.2)), side("L", hand=(0.12, -0.62, 0.12), aim=(0.75, -0.25, 0.60), elbow=(1, 0, -0.5))),
          st(FIGHT, dict(hip=(0, -0.03, 0), spine=(4, 2, 0)), side("R", hand=(0.02, -0.28, 0.52), aim=(-0.25, 0.95, 0.20), elbow=(0.9, -1, -0.2)), side("L", hand=(0.22, -0.40, 0.42), aim=(0.40, 0.80, 0.45), elbow=(0.9, -1, -0.2)))),
    whip=(st(POISE, side("R", hand=(0.26, -0.78, 0.26), aim=(0.30, -0.45, 0.85)), side("L", **ONHIP)),
          st(FIGHT, dict(hip=(0, -0.035, 0)), side("R", hand=(0.24, -0.42, 0.40), aim=(0.15, 0.75, 0.60), elbow=(0.9, -0.8, -0.3)), side("L", hand=(0.18, -0.58, 0.34), elbow=(0.7, -0.6, -0.8)))),
    monk=(st(SQUARE, dict(hipr=(0, 0, 0), L_foot=(0.14, 0.02, 10, 0, 0), R_foot=(0.14, 0, 10, 0, 0)), side("R", hand=(0.16, -0.76, 0.32), elbow=(0.8, -0.2, -0.8)), side("L", hand=(-0.14, -0.42, 0.42), elbow=(0.9, -1, -0.1))),
          st(FIGHT, side("R", hand=(0.18, -0.40, 0.42), elbow=(0.9, -0.8, -0.3)), side("L", hand=(-0.02, -0.26, 0.62), elbow=(0.6, -1, 0)))),
    casual=(st(RELAX, side("R", hand=(0.20, -0.88, 0.16)), side("L", **ONHIP)),
            st(FIGHT, dict(hip=(0, -0.035, 0)), side("R", hand=(0.06, -0.42, 0.50), elbow=(0.7, -1, -0.2)), side("L", hand=(0.10, -0.52, 0.44), elbow=(0.7, -1, -0.2)))),
    tech=(st(RELAX, side("R", hand=(-0.05, -0.52, 0.44), elbow=(0.7, -1, -0.2)), side("L", hand=(-0.12, -0.56, 0.42), elbow=(0.7, -1, -0.2))),
          st(FIGHT, dict(hip=(0, -0.035, 0)), side("R", hand=(0.0, -0.36, 0.52), elbow=(0.7, -1, -0.2)), side("L", hand=(0.10, -0.30, 0.60), elbow=(0.7, -1, -0.2)))),
)

# ================================================================== moves ==
# Each move: guard pose -> keys [(seconds from impact, pose)].


def seq(g, *keys):
    out, cur = [(-9.0, g)], g
    for t, ch in keys:
        cur = g if ch is None else P(cur, **ch)
        out.append((t, cur))
    out.append((9.0, g))
    return out


def lunge(z, dy, f=0.20):
    """Weight onto the front foot. Kept shallow: a deep split tears long skirts."""
    return dict(hip=(0, dy, z), L_foot=(0.15, 0.24 + f, 4, 0, 0), R_foot=(0.17, -0.22, 48, 0, 22))


def rear(dy=-0.05):
    return dict(hip=(0, dy, -0.07), L_foot=(0.15, 0.24, 6, 0, 0), R_foot=(0.17, -0.22, 48, 0, 0))


BACK2 = lambda g: ((0.62, None),)  # noqa: E731


def cut_down(g, big=1.0):
    return seq(g, (-0.62, {}),
               (-0.22, dict(rear(), hipr=(-52, 0, 0), spine=(-22, -6 * big, -4), R_hand=(0.22, 0.42 * big, -0.05), R_aim=(0.25, 0.75, -0.75), R_elbow=(1, 0.2, -0.2), R_clav=(14, 0), L_hand=(0.10, -0.2, 0.55))),
               (-0.10, dict(R_hand=(0.20, 0.45 * big, 0.12))),
               (0.02, dict(lunge(0.13, -0.10), hipr=(2, 0, 0), spine=(18, 18 * big, 4), R_hand=(-0.28, -0.42, 0.72), R_aim=(-0.45, -0.30, 0.95), R_elbow=(0.9, -0.5, 0), R_clav=(0, 10), L_hand=(0.30, -0.6, 0.0))),
               (0.14, dict(hipr=(12, 0, 0), spine=(24, 22 * big, 6), R_hand=(-0.42, -0.72, 0.42), R_aim=(-0.70, -0.55, 0.45))),
               (0.30, {}), (0.72, None))


def cut_flat(g):
    return seq(g, (-0.62, {}),
               (-0.22, dict(rear(-0.07), hipr=(-60, 0, 0), spine=(-30, 6, 0), R_hand=(0.62, -0.28, 0.05), R_aim=(0.90, 0.20, -0.45), R_elbow=(0.8, -0.2, -1), L_hand=(0.0, -0.3, 0.6))),
               (0.0, dict(lunge(0.10, -0.09), hipr=(-4, 0, 0), spine=(12, 10, 0), R_hand=(0.05, -0.22, 0.92), R_aim=(0.10, 0.02, 1), R_elbow=(1, -0.5, 0))),
               (0.12, dict(hipr=(18, 0, 0), spine=(32, 10, 0), R_hand=(-0.55, -0.20, 0.55), R_aim=(-0.95, 0.05, 0.20))),
               (0.30, {}), (0.72, None))


def cut_rise(g):
    return seq(g, (-0.62, {}),
               (-0.22, dict(rear(-0.10), hipr=(-55, 0, 0), spine=(-22, 16, 4), R_hand=(0.40, -0.85, -0.05), R_aim=(0.45, -0.45, -0.60), R_elbow=(0.6, 0, -1))),
               (0.0, dict(lunge(0.10, -0.05), hipr=(-2, 0, 0), spine=(16, 2, 0), R_hand=(-0.10, -0.10, 0.92), R_aim=(-0.10, 0.45, 0.90), R_elbow=(0.9, -0.6, 0))),
               (0.13, dict(hipr=(10, 0, 0), spine=(22, -8, -4), R_hand=(-0.28, 0.42, 0.62), R_aim=(-0.45, 0.90, 0.10), R_clav=(12, 6))),
               (0.32, {}), (0.72, None))


def combo(a, b, gap=0.42):
    """Two moves back to back: a's strike early, b's strike after."""
    cut = [k for k in a if k[0] <= 0.14]
    return cut + [(t + gap, p) for t, p in b if t >= -0.24]


def thrust(g, big=1.0):
    return seq(g, (-0.60, {}),
               (-0.20, dict(rear(-0.08), hipr=(-62, 0, 0), spine=(-16, 4, 0), R_hand=(0.30, -0.42, -0.42), R_aim=(-0.62, 0.05, 0.80), R_elbow=(0.6, 0.1, -1))),
               (0.0, dict(lunge(0.17 * big, -0.10, 0.24), hipr=(-22, 0, 0), spine=(6, 12, 0), R_hand=(-0.10, -0.30, 0.62), R_aim=(-0.30, 0.03, 0.96), R_elbow=(0.9, -0.6, -0.2), R_clav=(0, 12))),
               (0.16, dict(R_hand=(-0.10, -0.30, 0.66))), (0.30, {}), (0.72, None))


def slam(g, big=1.0):
    return seq(g, (-0.64, {}),
               (-0.24, dict(rear(-0.02), hipr=(-34, -4, 0), spine=(-8, -14, 0), head=(0, -6, 0), R_hand=(0.02, 0.48, 0.18), R_aim=(0.12, 0.60, -0.85), R_elbow=(0.9, 0.1, 0.3), R_clav=(16, 0))),
               (-0.12, dict(R_hand=(0.0, 0.52, 0.26))),
               (0.0, dict(lunge(0.12, -0.15 * big), hipr=(-12, 6, 0), spine=(8, 30 * big, 0), head=(0, 14, 0), R_hand=(-0.18, -0.42, 0.74), R_aim=(-0.22, -0.18, 0.95), R_elbow=(0.9, -0.5, 0), R_clav=(0, 10))),
               (0.10, dict(R_hand=(-0.18, -0.56, 0.68), R_aim=(-0.22, -0.34, 0.90))), (0.38, {}), (0.78, None))


def jab_cross(g):
    return seq(g, (-0.55, {}),
               (-0.30, dict(hipr=(-34, 0, 0))),
               (-0.20, dict(hipr=(-46, 0, 0), spine=(-8, 10, 0), hip=(0, -0.07, 0.04), L_hand=(-0.12, 0.02, 0.98), L_clav=(4, 16))),
               (-0.10, dict(L_hand=(-0.10, -0.04, 0.50), L_clav=(0, 0), hipr=(-44, 0, 0), R_hand=(0.02, -0.10, 0.30))),
               (0.0, dict(lunge(0.12, -0.09, 0.12), hipr=(14, 0, 0), spine=(20, 14, 0), R_hand=(-0.22, 0.02, 0.99), R_elbow=(0.7, -0.8, 0), R_clav=(4, 18), L_hand=(-0.10, -0.08, 0.34))),
               (0.12, dict(R_hand=(-0.22, 0.02, 0.97))), (0.50, None))


def uppercut(g):
    return seq(g, (-0.60, {}),
               (-0.20, dict(hip=(-0.04, -0.17, -0.02), hipr=(-55, 4, 0), spine=(-20, 20, 6), R_hand=(0.22, -0.72, 0.12), R_elbow=(0.6, -0.2, -1), L_hand=(-0.10, 0.0, 0.48))),
               (0.0, dict(hip=(0.02, 0.0, 0.10), hipr=(6, 0, 0), spine=(22, -6, -4), R_hand=(-0.28, 0.42, 0.68), R_elbow=(0.5, -1, 0.1), R_clav=(12, 12), L_hand=(0.04, -0.30, 0.25), R_foot=(0.17, -0.18, 40, 0, 30))),
               (0.16, dict(R_hand=(-0.26, 0.55, 0.55))), (0.62, None))


def ground_pound(g):
    return seq(g, (-0.66, {}),
               (-0.24, dict(hip=(0, 0.0, -0.05), hipr=(-10, -4, 0), spine=(0, -16, 0), head=(0, -8, 0), R_hand=(-0.05, 0.62, 0.22), L_hand=(-0.05, 0.62, 0.22), R_elbow=(1, 0, 0.3), L_elbow=(1, 0, 0.3), R_clav=(18, 0), L_clav=(18, 0))),
               (-0.12, {}),
               (0.0, dict(hip=(0, -0.24, 0.06), hipr=(-6, 12, 0), spine=(0, 40, 0), head=(0, 18, 0), R_hand=(-0.10, -0.72, 0.62), L_hand=(-0.10, -0.72, 0.62), R_elbow=(1, -0.3, -0.2), L_elbow=(1, -0.3, -0.2), R_clav=(0, 10), L_clav=(0, 10), L_foot=(0.19, 0.24, 14, 0, 0), R_foot=(0.2, -0.2, 40, 0, 16))),
               (0.40, {}), (0.85, None))


def cross_cut(g):
    return seq(g, (-0.60, {}),
               (-0.20, dict(rear(-0.07), hipr=(-20, 0, 0), spine=(0, -4, 0), R_hand=(0.42, 0.22, 0.05), L_hand=(0.42, 0.22, 0.05), R_aim=(0.40, 0.85, -0.45), L_aim=(0.40, 0.85, -0.45), R_elbow=(1, -0.3, -0.3), L_elbow=(1, -0.3, -0.3))),
               (0.0, dict(lunge(0.13, -0.10), hipr=(-10, 0, 0), spine=(4, 18, 0), R_hand=(-0.28, -0.25, 0.80), L_hand=(-0.28, -0.32, 0.74), R_aim=(-0.40, -0.05, 0.92), L_aim=(-0.40, -0.05, 0.92))),
               (0.12, dict(spine=(6, 24, 0), R_hand=(-0.45, -0.60, 0.45), L_hand=(-0.45, -0.66, 0.38), R_aim=(-0.80, -0.55, 0.30), L_aim=(-0.80, -0.55, 0.30))),
               (0.28, {}), (0.70, None))


def flurry(g):
    r, l_ = dict(R_hand=(0.40, 0.05, 0.20), R_aim=(0.60, 0.70, 0)), dict(L_hand=(0.40, 0.05, 0.20), L_aim=(0.60, 0.70, 0))
    rs = dict(R_hand=(-0.30, -0.25, 0.85), R_aim=(-0.65, 0.05, 0.75))
    ls = dict(L_hand=(-0.30, -0.25, 0.85), L_aim=(-0.65, 0.05, 0.75))
    return seq(g, (-0.58, {}), (-0.24, dict(rear(-0.07), hipr=(-55, 0, 0), spine=(-14, 6, 0), **r)),
               (-0.02, dict(lunge(0.08, -0.08, 0.12), hipr=(0, 0, 0), spine=(16, 10, 0), **rs, **l_)),
               (0.22, dict(hipr=(-46, 0, 0), spine=(-20, 12, 0), **ls, **r)),
               (0.44, dict(hipr=(4, 0, 0), spine=(18, 14, 0), **rs, **l_)), (0.62, {}), (1.05, None))


def shoot(g, shots=1, gap=0.26, up=0.0):
    aim = dict(hip=(0, -0.06, 0.02), hipr=(-42, 0, 0), spine=(-2, 4, 0), R_hand=(-0.16, -0.08, 0.46), R_aim=(-0.66, up, 0.76), R_elbow=(1, -0.6, 0), R_clav=(4, 4))
    kick = dict(hip=(0, -0.055, -0.03), spine=(-6, -3, 0), R_hand=(-0.12, -0.03, 0.34), R_aim=(-0.62, up + 0.16, 0.76))
    keys = [(-0.62, {}), (-0.28, aim), (0.0, {})]
    for i in range(shots):
        keys += [(0.05 + i * gap, kick), (0.05 + i * gap + gap * 0.75, aim)]
    end = 0.05 + shots * gap
    return seq(g, *keys, (end + 0.12, {}), (end + 0.5, None))


def fire_from_hip(g, shots=1, gap=0.3, up=0.0):
    aim = dict(hip=(0, -0.08, 0.03), hipr=(-34, 0, 0), spine=(2, 6, 0), R_hand=(0.02, -0.46, 0.40), R_aim=(-0.50, 0.02 + up, 0.90), R_elbow=(0.9, -0.2, -0.7))
    kick = dict(hip=(0, -0.07, -0.05), spine=(0, -4, 0), R_hand=(0.08, -0.42, 0.22), R_aim=(-0.50, 0.18 + up, 0.86))
    keys = [(-0.6, {}), (-0.24, aim), (0.0, {})]
    for i in range(shots):
        keys += [(0.06 + i * gap, kick), (0.06 + i * gap + gap * 0.75, aim)]
    end = 0.06 + shots * gap
    return seq(g, *keys, (end + 0.15, {}), (end + 0.55, None))


def pistol(g, n=1, wide=0.0):
    def shot(s, t, turn):
        o = "L" if s == "R" else "R"
        a = {s + "_hand": (-0.10 + wide, 0.0, 0.97), s + "_aim": (-0.05 + wide, 0.04, 1), s + "_clav": (3, 10), "hipr": (turn, 0, 0), o + "_hand": (0.02, -0.34, 0.55)}
        return [(t - 0.06, a), (t, {}), (t + 0.05, {s + "_hand": (-0.08 + wide, 0.10, 0.82), s + "_aim": (-0.05 + wide, 0.40, 0.9)})]
    ks = [(-0.6, {}), (-0.3, dict(hip=(0, -0.05, 0.02)))]
    for i in range(n):
        ks += shot("R" if i % 2 == 0 else "L", i * 0.24, -40 if i % 2 == 0 else -20)
    return seq(g, *ks, (n * 0.24 + 0.1, {}), (n * 0.24 + 0.5, None))


def draw_bow(g, up=0.0):
    nock = dict(L_hand=(0.93, 0.02 + up, 0.34), L_aim=(0, 1, 0.05 - up), L_elbow=(0.6, -0.8, 0), L_clav=(2 + up * 14, 4), R_hand=(-0.98, 0.02 + up * 0.6, 0.30), R_elbow=(1, 0.3, 0))
    draw = dict(hip=(0, -0.05, -0.03), spine=(-14, 0 - up * 14, 0), R_hand=(-0.36, 0.10 + up * 0.2, 0.34), R_elbow=(1, 0.25, -0.5), R_clav=(4, -10))
    loose = dict(R_hand=(0.12, 0.12, 0.10), R_elbow=(1, 0.1, -0.8), spine=(-20, -2 - up * 14, 0), L_aim=(0.05, 0.85, 0.5))
    return seq(g, (-0.62, {}), (-0.42, nock), (-0.10, draw), (0.0, {}), (0.07, loose), (0.40, {}), (0.85, None))


def bash(g):
    return seq(g, (-0.6, {}), (-0.2, dict(rear(-0.11), hipr=(-52, 0, 0), spine=(-12, 14, 0), L_hand=(-0.30, -0.28, 0.28))),
               (0.0, dict(lunge(0.18, -0.10, 0.2), hipr=(-30, 0, 0), spine=(-6, 16, 0), L_hand=(-0.36, -0.14, 0.76), L_clav=(4, 16), L_aim=(0.55, 0.05, 0.84), R_hand=(0.30, -0.6, -0.2))),
               (0.16, {}), (0.62, None))


def brace(g, s="L"):
    """Plant and hold: shields and walls."""
    o = "R" if s == "L" else "L"
    return seq(g, (-0.6, {}), (-0.25, {"hip": (0, 0.0, -0.02), "spine": (0, -4, 0), s + "_hand": (-0.25, 0.28, 0.45), s + "_clav": (12, 0), o + "_hand": (0.2, -0.5, 0.2)}),
               (0.0, {"hip": (0, -0.17, 0.03), "hipr": (-24, 4, 0), "spine": (2, 14, 0), s + "_hand": (-0.40, -0.22, 0.62), s + "_clav": (0, 8), o + "_hand": (0.05, -0.45, 0.45), "L_foot": (0.18, 0.30, 8, 0, 0), "R_foot": (0.2, -0.28, 46, 0, 0)}),
               (0.7, {}), (1.15, None))


def plant_staff(g, free=True, low=-0.36):
    """Staff lifted and struck on the ground, free hand up: wards and heals."""
    k = dict(L_on=0, L_hand=(0.30, 0.10, 0.55), L_elbow=(0.9, -0.8, 0)) if free else {}
    return seq(g, (-0.64, {}), (-0.24, dict(hip=(0, 0, 0), hipr=(-14, 0, 0), spine=(4, -5, 0), R_hand=(0.34, 0.06, 0.50), R_aim=(0.04, 1, 0.05), R_clav=(8, 4), **k)),
               (0.0, dict(hip=(0, -0.06, 0), hipr=(-14, 0, 0), spine=(4, 6, 0), R_hand=(0.40, low, 0.48), R_aim=(0.04, 1, 0.05), R_clav=(0, 6), **({"L_hand": (0.35, 0.45, 0.45), "L_clav": (8, 0)} if free else {}))),
               (0.75, {}), (1.2, None))


def raise_staff(g):
    return seq(g, (-0.66, {}), (-0.30, dict(hip=(0, -0.07, 0), hipr=(-14, 0, 0), spine=(4, 12, 0), R_hand=(0.06, -0.40, 0.45), R_aim=(-0.15, 0.95, 0.25), L_on=0, L_hand=(0.10, -0.40, 0.45))),
               (0.0, dict(hip=(0, 0.0, 0.02), hipr=(-10, 0, 0), spine=(4, -8, 0), head=(0, -12, 0), R_hand=(0.22, 0.72, 0.40), R_aim=(0.05, 0.98, 0.18), R_clav=(18, 0), L_hand=(0.50, 0.55, 0.35), L_elbow=(0.9, -0.6, 0), L_clav=(12, 0))),
               (0.75, {}), (1.25, None))


def point_staff(g):
    return seq(g, (-0.6, {}), (-0.22, dict(rear(-0.05), hipr=(-50, 0, 0), spine=(-14, 0, 0), R_hand=(0.32, 0.02, 0.05), R_aim=(0.15, 0.95, -0.15), R_elbow=(1, -0.2, -0.4), L_on=0, L_hand=(0.05, -0.10, 0.70))),
               (0.0, dict(lunge(0.09, -0.07, 0.10), hipr=(-10, 0, 0), spine=(10, 8, 0), R_hand=(-0.05, -0.10, 0.92), R_aim=(-0.12, 0.42, 0.90), R_elbow=(0.9, -0.6, 0), R_clav=(0, 12), L_hand=(0.35, -0.5, 0.10))),
               (0.30, {}), (0.75, None))


def throw(g, s="R", big=1.0):
    o = "L" if s == "R" else "R"
    sg = 1 if s == "R" else -1
    return seq(g, (-0.62, {}),
               (-0.20, {"hip": (0, -0.05, -0.08), "hipr": (-58 * sg if s == "R" else 10, 0, 0), "spine": (-20 * sg, -8, 0), s + "_hand": (0.42, 0.34, -0.25), s + "_elbow": (1, 0.0, -0.4), s + "_clav": (10, -8), s + "_aim": (0.1, 0.35, 0.95), o + "_on": 0, o + "_hand": (0.10, 0.05, 0.85)}),
               (0.0, {"hip": (0, -0.08, 0.13), "hipr": (6 * sg, 0, 0), "spine": (22 * sg, 14 * big, 0), s + "_hand": (-0.12, 0.12, 0.96), s + "_elbow": (0.9, -0.2, 0.2), s + "_clav": (4, 14), s + "_aim": (-0.05, 0.05, 1), o + "_hand": (0.35, -0.5, -0.05), "L_foot": (0.15, 0.40, 4, 0, 0), "R_foot": (0.17, -0.22, 45, 0, 26)}),
               (0.14, {s + "_hand": (-0.35, -0.35, 0.72), s + "_aim": (-0.3, -0.5, 0.8)}), (0.30, {}), (0.72, None))


def push(g):
    """Both palms or tools driven forward."""
    return seq(g, (-0.6, {}), (-0.22, dict(rear(-0.05), hipr=(-16, 0, 0), spine=(0, -3, 0), R_hand=(0.12, -0.30, 0.22), L_hand=(0.12, -0.30, 0.22), R_elbow=(1, -0.4, -0.7), L_elbow=(1, -0.4, -0.7))),
               (0.0, dict(lunge(0.10, -0.07, 0.10), hipr=(-10, 0, 0), spine=(4, 10, 0), R_hand=(-0.10, 0.0, 0.95), L_hand=(-0.10, 0.0, 0.95), R_clav=(2, 12), L_clav=(2, 12))),
               (0.40, {}), (0.85, None))


def bloom(g):
    """Arms gathered in, then opened overhead: heals and wide magic."""
    return seq(g, (-0.66, {}), (-0.28, dict(hip=(0, -0.08, 0), hipr=(-10, 0, 0), spine=(0, 14, 0), head=(0, 8, 0), R_hand=(-0.22, -0.35, 0.45), L_hand=(-0.22, -0.40, 0.42), R_elbow=(1, -0.6, 0), L_elbow=(1, -0.6, 0))),
               (0.0, dict(hip=(0, 0.0, 0), hipr=(-8, 0, 0), spine=(0, -9, 0), head=(0, -10, 0), R_hand=(0.52, 0.60, 0.38), L_hand=(0.52, 0.60, 0.38), R_aim=(0.45, 0.88, 0.1), L_aim=(0.45, 0.88, 0.1), R_elbow=(0.9, -0.6, 0), L_elbow=(0.9, -0.6, 0), R_clav=(14, 0), L_clav=(14, 0))),
               (0.75, {}), (1.25, None))


def sweep_arm(g, s="R"):
    """An open-handed or fan sweep across the front."""
    o = "L" if s == "R" else "R"
    sg = 1 if s == "R" else -1
    return seq(g, (-0.6, {}),
               (-0.22, {"hip": (-0.03 * sg, -0.05, -0.02), "hipr": (-40 if s == "R" else 8, 0, 0), "spine": (-22 * sg, 0, 0), s + "_hand": (0.66, 0.05, 0.10), s + "_aim": (0.85, 0.50, 0.05), s + "_elbow": (0.4, -0.5, -1), s + "_clav": (6, -6), o + "_hand": (0.12, -0.42, 0.40)}),
               (0.0, {"hip": (0.03 * sg, -0.06, 0.07), "hipr": (-8 if s == "R" else -34, 0, 0), "spine": (16 * sg, 6, 0), s + "_hand": (0.0, -0.05, 0.95), s + "_aim": (0.10, 0.60, 0.75), s + "_elbow": (0.9, -0.7, 0), s + "_clav": (2, 10)}),
               (0.16, {"hipr": (6 if s == "R" else -46, 0, 0), "spine": (26 * sg, 4, 0), s + "_hand": (-0.55, 0.05, 0.62), s + "_aim": (-0.75, 0.62, 0.15)}),
               (0.34, {}), (0.78, None))


def lash(g):
    """Whips, chains and flails: over the shoulder, a snap, a long follow-through."""
    return seq(g, (-0.64, {}),
               (-0.26, dict(rear(-0.05), hipr=(-52, 0, 0), spine=(-22, -6, -4), R_hand=(0.42, 0.40, -0.25), R_aim=(0.30, 0.50, -0.80), R_elbow=(1, 0.1, -0.2), R_clav=(12, -6), L_hand=(0.10, -0.15, 0.70))),
               (-0.06, dict(hipr=(-14, 0, 0), spine=(10, 6, 0), R_hand=(0.12, 0.35, 0.60), R_aim=(0.10, 0.90, 0.40))),
               (0.02, dict(lunge(0.11, -0.08, 0.12), hipr=(0, 0, 0), spine=(18, 14, 0), R_hand=(-0.15, 0.0, 0.95), R_aim=(-0.10, -0.05, 1), R_elbow=(0.9, -0.5, 0), R_clav=(2, 14), L_hand=(0.35, -0.45, 0.0))),
               (0.18, dict(hipr=(10, 0, 0), spine=(26, 14, 0), R_hand=(-0.45, -0.45, 0.65), R_aim=(-0.60, -0.40, 0.70))),
               (0.34, {}), (0.78, None))


def whirl(g):
    """Weapon circled overhead, then thrown out wide. The feet stay put."""
    c = [(0.30, 0.75, -0.10), (0.05, 0.80, 0.35), (-0.25, 0.75, 0.15), (0.05, 0.80, -0.20), (0.32, 0.75, 0.05)]
    a = [(0.2, 0.3, -0.95), (0.95, 0.2, 0.1), (0, 0.2, 0.95), (-0.95, 0.2, 0.1), (0.2, 0.3, -0.95)]
    ks = [(-0.62, {})]
    for i in range(5):
        ks.append((-0.46 + i * 0.09, dict(hip=(0, -0.04, 0), hipr=(-20, 0, 0), spine=(0, -4, 0), R_hand=c[i], R_aim=a[i], R_elbow=(1, 0, 0.1), R_clav=(16, 0), L_hand=(0.3, -0.35, 0.4))))
    ks += [(0.02, dict(lunge(0.09, -0.12, 0.10), hipr=(-4, 0, 0), spine=(12, 16, 0), R_hand=(-0.05, -0.10, 0.95), R_aim=(0, -0.10, 1), R_clav=(2, 12))),
           (0.18, dict(hipr=(12, 0, 0), spine=(26, 12, 0), R_hand=(-0.55, -0.10, 0.60), R_aim=(-0.9, 0.05, 0.3)))]
    return seq(g, *ks, (0.4, {}), (0.85, None))


def kick(g):
    """A front kick on the left leg."""
    return seq(g, (-0.6, {}), (-0.20, dict(hip=(0, -0.05, -0.08), hipr=(-30, 0, 0), spine=(0, 8, 0), R_hand=(0.12, -0.25, 0.42), L_hand=(0.05, -0.20, 0.52), R_foot=(0.12, -0.12, 40, 0.0, 0), L_foot=(0.12, 0.22, 4, 0.34, -10))),
               (0.0, dict(hip=(-0.02, 0.0, 0.0), hipr=(-22, -8, 0), spine=(0, 2, 0), L_foot=(0.06, 0.80, 0, 0.62, -50), R_foot=(0.10, -0.12, 38, 0, 0), L_hand=(0.42, -0.45, 0.25), R_hand=(0.20, -0.25, 0.45))),
               (0.10, {}), (0.26, dict(L_foot=(0.12, 0.32, 4, 0.30, -10), hipr=(-26, 0, 0))), (0.45, dict(L_foot=(0.15, 0.24, 6, 0, 0))), (0.75, None))


def pounce(g):
    return seq(g, (-0.64, {}),
               (-0.22, dict(hip=(0, -0.24, -0.06), hipr=(-24, 6, 0), spine=(-4, 24, 0), head=(0, 0, 0), R_hand=(0.34, -0.35, 0.05), L_hand=(0.30, -0.45, 0.20), R_elbow=(1, 0.2, -0.8), L_elbow=(1, 0.2, -0.8))),
               (0.0, dict(lunge(0.17, -0.13, 0.2), hipr=(4, 0, 0), spine=(18, 20, 0), R_hand=(-0.20, 0.10, 0.93), R_clav=(4, 14), L_hand=(0.38, 0.05, 0.10))),
               (0.12, dict(R_hand=(-0.45, -0.45, 0.62))),
               (0.30, dict(hipr=(-36, 0, 0), spine=(-14, 18, 0), L_hand=(-0.25, 0.0, 0.93), L_clav=(4, 14), R_hand=(0.35, -0.2, 0.1))),
               (0.42, dict(L_hand=(-0.50, -0.45, 0.60))), (0.95, None))


MOVES = {f.__name__: f for f in (cut_down, cut_flat, cut_rise, thrust, slam, jab_cross, uppercut, ground_pound, cross_cut,
                                 flurry, shoot, fire_from_hip, pistol, draw_bow, bash, brace, plant_staff, raise_staff,
                                 point_staff, throw, push, bloom, sweep_arm, lash, whirl, kick, pounce)}
MOVES.update(
    double_cut=lambda g: combo(cut_down(g), cut_rise(g)), cut_sweep=lambda g: combo(cut_rise(g), cut_flat(g)),
    triple_thrust=lambda g: combo(combo(thrust(g, .7), thrust(g, .8), .34), thrust(g), .68),
    double_slam=lambda g: combo(slam(g, .8), slam(g, 1.1), .6), one_two=lambda g: combo(jab_cross(g), uppercut(g), .42),
    shoot3=lambda g: shoot(g, 3), shoot_up=lambda g: shoot(g, 4, .2, .5), blast=lambda g: fire_from_hip(g, 1),
    blast3=lambda g: fire_from_hip(g, 3), blast_up=lambda g: fire_from_hip(g, 2, .34, .35),
    pistol4=lambda g: pistol(g, 4), pistol_wide=lambda g: pistol(g, 4, .25), bow_up=lambda g: draw_bow(g, .55),
    throw_l=lambda g: throw(g, "L"), throw2=lambda g: combo(throw(g), throw(g), .5), brace_r=lambda g: brace(g, "R"),
    sweep_both=lambda g: combo(sweep_arm(g), sweep_arm(g, "L"), .40), sweep_l=lambda g: sweep_arm(g, "L"),
    lash2=lambda g: combo(lash(g), cut_rise(g), .42), strike_staff=lambda g: plant_staff(g, low=-0.50), plant2=lambda g: plant_staff(g, False),
    fan_flourish=lambda g: combo(sweep_arm(g), bloom(g), .55))

# ================================================================= roster ==
# hunter: style, (Basic, Skill, Ultimate), then what makes this one theirs:
# m = mirrored idle, v = idle variant gestures, k = overrides to the idle pose, g = to the guard,
# e = energy of the idle (breath and bounce), p = seconds per idle loop
ROSTER = {
    "kai": dict(s="whip", a=("lash", "throw", "whirl"), v=("look", "roll"), e=1.1, p=4.0, k=dict(RELAX, L_hand=(0.22, -0.92, 0.1), L_elbow=(0.4, 0, -1), spine=(4, 2, -3))),
    "toma": dict(s="fists", a=("jab_cross", "brace", "uppercut"), v=("bump", "roll"), e=1.3, p=3.6),
    "lio": dict(s="bow", a=("draw_bow", "draw_bow", "bow_up"), v=("look", "shift"), e=0.9, p=4.4),
    "jax": dict(s="staff", a=("point_staff", "cut_flat", "raise_staff"), v=("open", "look"), e=1.0, p=4.2),
    "mina": dict(s="staff", a=("point_staff", "strike_staff", "raise_staff"), v=("bow", "look"), e=0.7, p=4.8, k=dict(L_hand=(-0.18, -0.50, 0.40), L_elbow=(0.9, -1, 0), L_foot=(0.10, 0.04, 8, 0, 0), R_foot=(0.12, -0.02, 14, 0, 0))),
    "doha": dict(s="shield", a=("bash", "brace", "brace"), v=("look", "shift"), e=0.8, p=5.0),
    "aya": dict(s="spear", a=("thrust", "thrust", "whirl2"), v=("look", "hair"), e=0.8, p=4.6),
    "yuna": dict(s="katana", a=("cut_down", "cut_flat", "double_cut"), v=("look", "shift"), e=0.8, p=4.4),
    "sera": dict(s="sword", a=("cut_down", "cut_flat", "raise_blade"), v=("look", "roll"), e=0.9, p=4.0, k=dict(L_hand=(0.10, -0.60, 0.06), L_elbow=(1, 0, -0.55))),
    "haru": dict(s="great", a=("cut_down", "cut_flat", "double_cut"), v=("roll", "look"), e=1.0, p=4.4),
    "rin": dict(s="dual", a=("cross_cut", "cross_cut", "flurry"), v=("look", "shift"), e=1.1, p=3.4, k=dict(FIGHT, hip=(0, -0.075, 0), spine=(4, 12, 0), R_hand=(0.26, -0.70, 0.30), L_hand=(0.24, -0.62, 0.40))),
    "ines": dict(s="staff", a=("point_staff", "plant_staff", "raise_staff"), v=("look", "shift"), e=0.8, p=4.6, m=0),
    "dex": dict(s="gun", a=("shoot", "shoot3", "shoot_up"), v=("look", "shift"), e=0.8, p=4.2),
    "pip": dict(s="casual", a=("throw_stab", "thrust_dagger", "raise_blade"), v=("hop", "look"), e=1.5, p=3.0, k=dict(L_hand=(0.12, -0.72, 0.30), L_elbow=(0.9, -0.2, -0.8), R_aim=(0.2, -0.3, 0.9), R_hand=(0.22, -0.78, 0.28))),
    "eira": dict(s="spear", a=("cut_flat", "whirl2", "thrust"), v=("hair", "look"), e=0.7, p=5.0, k=dict(L_hand=(0.24, -0.90, 0.10), L_elbow=(0.4, 0, -1))),
    "teo": dict(s="fists", a=("jab_cross", "ground_pound", "ground_pound"), v=("roll", "bump"), e=1.0, p=4.6, k=dict(R_hand=(-0.18, -0.52, 0.40), L_hand=(-0.18, -0.58, 0.36), R_elbow=(1, -0.5, 0), L_elbow=(1, -0.5, 0))),
    "suki": dict(s="staff", a=("point_staff", "plant_staff", "raise_staff"), v=("hair", "hop"), e=1.2, p=3.8, k=dict(POISE, R_hand=(0.30, -0.90, 0.18), R_elbow=(0.5, 0, -1), R_aim=NONE, L_hand=(0.10, -0.60, 0.06), L_elbow=(1, 0, -0.55))),
    "diego": dict(s="dual", a=("cross_cut", "cut_flat_dual", "flurry"), v=("roll", "bump"), e=1.3, p=3.6, k=dict(R_hand=(0.42, -0.72, 0.18), L_hand=(0.26, -0.80, 0.28), spine=(4, -2, -5))),
    "tavita": dict(s="hammer", a=("slam", "brace_club", "double_slam"), v=("roll", "look"), e=0.9, p=5.0),
    "lucien": dict(s="pistols", a=("pistol", "toast", "pistol4"), v=("hair", "bow"), e=0.8, p=4.6),
    "bao": dict(s="monk", a=("throw", "lash", "whirl"), v=("bow", "roll"), e=0.9, p=4.4),
    "anselm": dict(s="monk", a=("slam", "bloom", "bloom"), v=("bow", "look"), e=0.6, p=5.6),
    "silas": dict(M=1, s="scythe", a=("cut_down", "cut_flat", "double_cut"), v=("look", "shift"), e=0.6, p=5.4),
    "kofi": dict(s="spear", a=("throw", "throw", "throw2"), v=("hop", "roll"), e=1.3, p=3.6, k=dict(RELAX, L_hand=(0.22, -0.92, 0.1), L_elbow=(0.4, 0, -1))),
    "hollis": dict(s="hammer", a=("slam", "brace_club", "double_slam"), v=("roll", "shift"), e=0.8, p=5.2, k=dict(R_hand=(0.26, -0.84, 0.22), R_aim=(0.25, -0.62, 0.70), spine=(2, 6, 0))),
    "ezra": dict(s="casual", a=("throw_l", "throw_l", "bloom"), v=("look", "shift"), e=0.9, p=4.4, k=dict(L_hand=(0.16, -0.62, 0.36), L_elbow=(0.8, -0.8, -0.4), R_hand=(0.14, -0.62, 0.08), R_elbow=(1, 0, -0.5))),
    "corvin": dict(s="launcher", a=("blast", "blast3", "blast_up"), v=("look", "shift"), e=0.7, p=4.8),
    "mirelle": dict(s="whip", a=("lash", "beckon", "lash2"), v=("hair", "shift"), e=0.9, p=4.6),
    "odette": dict(s="fans", a=("sweep_arm", "sweep_both", "fan_flourish"), v=("fan", "hair"), e=0.8, p=4.8, k=dict(LEVEL, R_hand=(0.62, -0.08, 0.10), R_aim=(0.10, 0.98, 0.10), R_elbow=(0.2, -1, -0.1), L_hand=(0.52, -0.66, 0.10), L_aim=(0.80, -0.50, 0.15)), g=dict(R_hand=(0.50, -0.02, 0.32), R_aim=(0.10, 0.98, 0.10), R_elbow=(0.2, -1, -0.1), L_hand=(0.52, -0.40, 0.22), L_aim=(0.55, 0.75, 0.20), L_elbow=(0.2, -1, -0.3))),
    "coralie": dict(s="harp", a=("pluck", "pluck_wide", "bloom_r"), v=("sway", "hair"), e=0.9, p=5.0),
    "amara": dict(s="lady", a=("spray", "bloom", "bloom"), v=("hair", "sway"), e=0.9, p=4.6, m=0, k=dict(R_hand=(0.10, -0.60, 0.06), R_elbow=(1, 0, -0.55), L_hand=(0.04, -0.46, 0.44), L_elbow=(0.8, -1, -0.2))),
    "calla": dict(s="lady", a=("throw", "throw", "sweep_both"), v=("hair", "look"), e=0.7, p=5.0, k=dict(R_hand=(-0.06, -0.38, 0.40), R_elbow=(0.8, -1, -0.1))),
    "brigid": dict(s="launcher", a=("blast_big", "blast_low", "blast3"), v=("roll", "look"), e=1.0, p=4.2),
    "nadia": dict(s="lantern", a=("lantern_out", "lantern_low", "lantern_up"), v=("look", "bow"), e=0.6, p=5.4, k=dict(L_hand=(0.05, -0.74, 0.22), L_elbow=(0.8, 0, -1))),
    "juno": dict(s="tech", a=("point_r", "push", "bloom"), v=("look", "open"), e=1.1, p=3.8),
    "mags": dict(s="casual", a=("kick", "kick", "ground_pound"), v=("hop", "roll"), e=1.6, p=3.2, k=dict(R_hand=(0.08, -0.74, 0.30), L_hand=(0.08, -0.74, 0.30), R_elbow=(1, 0, -0.6), L_elbow=(1, 0, -0.6))),
    "wren": dict(s="dual", a=("pounce", "throw", "flurry"), v=("look", "roll"), e=1.1, p=3.8, m=1),
    "liv": dict(s="staff", a=("point_staff", "strike_staff", "raise_staff"), v=("bow", "look"), e=0.6, p=5.2, k=dict(L_hand=(-0.16, -0.44, 0.40), L_elbow=(0.9, -1, 0))),
    "estelle": dict(s="spear", a=("thrust", "raise_staff", "triple_thrust"), v=("hop", "hair"), e=1.2, p=3.8),
    "nikolai": dict(s="staff", a=("cut_flat", "strike_staff", "raise_staff"), v=("open", "roll"), e=0.9, p=4.6, k=dict(SQUARE, L_hand=(0.10, -0.62, 0.10), L_elbow=(1, 0, -0.55))),
    "oren": dict(s="shield", a=("bash", "brace", "brace"), v=("look", "roll"), e=0.8, p=4.8, M=1),
    "tamsin": dict(s="tech", a=("snap", "snap3", "snap_up"), v=("look", "hop"), e=1.2, p=3.6),
    "isolde": dict(s="staff", a=("thrust", "raise_staff", "whirl2"), v=("hair", "look"), e=0.6, p=5.6, k=dict(POISE, L_hand=(0.24, -0.72, 0.28), L_elbow=(0.8, -0.6, -0.6))),
    "anton": dict(s="whip", a=("lash", "lash", "slam1"), v=("roll", "look"), e=0.8, p=5.0, k=dict(SQUARE, L_hand=(0.22, -0.92, 0.12), L_elbow=(0.4, 0, -1))),
    "jola": dict(s="fists", a=("pounce", "cross_claw", "pounce"), v=("cat", "look"), e=1.0, p=4.0, k=dict(POISE, R_hand=(0.26, -0.80, 0.24), L_hand=(0.12, -0.60, 0.10), L_elbow=(1, 0, -0.5))),
    "malik": dict(s="whip", a=("throw", "whirl", "lash2"), v=("look", "shift"), e=0.7, p=4.6, k=dict(RELAX, L_hand=(0.06, -0.72, 0.24), L_elbow=(0.9, 0, -0.8))),
    "rowan": dict(s="hammer", a=("cut_flat", "plant2", "slam"), v=("shift", "look"), e=0.7, p=5.0, k=dict(R_hand=(0.27, -0.87, 0.18), R_aim=(0.05, -1, 0.04), R_elbow=(0.6, 0, -1))),
    "brix": dict(s="dual", a=("cross_cut", "flurry", "flurry"), v=("hop", "bump"), e=1.5, p=3.2),
    "kiri": dict(s="casual", a=("throw", "sweep_arm", "whirl"), v=("hop", "look"), e=1.3, p=3.4, k=dict(R_hand=(0.42, -0.50, 0.32), R_aim=(0.40, 0.88, 0.05), R_elbow=(0.7, -0.8, -0.4)), g=dict(R_hand=(0.42, -0.36, 0.42), R_aim=(0.42, 0.85, 0.20))),
    "noelle": dict(s="dual", a=("cross_cut", "flurry", "flurry"), v=("hair", "roll"), e=1.0, p=4.0, k=dict(POISE)),
}
STYLE["lantern"] = (P(st(RELAX), **side("R", hand=(0.40, 0.12, 0.56), aim=(0, -1, 0.02), elbow=(0.7, -1, -0.2)), **side("L", **HANG)),
                    P(st(FIGHT), **side("R", hand=(0.06, -0.08, 0.66), aim=(0, -1, 0.05), elbow=(0.7, -1, -0.2)), **side("L", hand=(0.10, -0.52, 0.40), elbow=(0.7, -0.6, -0.6))))
STYLE["scythe"] = (P(st(RELAX), **side("R", hand=(0.36, -0.50, 0.38), aim=(0.05, 1, 0.02), elbow=(0.8, -0.8, -0.4))), STYLE["great"][1])


def _raise_blade(g):
    return raise_staff(g)


def _two(g, on):
    return P(g, L_on=on)


def hung(move, lean=0.35):
    """The same move with something that hangs from the hand: it swings, it never points up."""
    def f(g):
        ks = MOVES[move](g)
        free = side("L", on=0, hand=g["L_hand"], elbow=g["L_elbow"])
        return [(t, P(p, R_aim=(0, -1, lean * (t == 0.0) - 0.25 * (-0.5 < t < -0.1)), **(free if p["L_on"] else {}))) for t, p in ks]
    return f


def _mirrored(f):
    return lambda g: [(t, mirror(p)) for t, p in f(mirror(g))]


MOVES.update(
    lantern_out=hung("point_staff", 0.8), lantern_low=hung("plant_staff"), lantern_up=hung("raise_staff"),
    raise_blade=_raise_blade, whirl2=lambda g: whirl(P(g, L_on=0, L_hand=(0.3, -0.4, 0.4))), cut_flat_dual=cut_flat,
    throw_stab=lambda g: thrust(P(g, L_on=0)), thrust_dagger=lambda g: thrust(P(g, L_on=0)),
    brace_club=lambda g: seq(g, (-0.6, {}), (-0.24, dict(hip=(0, 0, 0), spine=(0, -6, 0), R_hand=(-0.10, 0.10, 0.62), R_aim=(-0.15, 0.98, 0.1), R_clav=(8, 4))),
                             (0.0, dict(hip=(0, -0.16, 0.03), hipr=(-14, 4, 0), spine=(4, 12, 0), R_hand=(-0.22, -0.20, 0.66), R_aim=(-0.62, 0.70, 0.35), R_clav=(0, 6), L_foot=(0.2, 0.28, 10, 0, 0), R_foot=(0.2, -0.26, 46, 0, 0))),
                             (0.7, {}), (1.15, None)),
    toast=lambda g: seq(g, (-0.6, {}), (-0.25, dict(hip=(0, -0.04, 0), spine=(0, 8, 0), R_hand=(-0.1, -0.35, 0.45), L_hand=(0.12, -0.55, 0.10))),
                        (0.0, dict(hip=(-0.03, 0, 0), hipr=(-20, 0, -3), spine=(6, -6, 5), head=(0, -8, 0), R_hand=(0.10, 0.62, 0.55), R_aim=(0.05, 1, 0.1), R_clav=(14, 4), L_hand=(0.40, -0.35, 0.35))), (0.7, {}), (1.15, None)),
    beckon=lambda g: seq(g, (-0.6, {}), (-0.22, dict(hip=(0.02, -0.03, 0), hipr=(-34, 0, 0), spine=(-6, 0, 4), L_hand=(-0.05, 0.10, 0.45), L_elbow=(0.7, -1, 0))),
                         (0.0, dict(hip=(0.04, -0.03, 0.05), hipr=(-40, 0, 3), spine=(-4, 2, -6), L_hand=(0.02, 0.05, 0.97), L_clav=(2, 12), head=(0, 0, 6))),
                         (0.25, dict(L_hand=(0.02, 0.02, 0.88))), (0.5, {}), (0.95, None)),
    pluck=lambda g: seq(g, (-0.6, {}), (-0.18, dict(hip=(0, -0.03, -0.02), spine=(2, 6, 3), R_hand=(-0.32, -0.32, 0.42), head=(4, 6, 6))),
                        (0.0, dict(hip=(0, -0.04, 0.05), spine=(-6, 0, -3), R_hand=(0.42, -0.05, 0.72), R_elbow=(0.8, -0.8, -0.2), head=(0, 0, 0))), (0.4, {}), (0.85, None)),
    pluck_wide=lambda g: combo(MOVES["pluck"](g), MOVES["pluck"](g), .45),
    bloom_r=lambda g: seq(g, (-0.62, {}), (-0.25, dict(hip=(0, -0.07, 0), spine=(0, 12, 0), R_hand=(-0.30, -0.36, 0.42), head=(0, 8, 0))),
                          (0.0, dict(hip=(0, 0, 0), spine=(0, -8, 0), head=(0, -10, 0), R_hand=(0.55, 0.60, 0.35), R_elbow=(0.9, -0.6, 0), R_clav=(14, 0), L_hand=(0.02, -0.18, 0.55))), (0.75, {}), (1.2, None)),
    spray=lambda g: seq(g, (-0.6, {}), (-0.2, dict(hip=(-0.03, -0.03, -0.02), hipr=(-20, 0, 0), spine=(-4, 0, 4), L_hand=(-0.02, -0.12, 0.45))),
                        (0.0, dict(hip=(0.03, -0.04, 0.07), hipr=(-36, 0, 0), spine=(-8, 5, 0), L_hand=(-0.02, 0.06, 0.95), L_clav=(3, 12), R_hand=(0.30, -0.55, 0.10))), (0.4, {}), (0.85, None)),
    point_r=lambda g: seq(g, (-0.6, {}), (-0.22, dict(hipr=(-40, 0, 0), R_hand=(0.05, -0.05, 0.35), R_elbow=(1, -0.5, -0.3))),
                          (0.0, dict(hip=(0, -0.05, 0.07), hipr=(-6, 0, 0), spine=(12, 8, 0), R_hand=(-0.08, 0.05, 0.98), R_clav=(3, 14))), (0.35, {}), (0.8, None)),
    bash_r=_mirrored(bash), slam1=lambda g: slam(P(g, L_hand=(0.2, -0.4, 0.35))),
    cross_claw=cross_cut,
    snap=lambda g: seq(g, (-0.6, {}), (-0.22, dict(hip=(0, -0.08, 0.02), hipr=(-16, 0, 0), spine=(0, 8, 0), R_hand=(-0.20, 0.08, 0.44), L_hand=(-0.16, 0.04, 0.46), R_elbow=(0.8, -1, 0), L_elbow=(0.8, -1, 0))),
                       (0.0, {}), (0.06, dict(hip=(0, -0.07, -0.02), spine=(0, 3, 0))), (0.35, {}), (0.8, None)),
    snap3=lambda g: combo(MOVES["snap"](g), MOVES["snap"](mirrorish(g)), .4),
    snap_up=lambda g: seq(g, (-0.6, {}), (-0.24, dict(hip=(0, -0.1, 0), spine=(0, 14, 0), R_hand=(-0.25, -0.2, 0.42), L_hand=(-0.3, -0.25, 0.42))),
                          (0.0, dict(hip=(0, 0, 0.02), spine=(0, -6, 0), head=(0, -10, 0), R_hand=(-0.20, 0.75, 0.45), L_hand=(-0.22, 0.70, 0.45), R_clav=(14, 0), L_clav=(14, 0))), (0.7, {}), (1.15, None)),
    blast_low=lambda g: fire_from_hip(g, 2, .36, -.25),
    # Brigid's foam cannon: she braces low, and the shot shoves her back onto her rear foot with the barrel thrown up.
    blast_big=lambda g: seq(g, (-0.6, {}), (-0.26, dict(hip=(0, -0.15, 0.09), hipr=(-34, 4, 0), spine=(4, 12, 0), R_hand=(0.02, -0.48, 0.48), R_aim=(-0.50, 0.0, 0.90), R_elbow=(0.9, -0.2, -0.7), L_foot=(0.2, 0.26, 10, 0, 0), R_foot=(0.2, -0.26, 46, 0, 0))),
                            (0.0, {}), (0.08, dict(hip=(0, -0.10, -0.16), hipr=(-46, -4, 0), spine=(-4, -14, 0), head=(0, -8, 0), R_hand=(0.14, -0.26, 0.16), R_aim=(-0.45, 0.46, 0.76))),
                            (0.26, dict(hip=(0, -0.12, -0.12), spine=(-2, -8, 0))), (0.62, dict(hip=(0, -0.09, 0.0), spine=(2, 6, 0), R_hand=(0.02, -0.46, 0.38), R_aim=(-0.50, 0.04, 0.90))), (1.15, None)))


def mirrorish(g):
    return P(g, hip=(0.05, -0.05, 0.03))


# ---------------------------------------------------------------- idles --
def idle(p, sec, e, seed, gesture=None):
    """A loop that breathes: weight eases side to side, no turning of the trunk."""
    n = int(round(sec * Q.FPS)) + 1
    w = 2 * np.pi * np.arange(n) / (n - 1)
    r = np.random.default_rng(seed)
    a, b = r.uniform(-0.5, 0.5, 2)
    V = np.repeat(vec(p)[None], n, 0)
    at = {}
    i = 0
    for k, m in FIELDS:
        at[k] = i
        i += m
    br = np.sin(2 * w + a)          # two breaths a loop
    sh = np.sin(w + b)              # one weight shift a loop
    V[:, at["hip"]] += 0.010 * sh * e
    V[:, at["hip"] + 1] += -0.0045 * (1 - br) * e
    V[:, at["hipr"] + 2] += 0.8 * sh * e
    V[:, at["spine"] + 1] += -1.3 * br * e
    V[:, at["spine"] + 2] += -1.0 * sh * e
    V[:, at["head"]] += 4.0 * np.sin(w + b + 0.9) * e ** 0.5
    V[:, at["head"] + 1] += 1.2 * np.sin(2 * w + a - 0.7)
    for s, o in (("L", 0.35), ("R", 0.0)):
        V[:, at[s + "_clav"]] += 1.6 * br * e
        V[:, at[s + "_hand"] + 1] += 0.012 * np.sin(2 * w + a - 0.5 - o) * e
        V[:, at[s + "_hand"] + 2] += 0.010 * np.sin(w + b - 0.6 - o) * e
    if gesture:
        T = np.linspace(0, 1, n)
        for name, ch in GESTURE[gesture]:
            c, half = name
            g = np.clip(1 - np.abs(T - c) / half, 0, 1)
            g = g * g * (3 - 2 * g)
            for k, d in ch.items():
                absolute = k.startswith("=")
                k = k.lstrip("=")
                d = np.atleast_1d(np.asarray(d, float))
                j = at[k]
                cur = V[:, j:j + len(d)]
                V[:, j:j + len(d)] = cur + g[:, None] * ((d - cur) if absolute else d)
    return V


# (centre, half-width) of the loop, then what moves. "=field" goes to a value, "field" adds.
# Gestures use the free hand; ROSTER picks ones that suit whoever holds a weapon in the right.
GESTURE = dict(
    look=[((0.32, 0.22), dict(head=(26, 0, 0))), ((0.72, 0.20), dict(head=(-22, 3, 0)))],
    shift=[((0.5, 0.42), dict(hip=(0.07, 0, 0), hipr=(0, 0, 4), spine=(0, 0, -6), head=(-10, 0, 2)))],
    roll=[((0.30, 0.20), dict(L_clav=(12, -6), R_clav=(12, -6), spine=(0, -5, 0))), ((0.62, 0.24), dict(head=(0, 6, 14)))],
    bump=[((0.32, 0.22), {"=R_hand": (-0.42, -0.42, 0.45), "=L_hand": (-0.42, -0.42, 0.45), "=R_elbow": (1, -0.4, 0), "=L_elbow": (1, -0.4, 0), "=R_aim": NONE, "=L_aim": NONE}), ((0.7, 0.2), dict(head=(0, -4, -8)))],
    hop=[((0.25, 0.14), dict(hip=(0, -0.05, 0))), ((0.45, 0.14), dict(hip=(0, -0.05, 0), head=(12, 0, 6))), ((0.72, 0.2), dict(head=(-16, 0, -6)))],
    hair=[((0.45, 0.30), {"=L_hand": (0.05, 0.30, 0.22), "=L_elbow": (1, -0.2, 0.4), "=L_aim": NONE, "head": (8, 2, -8), "L_clav": (8, 0)})],
    bow=[((0.5, 0.34), dict(spine=(0, 16, 0), head=(0, 18, 0)))],
    open=[((0.45, 0.32), {"=L_hand": (0.42, -0.35, 0.55), "=L_elbow": (0.7, -1, -0.2), "=L_aim": NONE, "head": (10, 0, 4)})],
    fan=[((0.25, 0.16), dict(R_aim=(0.5, -0.2, 0.3))), ((0.45, 0.14), dict(R_aim=(-0.3, 0, 0.2))), ((0.66, 0.18), dict(R_aim=(0.5, -0.2, 0.3), head=(8, 0, 6)))],
    sway=[((0.28, 0.26), dict(hip=(0.05, 0, 0), spine=(0, 0, -6), head=(0, 0, 6))), ((0.74, 0.24), dict(hip=(-0.05, 0, 0), spine=(0, 0, 6), head=(0, 0, -6)))],
    cat=[((0.4, 0.3), dict(hip=(0, -0.08, 0), spine=(0, 14, 0), head=(16, -4, 10))), ((0.75, 0.18), dict(head=(-14, 0, -6)))],
)

# ================================================================== grips ==
# How each hand holds its weapon. The game used to hang every prop by its origin
# from the wrist along the fingers. Prop axes here are the FBX's own: x across,
# y through, z along the shaft (3.3 = a hunter's height).
#   at     the point that sits in the palm; slide = that height, centred on the shaft
#   tilt   how far the shaft leans from square across the palm towards the fingers
#   axes   which prop direction meets which hand direction (fing, thumb, palm, back,
#          hang = between fingers and palm, where a thing swings from a closed fist)
#   point  the prop direction a pose's aim steers, when it is not the shaft
#   pad    room between palm and centre when the handle's own thickness is not enough; wrist = worn, not held
#   mirror flip the left hand's copy. None = placed by its own case in Hunter3D.Weapons
Z, X_, FLIP = (0, 0, 1), (1, 0, 0), dict(axes=((0, 0, 1), "shaft", (-1, 0, 0), "fing"))
FACE = dict(axes=((0, 0, 1), "shaft", (0, -1, 0), "fing"))  # a flat head turned to the viewer when the weapon stands upright
GRIP = {
    "kofi-spear": dict(tilt=45, slide=0.6), "aya-lance": dict(tilt=45, slide=0.3), "eira-glaive": dict(tilt=45, slide=-0.15),
    "estelle-starspear": dict(tilt=45, slide=0.6), "isolde-spindle": dict(FACE, tilt=45, slide=0.9),
    "liv-candelabra": dict(FACE, tilt=20, slide=0.75), "nikolai-crook": dict(FACE, tilt=20, slide=0.77), "jax-staff": dict(tilt=20, slide=0.8),
    "mina-staff": dict(FACE, tilt=20, at=(0, 0, 0.52)), "ines-staff": dict(tilt=20, at=(0, 0, 0.5)), "nadia-lantern": dict(axes=(X_, "thumb", Z, "hang"), at=(0, 0, 0), point=Z),
    "rowan-spade": dict(FACE, slide=0.2), "hollis-sledgehammer": dict(slide=0.2), "tavita-club": dict(slide=0.15), "anton-flail": dict(slide=0.15),
    "yuna-katana": dict(FLIP, slide=0.10), "malik-kusarigama": dict(FLIP, slide=0.72), "noelle-sickles": dict(FLIP, slide=0.40),
    "wren-picks": dict(slide=0.14), "mirelle-whip": dict(slide=0.08), "calla-needles": dict(slide=0.07, tilt=55), "kiri-kite": dict(FACE, slide=0.03, tilt=35),
    "dex-rifle": dict(tilt=48, slide=-0.18), "corvin-rifle": dict(tilt=48, slide=0.23),
    "brigid-foamcannon": dict(axes=(Z, "thumb", (-1, 0, 0), "fing"), at=(0.48, 0, 0.45), point=(-1, 0, 0)),
    "odette-fan": dict(axes=(X_, "shaft", Z, "fing"), at=(-0.27, 0, 0.435), point=X_, tilt=15),
    "coralie-harp": dict(axes=(Z, "thumb", (0, -1, 0), "fing"), at=(0, -0.29, 0.36)),
    "amara-atomizer": dict(axes=(Z, "thumb", X_, "fing"), at=(-0.03, 0, 0.13), pad=0.05),
    "tamsin-camera": dict(axes=((0, 0, -1), "thumb", (0, 1, 0), "fing"), at=(0, 0, 0.36), point=(0, 1, 0)),
    "lio-bow": dict(axes=((0, 1, 0), "thumb", X_, "fing"), at=(0.0, 0, 0), point=(0, 1, 0)),
    "jola-claws": dict(axes=((0, 0, -1), "fing", X_, "thumb"), at=(0, 0, 0.19), wrist=1, mirror=1),
    "doha-shield": dict(axes=((0, 0, -1), "fing", (0, -1, 0), "back"), at=(-0.0625, 0.15, 0.025), wrist=1, point=(0, -1, 0)),
    "oren-shield": dict(axes=((0, 0, -1), "fing", (0, -1, 0), "back"), at=(0, 0.16, -0.12), wrist=1, point=(0, -1, 0)),
    "toma-gauntlets": None, "juno-drone": None, "mags-skateboard": None, "kai-chain-link": None,
}
HELD = dict(toma="toma-gauntlets", kofi="kofi-spear", lio="lio-bow", doha="doha-shield", aya="aya-lance", yuna="yuna-katana",
            rin="rin-daggers", eira="eira-glaive", diego="diego-hookswords", mirelle="mirelle-whip", coralie="coralie-harp",
            amara="amara-atomizer", calla="calla-needles", juno="juno-drone", mags="mags-skateboard", wren="wren-picks",
            liv="liv-candelabra", estelle="estelle-starspear", nikolai="nikolai-crook", oren="oren-shield", tamsin="tamsin-camera",
            isolde="isolde-spindle", anton="anton-flail", jola="jola-claws", malik="malik-kusarigama", rowan="rowan-spade",
            brix="brix-blades", kiri="kiri-kite", noelle="noelle-sickles", tavita="tavita-club", brigid="brigid-foamcannon",
            corvin="corvin-rifle", dex="dex-rifle", haru="haru-greatsword", ines="ines-staff", jax="jax-staff", mina="mina-staff",
            nadia="nadia-lantern", odette="odette-fan", pip="pip-dagger", kai="kai-blade")
FISTS = {"rin-daggers", "diego-hookswords", "yuna-katana"}  # hands modelled closed: the handle sits in the hollow
BOTH = {"rin", "diego", "wren", "jola", "brix", "noelle", "odette", "toma"}
LEFT = {"lio", "coralie", "amara", "doha"}
# weapons that are part of the body mesh: the shaft, as the hand bone sees it, runs
# from the hand to the registered tip (HunterModels.ModeledWeapons)
MESH_TIP = dict(anselm=("Right", 0.3036, 0.6444, 0.2108), bao=("Right", 0.1982, 0.5078, 0.0853),
                sera=("Right", -0.2440, 0.9731, 0.1781), silas=("Left", -0.0892, 0.9971, 0.0393),
                suki=("Right", 0.2479, 1.0, 0.2064))
# in-mesh weapons that run on from the fingers, both hands or one
ON_FINGERS = dict(hollis=("Right",), lucien=("Right", "Left"))
SHIELDS = dict(doha="Left", oren="Right")  # turned by the forearm only


def prop_file(h):
    return "kai-blade-" + h[-1] if h.startswith("kai") else HELD.get(h)


# handle half-thickness in prop units where the prop's own slice does not say it
RADIUS = {"odette-fan": 0.035, "kiri-kite": 0.035, "lio-bow": 0.05, "nadia-lantern": 0.03, "coralie-harp": 0.06,
          "amara-atomizer": 0.07, "tamsin-camera": 0.10, "calla-needles": 0.04, "rowan-spade": 0.05, "dex-rifle": 0.07,
          "corvin-rifle": 0.06, "brigid-foamcannon": 0.06, "mina-staff": 0.05, "ines-staff": 0.055, "isolde-spindle": 0.035, "mirelle-whip": 0.05,
          **{"kai-blade-" + k: 0.045 for k in "abcdes"}}


_centre = {}


def prop_verts(name):
    path = os.path.join(HERE, "../../unity/Assets/Ranksurge/Models/Weapons", name + ".fbx")
    with open(path, "rb") as fh:
        roots = Q.F.rw_parse(fh.read())[1]
    geo = [c for r in roots if r.name == "Objects" for c in r.children if c.name == "Geometry"][0]
    return Q.F.props(Q.F.kid(geo, "Vertices"))[0].reshape(-1, 3)


def radius(name):
    """Half the handle's thickness where the hand holds it, as a fraction of height."""
    if name not in RADIUS:
        g = GRIP.get(name) or {}
        V = prop_verts(name)
        V = V[np.abs(V[:, 2] - (g["at"][2] if "at" in g else g.get("slide", 0.03))) < 0.08]
        off = np.linalg.norm((V - (V.max(0) + V.min(0)) / 2)[:, :2], axis=1)
        RADIUS[name] = float(np.clip(np.percentile(off, 60), 0.025, 0.085))
    return RADIUS[name] / 3.3




def shaft_centre(name, z):
    """Where the handle runs at height z of a prop: props are fitted by tip, not by handle."""
    if (name, z) not in _centre:
        V = prop_verts(name)
        V = V[np.abs(V[:, 2] - z) < 0.06]
        _centre[name, z] = (V.max(0) + V.min(0)) / 2 if len(V) else np.array([0, 0, z])
    return np.r_[_centre[name, z][:2], z]


def grip_frame(rig, s, name):
    """Prop -> hand bone rotation, position (parts of the hunter's height) and mirroring."""
    g = GRIP.get(name, {})
    if g is None:
        return None
    f, t, pa = rig.hand_axes(s)
    u = rig.H / 3.3
    a = np.radians(g.get("tilt", 28))
    way = dict(fing=f, thumb=t, palm=pa, back=-pa, hang=Q.unit(f + pa), shaft=Q.unit(t * np.cos(a) + f * np.sin(a)))
    flip = np.diag([-1.0, 1, 1]) if g.get("mirror") and s == "Left" else np.eye(3)
    up = lambda v: flip @ np.array([v[0], v[2], -v[1]], float)  # noqa: E731  FBX z-up to y-up
    p1, h1, p2, h2 = g.get("axes", (Z, "shaft", X_, "fing"))
    R = rig.R0[s + "Hand"].T
    X = R @ Q.frame(way[h1], way[h2]) @ Q.frame(up(p1), up(p2)).T
    at = g["at"] if "at" in g else shaft_centre(name, g.get("slide", 0.03))
    seat = np.zeros(3) if g.get("wrist") else f * 0.045 * rig.H + pa * (0.014 * rig.H + max(g.get("pad", 0) * u, 0 if name in FISTS else radius(name) * rig.H))
    return X, (R @ seat - X @ up(at) * u) / rig.H, X @ up(g.get("point", p1)), bool(flip[0, 0] < 0)


def set_shafts(rig, h):
    base = "kai" if h.startswith("kai") else h
    sides = ("Left", "Right") if base in BOTH else ("Left",) if base in LEFT else ("Right",)
    if base in MESH_TIP:
        s, right, up, fwd = MESH_TIP[base]
        tip = np.array([-right, up, fwd]) * rig.H + np.array([0, rig.floor, 0])
        c = rig.p0[s + "Hand"] + rig.R0[s + "Hand"] @ rig.grip(s)[0]
        rig.shaft[s] = rig.R0[s + "Hand"].T @ Q.unit(tip - c)
        return
    if base in ON_FINGERS:
        for s in ON_FINGERS[base]:
            rig.shaft[s] = rig.R0[s + "Hand"].T @ rig.hand_axes(s)[0]
        return
    if base in SHIELDS:
        rig.shaft[SHIELDS[base]] = grip_frame(rig, SHIELDS[base], HELD[base])[2]
        rig.face.add(SHIELDS[base])
        return
    name = prop_file(h)
    for s in sides:
        g = grip_frame(rig, s, name) if name else None
        if g is not None:
            rig.shaft[s] = Q.unit(g[2])


# ================================================================= writing ==
def slots():
    """(clip, impact, length) per slot and idle variants per model, from HunterModels.cs."""
    import re
    src = open(os.path.join(HERE, "../../unity/Assets/Ranksurge/Scripts/Game/HunterModels.cs"), encoding="utf-8").read()
    pat = r'C\("(\w+)", ([\d.]+)f, ([\d.]+)f\)'
    helper = {m[1]: m[2] for m in re.finditer(r"static Rig (\w+)\(.*?\) => (.*?);", src)}
    out = {}
    for m in re.finditer(r'^\s*\["([\w-]+)"\] = (new Rig\((.*)|(\w+)\(\w*\),)', src, re.M):
        body = m[3] or helper.get(m[4], "")
        c = [(a, float(b), float(d)) for a, b, d in re.findall(pat, body)]
        if len(c) == 3:
            out[m[1]] = c
    return out


def author(h, src, dst, only=None):
    rig = Q.Rig(Q.F.Fbx(src))
    set_shafts(rig, h)
    base = "kai" if h.startswith("kai") else h
    c = ROSTER[base]
    rest, guard = STYLE[c["s"]]
    rest = P(rest, **c.get("k", {}))
    guard = P(guard, **c.get("g", {}))
    if c.get("m"):
        # mirror body and feet only; hands keep their weapons
        q = mirror(rest)
        rest = P(q, **{k: v for k, v in rest.items() if k[2:] in ("hand", "aim", "on", "at", "roll", "elbow")})
    if c.get("M"):  # the weapon is in the left hand: mirror everything
        rest, guard = mirror(rest), mirror(guard)
    seed = sum(map(ord, h))
    order = ("Left", "Right") if c.get("M") else ("Right", "Left")
    clips = {"Idle": idle(rest, c["p"], c["e"], seed),
             "Idle1": idle(rest, c["p"] * 1.35, c["e"], seed + 1, c["v"][0]),
             "CombatIdle": idle(guard, 2.6 + 0.25 * (seed % 4), c["e"] * 1.1, seed + 2),
             "Idle3": idle(rest, c["p"] * 1.35, c["e"], seed + 3, c["v"][1]),
             "Idle2": idle(rest, c["p"] * 1.35, c["e"], seed + 3, c["v"][1])}
    for name, V in clips.items():
        if name in rig.curve and only in (None, name):
            rig.write(name, [unvec(v, order) for v in V])
    for (clip, impact, length), move in zip(slots()[h], c["a"]):
        if only not in (None, clip):
            continue
        speed = min(1.6, max(1.0, impact / 0.5))
        t = np.arange(int(round(length * Q.FPS)) + 1) / Q.FPS
        move = _mirrored(MOVES[move]) if c.get("M") else MOVES[move]
        V, _ = play(move(guard), (t - impact) / speed, order)
        rig.write(clip, [unvec(v, order) for v in V])
    for clip, keys in (("HitReaction", hit(guard)), ("Victory", victory(base, rest, guard))):
        if clip in rig.curve and only in (None, clip):
            n = rig.frames(clip)
            stretch = max(1.0, (n / Q.FPS) / 3.4) if clip == "Victory" else 1.0
            V, _ = play(keys, np.arange(n) / Q.FPS / stretch, order)
            rig.write(clip, [unvec(v, order) for v in V])
    rig.f.save(dst)
    return rig


def hit(g):
    """Rocked back by a blow, then back to guard. Time runs from the start of the clip."""
    return [(0, g), (0.03, g), (0.13, P(g, hip=(0, -0.06, -0.10), hipr=(np.add(g["hipr"], (-6, -4, 0))), spine=(-8, -10, -5), head=(-10, -14, 8),
                                        R_hand=(0.22, -0.40, 0.42), L_hand=(0.26, -0.30, 0.45), L_on=0, R_foot=(0.18, -0.30, 48, 0, 0))),
            (0.30, P(g, hip=(0, -0.075, -0.06), spine=(-2, 10, 2), head=(0, 8, 0), L_on=0, L_hand=(0.12, -0.45, 0.42), R_foot=(0.18, -0.30, 48, 0, 0))),
            (0.75, g), (99, g)]


def victory(h, rest, guard):
    """Settle, celebrate, hold: a raised weapon, a flourish or a salute, by style."""
    s = ROSTER[h]["s"]
    up = dict(hip=(0.02, 0.0, 0.02), spine=(4, -8, -3), head=(0, -10, 0), R_hand=(0.18, 0.80, 0.30), R_aim=(0.02, 1, 0.05), R_clav=(18, 0), R_elbow=(0.9, -0.4, 0.2), L_on=0)
    kinds = dict(
        up=[up, dict(up, R_hand=(0.18, 0.72, 0.32)), up],
        fists=[dict(up, L_hand=(0.10, -0.60, 0.06), L_elbow=(1, 0, -0.5)), dict(R_hand=(0.10, 0.42, 0.42), spine=(4, 2, 0), head=NONE), dict(up)],
        bloom=[dict(hip=(0, 0, 0), spine=(0, -7, 0), head=(0, -8, 0), R_hand=(0.62, 0.35, 0.40), L_hand=(0.62, 0.35, 0.40), R_aim=(0.6, 0.8, 0.1), L_aim=(0.6, 0.8, 0.1),
                    R_elbow=(0.8, -0.7, 0), L_elbow=(0.8, -0.7, 0), R_clav=(10, 0), L_clav=(10, 0)), {}, dict(hip=(0.03, 0, 0), spine=(0, -3, -4), head=(8, 0, 4))],
        bow=[dict(hip=(0, -0.02, -0.03), spine=(0, 26, 0), head=(0, 26, 0), L_on=0, L_hand=(-0.20, -0.52, 0.36), L_elbow=(0.9, -0.8, 0)), {}, dict(spine=(0, 0, 0), head=(0, -4, 0), hip=(0, 0, 0))],
        two=[dict(up, L_hand=(0.18, 0.80, 0.30), L_aim=(0.02, 1, 0.05), L_clav=(18, 0), L_elbow=(0.9, -0.4, 0.2)), dict(R_hand=(0.45, 0.60, 0.30), L_hand=(0.45, 0.60, 0.30), R_aim=(0.4, 0.9, 0), L_aim=(0.4, 0.9, 0)), {}])
    k = dict(fists="fists", dual="two", fans="bloom", lady="bloom", harp="bow", monk="bow", tech="fists", shield="fists").get(s, "up")
    if h in ("mina", "liv", "nadia", "lucien", "silas", "isolde", "eira"):
        k = "bow"
    keys, cur = [(0, guard), (0.25, rest)], rest
    for t, ch in zip((0.85, 1.35, 1.85), kinds[k]):
        cur = P(cur, **ch)
        keys.append((t, cur))
    return keys + [(2.7, cur), (3.3, rest), (99, rest)]


def grips(models=None):
    """Grip placement per prop and hand, in the bone's own right-handed frame."""
    out = {}
    for h in sorted(os.listdir(models or MODELS)):
        base = "kai" if h.startswith("kai") else h
        name = prop_file(h)
        p = os.path.join(models or MODELS, h, h + ".fbx")
        if not name or GRIP.get(name, {}) is None or not os.path.exists(p):
            continue
        rig = Q.Rig(Q.F.Fbx(p))
        sides = ("Right", "Left") if base in BOTH else ("Left",) if base in LEFT else ("Right",)
        out[h] = {}
        for s in sides:
            X, o, way, flip = grip_frame(rig, s, name)
            out[h][s[0]] = dict(q=quat(X).round(4).tolist(), pos=(o * 3.3).round(4).tolist(), point=way.round(4).tolist())
            if flip:
                out[h][s[0]]["flip"] = 1
    return out


def quat(R):
    a, d = Q._axis(R)
    d = np.radians(d) / 2
    if abs(np.trace(R) + 1) < 1e-6:
        w, v = np.linalg.eigh((R + R.T) / 2)
        a = v[:, -1]
    return np.r_[a * np.sin(d), np.cos(d)]


if __name__ == "__main__":
    if sys.argv[1] == "--check":
        have = {"kai" if x.startswith("kai") else x for x in os.listdir(MODELS) if not x.endswith(".meta")}
        miss = have - set(ROSTER)
        bad = {h: m for h, c in ROSTER.items() for m in c["a"] if m not in MOVES}
        bad.update({h: v for h, c in ROSTER.items() for v in c["v"] if v not in GESTURE})
        print("missing", miss, "unknown", bad)
        sys.exit(bool(miss or bad))
    elif sys.argv[1] == "--grips-json":
        print(json.dumps(grips()))
    elif sys.argv[1] == "--grips-cs":
        # Unity mirrors x on import: (x, y, z) -> (-x, y, z), quaternion (x, y, z, w) -> (x, -y, -z, w)
        v3 = lambda p: "new Vector3(%.4ff, %.4ff, %.4ff)" % (-p[0], p[1], p[2])  # noqa: E731
        for h, d in grips().items():
            row = ", ".join("new Grip(%s, %s, new Quaternion(%.4ff, %.4ff, %.4ff, %.4ff), %s%s)" % (
                "true" if k == "L" else "false", v3(v["pos"]), v["q"][0], -v["q"][1], -v["q"][2], v["q"][3], v3(v["point"]),
                ", true" if v.get("flip") else "") for k, v in d.items())
            print('            ["%s"] = new[] { %s },' % (h, row))
    else:
        author(*sys.argv[1:5])
