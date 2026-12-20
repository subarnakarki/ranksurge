#!/usr/bin/env python3
"""Limb-bleed repair: undo skin weights that tie hands to thighs (and back).

Written for plans/2026-12-17-hunter-deformity-sweep.md. Meshy's auto-rigger
binds in an A-pose where many hunters rest a hand on (or near) the thigh, so
it leaks weights across the contact:

  * thigh / pants vertices pick up Hand or ForeArm weight, so every swing of
    the arm pulls a long strip of trouser up off the leg (kai-e: a
    1,905-vert pants island 14% LeftHand-weighted; in CombatIdle a sheet of
    thigh hangs from the left fist);
  * hand / sleeve islands pick up UpLeg or Hips weight, so every step drags
    the forearm toward the hip and the wrist stretches into a ribbon (kai-e's
    right forearm islands carry 2-18% RightUpLeg).

The edit is weight-only plus, where hand and thigh were modelled as ONE
surface, removal of the few faces that bridge them:

  1. Arm islands: a connected island whose weight is >= 60% on one side's
     Arm/ForeArm/Hand/finger chain is a sleeve, hand or held prop. Its leg and
     Hips weights are dropped and the rest renormalised; a vertex left with
     no arm weight goes to the nearest bone of that arm chain.
  2. Small islands (under WHOLE_ISLAND verts, not torso-weighted) that carry
     both lower-arm and leg weight, such as a chain loop or strap, go whole to
     the side with more weight, so they never split.
  2b. Every other vertex with both lower-arm and leg/Hips weight is sorted by
     shape: its distance to the nearest arm bone over the arm's radius versus
     its distance to the nearest leg bone over the leg's radius, with an
     optional texture cue (skin counts as hand; dark cloth counts as leg once
     the vertex is away from the hand). Hand-side vertices drop leg weight;
     leg-side vertices move their arm weight to the nearest leg/Hips bone.
     Upper-arm, shoulder, spine and head weights are never touched.
  3. Bridges: after 1-2, a face with one vertex on the lower-arm side and
     another on the leg side cannot follow both, so it is deleted (it is the
     palm-to-thigh contact patch, hidden in the bind pose). Orphan vertices
     go with it. The count is printed and capped (BRIDGE_CAP) so a model
     where this would carve real geometry aborts instead.

Before/after it measures posed stretch over every clip (edges longer than 3x
their bind length and longer than 3% of body height, sampled at 8 points per
clip) so the effect is a number, not a guess.

Export follows facelevel_kai_remnants.py: bare clip names, materials/images
stripped, all actions baked, simplify 1.0, -Z/Y axes.

Usage:
  blender -b --factory-startup -noaudio --python repair_limb_bleed.py -- \
      <in.fbx> <out.fbx> [export] [tex=<base.jpg>] [cap=<n>] [hug=<x>] [nocut]
Without "export" it only reports (diagnosis mode). "nocut" skips step 3: the
weights are cleaned and no face is deleted.
"""

import re
import bpy  # noqa: I001 (bpy must load before bmesh)
import bmesh
import sys
from collections import Counter, defaultdict

import numpy as np

BRIDGE_CAP = 600
CRUMB = 60
GLOVE_HUG = 1.6
WHOLE_ISLAND = 1500
TORSO_MAX = 0.05

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
do_export = "export" in argv[2:]
tex = next((x.split("=", 1)[1] for x in argv[2:] if x.startswith("tex=")), None)
hug_arg = next((float(x.split("=", 1)[1]) for x in argv[2:] if x.startswith("hug=")), None)
cap_arg = next((int(x.split("=", 1)[1]) for x in argv[2:] if x.startswith("cap=")), None)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
# Take names. Meshy nests them ("Armature|Armature|...|CombatIdle") and Blender
# cuts any name at 63 characters on import, so a deep nest arrives as
# "...|CombatIdl". Read the full names from the source file itself and map each
# action back to its own; stop rather than export a cut name, because the game
# finds clips by name and a missing clip fails silently.
with open(src, "rb") as fh:
    full_takes = [m.decode("utf-8", "replace").rsplit("|", 1)[-1] for m in
                  re.findall(rb"([^\x00-\x1f]+?)\x00\x01AnimStack", fh.read())]
