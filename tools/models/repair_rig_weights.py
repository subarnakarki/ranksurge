#!/usr/bin/env python3
"""Leg and hem weight repair: cross-leg bleed, torn skirts, hand-to-thigh bleed.

Written for plans/2026-12-20-eira-odette-rerig.md (step 3 of
plans/2026-12-17-rigging-quality.md made general). Weight-only: topology,
bind pose and clips are untouched, nothing is cut, so no holes.

Meshy's auto-rigger binds every hunter with the legs a few centimetres apart
and long cloth hanging between them. Three faults come out of that:

  1. Cross-leg bleed. The inner side of one boot or leg picks up the OTHER
     leg's weight (Eira: 44 right-boot verts dominant on LeftFoot, the heel
     stays behind when she steps). Fix: a vertex that sits on one leg
     (within LEG_HUG leg radii of that leg's bone chain, and clearly nearer
     it than the other leg) loses the other leg's weight.
  2. Torn hems. Skirt, coat and train panels that hang away from the legs
     carry a patchwork of LeftLeg / RightLeg / RightFoot weight, so the two
     legs pull neighbouring vertices apart (Eira's front panel folds onto her
     left boot; Odette's feather train shreds between her feet). Fix: a
     cloth vertex (more than CLOTH_IN leg radii from both legs, below the
     hips) is blended, by how far it hangs from the legs, toward a smooth
     target: Hips plus both thighs by lateral position, with a share of the
     nearer shin low on long hems so the hem still follows the step. Then
     the cloth weights are smoothed over the mesh (Laplacian, cloth vertices
     only, leg and arm vertices held fixed) so neighbouring vertices never
     disagree much: that is what removes the stretched edges.
  3. Hand-to-thigh bleed (the Kai fault, plans/2026-12-17-hunter-deformity-
     sweep.md). A vertex whose weight is mostly one arm chain (glove, fan,
     sleeve) loses its leg and Hips weight. A leg or cloth vertex further
     than ARM_HUG arm radii from that hand loses its arm weight. Unlike
     repair_limb_bleed.py nothing is cut: the few contact faces between a
     held prop and the skirt stretch a little instead of leaving a hole.

Every step can be switched off: no-cross, no-hem, no-hand. On the 2026-12-20
roster run, the cross-leg step (1) and the full hem step (2) on their own made
every model worse (hard edits leave sharp weight seams); what worked is the
relax step below, alone or after "between-only" (2, between-legs cloth only)
or the hand step (3). Per-model settings are in plans/2026-12-20-eira-odette-rerig.md.

  4. relax: the stretched edges of the clips (stretch_check.py metric) mark
     where neighbouring vertices disagree; their weights, RING rings around
     them, are smoothed toward their neighbours for SMOOTH passes, re-measured
     each round, and a round that does not lower the total is undone. Leg skin
     never averages in the other leg's skin; hand, fan and sleeve vertices are
     held fixed.
  5. cut-prop: delete the faces that join a held prop to the skirt (Odette's
     lower fan was generated fused to her feather skirt), capped at cut-cap.
  6. boots: other-leg weight inside each boot piece moves to this leg.
  7. hair=<texture>: hair (found by texture colour) loses its limb weights
     to the nearest head or spine bone.
  Weights always end limited to 4 bones per vertex and normalised, as Unity
  skins, and a bone that had weight keeps a token 0.01 so Unity does not strip
  it (a stripped Humanoid bone fails the avatar).

The posed stretch is printed before and after, per clip.

Usage:
  python repair_rig_weights.py -- <in.fbx> <out.fbx> [export]
      [no-cross] [no-hem] [no-hand] [between-only] [between=<radii>]
      [shin=<0..1>] [hips=<0..1>] [phantom-arm=<Left|Right>]
      [prop-reach=<x>] [prop-hug=<x>] [relax] [ring=<n>] [smooth=<n>]
      [rounds=<n>] [clips=<A,B,...>] [cut-prop] [cut-cap=<n>] [pct=<p>]
      [boots] [boot-top=<0..1>] [boots-cloth] [hair=<base texture>] [hair-h=<lo,hi>] [hair-s=<lo,hi>] [hair-v=<lo>]
Run with Blender's Python (pip bpy 4.2, as model-stretch.yml installs).
Without "export" it only reports. A Blender round trip drops the empty
"BindPose" stack that normalize_stored_pose.py puts first in some packs (Unity
binds those at rest through it): when the source's first take is BindPose,
re-run normalize_stored_pose.py on the output. The stretch gate fails on the
missing take otherwise.
"""

import os
import re
import sys

