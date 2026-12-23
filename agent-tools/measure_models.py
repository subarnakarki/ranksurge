"""Measures hunters and monsters the way ModelQaTests does, without Unity: every model, not just the first to fail.

Usage: python agent-tools/measure_models.py <hunters|monsters|file.fbx ...> [--clip Attack] [--fractions 0,0.5,1]

Poses the FBX's own takes (4 bones per vertex, cloth settled as HunterCloth does) and prints, as shares of the height the
game sizes the model by: ground = the standing idle's lowest point against the stored pose's (GroundOffsets not added),
feet = where the bare soles stand once the game has put the model down, attack = height at 55% of the attack against idle,
move = how far the middle and the busiest tenth of the body travel in that attack, lean = sideways and forward tilt of
hips-to-head in the idle, in degrees (+ is to the model's left, and forward). Needs numpy.
"""
import os
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "../tools/models"))
import cloth_sim  # noqa: E402
import fbx_mesh as F  # noqa: E402

MODELS = os.path.join(HERE, "../unity/Assets/Ranksurge/Models")
TICKS = 46186158000


def euler(e):
    """(...,3) degrees in FBX XYZ order to (...,3,3)."""
    x, y, z = np.moveaxis(np.radians(np.asarray(e, float)), -1, 0)
    cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    return np.stack([cz * cy, cz * sy * sx - sz * cx, cz * sy * cx + sz * sx,
                     sz * cy, sz * sy * sx + cz * cx, sz * sy * cx - cz * sx,
                     -sy, cy * sx, cy * cx], -1).reshape(x.shape + (3, 3))


class Model:
    def __init__(self, path):
        f = self.f = F.Fbx(path)
        root = {r.name: r for r in f.roots}
        objs = root["Objects"].children
        by_id = {F.props(o)[0]: o for o in objs if F.props(o)}
        self.name, self.local, self.parent = {}, {}, {}
        for i, o in by_id.items():
            if o.name != "Model":
                continue
            d = {F.props(q)[0]: F.props(q)[4:7] for q in F.kid(o, "Properties70").children}
            self.name[i] = F.label(F.props(o)[1])
            self.local[i] = [np.array(d.get(k, [v] * 3), float) for k, v in
                             ((b"Lcl Translation", 0), (b"Lcl Rotation", 0), (b"Lcl Scaling", 1), (b"PreRotation", 0))]
        layer, node, curve = {}, {}, {}
        for c in root["Connections"].children:
            p = F.props(c)
            a, b = by_id.get(p[1]), by_id.get(p[2])
            if a is None or b is None:
                continue
            if a.name == b.name == "Model":
                self.parent[p[1]] = p[2]
            elif a.name == "AnimationLayer":
                layer[p[1]] = p[2]
            elif a.name == "AnimationCurveNode" and b.name == "AnimationLayer":
                node.setdefault(p[1], {})["layer"] = p[2]
            elif a.name == "AnimationCurveNode" and b.name == "Model":
                node.setdefault(p[1], {}).update(bone=p[2], prop="TRS".index(p[3].decode()[4]))
            elif a.name == "AnimationCurve":
                t, v = (F.props(F.kid(a, k))[0] for k in ("KeyTime", "KeyValueFloat"))
                curve.setdefault(p[2], []).append(("XYZ".index(p[3].decode()[-1]), t / TICKS, np.array(v, float)))
        self.takes = {F.label(F.props(o)[1]).split("|")[-1]: [] for o in objs if o.name == "AnimationStack"}
        for i, d in node.items():
            if "bone" in d and "layer" in d and i in curve:
                take = F.label(F.props(by_id[layer[d["layer"]]])[1]).split("|")[-1]
                self.takes[take].append((d["bone"], d["prop"], curve[i]))
        self.order = []
        while len(self.order) < len(self.name):
            self.order += [i for i in self.name if i not in self.order and (i not in self.parent or self.parent[i] in self.order)]
        self.id = {n: i for i, n in self.name.items()}
        cut = np.sort(f.W, 1)[:, -4][:, None] if f.W.shape[1] > 4 else 0
        W = np.where(f.W >= cut, f.W, 0)
        self.W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
        self.inv = [F.props(F.kid(c, "Transform"))[0].reshape(4, 4).T for c in f.clusters]
        self.V = np.c_[f.V, np.ones(len(f.V))]
        self.stored = self.pose(next(iter(self.takes), None), [0])  # what Unity binds from: normalize_stored_pose.py
        self.cloth = [n for n in self.id if cloth_sim.is_cloth(n)]

    def length(self, take):
        return max(c[1][-1] for _, _, cs in self.takes[take] for c in cs)

    def pose(self, take, times):
        """{bone: (F,4,4)} in the scene's own axes (y up), the nodes' own values when take is None."""
        times = np.asarray(times, float)
        loc = {i: [np.repeat(v[None], len(times), 0) for v in q] for i, q in self.local.items()}
        for bone, prop, cs in self.takes[take] if take else ():
            for ax, t, v in cs:
                loc[bone][prop][:, ax] = np.interp(times, t, v)
        G = {}
        for i in self.order:
            T, R, S, pre = loc[i]
            M = np.tile(np.eye(4), (len(times), 1, 1))
            M[:, :3, :3] = euler(pre) @ euler(R) * S[:, None, :]
            M[:, :3, 3] = T
            G[i] = G[self.parent[i]] @ M if i in self.parent else M
        return {self.name[i]: m for i, m in G.items()}

    def hang(self, G):
        if self.cloth:
            need = ["Hips"] + cloth_sim.LEGS
            G.update(cloth_sim.settle({n: self.stored[n][0] for n in need + self.cloth}, {n: G[n] for n in need}, 0.0))
        return G

    def skin(self, G, frame=0):
        P = np.zeros((len(self.V), 3))
        for j, b in enumerate(self.f.bones):
            i = self.W[:, j] > 0
            P[i] += self.W[i, j][:, None] * (self.V[i] @ (G[b][frame] @ self.inv[j]).T)[:, :3]
        return P

    def verts(self, take, fractions):
        G = self.hang(self.pose(take, np.array(fractions) * self.length(take)))
        return [self.skin(G, k) for k in range(len(fractions))], G


