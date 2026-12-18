#!/usr/bin/env python3
"""Re-home kai-e's LeftHand-weighted thigh slab onto the left leg chain.

Written for plans/2026-12-17-kai-e-thigh-weight-fix.md. Owner device report
2026-12-17: Kai's E-rank model reads deformed in battle. Diagnosis on the
shipped kai-e.fbx: the model is clean at bind, but a 278-vert slab of the
LEFT THIGH's front surface (bind x [+0.07,+0.23], y [+0.06,+0.25],
z [0.54,0.89], hip-to-knee) is dominated by mixamorig:LeftHand. Meshy's
rigger smeared the hand's weights onto the thigh the fist rests against at
bind; in CombatIdle / Attack the slab is dragged with the hand and the leg
rips into a giant sheet (Attack f29: a ~2-body-length blade from the raised
hands to the rear boot).

Distance gates cannot separate fist from slab (the fist hangs ON the thigh
at bind: 522 of 662 in-box LeftHand-dominant verts sit within 0.10 m of the
hand segment). Connectivity can: over the graph of verts with LeftHand
weight >= 0.10, the fist is one edge-connected component (456 dominant
verts, median distance to the hand segment 0.037 m) and the slab is a
separate one (median 0.102 m). Two tiny components at the fist (18 + 5
verts, median 0.051 m) are hand/chain geometry and are kept.

Fix (weight-only; bind pose, topology, UVs, clips untouched): selected
slab verts lose their LeftHand and LeftForeArm weights; the remainder is
renormalized, and verts left weightless are assigned to the left leg chain
(UpLeg/Leg/Foot) by inverse segment distance. Export follows
strip_kai_remnants.py's protocol exactly (bare clip names before export,
materials/images stripped, all actions baked, simplify 1.0, -Z/Y axes) so
take names and frame ranges survive the round trip.

Usage:
  blender -b --factory-startup -noaudio --python repair_kai_e_thigh.py -- \
      <kai-e.fbx> <out.fbx> [export]
Without "export" the tool only reports the selection (diagnosis mode).
"""

import bpy
import sys
from collections import defaultdict

import numpy as np

P = "mixamorig:"
HAND = P + "LeftHand"
FORE = P + "LeftForeArm"
LEG_CHAIN = [P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot"]
W_MIN = 0.10          # graph membership threshold (LeftHand weight)
SLAB_MIN_DIST = 0.075  # median distance to hand segment, metres
SLAB_MAX_CZ = 0.95     # component centroid z ceiling
SLAB_MIN_SIZE = 40     # a cloth panel, not finger/chain fringe


def seg_dist(p, a, b):
    ab = b - a
    d = float(ab @ ab)
    t = 0.0 if d == 0 else max(0.0, min(1.0, float((p - a) @ ab) / d))
    return float(np.linalg.norm(p - (a + ab * t)))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out = argv[0], argv[1]
    do_export = len(argv) > 2 and argv[2] == "export"

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    for a in bpy.data.actions:
        if "|" in a.name:
            a.name = a.name.rsplit("|", 1)[-1]
    mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
    me = mesh.data
    gname = {g.index: g.name for g in mesh.vertex_groups}
    gidx = {n: i for i, n in gname.items()}
    bind = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", bind)
    bind = bind.reshape(-1, 3)

    # bone segments in mesh-local space
    m = mesh.matrix_world.inverted() @ arm.matrix_world

    def seg(bn):
        b = arm.data.bones[bn]
        return np.array(m @ b.head_local), np.array(m @ b.tail_local)

    hand_seg = seg(HAND)
    leg_segs = {bn: seg(bn) for bn in LEG_CHAIN}

    def weights(i):
        return {gname[g.group]: g.weight for g in me.vertices[i].groups}

    # components over verts with LeftHand weight >= W_MIN
    nodes = {v.index for v in me.vertices if weights(v.index).get(HAND, 0.0) >= W_MIN}
    adj = defaultdict(set)
    for e in me.edges:
        a, b = e.vertices
        if a in nodes and b in nodes:
            adj[a].add(b)
            adj[b].add(a)
    seen, comps = set(), []
    for s in sorted(nodes):
        if s in seen:
            continue
        stack, comp = [s], []
        seen.add(s)
        while stack:
            i = stack.pop()
            comp.append(i)
            for j in adj[i]:
                if j not in seen:
                    seen.add(j)
                    stack.append(j)
        comps.append(comp)
    comps.sort(key=len, reverse=True)

    # fist component: contains the node nearest the hand-bone midpoint
    mid = (hand_seg[0] + hand_seg[1]) / 2
    fist_root = min(nodes, key=lambda i: float(np.linalg.norm(bind[i] - mid)))
    fist_comp = next(c for c in comps if fist_root in c)

    print(f"components over LeftHand>={W_MIN} verts: "
          f"{[(len(c)) for c in comps]} (fist comp = {len(fist_comp)} verts)")
    selected = []
    for c in comps:
        if c is fist_comp:
            continue
        dh = sorted(seg_dist(bind[i], *hand_seg) for i in c)
        med = dh[len(dh) // 2]
        cz = float(np.mean([bind[i][2] for i in c]))
        verdict = (len(c) >= SLAB_MIN_SIZE and med > SLAB_MIN_DIST
                   and cz < SLAB_MAX_CZ)
        print(f"  comp n={len(c)} median d_hand={med:.3f} centroid z={cz:.3f} "
              f"-> {'SLAB (re-home)' if verdict else 'keep'}")
        if verdict:
            selected.extend(c)
    print("SELECTED slab verts:", len(selected))
    assert 150 <= len(selected) <= 700, "selection out of expected range - aborting"
    assert not (set(selected) & set(fist_comp)), "fist component touched - aborting"
    if not do_export:
        print("REPORT ONLY (no export)")
        return

    for i in selected:
        w = weights(i)
        w.pop(HAND, None)
        w.pop(FORE, None)
        for name in (HAND, FORE):
            mesh.vertex_groups[gidx[name]].remove([i])
        tot = sum(w.values())
        if tot <= 1e-6:
            # inverse-distance assignment over the leg chain
            ds = {bn: max(seg_dist(bind[i], *leg_segs[bn]), 0.01) for bn in LEG_CHAIN}
            inv = {bn: 1.0 / d for bn, d in ds.items()}
            s = sum(inv.values())
            for bn, iv in inv.items():
                mesh.vertex_groups[gidx[bn]].add([i], iv / s, "REPLACE")
        else:
            for name, wt in w.items():
                mesh.vertex_groups[gidx[name]].add([i], wt / tot, "REPLACE")
    print("RE-HOMED verts:", len(selected))

    me.materials.clear()
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)
    if arm.animation_data is None:
        arm.animation_data_create()
    idle = next((a for a in bpy.data.actions if a.name == "Idle"),
                bpy.data.actions[0] if bpy.data.actions else None)
    if idle is not None:
        arm.animation_data.action = idle
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=out,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=1.0,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
    )
    print("EXPORTED", out)


if __name__ == "__main__":
    main()