import bpy  # noqa: I001
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
flags = set(a for a in argv[2:] if "=" not in a)
opts = dict(a.split("=", 1) for a in argv[2:] if "=" in a)
do_export = "export" in flags
SHIN = float(opts.get("shin", 0.35))       # max share of the nearer shin at the hem
HIPS_SHARE = float(opts.get("hips", 0.4))  # share of Hips in the cloth target
SMOOTH = int(opts.get("smooth", 12))       # Laplacian passes over cloth weights
LEG_HUG = 1.8                              # leg radii: "on the leg"
CLOTH_IN, CLOTH_OUT = 1.4, 2.4             # leg radii: cloth blend ramps in between
ARM_HUG = 2.5                              # arm radii around the hand chain
BETWEEN_IN = float(opts.get("between", 1.1))  # leg radii: between-legs cloth starts here
PCT = float(opts.get("pct", 35))         # percentile of leg-dominant distances = limb radius
MAX_INF = 4                                # bones per vertex (Unity skin weights)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
with open(src, "rb") as fh:
    full_takes = [m.decode("utf-8", "replace").rsplit("|", 1)[-1] for m in
                  re.findall(rb"([^\x00-\x1f]+?)\x00\x01AnimStack", fh.read())]
for a in bpy.data.actions:
    bare = a.name.rsplit("|", 1)[-1]
    if full_takes and bare not in full_takes:
        hits = [t for t in full_takes if t.startswith(bare)]
        if len(hits) != 1:
            raise SystemExit("ABORT take name %r cut on import and not matched" % a.name)
        bare = hits[0]
    elif not full_takes and len(a.name) >= 63:
        raise SystemExit("ABORT take name %r may be cut on import" % a.name)
    a.name = bare

arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
me = mesh.data
sc = bpy.context.scene
NV = len(me.vertices)
E = np.array([e.vertices[:] for e in me.edges])


def short(n):
    return n.split(":")[-1]


def coords():
    dg = bpy.context.evaluated_depsgraph_get()
    e = mesh.evaluated_get(dg)
    m = e.to_mesh()
    c = np.empty(len(m.vertices) * 3)
    m.vertices.foreach_get("co", c)
    e.to_mesh_clear()
    M = np.array(mesh.matrix_world)
    return c.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]


arm.data.pose_position = "REST"
bpy.context.view_layer.update()
BIND = coords()
zmin = BIND[:, 2].min()
HEIGHT = BIND[:, 2].max() - zmin
L0 = np.linalg.norm(BIND[E[:, 0]] - BIND[E[:, 1]], axis=1)


def stretch(tag):
    arm.data.pose_position = "POSE"
    if arm.animation_data is None:
        arm.animation_data_create()
    total, per = 0, []
    for a in bpy.data.actions:
        if a.name == "BindPose":
            continue
        arm.animation_data.action = a
        f0, f1 = a.frame_range
        worst = 0
        for fr in (0.0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.9, 1.0):
            sc.frame_set(int(round(f0 + (f1 - f0) * fr)))
            p = coords()
            L = np.linalg.norm(p[E[:, 0]] - p[E[:, 1]], axis=1)
            worst = max(worst, int(((L > 3.0 * np.maximum(L0, 1e-9)) & (L > 0.03 * HEIGHT)).sum()))
        total += worst
        per.append("%s=%d" % (a.name, worst))
    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    print("STRETCH %s total %d | %s" % (tag, total, " ".join(per)))
    return total


before = stretch("before")

# ---- bones -------------------------------------------------------------
AW = arm.matrix_world
bones = {short(b.name): b.name for b in arm.data.bones}


def seg(n):
    b = arm.data.bones[bones[n]]
    return np.array(AW @ b.head_local), np.array(AW @ b.tail_local)


def chain_dist(P, names):
    d = np.full(len(P), np.inf)
    for n in names:
        if n not in bones:
            continue
        a, b = seg(n)
        ab = b - a
        t = np.clip(((P - a) @ ab) / max(ab @ ab, 1e-12), 0.0, 1.0)
        d = np.minimum(d, np.linalg.norm(P - (a + t[:, None] * ab), axis=1))
    return d


LEGS = {s: [s + k for k in ("UpLeg", "Leg", "Foot", "ToeBase")] for s in ("Left", "Right")}
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
ARMS = {s: [n for n in bones if n.startswith(s) and (n.endswith("Arm") or "Hand" in n)]
        for s in ("Left", "Right")}
LOWER = {s: [n for n in ARMS[s] if n.endswith("ForeArm") or "Hand" in n] for s in ARMS}

# ---- weights as a dense matrix ------------------------------------------
gidx = {g.index: short(g.name) for g in mesh.vertex_groups}
names = sorted(set(gidx.values()) | {"Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"} | set(LEGS["Left"]) | set(LEGS["Right"]))
names = [n for n in names if n in bones]
col = {n: i for i, n in enumerate(names)}
W = np.zeros((NV, len(names)))
for v in me.vertices:
    for g in v.groups:
        n = gidx.get(g.group)
        if n in col:
            W[v.index, col[n]] = g.weight
W0 = W.copy()


def cols(ns):
    return [col[n] for n in ns if n in col]


