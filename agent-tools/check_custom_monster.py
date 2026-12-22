"""Check exported custom-rigged monsters against the shipping rules, measured on the FBX itself.

usage: python check_custom_monster.py <out-dir> <a.fbx> [<b.fbx> ...]     exits 1 if any check fails

Checks: the 15 take names, at most 4 bones per vertex, no unweighted vertex, every joint inside or within 0.06 of its skin
(of the model's height), stretch at most 1500 (tools/models/stretch_check.py), feet on z = 0 at Idle frame 1 (hovering
creatures: above it), nothing below ground in any take, loops that close, one-shots that return to Idle frame 1, no root
drift, and ModelQaTests' monster bands. Writes <key>.png stills of every take, front and side. Same Python as rig_custom_monster.py.
"""
import os
import sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..", "tools", "models")]
import creature_stills
import custom_rigs
import stretch_check


def check(path, out):
    import bpy
    from mathutils.bvhtree import BVHTree
    key = os.path.splitext(os.path.basename(path))[0]
    creature = custom_rigs.CREATURES[key]
    bad, facts = [], []

    def test(ok, text):
        facts.append(text)
        if not ok:
            bad.append(text)

    r = stretch_check.measure_one(path)
    score = sum(r["clips"].values()) if isinstance(r.get("clips"), dict) else r.get("total", r.get("score"))
    test(score is not None and score <= stretch_check.NEW_LIMIT, "stretch %s" % score)
    takes = stretch_check.take_names(path)
    test(sorted(set(takes)) == sorted(custom_rigs.LENGTH), "%d takes" % len(set(takes)))

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    groups = [g.name for g in mesh.vertex_groups]
    infl = [[(groups[g.group], g.weight) for g in v.groups if g.weight > 0] for v in mesh.data.vertices]
    test(max(map(len, infl)) <= 4 and min(map(len, infl)) >= 1, "%d-%d bones per vertex" % (min(map(len, infl)), max(map(len, infl))))
    img = bpy.data.images.load(os.path.splitext(path)[0] + "-base.jpg")
    test(min(img.size) >= 512, "texture %d" % img.size[0])

    sc = bpy.context.scene

    def verts():
        e = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        m = e.to_mesh()
        c = np.empty(len(m.vertices) * 3)
        m.vertices.foreach_get("co", c)
        e.to_mesh_clear()
        mw = np.array(mesh.matrix_world)
        return c.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3]

    arm.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    rest = verts()
    H = np.ptp(rest[:, 2])
    test(abs(H - creature.height) < .02, "height %.2f" % H)
    mesh.data.calc_loop_triangles()
    tree = BVHTree.FromPolygons(rest.tolist(), [t.vertices[:] for t in mesh.data.loop_triangles])
    worst = (0, "")
    from mathutils import Vector

    def inside(p):
        votes = 0
        for d in (Vector((1, .13, .07)), Vector((-.11, 1, .05)), Vector((.09, -.07, -1))):
            n, o = 0, p.copy()
            while n < 60:
                hit = tree.ray_cast(o, d.normalized())
                if hit[0] is None:
                    break
                n, o = n + 1, hit[0] + d.normalized() * 1e-5
            votes += n % 2
        return votes >= 2
    skin = {}
    for i, w in enumerate(infl):
        for n, _ in w:
            skin.setdefault(n, []).append(i)
    no_skin = [b.name for b in arm.data.bones if b.name != "Root" and b.name not in skin]
    test(not no_skin, "every bone has skin" if not no_skin else "no skin on " + ", ".join(no_skin))
    for b in arm.data.bones:
        if b.name in skin:
            p = arm.matrix_world @ b.head_local
            gap = np.linalg.norm(rest[skin[b.name]] - np.array(p), axis=1).min() / H
            if not inside(p) and gap > worst[0]:
                worst = (gap, b.name)
    test(worst[0] <= .06, "joint furthest outside its skin %.3f %s" % worst)

    arm.data.pose_position = 'POSE'
    acts = {a.name.rsplit("|", 1)[-1]: a for a in bpy.data.actions}

    def at(take, f):
        arm.animation_data.action = acts[take]
        sc.frame_set(int(f))
        return verts()
    idle = at("Idle", 1)
    low = idle[:, 2].min()
    if creature.floats:
        test(0 <= low <= .1 * H, "hovers %.3f" % low)
    else:
        test(abs(low) <= .03, "Idle ground %.3f" % low)
    sink, seams, back, drift = 0, 0, 0, 0
    surf = creature_stills.surface(mesh)
    tiles = [creature_stills.tile(rest * 1.9 / max(H, np.ptp(rest[:, 1])), surf, 0, key + " bind pose")]
    scale = 1.9 / max(H, np.ptp(rest[:, 1]))
    for t, n in custom_rigs.LENGTH.items():
        a, b = at(t, 1), at(t, n + 1)
        if t in custom_rigs.LOOPS:
            seams = max(seams, np.abs(a - b).max() / H)
        elif t != "Dead":
            back = max(back, np.abs(a - idle).max() / H, np.abs(b - idle).max() / H)
        for f in sorted(set(creature_stills.MOMENTS[t]) | set(range(0, n + 1, 6))):
            v = at(t, f + 1)
            sink = min(sink, v[:, 2].min())
            if t != "Dead":
                drift = max(drift, np.linalg.norm((v.mean(0) - idle.mean(0))[:2]) / H)
            if f in creature_stills.MOMENTS[t]:
                tiles.append(creature_stills.tile(v * scale, surf, 0, "%s %d" % (t, f)))
    test(sink > -.01, "deepest sink %.3f" % sink)
    test(seams < .002, "loop seam %.4f" % seams)
    test(back < .002, "one-shot return %.4f" % back)
    test(drift < .3, "largest body travel %.2f" % drift)
    mid = at("Idle", 1 + custom_rigs.LENGTH["Idle"] / 2)
    lows = [at("Idle", f)[:, 2].min() for f in (1, 46, 91)]
    # ModelQaTests measures from the pose stored in the FBX, which the exporter leaves on Idle frame 1
    bind, bh = low, np.ptp(idle[:, 2])
    test(abs(min(lows) - bind) / bh <= .10, "QA idle drift %.3f" % ((min(lows) - bind) / bh))
    test(abs(np.ptp(mid[:, 2]) / bh - 1) <= .25, "QA idle span %.2f" % (np.ptp(mid[:, 2]) / bh))
    ratio = np.ptp(at("Attack", 1 + round(.55 * 60))[:, 2]) / np.ptp(mid[:, 2])
    test(.5 <= ratio <= 1.1, "QA attack height %.2f" % ratio)
    os.makedirs(out, exist_ok=True)
    creature_stills.grid(tiles, 4).save(os.path.join(out, key + ".png"))
    print(("FAIL " if bad else "PASS ") + key + ": " + "; ".join(facts) + ("  <-- " + "; ".join(bad) if bad else ""), flush=True)
    return not bad


if __name__ == "__main__":
    ok = [check(p, sys.argv[1]) for p in sys.argv[2:]]
    sys.stdout.flush()
    os._exit(0 if all(ok) else 1)     # bpy can crash while Python shuts down
