#!/usr/bin/env python3
"""Re-home kai-c's hand-weighted left-leg gear islands onto the leg chain.

Written for plans/2026-12-17-kai-c-leg-gear-weight-fix.md. Companion to
repair_kai_e_thigh.py (PR #169): the owner asked for kai-c to get the same
check after kai-e's thigh slab was found. Diagnosis on the shipped
kai-c.fbx: the body surface is clean (zero verts with LeftHand weight
>= 0.10 sitting more than 0.15 m from the hand segment), but Meshy's
rigger bled the left hand's weights across SIX small gear islands worn
over the left leg and hip - panels/straps whose verts are dominated by
the leg/hips bones yet carry heavy LeftHand / LeftForeArm minority
blends (summed LeftHand+LeftForeArm per island: 54.7, 33.8, 26.2, 13.6,
11.6, 8.9). At bind the left fist rests against the thigh, so the panels
sit in place and stills look fine; in Attack (f27/f29, fist raised
overhead) the blends drag the panels toward the hand and shred them:
intra-island edge stretch peaks at 12-16x (mean up to 4.3), and the
99-vert shin panel's centroid is pulled ~0.58 m off the leg. CombatIdle
and Idle1 stay <= ~1.3x, which is why the defect hides in idle.

Selection is by mesh island (edge-connected component over ALL verts),
not by the weight graph: kai-c's bleed lives on separate islands, so
connectivity at the geometry level is what separates leg gear from the
weapon chain. An island is selected iff its plurality dominant bone is a
leg/hips bone (LeftUpLeg / LeftLeg / LeftFoot / Hips) AND its summed
LeftHand+LeftForeArm weight is >= 5.0. That rule selects exactly the six
gear islands (515 verts) and provably excludes: the chain-link islands
down the left side (LeftHand-dominant - the weapon, kept), the fist and
forearm islands (arm-dominant, kept), the right fist/weapon island
(RightHand-dominant, kept), and a hips-dominant belt island whose
forearm blend sums to only 4.2 (kept).

Fix (weight-only; bind pose, topology, UVs, clips untouched): selected
islands' verts lose their LeftHand and LeftForeArm weights; the
remainder is renormalized, and verts left weightless are assigned to
the pelvis/left-leg chain (Hips/UpLeg/Leg/Foot) by inverse segment
distance. (Kai-e's tool re-homed onto the leg chain only; kai-c's set
includes two hip panels, so Hips joins the re-home chain - the nearest
segment still wins the bulk of each assignment.) Export follows
repair_kai_e_thigh.py's protocol exactly (bare clip names before
export, materials/images stripped, all actions baked, simplify 1.0,
-Z/Y axes) so take names and frame ranges survive the round trip.

Usage:
  blender -b --factory-startup -noaudio --python repair_kai_c_leg_gear.py -- \
      <kai-c.fbx> <out.fbx> [export]
Without "export" the tool only reports the selection (diagnosis mode).
"""

import bpy
import sys
from collections import defaultdict, Counter

import numpy as np

P = "mixamorig:"
HAND = P + "LeftHand"
FORE = P + "LeftForeArm"
STRIP = (HAND, FORE)
LEG_DOM = {P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot", P + "Hips"}
REHOME_CHAIN = [P + "Hips", P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot"]
MIN_HAND_SUM = 5.0  # summed LeftHand+LeftForeArm over the island
EXPECTED_ISLAND_SIZES = [150, 138, 99, 64, 36, 28]  # measured 2026-12-17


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

    rehome_segs = {bn: seg(bn) for bn in REHOME_CHAIN}

    def weights(i):
        return {gname[g.group]: g.weight for g in me.vertices[i].groups}

    # mesh islands: edge-connected components over all verts
    adj = defaultdict(set)
    for e in me.edges:
        a, b = e.vertices
        adj[a].add(b)
        adj[b].add(a)
    seen, islands = set(), []
    for s in range(len(me.vertices)):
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
        islands.append(sorted(comp))
    islands.sort(key=len, reverse=True)
    body = set(islands[0])
    print(f"mesh islands: {len(islands)}; body island = {len(body)} verts")

    selected = []
    for isl in islands[1:]:
        dom = Counter()
        for i in isl:
            w = weights(i)
            if w:
                dom[max(w, key=w.get)] += 1
        plurality = dom.most_common(1)[0][0] if dom else None
        hand_sum = sum(weights(i).get(HAND, 0.0) + weights(i).get(FORE, 0.0)
                       for i in isl)
        verdict = plurality in LEG_DOM and hand_sum >= MIN_HAND_SUM
        if hand_sum >= 1.0:
            print(f"  island n={len(isl)} plurality={plurality} "
                  f"LH+LFA={hand_sum:.1f} -> {'SELECT' if verdict else 'keep'}")
        if verdict:
            selected.extend(isl)
    sizes = sorted((len(i) for i in islands[1:]
                    if set(i) <= set(selected)), reverse=True)
    print("SELECTED islands sizes:", sizes)
    print("SELECTED verts:", len(selected))
    assert sizes == EXPECTED_ISLAND_SIZES, \
        f"selection {sizes} != expected {EXPECTED_ISLAND_SIZES} - aborting"
    assert not (set(selected) & body), "body island touched - aborting"
    if not do_export:
        print("REPORT ONLY (no export)")
        return

    for i in selected:
        w = weights(i)
        for name in STRIP:
            w.pop(name, None)
            mesh.vertex_groups[gidx[name]].remove([i])
        tot = sum(w.values())
        if tot <= 1e-6:
            # inverse-distance assignment over the pelvis/leg chain
            ds = {bn: max(seg_dist(bind[i], *rehome_segs[bn]), 0.01)
                  for bn in REHOME_CHAIN}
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