for a in bpy.data.actions:
    bare = a.name.rsplit("|", 1)[-1]
    if not full_takes and len(a.name) >= 63:
        raise SystemExit("ABORT take name %r may be cut on import" % a.name)
    if full_takes and bare not in full_takes:
        hits = [t for t in full_takes if t.startswith(bare)]
        if len(hits) != 1:
            raise SystemExit("ABORT take name %r cut on import and not matched (%s)"
                             % (a.name, hits))
        bare = hits[0]
    a.name = bare
mesh = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
arm = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"][0]
me = mesh.data
mw = mesh.matrix_world


def short(n):
    return n.split(":")[-1]


def side_of(n):
    s = short(n)
    return "L" if s.startswith("Left") else ("R" if s.startswith("Right") else None)


def is_leg(n):
    s = short(n)
    return any(s.endswith(k) for k in ("UpLeg", "Leg", "Foot", "ToeBase")) and side_of(n) is not None


def is_hips(n):
    return short(n) == "Hips"


def is_lower_arm(n):
    s = short(n)
    if side_of(n) is None:
        return False
    if s.endswith("ForeArm") or s.endswith("Hand"):
        return True
    return "Hand" in s and any(f in s for f in ("Thumb", "Index", "Middle", "Ring", "Pinky"))


def is_arm_chain(n):
    s = short(n)
    return side_of(n) is not None and (s.endswith("Arm") or is_lower_arm(n))


def seg_dist(p, a, b):
    ab = b - a
    d = ab.length_squared
    t = 0.0 if d == 0 else max(0.0, min(1.0, (p - a).dot(ab) / d))
    return (p - (a + ab * t)).length


SEG = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local)
       for b in arm.data.bones}


def nearest(p, names):
    names = [n for n in names if n in SEG]
    return min(names, key=lambda n: seg_dist(p, *SEG[n])) if names else None


# ---------------------------------------------------------------- stretch
def coords():
    dg = bpy.context.evaluated_depsgraph_get()
    e = mesh.evaluated_get(dg)
    m2 = e.to_mesh()
    c = np.empty(len(m2.vertices) * 3)
    m2.vertices.foreach_get("co", c)
    e.to_mesh_clear()
    return c.reshape(-1, 3)


def stretch_report(tag):
    ed = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", ed)
    ed = ed.reshape(-1, 2)
    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    c = coords()
    H = float(np.ptp(c[:, 2]))
    L0 = np.linalg.norm(c[ed[:, 0]] - c[ed[:, 1]], axis=1)
    arm.data.pose_position = "POSE"
    if arm.animation_data is None:
        arm.animation_data_create()
    sc = bpy.context.scene
    total = 0
    rows = []
    for act in bpy.data.actions:
        arm.animation_data.action = act
        f0, f1 = act.frame_range
        worst = 0
        for frac in (0.0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.9, 1.0):
            sc.frame_set(int(round(f0 + (f1 - f0) * frac)))
            x = coords()
            L = np.linalg.norm(x[ed[:, 0]] - x[ed[:, 1]], axis=1)
            r = np.where(L0 > 1e-4 * H, L / np.maximum(L0, 1e-9), 0)
            worst = max(worst, int(((r > 3) & (L > 0.03 * H)).sum()))
        rows.append("%s=%d" % (act.name, worst))
        total += worst
    print("STRETCH %s total %d | %s" % (tag, total, " ".join(rows)))
    return total


before = stretch_report("before")
arm.data.pose_position = "REST"
bpy.context.view_layer.update()

