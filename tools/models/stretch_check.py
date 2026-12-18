"""Stretch gate for hunter models (plans/2026-12-17-rigging-quality.md).

Measures how badly a rigged FBX deforms in its own clips: mesh edges pulled to
more than 3x their bind length and longer than 3% of the model's height,
sampled at 8 points per clip, worst frame per clip, summed over clips (the
metric of plans/2026-12-17-hunter-deformity-sweep.md). Also reads the take
names stored in the file itself, because Blender cuts names at 63 characters
on import and a cut name ("CombatIdl") is a clip the game can't find.

Measure one or more files (needs Blender's Python, e.g. pip bpy 4.2):
    python stretch_check.py measure <out.json> <a.fbx> [<b.fbx> ...]

Compare head against base measurements (plain Python, no Blender):
    python stretch_check.py compare <base.json> <head.json> [<summary.md>]
    exits 1 when a model got worse, is new and over NEW_LIMIT, or lost a take.
"""

import json
import re
import sys

RATIO = 3.0          # posed length / bind length
MIN_LEN = 0.03       # of model height
FRACS = (0.0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.9, 1.0)
NEW_LIMIT = 1500     # a brand-new model may score at most this
GROW_PCT = 0.05      # a changed model may rise by 5% ...
GROW_ABS = 25        # ... plus 25 edges of sampling noise


def take_names(path):
    """Take names as stored in the FBX (binary), last '|' segment, in order."""
    with open(path, "rb") as fh:
        raw = re.findall(rb"([^\x00-\x1f]+?)\x00\x01AnimStack", fh.read())
    return [m.decode("utf-8", "replace").rsplit("|", 1)[-1] for m in raw]


def measure_one(path):
    import bpy  # noqa: deferred so 'compare' runs without Blender
    import numpy as np

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if not arms or not meshes:
        return {"error": "no armature or mesh"}
    arm = arms[0]
    sc = bpy.context.scene

    def coords(m):
        dg = bpy.context.evaluated_depsgraph_get()
        e = m.evaluated_get(dg)
        me = e.to_mesh()
        c = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", c)
        e.to_mesh_clear()
        return c.reshape(-1, 3)

    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    ref = {}
    allc = np.concatenate([coords(m) for m in meshes])
    H = float(max(np.ptp(allc[:, 1]), np.ptp(allc[:, 2])))
    for m in meshes:
        ed = np.empty(len(m.data.edges) * 2, dtype=np.int64)
        m.data.edges.foreach_get("vertices", ed)
        ed = ed.reshape(-1, 2)
        c = coords(m)
        ref[m.name] = (ed, np.linalg.norm(c[ed[:, 0]] - c[ed[:, 1]], axis=1))
    arm.data.pose_position = "POSE"
    if arm.animation_data is None:
        arm.animation_data_create()
    clips = {}
    for act in bpy.data.actions:
        arm.animation_data.action = act
        f0, f1 = act.frame_range
        worst = 0
        for frac in FRACS:
            sc.frame_set(int(round(f0 + (f1 - f0) * frac)))
            n = 0
            for m in meshes:
                ed, L0 = ref[m.name]
                c = coords(m)
                L = np.linalg.norm(c[ed[:, 0]] - c[ed[:, 1]], axis=1)
                r = np.where(L0 > 1e-4 * H, L / np.maximum(L0, 1e-9), 0)
                n += int(((r > RATIO) & (L > MIN_LEN * H)).sum())
            worst = max(worst, n)
        clips[act.name.rsplit("|", 1)[-1]] = worst
    return {"score": sum(clips.values()), "clips": clips, "takes": take_names(path)}


def measure(out, paths):
    res = {}
    for p in paths:
        try:
            res[p] = measure_one(p)
        except Exception as e:  # report, don't hide: compare fails on it
            res[p] = {"error": repr(e)}
        print("STRETCH", p, json.dumps(res[p].get("score", res[p])), flush=True)
    with open(out, "w") as fh:
        json.dump(res, fh, indent=1, sort_keys=True)


def compare(base_json, head_json, summary=None):
    base = json.load(open(base_json))
    head = json.load(open(head_json))
    rows, fails = [], []
    for path in sorted(head):
        h = head[path]
        b = base.get(path)
        name = path.rsplit("/", 1)[-1]
        if "error" in h:
            fails.append("%s: could not be measured (%s)" % (name, h["error"]))
            rows.append((name, "-", "error", "FAIL"))
            continue
        if b is None or "error" in b:
            ok = h["score"] <= NEW_LIMIT
            rows.append((name, "new", h["score"], "ok" if ok else "FAIL"))
            if not ok:
                fails.append("%s: new model scores %d, above the %d limit"
                             % (name, h["score"], NEW_LIMIT))
            continue
        allow = int(b["score"] * (1 + GROW_PCT)) + GROW_ABS
        ok = h["score"] <= allow
        lost = [t for t in b["takes"] if t not in h["takes"]]
        if not ok:
            fails.append("%s: stretch rose from %d to %d (allowed %d)"
                         % (name, b["score"], h["score"], allow))
        if lost:
            fails.append("%s: takes missing or renamed: %s" % (name, ", ".join(lost)))
        rows.append((name, b["score"], h["score"], "ok" if ok and not lost else "FAIL"))
    lines = ["## Model stretch gate", "",
             "Edges pulled past %gx bind length (and over %g%% of height), worst frame "
             "per clip, summed over clips. Lower is better." % (RATIO, MIN_LEN * 100), "",
             "| Model | Base | This PR | Result |", "|---|---|---|---|"]
    lines += ["| %s | %s | %s | %s |" % r for r in rows]
    if fails:
        lines += ["", "**Failures**", ""] + ["- " + f for f in fails]
    text = "\n".join(lines) + "\n"
    print(text)
    if summary:
        with open(summary, "a") as fh:
            fh.write(text)
    return 1 if fails else 0


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if argv[0] == "measure":
        measure(argv[1], argv[2:])
    elif argv[0] == "compare":
        sys.exit(compare(argv[1], argv[2], argv[3] if len(argv) > 3 else None))
    else:
        sys.exit(__doc__)
