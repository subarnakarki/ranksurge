#!/usr/bin/env python3
"""Cloth weight repairs for the QA fix-all CLOTH class (plans/2026-12-15-qa-fix-all-cloth.md).

Weight-only edits on the shipped game FBX (mixamorig names); bind pose,
topology and clips are untouched. Export uses the same FBX settings
as repair_silas_hem.py / merge_hunter.py, and the armature is left in POSE
position at export so clips do not bake as the rest pose. Shipped edits:
skirt-blend (calla, mina), skirt-blend-train (odette), panel2 (dex).
Explored and rejected/superseded: skirt, skirt-hips, skirt-blend25, panel,
sleeve — each mode's notes below say why, with the measurements.

skirt <in> <out>
    The silas-hem pattern generalized (that tool is Silas-specific in name
    only): loose-cloth verts — leg-chain weight >= 0.5, more than 0.12 from
    every leg-bone capsule at bind, below the knee line — have their
    Leg/Foot/ToeBase weight moved onto that side's UpLeg (thigh), feathered
    by bind height (full low, none at the knee). Garments then drape over the
    thighs instead of being dragged by the shins/feet/toes. Diagnosed on:
    calla (gown dominant-weighted to the shin bones: 7,652 R + 6,872 L verts
    with Leg as dominant group), odette (feather skirt: 1,489 verts dominant
    on RightToeBase), mina (robe panels split across both leg chains incl.
    feet, tenting into a cone in the seated/crouched poses).

panel <in> <out>  — v1, SUPERSEDED by panel2 (kept for the record):
    Dex: a back/side jacket panel (330 verts, bind y > 0.02 behind the body,
    z 0.65-1.20, > 0.12 from the hand capsule) is weighted >= 0.5 to a hand,
    so Idle1's rifle grip swings it out into a flat slab wing. Its Hand
    weight moves to Hips; the panel then hangs at the hip it was modelled on.
    Rifle/glove verts are protected: they sit in front (y <= 0.02) or hug
    the hand capsule (<= 0.12). V1 missed the panel's side half (the
    y ~ 0.00 bucket) and the slab survived it; panel2 is the shipped edit.

sleeve <in> <out>  — MEASURED AND REJECTED for Bao (kept for the record):
    the hypothesis was foreign anchors (Hips/Spine/leg weight on arm-dominant
    verts) stretching his sleeves. The purge was applied and the right-sleeve
    region's posed bbox did not move (Idle1 0.39 x 0.42, Attack 0.49 x 0.58,
    identical before/after), so Bao's shipped FBX does NOT carry this edit:
    his sack sleeves are mesh geometry swung with the forearm, and the
    face-covering idle read was the Idle2 back-arch (rotation fix, see the
    cloth plan). Do not re-apply without new evidence.

Usage:
  blender -b --factory-startup -noaudio --python repair_cloth_weights.py -- \
      <mode> <in.fbx> <out.fbx> [export]
Without "export" the tool only reports the selection (diagnosis mode).
"""

import bpy
import json
import sys

argv = sys.argv[sys.argv.index("--") + 1:]
mode, in_fbx, out_fbx = argv[0], argv[1], argv[2]
do_export = len(argv) > 3 and argv[3] == "export"