# ---------------------------------------------------------------- weights
gname = {g.index: g.name for g in mesh.vertex_groups}
bones = list(SEG)
LEGHIP = [n for n in bones if is_leg(n) or is_hips(n)]
ARMCH = {s: [n for n in bones if is_arm_chain(n) and side_of(n) == s] for s in "LR"}
LOWER = {s: [n for n in ARMCH[s] if is_lower_arm(n)] for s in "LR"}


def norm(w, p, fallback):
    """Renormalise to 1. If nothing is left (all weights zero), give the
    vertex wholly to the nearest fallback bone instead of dividing by zero."""
    w = {g: x for g, x in w.items() if x > 0.0}
    t = sum(w.values())
    if t <= 0.0:
        return {nearest(p, fallback): 1.0}
    return {g: x / t for g, x in w.items()}


def weights_of(v):
    return {gname[g.group]: g.weight for g in v.groups if g.group in gname}


n = len(me.vertices)
parent = list(range(n))


def find(x):
    while parent[x] != x:
        parent[x] = parent[parent[x]]
        x = parent[x]
    return x


for e in me.edges:
    a, b = find(e.vertices[0]), find(e.vertices[1])
    if a != b:
        parent[a] = b
islands = defaultdict(list)
for i in range(n):
    islands[find(i)].append(i)

W = [weights_of(v) for v in me.vertices]
P = [mw @ v.co for v in me.vertices]
new_w = {}
arm_island_verts = 0
for vs in islands.values():
    tot = Counter()
    for i in vs:
        for g, w in W[i].items():
            tot[g] += w
    s = sum(tot.values()) or 1.0
    torso = sum(x for g, x in tot.items()
                if short(g).startswith(("Spine", "Neck", "Head")) or is_hips(g)) / s
    for side in "LR":
        share = sum(tot[g] for g in ARMCH[side]) / s
        # A jacket whose sleeves dominate its weights still hangs from the
        # torso (Bao): only islands with almost no torso weight are limbs.
        if share >= 0.6 and torso < TORSO_MAX:
            for i in vs:
                w = dict(W[i])
                drop = {g: x for g, x in w.items() if is_leg(g) or is_hips(g)}
                if not drop:
                    continue
                for g in drop:
                    del w[g]
                if sum(x for g, x in w.items() if g in ARMCH[side]) <= 0.0:
                    tgt = nearest(P[i], ARMCH[side])
                    w[tgt] = w.get(tgt, 0.0) + sum(drop.values())
                new_w[i] = norm(w, P[i], ARMCH[side])
                arm_island_verts += 1
            break

in_arm_island = set()
for vs in islands.values():
    tot = Counter()
    for i in vs:
        for g, w in W[i].items():
            tot[g] += w
    s_ = sum(tot.values()) or 1.0
    torso_ = sum(x for g, x in tot.items()
                 if short(g).startswith(("Spine", "Neck", "Head")) or is_hips(g)) / s_
    if torso_ < TORSO_MAX and any(sum(tot[g] for g in ARMCH[sd]) / s_ >= 0.6 for sd in "LR"):
        in_arm_island.update(vs)

LEGB = [b for b in bones if is_leg(b) and short(b).endswith(("UpLeg", "Leg"))]


def radius(pred, segs):
    ds = []
    for i in range(0, n, 3):
        w = W[i]
        if not w:
            continue
        dom = max(w, key=w.get)
        if w[dom] > 0.9 and pred(dom):
            ds.append(seg_dist(P[i], *SEG[dom]))
    return float(np.median(ds)) if ds else 0.05


R_LEG = radius(lambda g: g in LEGB, None)
R_ARM = radius(lambda g: is_lower_arm(g), None)
print("RADII leg %.3f lower-arm %.3f" % (R_LEG, R_ARM))