legc = {s: cols(LEGS[s]) for s in LEGS}
armc = {s: cols(ARMS[s]) for s in ARMS}
dL = chain_dist(BIND, LEGS["Left"])
dR = chain_dist(BIND, LEGS["Right"])
dom = W.argmax(1)


def radius(names_, d):
    m = np.isin(dom, cols(names_))
    return float(np.percentile(d[m], PCT)) if m.any() else 0.08 * HEIGHT / 1.9


R_LEG = 0.5 * (radius(LEGS["Left"], dL) + radius(LEGS["Right"], dR))
dArm = {s: chain_dist(BIND, LOWER[s]) for s in LOWER}
R_ARM = 0.5 * sum(radius(LOWER[s], dArm[s]) for s in LOWER)
hip_z = float(seg("Hips")[0][2])
knee_z = 0.5 * float(seg("LeftLeg")[0][2] + seg("RightLeg")[0][2])
ankle_z = 0.5 * float(seg("LeftFoot")[0][2] + seg("RightFoot")[0][2])
print("RADII leg %.3f arm %.3f  hip_z %.3f knee_z %.3f ankle_z %.3f"
      % (R_LEG, R_ARM, hip_z, knee_z, ankle_z))

below_hip = BIND[:, 2] < hip_z
arm_share = {s: W[:, armc[s]].sum(1) for s in armc}
arm_dom = np.zeros(NV, bool)
for s in armc:
    arm_dom |= arm_share[s] >= 0.5

# ---- 3. hand-to-thigh ---------------------------------------------------
# Below the hips, a vertex that is not mostly one arm chain (< HAND_KEEP) is
# skirt, trouser or thigh: its lower-arm weight goes to the thigh on its side
# (or Hips when it hangs between the legs). A vertex that is mostly one arm
# chain (glove, held fan) loses any leg and Hips weight.
# phantom-arm=<Left|Right>: the rigger fitted that arm's bones hanging at the
# side while the modelled arm is raised (Odette's right arm: hand bone at hip
# height inside the feather skirt, the raised glove and fan weighted to the
# upper arm). Then every lower-arm weight on that side moves: below the hips
# to the legs (the skirt stops flying with a hand that is not there), above
# them to the upper arm, so the raised forearm, glove and fan stay one rigid
# piece with the upper arm, as they already mostly are.
HAND_KEEP = 0.8
PROP_REACH = float(opts.get("prop-reach", 0.0))  # 0: no held prop protected
PROP_HUG = float(opts.get("prop-hug", 0.12))
n_hand = 0
phantom = opts.get("phantom-arm", "")
if "no-hand" not in flags:
    leg_hip = legc["Left"] + legc["Right"] + cols(["Hips"])
    for s in armc:
        low = cols(LOWER[s])
        lw = W[:, low].sum(1)
        if s == phantom:
            sel = below_hip & (lw > 0)
            up = (~below_hip) & (lw > 0)
            W[up, col[s + "Arm"]] += lw[up]
            W[np.ix_(up, low)] = 0.0
            n_hand += int(up.sum())
        else:
            m = (arm_share[s] >= 0.5) & (W[:, leg_hip].sum(1) > 0)
            W[np.ix_(m, leg_hip)] = 0.0
            n_hand += int(m.sum())
            sel = below_hip & (lw > 0) & (lw < HAND_KEEP)
            # a prop held past the hand (Odette's lower fan) keeps its hand
            # weight: vertices near the hand bone extended PROP_REACH times
            # its length beyond the tail are the prop, not the skirt
            ha, hb = seg(s + "Hand")
            hb2 = hb + (hb - ha) * PROP_REACH
            ab = hb2 - ha
            t = np.clip(((BIND - ha) @ ab) / max(ab @ ab, 1e-12), 0.0, 1.0)
            dprop = np.linalg.norm(BIND - (ha + t[:, None] * ab), axis=1)
            sel &= dprop > PROP_HUG * HEIGHT / 1.9
        moved = W[sel][:, low].sum(1)
        W[np.ix_(sel, low)] = 0.0
        idx = np.where(sel)[0]
        rel = np.abs(dL[sel] - dR[sel]) / np.maximum(np.minimum(dL[sel], dR[sel]), 1e-9)
        tgt = np.where(rel < 0.3, col["Hips"],
                       np.where(dL[sel] < dR[sel], col["LeftUpLeg"], col["RightUpLeg"]))
        W[idx, tgt] += moved
        n_hand += int(sel.sum())
    arm_share = {s: W[:, armc[s]].sum(1) for s in armc}
    arm_dom = np.zeros(NV, bool)
    for s in armc:
        arm_dom |= arm_share[s] >= 0.5
print("HAND verts edited %d (phantom arm %s)" % (n_hand, phantom or "none"))

