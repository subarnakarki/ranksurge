"""Make monster attacks start where the monster stands, by moving a whole take.

usage: python plant_attacks.py [--check] [--stills <dir>] <model.fbx> [...]     the file name is the monster key

A library clip can start metres behind or ahead of its idle, so in battle the body jumps there before it strikes. This shifts
the root bone of each attack take by one constant amount, so its first frame stands where Idle's does: every pose, and every
step inside the take, stays as it was. Prints start, contact and exit positions of the hips in shares of the
model's height (+ is forward), and how far ahead of its feet the body is when the basic lands (MonsterModels.Reaches).
--check only measures and exits 1 if a take starts more than 0.05 away. --stills draws the takes from the side. Needs numpy and pillow.
"""
import os
import sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_actor
from fbx_actor import AXES, child, props, set_array

# seconds of the contact in each take (MonsterModels.ImpactDelay)
CONTACT = {"Attack": 1.07, "DoubleCombo": .63, "TripleCombo": .77}
POUNCE = {"dockfang": .4, "lurker": .5}       # their DoubleCombo
NEAR = .05
BASIC = {"lurker": "Skill1", "dockfang": "DoubleCombo"}     # MonsterModels.SlotClip


def root_of(a):
    return next(b for b in a.bones if a.parent[b] not in a.bones)


def track(a, take, times):
    """Where the root bone is on the ground plane, (n, 2): x left, y back (creature_rig axes)."""
    b = root_of(a)
    return np.array([(AXES @ a.globals(take, t)[b][:3, 3])[:2] for t in times])


def move(a, take, offset):
    """Shifts the root bone of a take by one ground-plane offset (2,)."""
    b = root_of(a)
    ch = a.curves(take)[b][0]
    parent = a.globals(take, 0)[a.parent[b]] if a.parent[b] else np.eye(4)
    inv = np.linalg.inv(parent[:3, :3]) @ np.linalg.inv(AXES)
    for k in range(3):
        node = child(ch[k], "KeyValueFloat")
        set_array(node, b'f', props(node)[0].astype(float) + (inv @ [*offset, 0])[k])
    a.decoded.pop(take, None)


def run(path, check, stills):
    key = os.path.splitext(os.path.basename(path))[0]
    a = fbx_actor.Actor(path)
    H = np.ptp(a.skin(a.globals())[:, 2])
    home = track(a, "Idle", [0])[0]
    changed, bad, text = False, False, []
    contact = dict(CONTACT, DoubleCombo=POUNCE.get(key, CONTACT["DoubleCombo"]))
    for take, hit in contact.items():
        if take not in a.takes:
            continue
        start = track(a, take, [0])[0] - home
        if not check and np.linalg.norm(start) > .02 * H:
            move(a, take, -start)
            changed = True
        at = [0, hit, min(hit + .8, a.length(take))]
        q = (track(a, take, at) - home) / H
        off = np.linalg.norm(q[0])
        bad |= off > NEAR
        text.append("%s %s" % (take, " ".join("%+.2f" % -y for y in q[:, 1])) + (" (side %+.2f)" % q[0, 0] if abs(q[0, 0]) > NEAR else ""))
    basic = BASIC.get(key, "Attack")
    hit = 1.07 if basic not in contact or basic == "Attack" else contact[basic]
    reach = -np.percentile(a.skin(a.globals(basic, hit))[:, 1], .5) / H
    text.append("reach %.2f" % reach)
    if changed:
        a.save(path)
    print("BAD " if bad else "ok  ", key.ljust(13), " | ".join(text), "| changed" if changed else "", flush=True)
    if stills:
        import creature_stills as cs
        from PIL import Image
        tex = np.asarray(Image.open(os.path.splitext(path)[0] + "-base.jpg").convert("RGB"))[::-2, ::2] / 255.
        side = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]], float)
        k = 1.2 / H
        os.makedirs(stills, exist_ok=True)
        tiles = [cs.tile(a.skin(a.globals(t, s)) @ side.T * k, (a.T, a.UV, tex), a.skin(a.globals())[:, 2].min() * k, "%s %s %.2f" % (key, t, s), 190)
                 for t, s in [("Idle", 0)] + [(t, s) for t, hit in contact.items() if t in a.takes for s in (0, hit, hit + .8)][:7]]
        cs.grid(tiles, 4).save(os.path.join(stills, key + ".png"))
    return not bad


if __name__ == "__main__":
    args, check, stills = sys.argv[1:], False, None
    while args and args[0].startswith("--"):
        if args[0] == "--check":
            check, args = True, args[1:]
        elif args[0] == "--stills":
            stills, args = args[1], args[2:]
        else:
            raise SystemExit(__doc__)
    if not args:
        raise SystemExit(__doc__)
    sys.exit(0 if all([run(p, check, stills) for p in args]) else 1)