P = "mixamorig:"
HIPS = P + "Hips"
LEG = {"L": [P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot", P + "LeftToeBase"],
       "R": [P + "RightUpLeg", P + "RightLeg", P + "RightFoot", P + "RightToeBase"]}
ALL_LEG = LEG["L"] + LEG["R"]
MOVE = [P + s for s in ("LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase")]
ARM = {"L": [P + s for s in ("LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand")],
       "R": [P + s for s in ("RightShoulder", "RightArm", "RightForeArm", "RightHand")]}


def seg_dist(p, a, b):
    ab = b - a
    d = ab.length_squared
    t = 0.0 if d == 0 else max(0.0, min(1.0, (p - a).dot(ab) / d))
    return (p - (a + ab * t)).length


def smoothstep(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3.0 - 2.0 * t)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
arm.data.pose_position = "REST"
bpy.context.view_layer.update()

dg = bpy.context.evaluated_depsgraph_get()
eo = mesh.evaluated_get(dg)
em = eo.to_mesh()
bind_z = [(eo.matrix_world @ v.co).z for v in em.vertices]
eo.to_mesh_clear()
height = max(bind_z) - min(bind_z)
s = height / 1.9
min_z = min(bind_z)


def bone_world(name):
    b = arm.data.bones.get(name)
    return (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) if b else None


gname = {g.index: g.name for g in mesh.vertex_groups}
mw = mesh.matrix_world


def weights_of(v):
    return {gname[g.group]: g.weight for g in v.groups if g.group in gname}


edits = []  # (vert index, {group: new_weight}) — full replacement weight set per vert

if mode == "skirt":
    chains = {}
    for side, names in LEG.items():
        pts = [bone_world(n)[0] for n in names]
        pts.append(bone_world(names[-1])[1])
        chains[side] = [(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]
    knee_z = 0.5 * (bone_world(P + "LeftLeg")[0].z + bone_world(P + "RightLeg")[0].z)
    DIST_MIN = 0.12 * s
    Z_LO = 0.12 * s + min_z
    Z_HI = knee_z + 0.05 * s
    side_of = {}
    for names in LEG.values():
        for n in names[1:]:
            side_of[n] = names[0]
    for v in mesh.data.vertices:
        w = weights_of(v)
        if sum(w.get(n, 0.0) for n in ALL_LEG) < 0.5:
            continue
        p = mw @ v.co
        d = min(min(seg_dist(p, a, b) for a, b in chains[side]) for side in "LR")
        if d <= DIST_MIN or p.z >= Z_HI:
            continue
        t = 1.0 - smoothstep(Z_LO, Z_HI, p.z)
        if t <= 0.0:
            continue
        nw = dict(w)
        for n in MOVE:
            cur = nw.get(n, 0.0)
            if cur > 0.0:
                mv = cur * t
                nw[n] = cur - mv
                nw[side_of[n]] = nw.get(side_of[n], 0.0) + mv
        if nw != w:
            edits.append((v.index, nw))
    print("SKIRT selected %d verts (knee_z %.3f)" % (len(edits), knee_z))

elif mode == "skirt-hips":
    # Variant for gowns/panels whose verts are split across BOTH leg chains
    # (calla, odette, mina): thigh anchoring still lets the two thighs tear
    # the garment apart in a lunge/seat, so the whole leg chain's weight on
    # loose cloth moves to Hips — the garment hangs from the waist as one
    # piece. Feathered by bind height: full at/below the knee line, fading
    # to none at the hip line so waist-blend verts keep their blend.
    chains = {}
    for side, names in LEG.items():
        pts = [bone_world(n)[0] for n in names]
        pts.append(bone_world(names[-1])[1])
        chains[side] = [(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]
    knee_z = 0.5 * (bone_world(P + "LeftLeg")[0].z + bone_world(P + "RightLeg")[0].z)
    hip_z = bone_world(HIPS)[0].z
    DIST_MIN = 0.12 * s
    for v in mesh.data.vertices:
        w = weights_of(v)
        leg_w = sum(w.get(n, 0.0) for n in ALL_LEG)
        if leg_w < 0.5:
            continue
        p = mw @ v.co
        d = min(min(seg_dist(p, a, b) for a, b in chains[side]) for side in "LR")
        if d <= DIST_MIN or p.z >= hip_z:
            continue
        if mode == "skirt-blend-train" and p.z < 0.22 * s + min_z:
            continue  # ground train keeps its original leg/toe drive (odette)
        t = 1.0 - smoothstep(knee_z, hip_z, p.z)
        nw = dict(w)
        moved = 0.0
        for n in ALL_LEG:
            cur = nw.get(n, 0.0)
            if cur > 0.0:
                mv = cur * t
                nw[n] = cur - mv
                moved += mv
        if moved > 0.0:
            nw[HIPS] = nw.get(HIPS, 0.0) + moved
            edits.append((v.index, nw))
    print("SKIRT-HIPS selected %d verts (knee_z %.3f hip_z %.3f)" % (len(edits), knee_z, hip_z))

elif mode in ("skirt-blend", "skirt-blend25", "skirt-blend-train"):
    # Final variant for calla/odette/mina, chosen by measurement on the first
    # two: pure thigh anchoring (skirt) let the two thighs tear the garment
    # in lunges (odette's feathers exploded sideways in Attack), and pure
    # Hips anchoring (skirt-hips) speared the hem through the floor in the
    # shared Attack crouch (min z -0.49 calla / -0.50 odette / -0.31 mina at
    # the 55% sample, vs +0.05 unmodified — the pelvis-pitch effect the
    # silas-hem plan measured). The blend splits each loose-cloth vert's leg
    # weight half to Hips (garment stays one waist-hung piece) and half to
    # its dominant side's UpLeg (hem follows the legs instead of the pelvis
    # pitch alone), feathered by bind height as in skirt-hips.
    chains = {}
    for side, names in LEG.items():
        pts = [bone_world(n)[0] for n in names]
        pts.append(bone_world(names[-1])[1])
        chains[side] = [(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]
    knee_z = 0.5 * (bone_world(P + "LeftLeg")[0].z + bone_world(P + "RightLeg")[0].z)
    hip_z = bone_world(HIPS)[0].z
    DIST_MIN = 0.12 * s
    for v in mesh.data.vertices:
        w = weights_of(v)
        leg_w = sum(w.get(n, 0.0) for n in ALL_LEG)
        if leg_w < 0.5:
            continue
        p = mw @ v.co
        d = min(min(seg_dist(p, a, b) for a, b in chains[side]) for side in "LR")
        if d <= DIST_MIN or p.z >= hip_z:
            continue
        if mode == "skirt-blend-train" and p.z < 0.22 * s + min_z:
            continue  # ground train keeps its original leg/toe drive (odette)
        t = 1.0 - smoothstep(knee_z, hip_z, p.z)
        if t <= 0.0:
            continue
        lw = {side: sum(w.get(n, 0.0) for n in LEG[side]) for side in "LR"}
        dom_side = "L" if lw["L"] >= lw["R"] else "R"
        thigh = LEG[dom_side][0]
        nw = dict(w)
        moved = 0.0
        for n in ALL_LEG:
            cur = nw.get(n, 0.0)
            if cur > 0.0:
                mv = cur * t
                nw[n] = cur - mv
                moved += mv
        if moved > 0.0:
            hips_share = 0.25 if mode == "skirt-blend25" else 0.5
            nw[HIPS] = nw.get(HIPS, 0.0) + hips_share * moved
            nw[thigh] = nw.get(thigh, 0.0) + (1.0 - hips_share) * moved
            edits.append((v.index, nw))
    print("SKIRT-BLEND selected %d verts (knee_z %.3f hip_z %.3f)" % (len(edits), knee_z, hip_z))

elif mode == "panel":
    segs = {side: bone_world(names[-1]) for side, names in ARM.items()}
    for v in mesh.data.vertices:
        w = weights_of(v)
        p = mw @ v.co
        if not (p.y > 0.02 and 0.65 * s + min_z < p.z < 1.20 * s + min_z):
            continue
        nw = dict(w)
        changed = False
        for side, names in ARM.items():
            h = names[-1]
            if w.get(h, 0.0) >= 0.5 and seg_dist(p, *segs[side]) > 0.12 * s:
                nw[HIPS] = nw.get(HIPS, 0.0) + nw[h]
                nw[h] = 0.0
                changed = True
        if changed:
            edits.append((v.index, nw))
    print("PANEL selected %d verts" % len(edits))

elif mode == "panel2":
    # Dex v2 (supersedes "panel"): the slab is the jacket's right side/back
    # panel, dominant-weighted to RightHand. Bucketed at bind (RightHand-
    # dominant verts): the panel clusters at x > 0.08, y > -0.05, z < 1.30
    # (~600 verts); the rifle clusters in front (y < -0.05) and at chest
    # height on the centre/left. The v1 rule's y > 0.02 cut missed the
    # panel's side half (y ~ 0.00 bucket), leaving the slab in place.
    h = P + "RightHand"
    seg = bone_world(h)
    for v in mesh.data.vertices:
        w = weights_of(v)
        if w.get(h, 0.0) < 0.4:
            continue
        p = mw @ v.co
        if not (p.x > 0.08 * s and p.y > -0.05 * s and p.z < 1.30 * s + min_z):
            continue
        if seg_dist(p, *seg) <= 0.08 * s:
            continue
        nw = dict(w)
        nw[HIPS] = nw.get(HIPS, 0.0) + nw[h]
        nw[h] = 0.0
        edits.append((v.index, nw))
    print("PANEL2 selected %d verts" % len(edits))

elif mode == "sleeve":
    foreign_bones = [HIPS, P + "Spine", P + "Spine1", P + "Spine2"] + ALL_LEG
    for v in mesh.data.vertices:
        w = weights_of(v)
        for side, names in ARM.items():
            chain = sum(w.get(n, 0.0) for n in names)
            if chain < 0.5:
                continue
            other = ARM["R" if side == "L" else "L"]
            foreign = sum(w.get(n, 0.0) for n in foreign_bones + other)
            if foreign < 0.08:
                continue
            nw = {n: wt for n, wt in w.items() if n not in foreign_bones and n not in other}
            tot = sum(nw.values())
            if tot <= 0.0:
                continue
            nw = {n: wt / tot for n, wt in nw.items()}
            edits.append((v.index, nw))
            break
    print("SLEEVE selected %d verts" % len(edits))

else:
    raise SystemExit("unknown mode " + mode)

if do_export:
    total_moved = 0.0
    for idx, nw in edits:
        v = mesh.data.vertices[idx]
        old = weights_of(v)
        for n in set(old) | set(nw):
            if n not in mesh.vertex_groups:
                continue
            g = mesh.vertex_groups[n]
            new = nw.get(n, 0.0)
            if abs(new - old.get(n, 0.0)) > 1e-6:
                total_moved += abs(new - old.get(n, 0.0))
                if new <= 0.0:
                    g.remove([idx])
                else:
                    g.add([idx], new, "REPLACE")
    print("EDITS applied to %d verts, total |dw| %.1f" % (len(edits), total_moved))
    arm.data.pose_position = "POSE"
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0
    if arm.animation_data is None:
        arm.animation_data_create()
    idle = next((a for a in bpy.data.actions if a.name.endswith("Idle")), None)
    if idle is not None:
        arm.animation_data.action = idle
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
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
    print("EXPORTED", out_fbx)