# Optional colour cue (tex=<base.jpg>): where a hand rests on a same-coloured
# pocket or pouch, distance alone hands the pouch to the fist. Bare skin is a
# reliable "this is hand" signal and near-black cloth a reliable "this is
# trouser" one; anything else (chains, gloves, metal) falls back to distance.
vcol = {}
if tex:
    img = bpy.data.images.load(tex)
    iw, ih = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(ih, iw, img.channels)[:, :, :3]
    uvl = me.uv_layers.active.data
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            if vi not in vcol:
                u, v = uvl[li].uv
                x = min(iw - 1, max(0, int(u * iw)))
                y = min(ih - 1, max(0, int(v * ih)))
                vcol[vi] = px[y, x]


def colour_class(i):
    c = vcol.get(i)
    if c is None:
        return None
    r, g, b = float(c[0]), float(c[1]), float(c[2])
    hi, lo = max(r, g, b), min(r, g, b)
    lum = (r + g + b) / 3.0
    sat = (hi - lo) / max(hi, 1e-5)
    if r >= g >= b and r - b > 0.08 and lum > 0.28 and 0.12 < sat < 0.65:
        return "arm"
    if lum < 0.16:
        return "leg"
    return None

klass = {}
moved_to_leg = moved_to_arm = 0
# Small islands that hang between hand and thigh (a chain loop, a strap)
# are not split: the whole piece goes to whichever side carries more of its
# weight, so it moves rigidly instead of being cut into flying links.
whole = {}
for vs in islands.values():
    if len(vs) >= WHOLE_ISLAND or vs[0] in in_arm_island:
        continue
    a_w = sum(x for i in vs for g, x in W[i].items() if is_lower_arm(g))
    l_w = sum(x for i in vs for g, x in W[i].items() if is_leg(g) or is_hips(g))
    t_w = sum(x for i in vs for g, x in W[i].items() if short(g).startswith(("Spine", "Neck", "Head")))
    all_w = sum(x for i in vs for x in W[i].values()) or 1.0
    if a_w > 0 and l_w > 0 and t_w / all_w < TORSO_MAX:
        sides = Counter(side_of(g) for i in vs for g in W[i] if is_lower_arm(g))
        sd = sides.most_common(1)[0][0]
        for i in vs:
            whole[i] = ("arm", sd) if a_w >= l_w else ("leg", sd)
for i in range(n):
    if i in in_arm_island:
        continue
    if i in whole:
        c, sd = whole[i]
        w = dict(W[i])
        if not w:
            continue
        if c == "arm":
            w = {g: x for g, x in w.items() if not (is_leg(g) or is_hips(g))}
            if sum(x for g, x in w.items() if g in ARMCH[sd]) <= 0.0:
                w[nearest(P[i], ARMCH[sd])] = 1.0
        else:
            bleed = sum(x for g, x in w.items() if is_lower_arm(g))
            w = {g: x for g, x in w.items() if not is_lower_arm(g)}
            if bleed > 0 or not w:
                tgt = nearest(P[i], LEGHIP)
                w[tgt] = w.get(tgt, 0.0) + max(bleed, 1e-3)
        new_w[i] = norm(w, P[i], LEGHIP)
        klass[i] = "whole"
        continue
    w = dict(W[i])
    if not w:
        continue
    armw = {g: x for g, x in w.items() if is_lower_arm(g)}
    legw = {g: x for g, x in w.items() if is_leg(g) or is_hips(g)}
    cc = colour_class(i) if (armw and tex) else None
    if cc == "leg":
        # Dark is trouser only away from the hand itself: a black glove
        # hugs the hand bones (normalised distance ~1), a pouch the fist
        # rests on does not.
        sd = side_of(max(armw, key=armw.get))
        da = min(seg_dist(P[i], *SEG[g]) for g in LOWER[sd] if g in SEG) / R_ARM
        if da <= (hug_arg if hug_arg is not None else GLOVE_HUG):
            cc = None
    if armw and cc == "leg" and not legw:
        dl = min(seg_dist(P[i], *SEG[g]) for g in LEGB) / R_LEG
        if dl < 3.5:
            legw = {nearest(P[i], LEGHIP): 0.0}
    if not armw or not legw:
        if armw and max(w, key=w.get) in armw:
            klass[i] = "arm"
        elif legw and max(w, key=w.get) in legw:
            klass[i] = "leg"
        continue
    side = side_of(max(armw, key=armw.get))
    d_arm = min(seg_dist(P[i], *SEG[g]) for g in LOWER[side] if g in SEG) / R_ARM
    d_leg = min(seg_dist(P[i], *SEG[g]) for g in LEGB + [b for b in bones if is_hips(b)]) / R_LEG
    is_arm = (cc == "arm") if cc else d_arm < d_leg
    if is_arm:
        klass[i] = "arm"
        for g in [g for g in w if is_leg(g) or is_hips(g)]:
            del w[g]
        w = {g: x for g, x in w.items() if x > 0.0}
        if sum(x for g, x in w.items() if g in ARMCH[side]) <= 0.0:
            w[nearest(P[i], ARMCH[side])] = 1.0
        moved_to_arm += 1
    else:
        klass[i] = "leg"
        bleed = sum(armw.values())
        for g in armw:
            del w[g]
        tgt = nearest(P[i], LEGHIP)
        w[tgt] = w.get(tgt, 0.0) + bleed
        moved_to_leg += 1
    new_w[i] = norm(w, P[i], LEGHIP)