# ---- 1a. hair ------------------------------------------------------------
# "hair=<base texture>": Meshy weights long hair to whatever bone it hangs
# past, so Odette's hair rode both arms, both shoulders and her right thigh
# (in her attacks the hair spread out like wings and swept across her face).
# Hair is found by its texture colour (hue/saturation/value range, defaults
# fit blonde: hair-h, hair-s, hair-v), above the hips, cleaned by a majority
# vote over mesh neighbours; every weight it has on a limb (arm, shoulder,
# leg) moves to the nearest of Head, Neck, Spine2, Spine1, Spine, Hips, and
# the hair weights are smoothed among hair vertices so strands do not split.
n_hair = 0
hair_cut = []
if opts.get("hair"):
    import colorsys
    img = bpy.data.images.load(opts["hair"])
    tw, th = img.size
    tpx = np.array(img.pixels[:]).reshape(th, tw, img.channels)[:, :, :3]
    uvl = me.uv_layers.active.data
    vt = np.zeros((NV, 2))
    for lp in me.loops:
        vt[lp.vertex_index] = uvl[lp.index].uv
    tx = (np.mod(vt[:, 0], 1.0) * (tw - 1)).astype(int)
    ty = (np.mod(vt[:, 1], 1.0) * (th - 1)).astype(int)
    rgb = tpx[ty, tx]
    hsv = np.array([colorsys.rgb_to_hsv(*c) for c in rgb])
    hlo, hhi = map(float, opts.get("hair-h", "0.072,0.13").split(","))
    slo, shi = map(float, opts.get("hair-s", "0.2,0.65").split(","))
    vlo = float(opts.get("hair-v", 0.45))
    hair = ((hsv[:, 0] >= hlo) & (hsv[:, 0] <= hhi) & (hsv[:, 1] >= slo) & (hsv[:, 1] <= shi)
            & (hsv[:, 2] >= vlo) & ~below_hip)
    a_, b_ = E[:, 0], E[:, 1]
    deg_all = np.bincount(a_, minlength=NV) + np.bincount(b_, minlength=NV) + 1
    for _ in range(2):
        votes = hair.astype(float).copy()
        np.add.at(votes, a_, hair[b_])
        np.add.at(votes, b_, hair[a_])
        hair = (votes / deg_all >= 0.5) & ~below_hip
    # shaded strands and curl tips: grow a few rings into a looser colour range
    loose = ((hsv[:, 0] >= 0.055) & (hsv[:, 0] <= 0.14) & (hsv[:, 1] >= 0.15) & (hsv[:, 1] <= 0.55)
             & (hsv[:, 2] >= 0.15) & (hsv[:, 2] <= 0.85) & ~below_hip)
    for _ in range(int(opts.get("hair-grow", 3))):
        g = hair.copy()
        g[a_[hair[b_] & loose[a_]]] = True
        g[b_[hair[a_] & loose[b_]]] = True
        hair = g
    # hair is what of that colour hangs from the scalp: flood from vertices
    # the head or neck already carries, through the mask only (fan sticks and
    # gold trim of the same colour are reached only through other material);
    # loose pieces (curls) that are mostly that colour count as hair too
    nbr = [[] for _ in range(NV)]
    for x_, y_ in E:
        nbr[x_].append(y_)
        nbr[y_].append(x_)
    hc = [col[n] for n in ("Head", "Neck") if n in col]
    seed = hair & (W[:, hc].sum(1) >= 0.3)
    reach = seed.copy()
    stack = list(np.where(seed)[0])
    while stack:
        i = stack.pop()
        for j in nbr[i]:
            if (hair[j] or loose[j]) and not reach[j]:
                reach[j] = True
                stack.append(j)
    lab = -np.ones(NV, int)
    k_ = 0
    for s0 in range(NV):
        if lab[s0] >= 0:
            continue
        lab[s0] = k_
        stack = [s0]
        while stack:
            i = stack.pop()
            for j in nbr[i]:
                if lab[j] < 0:
                    lab[j] = k_
                    stack.append(j)
        k_ += 1
    frac = np.bincount(lab, weights=hair.astype(float)) / np.bincount(lab)
    size = np.bincount(lab)
    curl = (frac[lab] >= 0.7) & (size[lab] < 0.02 * NV) & ~below_hip
    hair = reach | curl
    if os.environ.get("HAIR_DUMP"):
        np.save(os.environ["HAIR_DUMP"], hair)
    keep = [n for n in ("Head", "HeadTop_End", "HeadEnd", "headfront", "Neck", "Spine2", "Spine1", "Spine", "Hips") if n in col]
    tgt_names = [n for n in ("Head", "Neck", "Spine2", "Spine1", "Spine", "Hips") if n in col]
    dist = np.stack([chain_dist(BIND, [n]) for n in tgt_names], 1)
    nearest = np.array([col[n] for n in tgt_names])[dist.argmin(1)]
    limb = [j for n, j in col.items() if n not in keep]
    idx = np.where(hair)[0]
    moved = W[np.ix_(idx, limb)].sum(1)
    W[np.ix_(idx, limb)] = 0.0
    W[idx, nearest[idx]] += moved
    ok = hair[a_] & hair[b_]
    ha, hb = a_[ok], b_[ok]
    hdeg = np.bincount(ha, minlength=NV) + np.bincount(hb, minlength=NV)
    for _ in range(6):
        acc = np.zeros_like(W)
        np.add.at(acc, ha, W[hb])
        np.add.at(acc, hb, W[ha])
        m = hair & (hdeg > 0)
        W[m] = 0.5 * W[m] + 0.5 * acc[m] / hdeg[m, None]
    n_hair = int(hair.sum())
    # hair fused to a held prop or glove (Odette's raised fan): the faces that
    # join them would tear now that one side follows the head and the other
    # the arm, so they are deleted after the weights are written (cut list).
    ash = np.zeros(NV)
    for s_ in armc:
        ash = np.maximum(ash, W[:, armc[s_]].sum(1))
    hair_cut = [poly.index for poly in me.polygons
                if hair[list(poly.vertices)].any() and (ash[list(poly.vertices)] >= 0.5).any()]
    print("HAIR prop faces to cut %d" % len(hair_cut))
    arm_share = {s_: W[:, armc[s_]].sum(1) for s_ in armc}
    arm_dom = np.zeros(NV, bool)
    for s_ in armc:
        arm_dom |= arm_share[s_] >= 0.5
