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

Roster check (plans/2026-12-20-eira-odette-rerig.md): the compare gate only
looks at models a PR changes, against their own old score, so a model that
shipped deformed passed it forever (Eira and Odette did). The roster check
measures every hunter the way the game shows them: only the clips the game
plays (HunterModels.cs rig table: its idles, Basic/Skill/Ultimate, HitReaction,
Victory, plus Dead for the death state) and with at most 4 bones per vertex; a
clip the game plays that the model lacks fails the check, as Unity skins. A hunter over
ROSTER_LIMIT fails unless tools/models/stretch_known.json lists it with the
reason and the score it is held to; a listed hunter fails if it rises past
that score (5% plus 25 edges of noise allowed).
    python stretch_check.py roster-measure <out.json> <a.fbx> [<b.fbx> ...]   (Blender)
    python stretch_check.py roster-check <roster.json> <known.json> [<summary.md>]
"""

import json
import os
import re
import sys

RATIO = 3.0          # posed length / bind length
MIN_LEN = 0.03       # of model height
FRACS = (0.0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.9, 1.0)
NEW_LIMIT = 1500     # a brand-new model may score at most this
GROW_PCT = 0.05      # a changed model may rise by 5% ...
GROW_ABS = 25        # ... plus 25 edges of sampling noise
ROSTER_LIMIT = 1500  # in-game clips, 4 bones per vertex
MAX_INF = 4          # Unity skins with at most 4 bones per vertex


def take_names(path):
    """Take names as stored in the FBX (binary), last '|' segment, in order."""
    with open(path, "rb") as fh:
        raw = re.findall(rb"([^\x00-\x1f]+?)\x00\x01AnimStack", fh.read())
    return [m.decode("utf-8", "replace").rsplit("|", 1)[-1] for m in raw]


def game_clips():
    """{hunter id: clips the game plays} from the rig table in HunterModels.cs."""
    src_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "unity",
                            "Assets", "Ranksurge", "Scripts", "Game", "HunterModels.cs")
    src = open(src_path).read()
    helpers = {m.group(1): m.group(2) for m in
               re.finditer(r'static Rig (\w+)\(.*?\) => new Rig\((.*)\);', src)}
    lists = {m.group(1): re.findall(r'"(\w+)"', m.group(2)) for m in
             re.finditer(r'static string\[\] (\w+) => new\[\] \{([^}]*)\};', src)}
    out = {}
    for m in re.finditer(r'\["([\w-]+)"\] = (new Rig\(.*|(\w+)\((\w*)\)),', src):
        body = m.group(2) if m.group(2).startswith("new") else helpers.get(m.group(3), "")
        body = body.split("//")[0]
        mi = re.search(r'new\s*\[\]\s*\{([^}]*)\}', body)
        idles = re.findall(r'"(\w+)"', mi.group(1)) if mi else []
        named = [n for n in lists if re.search(r'\b%s\b' % n, m.group(4) or body)]
        for n in named[:1]:   # Api(AllFour), new Rig(30, AllFour, ...) or Api()'s own default
            idles = lists[n]
        skills = re.findall(r'C\("(\w+)"', body)
        if skills:
            # Dead: HunterModelSetup wires it to the Death state that battle deaths play
            out[m.group(1)] = sorted(set(["Idle"] + idles + skills + ["HitReaction", "Victory", "Dead"]))
    return out


def limit_influences(meshes):
    """Keep each vertex's MAX_INF strongest weights, renormalised, as Unity does."""
    for m in meshes:
        for v in m.data.vertices:
            gs = sorted(((g.weight, g.group) for g in v.groups), reverse=True)
            if len(gs) <= MAX_INF:
                continue
            keep = gs[:MAX_INF]
            tot = sum(w for w, _ in keep) or 1.0
            for _, gi in gs[MAX_INF:]:
                m.vertex_groups[gi].remove([v.index])
            for w, gi in keep:
                m.vertex_groups[gi].add([v.index], w / tot, "REPLACE")