print("WEIGHTS arm-island verts %d, leg-side verts cleaned %d, hand-side verts cleaned %d"
      % (arm_island_verts, moved_to_leg, moved_to_arm))

for i, w in new_w.items():
    old = W[i]
    for g in set(old) | set(w):
        vg = mesh.vertex_groups.get(g)
        if vg is None:
            vg = mesh.vertex_groups.new(name=g)
        x = w.get(g, 0.0)
        if x <= 1e-6:
            if g in old:
                vg.remove([i])
        else:
            vg.add([i], x, "REPLACE")


def cls(i):
    if i in klass:
        return klass[i]
    w = new_w.get(i, W[i])
    if not w:
        return None
    dom = max(w, key=w.get)
    if is_lower_arm(dom):
        return "arm"
    if is_leg(dom) or is_hips(dom):
        return "leg"
    return None


bridges = [p.index for p in me.polygons
           if {"arm", "leg"} <= {cls(v) for v in p.vertices}]
print("BRIDGE faces %d" % len(bridges))
if cap_arg is not None:
    BRIDGE_CAP = cap_arg
if "nocut" in argv[2:]:
    # weight-only: leave the contact faces in place (they stretch a little
    # instead of leaving a hole; repair_rig_weights.py relax smooths after)
    bridges = []
if len(bridges) > BRIDGE_CAP:
    raise SystemExit("bridge count above cap %d - inspect before cutting" % BRIDGE_CAP)
if bridges:
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    lay = bm.verts.layers.int.new("orig_island")
    bm.verts.ensure_lookup_table()
    for i, bv in enumerate(bm.verts):
        bv[lay] = len(islands[find(i)])
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in bridges], context="FACES")
    orphans = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=orphans, context="VERTS")
    # The cut can leave crumbs: a few faces of pouch or cuff that end up
    # alone on the wrong side. A piece under CRUMB verts carved out of an
    # island of 200+ verts is removed rather than left flying with the hand.
    seen, crumbs = set(), []
    for bv in bm.verts:
        if bv in seen:
            continue
        comp, stack = [], [bv]
        seen.add(bv)
        while stack:
            x = stack.pop()
            comp.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen:
                    seen.add(y)
                    stack.append(y)
        if len(comp) < CRUMB and max(x[lay] for x in comp) >= 200:
            crumbs.extend(comp)
    print("CRUMB verts removed %d" % len(crumbs))
    bmesh.ops.delete(bm, geom=crumbs, context="VERTS")
    bm.verts.layers.int.remove(lay)
    bm.to_mesh(me)
    bm.free()
print("POST verts:", len(me.vertices), "polys:", len(me.polygons))

after = stretch_report("after")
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
    bpy.context.scene.frame_set(0)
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