print("HAIR verts %d" % n_hair)
if hair_cut:
    # measure as if cut already (the faces go at the end, with cut-prop):
    # only edges of the faces that stay count
    if len(hair_cut) > int(opts.get("hair-cut-cap", 300)):
        raise SystemExit("hair cut above cap - inspect before cutting")
    gone = set(hair_cut)
    es = set()
    for poly in me.polygons:
        if poly.index not in gone:
            for ek in poly.edge_keys:
                es.add(ek)
    E = np.array(sorted(es))
    L0 = np.linalg.norm(BIND[E[:, 0]] - BIND[E[:, 1]], axis=1)

# ---- 1. cross-leg bleed -------------------------------------------------
n_cross = 0
if "no-cross" not in flags:
    for s, o in (("Left", "Right"), ("Right", "Left")):
        ds, do = (dL, dR) if s == "Left" else (dR, dL)
        on = (~arm_dom) & below_hip & (ds < LEG_HUG * R_LEG) & (do > 1.25 * ds + 0.25 * R_LEG)
        bad = on & (W[:, legc[o]].sum(1) > 0)
        moved = W[np.ix_(bad, legc[o])]
        W[np.ix_(bad, legc[o])] = 0.0
        # each foreign bone's weight goes to the same bone on this side
        for k, (a, b) in enumerate(zip(LEGS[o], LEGS[s])):
            if a in col and b in col:
                W[bad, col[b]] += moved[:, legc[o].index(col[a])] if col[a] in legc[o] else 0.0
        n_cross += int(bad.sum())
print("CROSS verts cleaned %d" % n_cross)

# ---- 1b. boots ----------------------------------------------------------
# "boots": each boot is its own mesh piece. Below mid-shin (boot-top, as a
# share of ankle to knee), any weight on the
# OTHER leg's bones in that piece moves to the same bone on this side (Eira's
# left heel carried about 0.2 of RightFoot and RightToeBase, so in her idle,
# where the feet move apart, the heel was dragged off the boot and showed as
# a loose block on the ground). Found by connectivity from the lowest vertex
# under each toe, so nothing outside the boot is touched. Below the ankle the
# boot's shin weight fades to the foot, so the heel turns with the foot.
n_boot = 0
BOOT_TOP = ankle_z + float(opts.get("boot-top", 0.25)) * (knee_z - ankle_z)
in_boot = np.zeros(NV, bool)
if "boots" in flags:
    nbr = [[] for _ in range(NV)]
    for a_, b_ in E:
        nbr[a_].append(b_)
        nbr[b_].append(a_)
    for s, o in (("Left", "Right"), ("Right", "Left")):
        toe = seg(s + "ToeBase")[1]
        d = np.linalg.norm(BIND[:, :2] - toe[:2], axis=1) + 4.0 * (BIND[:, 2] - zmin)
        start = int(np.argmin(d))
        ds, do = (dL, dR) if s == "Left" else (dR, dL)
        mine = (BIND[:, 2] < BOOT_TOP) & (ds < do) & (ds < 2.0 * R_LEG)
        boot = np.zeros(NV, bool)
        boot[start] = True
        stack = [start]
        while stack:
            i = stack.pop()
            for j in nbr[i]:
                if not boot[j] and mine[j]:
                    boot[j] = True
                    stack.append(j)
        if boot.sum() > 0.10 * NV:
            print("BOOT %s piece too large (%d verts), skipped" % (s, int(boot.sum())))
            continue
        bad = boot & (W[:, legc[o]].sum(1) > 0)
        for a, b in zip(LEGS[o], LEGS[s]):
            if a in col and b in col:
                W[bad, col[b]] += W[bad, col[a]]
                W[bad, col[a]] = 0.0
        n_boot += int(bad.sum())
        in_boot |= boot
        # below the ankle the boot (heel, sole) moves with the foot: shin
        # weight there fades out over a few centimetres under the ankle joint
        az = float(seg(s + "Foot")[0][2])
        u = HEIGHT / 1.9
        f = np.clip(((az - 0.02 * u) - BIND[:, 2]) / (0.05 * u), 0.0, 1.0) * boot
        if s + "Leg" in col and s + "Foot" in col:
            mv = W[:, col[s + "Leg"]] * f
            W[:, col[s + "Leg"]] -= mv
            W[:, col[s + "Foot"]] += mv
        print("BOOT %s piece %d verts, %d cleaned" % (s, int(boot.sum()), int(bad.sum())))
    # boots-cloth (off by default: on Eira it left a sliver of trim behind):
    # cloth that is not part of either boot and hangs well clear of the feet
    # (Eira's cape tips reach her ankles) loses any foot or toe weight to the shin on the same side, so a
    # cape corner does not flick with the toes
    if in_boot.any() and "boots-cloth" in flags:
        dfoot = np.minimum(chain_dist(BIND, ["LeftFoot", "LeftToeBase"]),
                           chain_dist(BIND, ["RightFoot", "RightToeBase"]))
        cloth_ft = ~in_boot & (dfoot > 2.0 * R_LEG)
        for s in ("Left", "Right"):
            for n in (s + "Foot", s + "ToeBase"):
                if n in col and s + "Leg" in col:
                    m = cloth_ft & (W[:, col[n]] > 0)
                    W[m, col[s + "Leg"]] += W[m, col[n]]
                    W[m, col[n]] = 0.0
                    n_boot += int(m.sum())
        print("BOOT cloth verts off the feet %d" % int((cloth_ft & (W0[:, cols([s_ + k for s_ in ("Left", "Right") for k in ("Foot", "ToeBase")])].sum(1) > 0)).sum()))  # noqa: E501

