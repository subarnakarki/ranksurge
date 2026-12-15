#!/usr/bin/env python3
"""Author quadruped clips for the Meshy wolves (Rank Surge monster pipeline).

Why this exists (plans/2026-12-15-wolf-model-fix.md): Meshy rigged the two
wolves onto its 28-bone humanoid template and the packs shipped with Meshy's
humanoid *library* clips, which fold the quadruped body upright into a blob
the moment any clip plays. The meshes, the conforming skeletons and the skin
weights are all correct in rest pose — only the motion is wrong. Meshy's API
rigging offers no non-humanoid template, so the clips are authored here,
directly on each wolf's own skeleton.

How it works:
  1. MODE=measure: for each semantic driver (body pitch, head pitch, front
     leg swing, ...) the script rotates candidate bones about each local
     axis on the *evaluated* mesh and records which (bone, axis, sign) moves
     the target vertex-group centroid in the wanted world direction. Roles
     are measured, never assumed from bone names — the two wolves' skinning
     maps differ (boss-wolf has no Spine weights at all, and its RightHand
     group sits in the mane, so that driver is dropped there by a rest-pose
     sanity check). Results land in <tag>-drivers.json.
  2. MODE=a|b|walk|run: author the clip subset as actions on the rig and
     export one FBX per subset, using the Meshy take names merge_monster.py
     expects (CLIP_MAP keys). Feed the four files plus the original
     rigged.fbx into merge_monster.py as a normal pack.

Usage:
  blender -b --factory-startup -noaudio --python author_quadruped_clips.py -- \
      <rigged.fbx> <tag> <out_dir> <MODE> [PROFILE]

PROFILE is wolf (default), drake or wyrm (boss-drake): the drake and the
serpent wyrm have different bone roles from the wolves (measured per rig —
plans/2026-12-15-drake-quadruped-audit.md), so each profile carries its own
driver table and clip designs. The wolf profile is the original behaviour,
unchanged.

Clip design notes: 30 fps; bite impacts sit on the frames
MonsterModels.ImpactDelay already assumes (Attack f32, DoubleCombo first
hit f19, TripleCombo f23). Amplitudes are radians.
"""

import bpy
import json
import math
import os
import sys
from mathutils import Vector

D = math.radians

# ---------------------------------------------------------------- drivers --
# semantic driver -> (candidate bones in priority order, target vertex group,
#                     wanted world direction of the target centroid, sanity)
# sanity: optional predicate on the target group's REST centroid.
DOWN = Vector((0, 0, -1))
UP = Vector((0, 0, 1))
FWD = Vector((0, -1, 0))
FOLD = Vector((0, 0.35, 1)).normalized()  # paw lifts and tucks back

DRIVERS = {
    "body_pitch":  (["Hips"], "headfront", DOWN, None),          # + = nose down
    "front_pitch": (["Spine", "Spine01", "neck"], "headfront", DOWN, None),
    "head_pitch":  (["Head", "neck"], "headfront", DOWN, None),  # + = head down
    "snout":       (["headfront"], "headfront", UP, None),       # + = snout up / mouth open
    "swing_l":     (["LeftUpLeg"], "LeftToeBase", FWD, "front_foot"),
    "swing_r":     (["RightUpLeg"], "RightToeBase", FWD, "front_foot"),
    "fold_l":      (["LeftLeg"], "LeftFoot", FOLD, "front_foot"),
    "fold_r":      (["RightLeg"], "RightFoot", FOLD, "front_foot"),
    "hind_l":      (["LeftForeArm", "LeftArm"], "LeftHand", UP, "hind"),
    "hind_r":      (["RightForeArm", "RightArm"], "RightHand", UP, "hind"),
    "rear":        (["LeftArm", "RightArm"], "LeftHand", DOWN, "hind"),  # + = rear drops
}

SANITY = {
    # a front paw target sits near the ground in the front half of the body
    "front_foot": lambda c: c.z < 0.35 and c.y < 0.2,
    # a hind paw target sits in the rear half, below back height
    "hind": lambda c: c.y > 0.3 and c.z < 1.3,
}

MIN_STRENGTH = 0.05  # centroid metres moved per radian; below this the bone barely drives the target

# ------------------------------------------------------------- drake/wyrm --
# Profiles for plans/2026-12-15-drake-quadruped-audit.md. Same measure-first
# discipline: candidate bones in priority order, roles proven by centroid
# movement, sanity predicates on REST centroids. Layouts were mapped with
# skinning probes before these tables were written:
#   drake — UpLeg chains are the front legs; the RightLeg/RightFoot chain runs
#     under the body to the hind foot + tail base; the raised wing rides the
#     RightArm chain; the folded wing + tail ride the LeftArm/LeftHand chain.
#   wyrm (boss-drake) — a serpent: the Arm chains are real arms (+ wings via
#     the shoulders); the leg chains run down the tail coil (LeftToeBase group
#     is the tail tip section).
SIDE = Vector((1, 0, 0))  # + = target moves to the rig's left; sine tracks swing it both ways