def measure(path, idle=None, attack="Attack", fractions=(0, 0.5, 1)):
    m = Model(path)
    idle = idle or ("Idle1" if "Idle1" in m.takes else "Idle")
    bind = m.skin(m.stored)
    lo, H = bind[:, 1].min(), np.ptp(bind[:, 1])
    P, G = m.verts(idle, fractions)
    mid = P[len(P) // 2]
    (A,), _ = m.verts(attack, [0.55])
    far = np.linalg.norm(A - mid, axis=1) / H
    soles = np.isin(m.W.argmax(1), [j for j, b in enumerate(m.f.bones) if re.search("Foot|Toe", b)])
    out = dict(idle=idle, height=H, bind=lo / H, ground=(min(p[:, 1].min() for p in P) - lo) / H,
               attack=np.ptp(A[:, 1]) / np.ptp(mid[:, 1]), move=np.median(far), busy=np.percentile(far, 90),
               feet=(min(p[soles, 1].min() for p in P) - lo) / H if soles.any() else np.nan, side=np.nan, front=np.nan)
    if "Head" in G and "Hips" in G:
        d = np.mean(G["Head"][:, :3, 3] - G["Hips"][:, :3, 3], 0)
        out.update(side=np.degrees(np.arctan2(d[0], d[1])), front=np.degrees(np.arctan2(d[2], d[1])))
    return out


# Models whose basic attack is not their Attack take (MonsterModels.SlotClip).
BASIC = {"lurker": "Skill1", "dockfang": "DoubleCombo"}


def row(p, opt):
    """One model's line, measured in a process of its own so the roster runs side by side."""
    if "--one" not in opt:
        cmd = [sys.executable, os.path.abspath(__file__), p, "--one", "1"] + [x for kv in opt.items() for x in kv]
        done = subprocess.run(cmd, capture_output=True, text=True, env=dict(os.environ, OPENBLAS_NUM_THREADS="1"))
        return done.stdout.strip() or p + " could not be measured: " + done.stderr.strip()[-200:]
    r = measure(p, attack=opt.get("--clip", BASIC.get(os.path.basename(p)[:-4], "Attack")), fractions=[float(v) for v in opt.get("--fractions", "0,0.5,1").split(",")])
    return "%-14s %-10s %+7.4f %+7.4f %7.3f %7.3f %6.3f %+6.1f %+6.1f" % (os.path.basename(p)[:-4], r["idle"], r["ground"], r["feet"],
                                                                      r["attack"], r["move"], r["busy"], r["side"], r["front"])


if __name__ == "__main__":
    a = sys.argv[1:]
    if not a:
        sys.exit(__doc__)
    opt = {k: a.pop(a.index(k) + 1) for k in ("--clip", "--fractions", "--one") if k in a}
    if "--one" in opt:
        print(row(a[0], opt))
        sys.exit()
    files = [x for x in a if not x.startswith("--")]
    if files[0] in ("hunters", "monsters"):
        top = os.path.join(MODELS, files[0].capitalize())
        files = [os.path.join(top, k, k + ".fbx") for k in sorted(os.listdir(top)) if os.path.isfile(os.path.join(top, k, k + ".fbx"))]
    print("%-14s %-10s %7s %7s %7s %7s %6s %6s %6s" % ("model", "idle", "ground", "feet", "attack", "move", "busy", "side", "front"))
    with ThreadPoolExecutor(os.cpu_count()) as pool:
        for line in pool.map(lambda p: row(p, opt), files):
            print(line)
