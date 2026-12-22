"""Give monster FBX files their hand-choreographed Dead take (monster_deaths.py), leaving every other byte of motion alone.

usage: python author_deaths.py [--stills <dir>] [--out <dir>] <model.fbx> [...]     the file name is the monster key
Rewrites each file in place, or into <dir>/<key>.fbx with --out. --stills writes a film strip of the take, front and side,
from the saved file. Prints how deep the body goes under the floor, the fastest vertex, and when the fall is over; exits 1 if a check fails.
Needs numpy, scipy and pillow.
"""
import os
import sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import creature_stills as cs
import fbx_actor
import monster_deaths as md


def run(path, out, stills):
    key = os.path.splitext(os.path.basename(path))[0]
    a = fbx_actor.Actor(path)
    before = {t: a.skin(a.globals(t, .5)) for t in a.takes if t != "Dead"}
    rig = a.rig()
    H, start = np.ptp(a.V[:, 2]), a.V
    a.rewrite("Dead", md.animate(a, rig, key, md.FACING.get(key, 0.0)))
    dest = os.path.join(out, key + ".fbx") if out else path
    a.save(dest)
    b = fbx_actor.Actor(dest)
    S = [b.skin(b.globals("Dead", f / 30)) for f in range(md.FRAMES)]
    sink = min(s[:, 2].min() for s in S) - a.floor
    speed = [np.abs(np.linalg.norm(q - p, axis=1)).max() / H for p, q in zip(S, S[1:])]
    still = [np.linalg.norm(s - S[-1], axis=1).mean() / H for s in S]
    down = next(f for f in range(md.FRAMES) if max(still[f:]) < .06)
    jump = max(np.linalg.norm(b.skin(b.globals(t, .5)) - v, axis=1).max() for t, v in before.items())
    tests = [(abs(b.length("Dead") - (md.FRAMES - 1) / 30) < 1e-3, "%.2f s" % b.length("Dead")), (sink > -.012 * H, "sink %.3f" % (sink / H)),
             (np.abs(S[0] - start).max() < .002 * H, "starts on Idle"), (jump < 1e-6, "other takes unchanged"),
             (down <= md.FALL_ENDS + 6, "settled by frame %d" % down)]
    bad = [t for ok, t in tests if not ok]
    f = int(np.argmax(speed))
    print("PASS" if not bad else "FAIL", key, "; ".join(t for _, t in tests), "; fastest %.2f heights/frame at %d; end height %.2f" %
          (speed[f], f, np.ptp(S[-1][:, 2]) / H), *(["| BAD: " + "; ".join(bad)] if bad else []), flush=True)
    if stills:
        tex = np.asarray(Image.open(os.path.splitext(path)[0] + "-base.jpg").convert("RGB"))[::-2, ::2] / 255.
        r = np.radians(-md.FACING.get(key, 0))
        R = np.array([[np.cos(r), -np.sin(r), 0], [np.sin(r), np.cos(r), 0], [0, 0, 1]])
        k = 1.5 / max(H, np.ptp(start[:, 1]) * .8, np.ptp(start[:, 0]) * .8)
        cs.grid([cs.tile(S[f] @ R.T * k, (b.T, b.UV, tex), a.floor * k, "%s %d" % (key, f), 190) for f in (8, 18, 28, 38, 48, 58, 66, 89)], 4).save(os.path.join(stills, key + ".png"))
    return not bad


if __name__ == "__main__":
    args, opt = sys.argv[1:], {"--stills": None, "--out": None}
    while args and args[0] in opt:
        opt[args[0]] = args[1]
        os.makedirs(args[1], exist_ok=True)
        args = args[2:]
    if not args:
        raise SystemExit(__doc__)
    sys.exit(0 if all([run(p, opt["--out"], opt["--stills"]) for p in args]) else 1)