DRIVERS_DRAKE = {
    "body_pitch":  (["Hips"], "headfront", DOWN, None),          # + = nose down
    "front_pitch": (["Spine", "Spine01", "neck"], "headfront", DOWN, None),
    "head_pitch":  (["Head", "neck"], "headfront", DOWN, None),  # + = head down
    "snout":       (["headfront"], "headfront", UP, None),       # + = snout up / mouth open
    "swing_l":     (["LeftUpLeg"], "LeftToeBase", FWD, "front_foot"),
    "swing_r":     (["RightUpLeg"], "RightToeBase", FWD, "front_foot"),
    "fold_l":      (["LeftLeg"], "LeftFoot", FOLD, "front_foot"),
    "fold_r":      (["RightFoot", "RightLeg"], "RightToeBase", FOLD, "front_foot"),
    "hind_l":      (["LeftHand", "LeftForeArm"], "LeftHand", UP, "hind_drake"),
    "hind_r":      (["RightFoot"], "RightFoot", UP, "hind_drake_r"),
    "rear":        (["RightLeg", "LeftHand"], "RightFoot", DOWN, "hind_drake_r"),  # + = rear drops
    "wing_r":      (["RightShoulder", "RightArm"], "RightHand", UP, None),  # + = raised wingtip up
    "wing_l":      (["LeftShoulder", "LeftArm"], "LeftHand", UP, None),
    "tail_sway":   (["LeftHand", "LeftForeArm"], "LeftHand", SIDE, "hind_drake"),
}

SANITY_DRAKE = dict(SANITY, **{
    # the tail + hind-left mass: rear half, below back height
    "hind_drake": lambda c: c.y > 0.3 and c.z < 1.0,
    # the hind-right foot + tail base: low, at or behind body centre
    "hind_drake_r": lambda c: c.y > -0.1 and c.z < 0.35,
})

DRIVERS_WYRM = {
    "body_pitch":  (["Hips"], "headfront", DOWN, None),          # + = torso leans in / head down
    "front_pitch": (["Spine", "Spine01", "neck"], "headfront", DOWN, None),
    "head_pitch":  (["Head", "neck"], "headfront", DOWN, None),
    "snout":       (["headfront"], "headfront", UP, None),
    "sway":        (["Spine", "Hips"], "headfront", SIDE, None),  # lateral bend; sine swings both ways
    "tail_sway":   (["LeftUpLeg", "LeftLeg"], "LeftToeBase", SIDE, None),
    "tail_lift":   (["LeftUpLeg", "LeftLeg"], "LeftToeBase", UP, None),
    "swipe_l":     (["LeftArm"], "LeftHand", FWD, None),
    "swipe_r":     (["RightArm"], "RightHand", FWD, None),
    "wing_l":      (["LeftShoulder", "LeftArm"], "LeftHand", UP, None),
    "wing_r":      (["RightShoulder", "RightArm"], "RightHand", UP, None),
}

PROFILES = {
    "wolf": (DRIVERS, SANITY),
    "drake": (DRIVERS_DRAKE, SANITY_DRAKE),
    "wyrm": (DRIVERS_WYRM, SANITY),
}