# ---- 2. hems ------------------------------------------------------------
n_hem = 0
if "no-hem" not in flags:
    dmin = np.minimum(dL, dR) / R_LEG
    c = np.clip((dmin - CLOTH_IN) / (CLOTH_OUT - CLOTH_IN), 0.0, 1.0)
    c = c * c * (3 - 2 * c)
    # cloth hanging between the legs (Eira's front panel): about as far from
    # one leg as from the other and not inside either leg
    near = np.minimum(dL, dR)
    rel = np.abs(dL - dR) / np.maximum(near, 1e-9)
    b = 1.0 - np.clip((rel - 0.15) / 0.30, 0.0, 1.0)
    b *= np.clip((near / R_LEG - BETWEEN_IN) / 0.3, 0.0, 1.0)
    b *= BIND[:, 2] < knee_z + 0.5 * (hip_z - knee_z)
    if "between-only" in flags:
        c = np.zeros_like(c)
    c = np.maximum(c, b * b * (3 - 2 * b))
    # fade in below the hips so the waistband keeps its blend
    fz = np.clip((hip_z - BIND[:, 2]) / (0.06 * HEIGHT), 0.0, 1.0)
    c *= fz
    c[arm_dom] = 0.0
    leg_w = W[:, legc["Left"] + legc["Right"]].sum(1)
    c[leg_w < 0.05] = 0.0   # cloth already hung from the torso is left alone
    cloth = c > 0.0
    # target: Hips + thighs by lateral position, nearer shin low on the hem
    lat = dR / np.maximum(dL + dR, 1e-9)          # 1 = on the left leg, 0 = on the right
    lat = np.clip((lat - 0.5) * 1.6 + 0.5, 0.0, 1.0)
    low = np.clip((knee_z - BIND[:, 2]) / max(knee_z - ankle_z, 1e-6), 0.0, 1.0)
    shin = SHIN * low
    T = np.zeros_like(W)
    T[:, col["Hips"]] = HIPS_SHARE
    rest = 1.0 - HIPS_SHARE
    for s, share in (("Left", lat), ("Right", 1.0 - lat)):
        T[:, col[s + "UpLeg"]] += rest * share * (1.0 - shin)
        T[:, col[s + "Leg"]] += rest * share * shin
    W[cloth] = (1.0 - c[cloth, None]) * W[cloth] + c[cloth, None] * T[cloth]
    n_hem = int(cloth.sum())
    # Laplacian smoothing over cloth verts; leg-skin and arm verts are fixed
    # and arm-dominant neighbours are not averaged in (a fan never drags the skirt).
    if SMOOTH > 0:
        a_, b_ = E[:, 0], E[:, 1]
        ok = ~(arm_dom[a_] | arm_dom[b_])
        a_, b_ = a_[ok], b_[ok]
        deg = np.bincount(a_, minlength=NV) + np.bincount(b_, minlength=NV)
        for _ in range(SMOOTH):
            acc = np.zeros_like(W)
            np.add.at(acc, a_, W[b_])
            np.add.at(acc, b_, W[a_])
            avg = acc / np.maximum(deg, 1)[:, None]
            m = cloth & (deg > 0)
            W[m] = 0.5 * W[m] + 0.5 * avg[m]