def measure_one(path, game=None):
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
    floor_y = min(float((np.array(m.matrix_world)[2, :3] @ coords(m).T + m.matrix_world[2][3]).min()) for m in meshes)
    arm.data.pose_position = "POSE"
    if arm.animation_data is None:
        arm.animation_data_create()
    full = take_names(path)

    def bare(act):
        # Blender cuts action names at 63 characters (Jax's "Armature|...|CombatIdl"):
        # map a cut name back to the one take in the file that it starts
        nm = act.name.rsplit("|", 1)[-1]
        if full and nm not in full:
            hits = [t for t in full if t.startswith(nm)]
            if len(hits) == 1:
                nm = hits[0]
        return nm

    def run(names=None):
        out = {}
        for act in bpy.data.actions:
            nm = bare(act)
            if names is not None and nm not in names:
                continue
            out[nm] = clip_worst(act)
        return out

    # skirts and coats: no clip moves their bones, HunterCloth.cs does, so pose them as it would
    short = {b.name.split(":")[-1]: b.name for b in arm.data.bones}
    cloth = [n for n in short if n.startswith("cloth_")]
    hung = {}

    def frames(act):
        f0, f1 = act.frame_range
        return [int(round(f0 + (f1 - f0) * frac)) for frac in FRACS]

    if cloth:
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        import cloth_sim
        from mathutils import Matrix
        up = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, -1, 0, 0], [0, 0, 0, 1.0]])
        aw = up @ np.array(arm.matrix_world)
        need = ["Hips"] + cloth_sim.LEGS
        rest = {n: aw @ np.array(arm.data.bones[short[n]].matrix_local) for n in need + cloth}
        seen, keys = {n: [] for n in need}, []
        for act in bpy.data.actions:
            arm.animation_data.action = act
            for f in frames(act):
                sc.frame_set(f)
                keys.append((act.name, f))
                for n in need:
                    seen[n].append(aw @ np.array(arm.pose.bones[short[n]].matrix))
        got = cloth_sim.settle(rest, {n: np.array(v) for n, v in seen.items()}, floor_y)
        back = np.linalg.inv(aw)
        for i, k in enumerate(keys):
            hung[k] = {short[n]: Matrix((back @ got[n][i]).tolist()) for n in cloth}

    def clip_worst(act):
        arm.animation_data.action = act
        worst = 0
        for f in frames(act):
            sc.frame_set(f)
            if cloth:
                for n, M in hung[act.name, f].items():
                    arm.pose.bones[n].matrix = M
                bpy.context.view_layer.update()
            n = 0
            for m in meshes:
                ed, L0 = ref[m.name]
                c = coords(m)
                L = np.linalg.norm(c[ed[:, 0]] - c[ed[:, 1]], axis=1)
                r = np.where(L0 > 1e-4 * H, L / np.maximum(L0, 1e-9), 0)
                n += int(((r > RATIO) & (L > MIN_LEN * H)).sum())
            worst = max(worst, n)
        return worst

    clips = run()
    res = {"score": sum(clips.values()), "clips": clips, "takes": full}
    if game:
        limit_influences(meshes)
        g = run(set(game))
        res["game"] = sum(g.values())
        res["game_clips"] = g
        missing = sorted(set(game) - set(g))
        if missing:
            res["missing_clips"] = missing
    return res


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


def hunter_id(path):
    return os.path.basename(os.path.dirname(os.path.abspath(path)))


def roster_measure(out, paths):
    games = game_clips()
    res = {}
    for p in paths:
        hid = hunter_id(p)
        try:
            res[hid] = measure_one(p, games.get(hid))
        except Exception as e:  # report, don't hide: the check fails on it
            res[hid] = {"error": repr(e)}
        print("ROSTER", hid, json.dumps(res[hid].get("game", res[hid].get("error"))), flush=True)
    with open(out, "w") as fh:
        json.dump(res, fh, indent=1, sort_keys=True)
    return res


def roster_check(res, known_json, summary=None):
    if isinstance(res, str):
        res = json.load(open(res))
    known = {k: v for k, v in json.load(open(known_json)).items() if not k.startswith("_")}
    rows, fails = [], []
    for hid in sorted(res):
        r = res[hid]
        if "error" in r or "game" not in r:
            fails.append("%s: could not be measured (%s)" % (hid, r.get("error", "no rig entry")))
            rows.append((hid, "-", "-", "FAIL"))
            continue
        if r.get("missing_clips"):
            fails.append("%s: clips the game plays are missing from the model: %s"
                         % (hid, ", ".join(r["missing_clips"])))
            rows.append((hid, r["game"], "-", "FAIL"))
            continue
        k = known.get(hid)
        if k is None:
            ok = r["game"] <= ROSTER_LIMIT
            rows.append((hid, r["game"], "limit %d" % ROSTER_LIMIT, "ok" if ok else "FAIL"))
            if not ok:
                fails.append("%s: scores %d in its in-game clips, above the %d limit and not in "
                             "stretch_known.json" % (hid, r["game"], ROSTER_LIMIT))
        else:
            allow = int(k["score"] * (1 + GROW_PCT)) + GROW_ABS
            ok = r["game"] <= allow
            rows.append((hid, r["game"], "known %d" % k["score"], "ok" if ok else "FAIL"))
            if not ok:
                fails.append("%s: rose from its known %d to %d (allowed %d)"
                             % (hid, k["score"], r["game"], allow))
    lines = ["## Hunter roster stretch check", "",
             "Every hunter, in the clips the game plays, skinned with at most %d bones per "
             "vertex as Unity does. Known faults are listed in tools/models/stretch_known.json "
             "with their reason." % MAX_INF, "",
             "| Hunter | Score | Held to | Result |", "|---|---|---|---|"]
    lines += ["| %s | %s | %s | %s |" % r for r in rows]
    if fails:
        lines += ["", "**Failures**", ""] + ["- " + f for f in fails]
    text = "\n".join(lines) + "\n"
    print(text)
    if summary:
        with open(summary, "a") as fh:
            fh.write(text)
    return 1 if fails else 0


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
    elif argv[0] == "roster-measure":
        roster_measure(argv[1], argv[2:])
    elif argv[0] == "roster-check":
        sys.exit(roster_check(argv[1], argv[2], argv[3] if len(argv) > 3 else None))
    elif argv[0] == "compare":
        sys.exit(compare(argv[1], argv[2], argv[3] if len(argv) > 3 else None))
    else:
        sys.exit(__doc__)