def import_rig(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'XYZ'
    return arm, mesh


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_euler = (0, 0, 0)
        pb.location = (0, 0, 0)
    bpy.context.view_layer.update()


def group_centroids(mesh):
    """Weighted centroid of every vertex group, evaluated (posed) mesh."""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    names = {g.index: g.name for g in mesh.vertex_groups}
    src = {v.index: [(names[g.group], g.weight) for g in v.groups] for v in mesh.data.vertices}
    acc = {}
    for v in ev.data.vertices:
        for name, w in src.get(v.index, ()):  # vertex order is preserved by evaluation
            c, tw = acc.get(name, (Vector((0, 0, 0)), 0.0))
            acc[name] = (c + v.co * w, tw + w)
    return {n: c / w for n, (c, w) in acc.items() if w > 0}


def whole_centroid(mesh):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    c = Vector((0, 0, 0))
    for v in ev.data.vertices:
        c += v.co
    return c / max(1, len(ev.data.vertices))


def measure(arm, mesh, out_json, drivers=None, sanity_map=None):
    drivers = DRIVERS if drivers is None else drivers
    sanity_map = SANITY if sanity_map is None else sanity_map
    reset_pose(arm)
    rest = group_centroids(mesh)
    rest_c = whole_centroid(mesh)
    # Hips location basis: world displacement per unit of each local component.
    hips = arm.pose.bones["Hips"]
    basis = []
    for i in range(3):
        reset_pose(arm)
        loc = [0, 0, 0]
        loc[i] = 0.1
        hips.location = loc
        bpy.context.view_layer.update()
        basis.append([round(v, 4) for v in (whole_centroid(mesh) - rest_c) / 0.1])
    reset_pose(arm)
    print('HIPS BASIS', basis)
    table = {}
    for key, (bones, target, want, sanity) in drivers.items():
        if target not in rest:
            table[key] = None
            print('DRIVER %-12s dropped: no vertex group %s' % (key, target))
            continue
        if sanity and not sanity_map[sanity](rest[target]):
            table[key] = None
            print('DRIVER %-12s dropped: %s centroid %s fails sanity %s' % (key, target, tuple(round(v, 2) for v in rest[target]), sanity))
            continue
        best = None
        for bone in bones:
            pb = arm.pose.bones.get(bone)
            if pb is None:
                continue
            for axis in range(3):
                for sign in (1, -1):
                    reset_pose(arm)
                    e = [0, 0, 0]
                    e[axis] = sign * 0.25
                    pb.rotation_euler = e
                    bpy.context.view_layer.update()
                    c = group_centroids(mesh)
                    if target not in c:
                        continue
                    score = (c[target] - rest[target]).dot(want) / 0.25
                    if best is None or score > best[3]:
                        best = (bone, axis, sign, score)
            if best and best[3] >= MIN_STRENGTH:
                break  # priority order: first candidate that drives it well enough wins
        reset_pose(arm)
        if best and best[3] >= MIN_STRENGTH:
            table[key] = {"bone": best[0], "axis": best[1], "sign": best[2], "strength": round(best[3], 3)}
            print('DRIVER %-12s -> %s axis %d sign %+d strength %.3f' % (key, best[0], best[1], best[2], best[3]))
        else:
            table[key] = None
            print('DRIVER %-12s dropped: best strength %s below %.2f' % (key, None if best is None else round(best[3], 3), MIN_STRENGTH))
    with open(out_json, 'w') as f:
        json.dump({"drivers": table, "hips_basis": basis}, f, indent=1)
    print('wrote', out_json)


# ----------------------------------------------------------------- posing --
class Rig:
    """Applies semantic driver values to the pose bones via the measured table."""

    def __init__(self, arm, table, hips_basis=None):
        self.arm = arm
        self.table = table
        # Hips location is keyed directly (bob / lunge / collapse).
        self.hips = arm.pose.bones["Hips"]
        # Pose-bone location is in the bone's local frame, which is rotated:
        # convert the world-space offsets the clips are designed in through
        # the measured basis (world displacement per unit local component).
        self.hips_inv = None
        if hips_basis:
            from mathutils import Matrix
            m = Matrix((Vector(hips_basis[0]), Vector(hips_basis[1]), Vector(hips_basis[2]))).transposed()
            self.hips_inv = m.inverted()

    def to_local(self, world):
        if self.hips_inv is None:
            return world
        v = self.hips_inv @ Vector(world)
        return (v.x, v.y, v.z)

    def apply(self, vals, hips_loc=(0, 0, 0)):
        for pb in self.arm.pose.bones:
            pb.rotation_euler = (0, 0, 0)
            pb.location = (0, 0, 0)
        for key, v in vals.items():
            if v == 0:
                continue
            d = self.table.get(key)
            if not d:
                continue
            pb = self.arm.pose.bones[d["bone"]]
            e = list(pb.rotation_euler)
            e[d["axis"]] += d["sign"] * v
            pb.rotation_euler = e
        self.hips.location = self.to_local(hips_loc)


def smooth(a, b, x):
    """Smoothstep between keyframe values a->b at fraction x."""
    x = max(0.0, min(1.0, x))
    s = x * x * (3 - 2 * x)
    return a + (b - a) * s


class Track:
    """Piecewise-smoothstep value track over frames."""

    def __init__(self, keys):
        self.keys = sorted(keys)

    def at(self, f):
        ks = self.keys
        if f <= ks[0][0]:
            return ks[0][1]
        for (f0, v0), (f1, v1) in zip(ks, ks[1:]):
            if f <= f1:
                return smooth(v0, v1, (f - f0) / max(1, f1 - f0))
        return ks[-1][1]


def sine_track(frames, amp, cycles=1.0, phase=0.0, fn=math.sin):
    return Track([(f, amp * fn(2 * math.pi * cycles * (f - 1) / max(1, frames - 1) + phase))
                  for f in range(1, frames + 1, 4)] + [(frames, amp * fn(phase))])


def bump_track(frames, f0, f1, peak):
    """0 everywhere except a smooth bump peaking between f0..f1."""
    mid = (f0 + f1) / 2
    return Track([(1, 0), (f0, 0), (mid, peak), (f1, 0), (frames, 0)])


def add_action(arm, rig, name, frames, pose_fn, step=2):
    """pose_fn(f) -> (driver dict, hips_loc). Samples and keys every driver bone."""
    act = bpy.data.actions.new(name)
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = act
    driven = set()
    for d in rig.table.values():
        if d:
            driven.add(d["bone"])
    for f in range(1, frames + 1, step):
        vals, loc = pose_fn(f)
        rig.apply(vals, loc)
        for bone in driven:
            arm.pose.bones[bone].keyframe_insert("rotation_euler", frame=f)
        rig.hips.keyframe_insert("location", frame=f)
    if (frames - 1) % step != 0:  # always key the final frame
        vals, loc = pose_fn(frames)
        rig.apply(vals, loc)
        for bone in driven:
            arm.pose.bones[bone].keyframe_insert("rotation_euler", frame=frames)
        rig.hips.keyframe_insert("location", frame=frames)
    for fc in act.fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
    return act


def const(v):
    return Track([(1, v), (9999, v)])


def combine(*tracks):
    return Track([(f, sum(t.at(f) for t in tracks)) for f in range(1, 400, 2)])


# ------------------------------------------------------------------ clips --
def build_clips(arm, table, hips_basis=None):
    rig = Rig(arm, table, hips_basis)
    A = {}  # action name -> (frames, pose_fn)

    def P(drivers=None, hips=(0, 0, 0)):
        drivers = drivers or {}
        return lambda f: ({k: (v.at(f) if isinstance(v, Track) else v) for k, v in drivers.items()},
                          (hips[0].at(f) if isinstance(hips[0], Track) else hips[0],
                           hips[1].at(f) if isinstance(hips[1], Track) else hips[1],
                           hips[2].at(f) if isinstance(hips[2], Track) else hips[2]))

    # --- idles -------------------------------------------------------------
    A["Idle"] = (121, P({
        "front_pitch": sine_track(121, 0.022),
        "head_pitch": sine_track(121, -0.016),
        "rear": sine_track(121, 0.014, phase=1.3),
    }, hips=(0, 0, sine_track(121, 0.005))))
    A["Idle_02"] = (57, P({
        "front_pitch": sine_track(57, 0.02),
        "head_pitch": sine_track(57, 0.05),
        "rear": sine_track(57, 0.012, phase=0.7),
    }, hips=(0, 0, sine_track(57, 0.004))))
    sniff = bump_track(129, 52, 84, 0.17)
    A["Idle_03"] = (129, P({
        "front_pitch": combine(sine_track(129, 0.02, cycles=2), bump_track(129, 52, 84, 0.05)),
        "head_pitch": combine(sine_track(129, -0.014, cycles=2), sniff),
        "snout": bump_track(129, 58, 78, -0.10),
    }, hips=(0, 0, sine_track(129, 0.005, cycles=2))))
    scrape = bump_track(51, 28, 46, 0.32)
    A["Combat_Stance"] = (51, P({
        "body_pitch": const(0.035),
        "head_pitch": combine(const(0.10), sine_track(51, 0.014, cycles=2)),
        "snout": const(0.12),
        "fold_l": scrape,
        "swing_l": bump_track(51, 28, 46, -0.18),
    }, hips=(0, 0, const(-0.028))))

    # --- gait ---------------------------------------------------------------
    def gait(frames, swing_amp, fold_amp, hind_amp, bob, pitch_amp, cycles=1.0):
        ph = lambda f, off: 2 * math.pi * cycles * (f - 1) / max(1, frames - 1) + off
        def fn(f):
            vals = {
                "swing_l": swing_amp * math.sin(ph(f, 0)),
                "swing_r": swing_amp * math.sin(ph(f, math.pi)),
                "fold_l": fold_amp * max(0.0, math.sin(ph(f, -0.9))),
                "fold_r": fold_amp * max(0.0, math.sin(ph(f, math.pi - 0.9))),
                "hind_l": hind_amp * max(0.0, math.sin(ph(f, math.pi - 0.7))),
                "hind_r": hind_amp * max(0.0, math.sin(ph(f, -0.7))),
                "body_pitch": pitch_amp * math.sin(ph(f, 0.4)),
                "head_pitch": -pitch_amp * 0.7 * math.sin(ph(f, 0.4)),
            }
            return vals, (0, 0, bob * math.sin(ph(f, 0) * 2))
        return fn
    A["Walking"] = (32, gait(32, 0.30, 0.35, 0.30, 0.010, 0.020))
    A["Running"] = (20, gait(20, 0.50, 0.45, 0.42, 0.026, 0.065))

    # --- attacks --------------------------------------------------------------
    def bite(frames, strikes, lunge=0.30, bite_amp=0.38):
        """strikes: list of impact frames. Windup before each, snap at impact."""
        def fn(f):
            head = Track([(1, 0)])
            y = Track([(1, 0)])
            snout = Track([(1, 0)])
            for imp in strikes:
                head = combine(head, bump_track(frames, imp - 17, imp + 9, bite_amp),
                               bump_track(frames, imp - 24, imp - 12, -0.13))
                y = combine(y, bump_track(frames, imp - 15, imp + 13, -lunge))
                snout = combine(snout, bump_track(frames, imp - 3, imp + 7, 0.26))
            return ({"head_pitch": head.at(f), "snout": snout.at(f),
                     "body_pitch": 0.05 * (head.at(f) / max(bite_amp, 1e-6)),
                     "swing_l": 0.30 * (head.at(f) / max(bite_amp, 1e-6)),
                     "swing_r": 0.30 * (head.at(f) / max(bite_amp, 1e-6))},
                    (0, y.at(f), -0.03 * (head.at(f) / max(bite_amp, 1e-6))))
        return fn
    A["Attack"] = (85, bite(85, [32]))
    A["Double_Combo_Attack"] = (86, bite(86, [19, 58], lunge=0.26, bite_amp=0.36))
    # Triple: two bites, then a leaping finisher.
    base_triple = bite(131, [23, 52], lunge=0.27, bite_amp=0.37)
    def triple(f):
        vals, loc = base_triple(f)
        leap = bump_track(131, 66, 96, 1.0)
        vals["head_pitch"] += 0.14 * leap.at(f)
        vals["fold_l"] = 0.5 * leap.at(f)
        vals["fold_r"] = 0.5 * leap.at(f)
        vals["hind_l"] = 0.4 * leap.at(f)
        vals["hind_r"] = 0.4 * leap.at(f)
        return vals, (loc[0], loc[1] - 0.16 * leap.at(f), loc[2] + 0.085 * leap.at(f))
    A["Triple_Combo_Attack"] = (131, triple)

    # --- reactions ------------------------------------------------------------
    A["Hit_Reaction"] = (50, P({
        "head_pitch": combine(bump_track(50, 2, 20, -0.24), sine_track(50, 0.02, cycles=5)),
        "body_pitch": bump_track(50, 2, 22, -0.05),
    }, hips=(0, bump_track(50, 2, 24, 0.15), bump_track(50, 2, 24, 0.02))))
    fold_all = lambda pk: None
    A["Dead"] = (90, P({
        "fold_l": Track([(1, 0), (22, 0.62), (90, 0.62)]),
        "fold_r": Track([(1, 0), (24, 0.62), (90, 0.62)]),
        "swing_l": Track([(1, 0), (26, 0.45), (90, 0.45)]),
        "swing_r": Track([(1, 0), (28, 0.45), (90, 0.45)]),
        "hind_l": Track([(1, 0), (26, 0.55), (90, 0.55)]),
        "hind_r": Track([(1, 0), (28, 0.55), (90, 0.55)]),
        "head_pitch": Track([(1, 0), (30, 0.30), (90, 0.30)]),
        "body_pitch": Track([(1, 0), (30, 0.05), (90, 0.05)]),
    }, hips=(0, Track([(1, 0), (32, 0.03), (90, 0.03)]),
             Track([(1, 0), (32, -0.24), (44, -0.22), (90, -0.22)]))))
    A["victory"] = (150, P({
        "head_pitch": combine(bump_track(150, 8, 140, -0.30), sine_track(150, 0.012, cycles=3)),
        "snout": bump_track(150, 8, 140, -0.10),
        "front_pitch": bump_track(150, 8, 140, -0.05),
        "fold_l": bump_track(150, 18, 44, 0.3),
    }))
    A["Skill_01"] = (33, P({  # paw swipe
        "swing_l": Track([(1, 0), (8, -0.30), (16, 0.65), (33, 0)]),
        "fold_l": Track([(1, 0), (8, 0.5), (16, 0.1), (33, 0)]),
        "head_pitch": bump_track(33, 8, 22, 0.16),
    }))
    A["Skill_02"] = (40, bite(40, [22], lunge=0.30, bite_amp=0.42))  # short pounce-bite
    A["Regular_Jump"] = (57, P({
        "fold_l": bump_track(57, 10, 40, 0.5),
        "fold_r": bump_track(57, 10, 40, 0.5),
        "hind_l": bump_track(57, 10, 40, 0.4),
        "hind_r": bump_track(57, 10, 40, 0.4),
        "body_pitch": bump_track(57, 12, 38, -0.06),
    }, hips=(0, 0, Track([(1, 0), (12, -0.06), (24, 0.16), (38, 0.0), (46, -0.03), (57, 0)]))))
    return A


def P_(drivers=None, hips=(0, 0, 0)):
    """pose_fn factory for the drake/wyrm builders (module-level twin of the
    wolf builder's nested P): values may be scalars or Tracks; hips is a
    (x, y, z) tuple of scalars or Tracks in WORLD offsets."""
    drivers = drivers or {}

    def val(v, f):
        return v.at(f) if isinstance(v, Track) else v

    return lambda f: ({k: val(v, f) for k, v in drivers.items()},
                      (val(hips[0], f), val(hips[1], f), val(hips[2], f)))


def bite_drake(frames, strikes, lunge=0.28, bite_amp=0.36, swipe_key=None):
    """Drake bites on the given impact frames: windup, head snap, snout flare,
    front legs brace, raised wing flares, hips lunge. With swipe_key, the LAST
    strike is a claw rake on that driver instead of a bite."""
    def fn(f):
        head = Track([(1, 0)])
        y = Track([(1, 0)])
        snout = Track([(1, 0)])
        swipe = Track([(1, 0)])
        for i, imp in enumerate(strikes):
            if swipe_key and i == len(strikes) - 1:
                swipe = combine(swipe, bump_track(frames, imp - 13, imp + 9, 0.60),
                                bump_track(frames, imp - 19, imp - 9, -0.28))
                head = combine(head, bump_track(frames, imp - 13, imp + 9, bite_amp * 0.45))
                y = combine(y, bump_track(frames, imp - 11, imp + 11, -lunge * 0.7))
            else:
                head = combine(head, bump_track(frames, imp - 17, imp + 9, bite_amp),
                               bump_track(frames, imp - 24, imp - 12, -0.13))
                y = combine(y, bump_track(frames, imp - 15, imp + 13, -lunge))
                snout = combine(snout, bump_track(frames, imp - 3, imp + 7, 0.26))
        h = head.at(f) / bite_amp
        vals = {"head_pitch": head.at(f), "snout": snout.at(f),
                "body_pitch": 0.05 * h, "swing_l": 0.26 * h, "swing_r": 0.26 * h,
                "wing_r": 0.20 * max(0.0, h)}
        if swipe_key:
            vals[swipe_key] = swipe.at(f)
            vals["fold_l"] = 0.35 * max(0.0, swipe.at(f) / 0.60)
        return vals, (0, y.at(f), -0.03 * h)
    return fn


def build_clips_drake(arm, table, hips_basis=None):
    rig = Rig(arm, table, hips_basis)
    A = {}
    P = P_

    # --- idles -------------------------------------------------------------
    A["Idle"] = (121, P({
        "front_pitch": sine_track(121, 0.020),
        "head_pitch": sine_track(121, -0.014),
        "wing_r": sine_track(121, 0.030, phase=0.6),
        "tail_sway": sine_track(121, 0.055),
        "hind_l": sine_track(121, 0.010, phase=1.1),
    }, hips=(0, 0, sine_track(121, 0.004))))
    A["Idle_02"] = (57, P({
        "front_pitch": sine_track(57, 0.018),
        "head_pitch": sine_track(57, 0.045),
        "tail_sway": sine_track(57, 0.05),
    }, hips=(0, 0, sine_track(57, 0.004))))
    A["Idle_03"] = (129, P({  # sniff the ground, then scrape a claw
        "front_pitch": combine(sine_track(129, 0.018, cycles=2), bump_track(129, 52, 84, 0.05)),
        "head_pitch": combine(sine_track(129, -0.012, cycles=2), bump_track(129, 52, 84, 0.16)),
        "snout": bump_track(129, 58, 78, -0.10),
        "fold_l": bump_track(129, 96, 118, 0.30),
        "swing_l": bump_track(129, 96, 118, -0.16),
        "tail_sway": sine_track(129, 0.05, cycles=2),
    }, hips=(0, 0, sine_track(129, 0.004, cycles=2))))
    A["Combat_Stance"] = (51, P({
        "body_pitch": const(0.035),
        "head_pitch": combine(const(0.10), sine_track(51, 0.013, cycles=2)),
        "snout": const(0.12),
        "wing_r": const(0.14),  # threat display: raised wing lifts a touch
        "tail_sway": sine_track(51, 0.04, cycles=2),
    }, hips=(0, 0, const(-0.026))))

    # --- gait ---------------------------------------------------------------
    def gait(frames, swing_amp, fold_amp, hind_amp, bob, pitch_amp, cycles=1.0):
        ph = lambda f, off: 2 * math.pi * cycles * (f - 1) / max(1, frames - 1) + off

        def fn(f):
            vals = {
                "swing_l": swing_amp * math.sin(ph(f, 0)),
                "swing_r": swing_amp * math.sin(ph(f, math.pi)),
                "fold_l": fold_amp * max(0.0, math.sin(ph(f, -0.9))),
                "fold_r": fold_amp * max(0.0, math.sin(ph(f, math.pi - 0.9))),
                "hind_l": hind_amp * max(0.0, math.sin(ph(f, math.pi - 0.7))),
                # hind_r measured below threshold on this rig (the RightFoot
                # group is the foot itself); the right-hind push rides `rear`
                # inverted instead (rear + drops the rear end, - lifts it).
                "rear": -hind_amp * max(0.0, math.sin(ph(f, -0.7))),
                "body_pitch": pitch_amp * math.sin(ph(f, 0.4)),
                "head_pitch": -pitch_amp * 0.7 * math.sin(ph(f, 0.4)),
                "tail_sway": 0.07 * math.sin(ph(f, 0.9)),
            }
            return vals, (0, 0, bob * math.sin(ph(f, 0) * 2))
        return fn
    A["Walking"] = (32, gait(32, 0.26, 0.32, 0.24, 0.009, 0.018))
    run = gait(20, 0.44, 0.40, 0.36, 0.022, 0.055)

    def run_fn(f):
        vals, loc = run(f)
        vals["wing_r"] = 0.16  # half-spread at the charge
        vals["wing_l"] = 0.06
        return vals, loc
    A["Running"] = (20, run_fn)

    # --- attacks --------------------------------------------------------------
    A["Attack"] = (85, bite_drake(85, [32]))
    A["Double_Combo_Attack"] = (86, bite_drake(86, [19, 58], swipe_key="swing_l"))
    base_triple = bite_drake(131, [23, 52])

    def triple(f):
        vals, loc = base_triple(f)
        leap = bump_track(131, 66, 98, 1.0)  # leaping finisher, wings flare
        vals["head_pitch"] += 0.13 * leap.at(f)
        vals["fold_l"] = 0.45 * leap.at(f)
        vals["fold_r"] = 0.45 * leap.at(f)
        vals["hind_l"] = 0.35 * leap.at(f)
        vals["rear"] = -0.30 * leap.at(f)  # hind_r dropped in measure; rear inverted
        vals["wing_r"] = 0.38 * leap.at(f)
        vals["wing_l"] = 0.15 * leap.at(f)
        return vals, (loc[0], loc[1] - 0.14 * leap.at(f), loc[2] + 0.07 * leap.at(f))
    A["Triple_Combo_Attack"] = (131, triple)

    # --- reactions ------------------------------------------------------------
    A["Hit_Reaction"] = (50, P({
        "head_pitch": combine(bump_track(50, 2, 20, -0.24), sine_track(50, 0.02, cycles=5)),
        "body_pitch": bump_track(50, 2, 22, -0.05),
        "wing_r": bump_track(50, 2, 20, 0.18),
    }, hips=(0, bump_track(50, 2, 24, 0.15), bump_track(50, 2, 24, 0.02))))
    A["Dead"] = (90, P({
        "fold_l": Track([(1, 0), (22, 0.60), (90, 0.60)]),
        "fold_r": Track([(1, 0), (24, 0.40), (90, 0.40)]),  # RightFoot bone: keep the twist modest
        "swing_l": Track([(1, 0), (26, 0.42), (90, 0.42)]),
        "swing_r": Track([(1, 0), (28, 0.42), (90, 0.42)]),
        "hind_l": Track([(1, 0), (26, 0.50), (90, 0.50)]),
        "rear": Track([(1, 0), (30, 0.22), (90, 0.22)]),  # hindquarters sag (hind_r dropped)
        "head_pitch": Track([(1, 0), (30, 0.30), (90, 0.30)]),
        "body_pitch": Track([(1, 0), (30, 0.05), (90, 0.05)]),
        "wing_r": Track([(1, 0), (34, -0.30), (90, -0.30)]),  # raised wing droops
        "tail_sway": Track([(1, 0), (40, 0.10), (90, 0.10)]),
    }, hips=(0, Track([(1, 0), (32, 0.03), (90, 0.03)]),
             Track([(1, 0), (32, -0.46), (44, -0.44), (90, -0.44)]))))
    A["victory"] = (257, P({  # long roar: head up, wings spread, one stomp
        "head_pitch": combine(bump_track(257, 10, 240, -0.30), sine_track(257, 0.012, cycles=3)),
        "snout": bump_track(257, 10, 240, 0.14),
        "front_pitch": bump_track(257, 10, 240, -0.06),
        "wing_r": bump_track(257, 14, 246, 0.38),
        "wing_l": bump_track(257, 14, 246, 0.16),
        "fold_l": bump_track(257, 20, 52, 0.30),
        "tail_sway": sine_track(257, 0.06, cycles=3),
    }))
    A["Skill_01"] = (33, P({  # claw rake
        "swing_l": Track([(1, 0), (8, -0.30), (16, 0.65), (33, 0)]),
        "fold_l": Track([(1, 0), (8, 0.5), (16, 0.1), (33, 0)]),
        "head_pitch": bump_track(33, 8, 22, 0.16),
        "wing_r": bump_track(33, 8, 24, 0.15),
    }))
    A["Skill_02"] = (40, P({  # starfire breath: rear back, blast forward
        "head_pitch": Track([(1, 0), (10, -0.22), (20, 0.26), (32, 0.10), (40, 0)]),
        "snout": Track([(1, 0), (12, 0.05), (22, 0.34), (34, 0.12), (40, 0)]),
        "body_pitch": Track([(1, 0), (10, -0.04), (20, 0.07), (40, 0)]),
        "wing_r": Track([(1, 0), (12, 0.20), (26, 0.30), (40, 0.05)]),
    }, hips=(0, Track([(1, 0), (20, -0.08), (40, 0)]), 0)))
    A["Regular_Jump"] = (57, P({
        "fold_l": bump_track(57, 10, 40, 0.5),
        "fold_r": bump_track(57, 10, 40, 0.5),
        "hind_l": bump_track(57, 10, 40, 0.4),
        "rear": bump_track(57, 10, 40, -0.30),  # hind_r dropped in measure; rear inverted
        "body_pitch": bump_track(57, 12, 38, -0.06),
        "wing_r": bump_track(57, 10, 40, 0.30),
    }, hips=(0, 0, Track([(1, 0), (12, -0.06), (24, 0.15), (38, 0.0), (46, -0.03), (57, 0)]))))
    return A


def build_clips_wyrm(arm, table, hips_basis=None):
    rig = Rig(arm, table, hips_basis)
    A = {}
    P = P_

    def bite(frames, strikes, lunge=0.26, bite_amp=0.36):
        def fn(f):
            head = Track([(1, 0)])
            y = Track([(1, 0)])
            snout = Track([(1, 0)])
            for imp in strikes:
                head = combine(head, bump_track(frames, imp - 17, imp + 9, bite_amp),
                               bump_track(frames, imp - 24, imp - 12, -0.14))
                y = combine(y, bump_track(frames, imp - 15, imp + 13, -lunge))
                snout = combine(snout, bump_track(frames, imp - 3, imp + 7, 0.26))
            h = head.at(f) / bite_amp
            return ({"head_pitch": head.at(f), "snout": snout.at(f),
                     "body_pitch": 0.06 * h, "front_pitch": 0.05 * h,
                     "tail_lift": 0.10 * h},
                    (0, y.at(f), -0.02 * h))
        return fn

    # --- idles: slow sway, the wave travelling down the coil -----------------
    A["Idle"] = (121, P({
        "sway": sine_track(121, 0.045),
        "front_pitch": sine_track(121, 0.016),
        "head_pitch": sine_track(121, -0.012, phase=0.8),
        "tail_sway": sine_track(121, 0.06, phase=1.4),
        "tail_lift": sine_track(121, 0.02, phase=0.4),
    }, hips=(0, 0, sine_track(121, 0.004))))
    A["Idle_02"] = (57, P({
        "sway": sine_track(57, 0.07),
        "head_pitch": sine_track(57, 0.04),
        "tail_sway": sine_track(57, 0.06, phase=1.0),
    }, hips=(0, 0, sine_track(57, 0.003))))
    A["Idle_03"] = (129, P({  # the coil shifts, tail tip rises and probes
        "sway": sine_track(129, 0.05, cycles=2),
        "tail_sway": sine_track(129, 0.07, cycles=2, phase=1.2),
        "tail_lift": bump_track(129, 55, 88, 0.16),
        "head_pitch": combine(sine_track(129, -0.012, cycles=2), bump_track(129, 55, 88, 0.10)),
        "snout": bump_track(129, 60, 80, -0.08),
    }, hips=(0, 0, sine_track(129, 0.004, cycles=2))))
    A["Combat_Stance"] = (51, P({
        "body_pitch": const(0.045),
        "head_pitch": combine(const(0.09), sine_track(51, 0.012, cycles=2)),
        "snout": const(0.10),
        "tail_lift": const(0.17),  # tail tip cocked like a scorpion's
        "wing_l": const(0.07),
        "wing_r": const(0.07),
        "sway": sine_track(51, 0.02, cycles=2),
    }, hips=(0, 0, const(-0.015))))

    # --- slither --------------------------------------------------------------
    def slither(frames, sway_amp, tail_amp, bob, cycles=1.0):
        ph = lambda f, off: 2 * math.pi * cycles * (f - 1) / max(1, frames - 1) + off

        def fn(f):
            vals = {
                "sway": sway_amp * math.sin(ph(f, 0)),
                "tail_sway": tail_amp * math.sin(ph(f, 1.1)),
                "front_pitch": 0.02 * math.sin(ph(f, 0.5)),
                "head_pitch": -0.02 * math.sin(ph(f, 0.5)),
                "tail_lift": 0.03 + 0.02 * math.sin(ph(f, 2.0)),
            }
            return vals, (0, 0, bob * math.sin(ph(f, 0) * 2))
        return fn
    A["Walking"] = (32, slither(32, 0.085, 0.11, 0.007))
    A["Running"] = (20, slither(20, 0.13, 0.17, 0.013))

    # --- attacks --------------------------------------------------------------
    A["Attack"] = (85, bite(85, [32], lunge=0.30))
    dbl = bite(86, [19], lunge=0.24)

    def double(f):
        vals, loc = dbl(f)
        sw = combine(bump_track(86, 45, 67, 0.55), bump_track(86, 38, 48, -0.22))
        s = max(0.0, sw.at(f) / 0.55)
        vals["swipe_l"] = sw.at(f)
        vals["sway"] = 0.10 * s
        vals["head_pitch"] += 0.14 * s
        return vals, loc
    A["Double_Combo_Attack"] = (86, double)
    tri = bite(131, [23, 52], lunge=0.25)

    def triple(f):
        vals, loc = tri(f)
        lash = bump_track(131, 70, 100, 1.0)  # tail-lash finisher
        vals["tail_sway"] = 0.30 * lash.at(f)
        vals["tail_lift"] = 0.22 * lash.at(f)
        vals["head_pitch"] += 0.16 * lash.at(f)
        vals["snout"] += 0.20 * lash.at(f)
        return vals, (loc[0], loc[1] - 0.10 * lash.at(f), loc[2])
    A["Triple_Combo_Attack"] = (131, triple)

    # --- reactions ------------------------------------------------------------
    A["Hit_Reaction"] = (50, P({
        "head_pitch": combine(bump_track(50, 2, 20, -0.24), sine_track(50, 0.018, cycles=5)),
        "body_pitch": bump_track(50, 2, 22, -0.06),
        "sway": bump_track(50, 2, 22, 0.10),
    }, hips=(0, bump_track(50, 2, 24, 0.13), bump_track(50, 2, 24, 0.015))))
    A["Dead"] = (90, P({  # the torso slumps onto its own coil, wings droop
        "body_pitch": Track([(1, 0), (34, 0.22), (90, 0.22)]),
        "head_pitch": Track([(1, 0), (38, 0.34), (90, 0.34)]),
        "front_pitch": Track([(1, 0), (36, 0.15), (90, 0.15)]),
        "wing_l": Track([(1, 0), (40, -0.25), (90, -0.25)]),
        "wing_r": Track([(1, 0), (40, -0.25), (90, -0.25)]),
        "tail_sway": Track([(1, 0), (48, 0.12), (90, 0.12)]),
        "swipe_l": Track([(1, 0), (42, 0.20), (90, 0.20)]),
        "swipe_r": Track([(1, 0), (42, 0.20), (90, 0.20)]),
    }, hips=(0, Track([(1, 0), (36, 0.04), (90, 0.04)]),
             Track([(1, 0), (38, -0.52), (52, -0.50), (90, -0.50)]))))
    A["victory"] = (257, P({  # rears tall under the eclipse, wings spread
        "body_pitch": bump_track(257, 12, 244, -0.10),
        "head_pitch": combine(bump_track(257, 12, 244, -0.24), sine_track(257, 0.012, cycles=3)),
        "snout": bump_track(257, 12, 244, 0.13),
        "wing_l": combine(bump_track(257, 16, 246, 0.30), sine_track(257, 0.03, cycles=4)),
        "wing_r": combine(bump_track(257, 16, 246, 0.30), sine_track(257, 0.03, cycles=4, phase=0.5)),
        "swipe_l": bump_track(257, 16, 120, -0.30),  # one arm raised, then the other
        "swipe_r": bump_track(257, 130, 246, -0.30),
        "sway": sine_track(257, 0.03, cycles=3),
        "tail_sway": sine_track(257, 0.05, cycles=3, phase=1.2),
    }, hips=(0, 0, bump_track(257, 12, 244, 0.06))))
    A["Skill_01"] = (33, P({  # double claw rake
        "swipe_l": Track([(1, 0), (7, -0.28), (14, 0.60), (33, 0)]),
        "swipe_r": Track([(1, 0), (12, -0.28), (20, 0.60), (33, 0)]),
        "head_pitch": bump_track(33, 8, 24, 0.15),
        "sway": bump_track(33, 8, 24, 0.06),
    }))
    A["Skill_02"] = (40, P({  # eclipse breath: rear back, blast forward
        "head_pitch": Track([(1, 0), (10, -0.24), (20, 0.28), (32, 0.12), (40, 0)]),
        "snout": Track([(1, 0), (12, 0.05), (22, 0.36), (34, 0.14), (40, 0)]),
        "body_pitch": Track([(1, 0), (10, -0.05), (20, 0.08), (40, 0)]),
        "wing_l": Track([(1, 0), (12, 0.22), (28, 0.30), (40, 0.05)]),
        "wing_r": Track([(1, 0), (12, 0.22), (28, 0.30), (40, 0.05)]),
    }, hips=(0, Track([(1, 0), (20, -0.08), (40, 0)]), 0)))
    A["Regular_Jump"] = (57, P({  # coil-spring hop, wings flare
        "tail_lift": bump_track(57, 10, 40, 0.30),
        "body_pitch": bump_track(57, 12, 38, -0.07),
        "wing_l": bump_track(57, 10, 40, 0.30),
        "wing_r": bump_track(57, 10, 40, 0.30),
        "swipe_l": bump_track(57, 12, 38, 0.25),
        "swipe_r": bump_track(57, 12, 38, 0.25),
    }, hips=(0, 0, Track([(1, 0), (12, -0.07), (24, 0.17), (38, 0.0), (46, -0.03), (57, 0)]))))
    return A


BUILDERS = {"wolf": build_clips, "drake": build_clips_drake, "wyrm": build_clips_wyrm}


SETS = {
    "a": ["Idle", "Idle_02", "Idle_03", "Combat_Stance", "Attack",
          "Double_Combo_Attack", "Hit_Reaction", "Dead"],
    "b": ["Triple_Combo_Attack", "Skill_01", "Skill_02", "Regular_Jump", "victory"],
    "walk": ["Walking"],
    "run": ["Running"],
}
OUT_NAME = {"a": "clips-a.fbx", "b": "clips-b.fbx", "walk": "walking.fbx", "run": "running.fbx"}


def export(arm, mesh, path):
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=1.0,
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
    )


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    rigged, tag, out_dir, mode = argv[:4]
    profile = argv[4] if len(argv) > 4 else "wolf"
    drivers, sanity_map = PROFILES[profile]
    os.makedirs(out_dir, exist_ok=True)
    arm, mesh = import_rig(rigged)
    bpy.context.scene.render.fps = 30
    if mode == "measure":
        measure(arm, mesh, os.path.join(out_dir, tag + "-drivers.json"),
                drivers, sanity_map)
        return
    with open(os.path.join(out_dir, tag + "-drivers.json")) as f:
        data = json.load(f)
    table, basis = data["drivers"], data["hips_basis"]
    clips = BUILDERS[profile](arm, table, basis)
    keep = SETS[mode]
    rig = Rig(arm, table, basis)
    for name in keep:
        frames, fn = clips[name]
        add_action(arm, rig, name, frames, fn)
    # drop any actions the rig file itself carried
    for a in list(bpy.data.actions):
        if a.name not in keep:
            bpy.data.actions.remove(a)
    out = os.path.join(out_dir, OUT_NAME[mode])
    export(arm, mesh, out)
    print('exported', out, 'actions', keep)


if __name__ == "__main__":
    main()