print("HEM cloth verts %d (smooth %d, hips %.2f, shin %.2f)" % (n_hem, SMOOTH, HIPS_SHARE, SHIN))

# ---- 4. relax: smooth weights where the clips actually tear --------------
# The stretched edges of every clip (same metric as stretch_check.py) mark
# where neighbouring vertices disagree; their weights (plus RING rings around
# them) are smoothed toward their neighbours, a few rounds, re-measured each
# round, and a round that does not lower the total is undone. Constraints: a
# vertex that is clearly the skin of one leg never averages in the other
# leg's skin (no webbing between the thighs), and arm-dominant vertices
# (hands, fans, sleeves) are neither smoothed nor averaged into others.
def stretched_verts(Wcur):
    write(Wcur)
    arm.data.pose_position = "POSE"
    bad_all = np.zeros(len(E), bool)
    total = 0
    for a in bpy.data.actions:
        if a.name == "BindPose" or (CLIPS and a.name not in CLIPS):
            continue
        arm.animation_data.action = a
        f0, f1 = a.frame_range
        worst = 0
        for fr in (0.0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.9, 1.0):
            sc.frame_set(int(round(f0 + (f1 - f0) * fr)))
            p = coords()
            L = np.linalg.norm(p[E[:, 0]] - p[E[:, 1]], axis=1)
            bad = (L > 3.0 * np.maximum(L0, 1e-9)) & (L > 0.03 * HEIGHT)
            bad_all |= bad
            worst = max(worst, int(bad.sum()))
        total += worst
    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    return bad_all, total


def normed(Wx):
    """Drop weights under 1e-4, keep exactly the MAX_INF strongest per vertex
    (by index, so ties cannot keep a fifth), renormalise."""
    Wx = Wx.copy()
    Wx[Wx < 1e-4] = 0.0
    if Wx.shape[1] > MAX_INF:
        drop = np.argsort(-Wx, axis=1, kind="stable")[:, MAX_INF:]
        np.put_along_axis(Wx, drop, 0.0, axis=1)
    s_ = Wx.sum(1)
    Wx[s_ > 0] /= s_[s_ > 0, None]
    return Wx


def write(Wx):
    for n in names:
        if mesh.vertex_groups.get(bones[n]) is None:
            mesh.vertex_groups.new(name=bones[n])
    vgs = {n: mesh.vertex_groups[bones[n]] for n in names}
    cur = write.cur
    diff = np.where(np.abs(Wx - cur).max(1) > 1e-6)[0]
    for i in diff:
        i = int(i)
        for n, j in col.items():
            x = float(Wx[i, j])
            if x <= 0.0:
                if cur[i, j] > 0.0:
                    vgs[n].remove([i])
            elif abs(x - cur[i, j]) > 1e-7:
                vgs[n].add([i], x, "REPLACE")
    write.cur = Wx.copy()


write.cur = W0.copy()
CLIPS = [c for c in opts.get("clips", "").split(",") if c]
RING = int(opts.get("ring", 2))
ROUNDS = int(opts.get("rounds", 6))
if "relax" in flags:
    W = normed(W)
    side = np.zeros(NV, int)              # +1 left-leg skin, -1 right-leg skin
    side[(dL < 1.2 * R_LEG) & (dR > 1.6 * R_LEG)] = 1
    side[(dR < 1.2 * R_LEG) & (dL > 1.6 * R_LEG)] = -1
    a_, b_ = E[:, 0], E[:, 1]
    ok = ~(arm_dom[a_] | arm_dom[b_]) & ~(side[a_] * side[b_] < 0)
    ea, eb = a_[ok], b_[ok]
    deg = np.bincount(ea, minlength=NV) + np.bincount(eb, minlength=NV)
    bad, best = stretched_verts(W)
    print("RELAX start %d" % best)
    seen = np.zeros(NV, bool)
    passes = SMOOTH
    for r in range(ROUNDS):
        reg = seen.copy()
        reg[E[bad].ravel()] = True
        for _ in range(RING):
            g = reg.copy()
            g[ea[reg[eb]]] = True
            g[eb[reg[ea]]] = True
            reg = g
        reg &= ~arm_dom & (deg > 0)
        Wn = W.copy()
        for _ in range(passes):
            acc = np.zeros_like(Wn)
            np.add.at(acc, ea, Wn[eb])
            np.add.at(acc, eb, Wn[ea])
            avg = acc / np.maximum(deg, 1)[:, None]
            Wn[reg] = 0.5 * Wn[reg] + 0.5 * avg[reg]
        Wn = normed(Wn)
        nbad, tot = stretched_verts(Wn)
        print("RELAX round %d region %d passes %d -> %d" % (r + 1, int(reg.sum()), passes, tot))
        if tot >= best:
            if passes <= 2:
                break
            passes //= 2
            continue
        W, bad, best = Wn, nbad, tot
        seen = reg
    write(W0)
    write.cur = W0.copy()

# ---- limit influences, normalise, write back ----------------------------
W = normed(W)
# ---- keep every bone that had weight ------------------------------------
# Unity's importer strips a bone no vertex is weighted to, and a Humanoid
# avatar then fails (Odette's RightForeArm after phantom-arm). A bone that had
# weight and lost all of it keeps 0.01 on the 4 vertices nearest its head
# among those its parent dominates (a few millimetres of pull at most).
parent = {short(b.name): short(b.parent.name) for b in arm.data.bones if b.parent}
for n in names:
    j = col[n]
    if W0[:, j].max() > 0 and W[:, j].max() <= 0:
        pj = col.get(parent.get(n, ""), None)
        cand = np.where(W.argmax(1) == pj)[0] if pj is not None else np.arange(NV)
        if len(cand) == 0:
            cand = np.arange(NV)
        h = seg(n)[0]
        pick = cand[np.argsort(np.linalg.norm(BIND[cand] - h, axis=1))[:4]]
        for i in pick:
            nz = np.where(W[i] > 0)[0]
            if len(nz) >= MAX_INF:
                W[i, nz[np.argmin(W[i, nz])]] = 0.0
            W[i] *= 0.99 / max(W[i].sum(), 1e-9)
            W[i, j] = 0.01
        print("KEEP bone %s: 0.01 on %d verts" % (n, len(pick)))
# a row is rewritten when a weight moved or a bone joined or left it (a tiny
# weight dropped by the limit must leave the mesh too)
changed = np.where((np.abs(W - W0).max(1) > 1e-4) | ((W > 0) != (W0 > 0)).any(1))[0]
for n in names:
    if mesh.vertex_groups.get(bones[n]) is None:
        mesh.vertex_groups.new(name=bones[n])
vg = {n: mesh.vertex_groups[bones[n]] for n in names}
for i in changed:
    i = int(i)
    for n, j in col.items():
        x = float(W[i, j])
        if x <= 0.0:
            if W0[i, j] > 0.0:
                vg[n].remove([i])
        else:
            vg[n].add([i], x, "REPLACE")
print("CHANGED verts %d of %d" % (len(changed), NV))


def cut_faces(faces):
    """Delete faces; Blender also drops vertices no surviving face uses and
    renumbers the rest, so BIND is re-indexed through the old index of each
    surviving vertex. Returns the new edge list and bind lengths."""
    global BIND
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    old = bm.verts.layers.int.new("orig_index")
    for v in bm.verts:
        v[old] = v.index
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in faces], context="FACES")
    keep = np.array([v[old] for v in bm.verts])
    bm.verts.layers.int.remove(old)
    bm.to_mesh(me)
    bm.free()
    BIND = BIND[keep]
    e_ = np.array([e.vertices[:] for e in me.edges])
    return e_, np.linalg.norm(BIND[e_[:, 0]] - BIND[e_[:, 1]], axis=1)


# ---- 5. optional: cut the faces that join a held prop to the skirt -------
# "cut-prop": after the weights are clean, a face with one vertex mostly on a
# lower-arm chain (the prop) and another with almost none of it (the skirt)
# cannot follow both; when a model's prop was generated fused to its skirt
# (Odette's lower fan), those faces are deleted. Capped at CUT_CAP faces so a
# model where this would carve real geometry aborts.
if hair_cut and "cut-prop" not in flags:
    E, L0 = cut_faces(hair_cut)
    print("CUT hair-prop faces %d" % len(hair_cut))
if "cut-prop" in flags:
    CUT_CAP = int(opts.get("cut-cap", 400))
    lowc = {s_: cols(LOWER[s_]) for s_ in LOWER}
    side_w = {s_: W[:, lowc[s_]].sum(1) for s_ in lowc}
    bad_f = []
    for poly in me.polygons:
        vs = list(poly.vertices)
        for s_ in side_w:
            ws = side_w[s_][vs]
            if ws.max() >= 0.5 and ws.min() <= 0.05 and BIND[vs, 2].mean() < hip_z:
                bad_f.append(poly.index)
                break
    print("CUT prop-skirt faces %d" % len(bad_f))
    if len(bad_f) > CUT_CAP:
        raise SystemExit("cut above cap %d - inspect before cutting" % CUT_CAP)
    if hair_cut:
        print("CUT hair-prop faces %d" % len(hair_cut))
        bad_f = sorted(set(bad_f) | set(hair_cut))
    E, L0 = cut_faces(bad_f)

after = stretch("after")
print("RESULT %s before %d after %d" % (src, before, after))

if do_export:
    arm.data.pose_position = "POSE"
    me.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)
    idle = next((a for a in bpy.data.actions if a.name == "Idle"),
                bpy.data.actions[0] if bpy.data.actions else None)
    if idle is not None:
        arm.animation_data.action = idle
    sc.frame_set(0)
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
