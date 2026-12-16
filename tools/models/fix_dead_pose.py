#!/usr/bin/env python3
"""Pose-edit limb floor penetration in single takes (Rank Surge model repair).

Written for plans/2026-12-15-qa-fix-all-deadpose.md, the follow-up to the
residuals pass (plans/2026-12-15-qa-fix-all-residuals.md §2a/2b/3b). That pass
ground-truthed the battle-coverage Dead flags at vertex level: neither corpse
sinks as a body (root lifts were correctly rejected); what remains is
single-limb penetration in the resting pose:

  odette Dead          RightFoot/RightToeBase-weighted verts spear to
                       -0.6338 (f88, persistent in the final frames) while
                       the corpse bulk rests at 0.1-0.4.
  kai-a Dead           LeftLeg/LeftUpLeg-blended shin verts reach -0.2919
                       (f75) and stay below floor to the final frame, while
                       the corpse bulk matches the doha reference corpse.
  doha ShieldPushLeft  the shield rim (LeftForeArm/LeftHand-weighted) plants
                       to -0.2219 during f22-31 while the body stays grounded
                       (judgment item: reduce the overshoot to -0.05..0 only
                       if the plant read survives).

Method: per frame in a feathered window, a greedy coordinate-ascent solver
finds the smallest local-axis rotation deltas on the named bones (applied on
top of the evaluated pose) that lift the target-bone-weighted verts
(weight >= 0.05) to the goal min z. Deltas are scaled by the window envelope
(smoothstep feather in / out) and keyframed into the take's existing
quaternion fcurves — no other take, bone, weight, or the bind pose is
touched. Two solver modes, chosen per pack in CONFIGS from measurement:
warm-start (odette, doha — each frame starts from the previous frame's
solution; cold solutions flipped axis family between frames there and any
smoothing cancelled them) and cold + rotation-vector box smoothing (kai-a —
its cold solutions stay in one axis family; warm-starting there ratcheted
the leg to 57/46 degrees by the final frames). kai-a carries an ankle
guard: a candidate step is rejected if it would raise the LeftFoot head
more than 0.30 in z or 0.35 in xy from its unedited position that frame,
so the shin is not fixed by flinging the foot into the air.

Export follows repair_silas_hem.py / strip_kai_remnants.py discipline:
actions renamed to bare clip names before export (a naive round trip gains
"Armature|" prefixes and breaks Unity clip lookup), armature in POSE
position at export (REST would bake the rest pose into every clip),
merge_hunter FBX settings, fps 30.

Keyframe-phase pitfall (found 2026-12-16, odette idle takes): the compose
step must read each bone's un-edited rotation from the action's FCURVES,
captured for ALL frames BEFORE any key is inserted. Two failure modes
stacked: (1) after the solve phase's direct pose-bone assignments, a pose
bone's evaluated rotation can lag its fcurve value; (2) some bones'
curves are SPARSE (odette's RightToeBase has no keys near the middle of
CombatIdle), so once keys are inserted at earlier frames, evaluating a
later frame interpolates through the inserted keys and the "original"
read is already contaminated (measured: toe read (0.717, ...) mid-loop vs
the pristine (0.989, ...); the exported take carried a ~90-degree toe
rotation while the densely-keyed foot keyed correctly). The keyframe
loop therefore precomputes orig from the curves up front and warns
(KEYWARN) if a keyed value differs from orig @ delta. The earlier
Dead/ShieldPushLeft exports were verified on the exported files
themselves, so they stand; any new use should re-verify the same way.

Packs whose shipped file carries the stored-pose normalization
(odette, doha: empty `Armature|BindPose` stack first) lose that stack in a
Blender round trip — re-run normalize_stored_pose.py on the output
(idempotent; it also re-patches the rest Lcl values). kai-a never carried
the stack and is NOT normalized here (out of scope; see residuals §3a note
for the kai-c analogue).

Usage:
  blender -b --factory-startup -noaudio --python fix_dead_pose.py -- \
      <in.fbx> <out.fbx> <odette|kaia|doha>
"""

import bpy
import json
import math
import sys
from mathutils import Quaternion, Vector

CONFIGS = {
    "odette": dict(
        take="Dead",
        bones=["mixamorig:RightFoot", "mixamorig:RightToeBase"],
        targets=["mixamorig:RightFoot", "mixamorig:RightToeBase"],
        window=(56, 90), feather_in=(56, 64), feather_out=None,
        goal=-0.01, guard=None, warm=True, smooth_passes=0,
    ),
    "kaia": dict(
        take="Dead",
        bones=["mixamorig:LeftUpLeg", "mixamorig:LeftLeg"],
        targets=["mixamorig:LeftUpLeg", "mixamorig:LeftLeg"],
        window=(43, 90), feather_in=(43, 51), feather_out=None,
        goal=-0.01,
        guard=("mixamorig:LeftFoot", 0.30, 0.35),
        warm=False, smooth_passes=2,
    ),
    "doha": dict(
        take="ShieldPushLeft",
        bones=["mixamorig:LeftArm", "mixamorig:LeftForeArm", "mixamorig:LeftHand"],
        targets=["mixamorig:LeftForeArm", "mixamorig:LeftHand"],
        window=(18, 35), feather_in=(18, 22), feather_out=(31, 35),
        goal=-0.02, guard=None, warm=True, smooth_passes=0,
    ),
    # qa-fix-all CI round (2026-12-16): odette's idle takes spear the same
    # RightToeBase-weighted feather-skirt mass through the floor constantly
    # (Idle -0.041, Idle1 -0.027, CombatIdle -0.092 measured on the shipped
    # file; her feet are grounded, the gate residual was -0.046 of height).
    # Looping takes: no feather (envelope 1.0) so the loop seam keeps the
    # correction; warm start keeps the deltas on one axis family.
    "odetteidle": dict(
        take="Idle",
        bones=["mixamorig:RightFoot", "mixamorig:RightToeBase",
               "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        targets=["mixamorig:RightFoot", "mixamorig:RightToeBase",
                 "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        window=(1, 121), feather_in=None, feather_out=None,
        goal=-0.005, guard=None, warm=True, smooth_passes=0,
    ),
    "odetteidle1": dict(
        take="Idle1",
        bones=["mixamorig:RightFoot", "mixamorig:RightToeBase",
               "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        targets=["mixamorig:RightFoot", "mixamorig:RightToeBase",
                 "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        window=(1, 57), feather_in=None, feather_out=None,
        goal=-0.005, guard=None, warm=True, smooth_passes=0,
    ),
    "odettecombatidle": dict(
        take="CombatIdle",
        bones=["mixamorig:RightFoot", "mixamorig:RightToeBase",
               "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        targets=["mixamorig:RightFoot", "mixamorig:RightToeBase",
                 "mixamorig:LeftFoot", "mixamorig:LeftToeBase"],
        window=(1, 51), feather_in=None, feather_out=None,
        goal=-0.005, guard=None, warm=True, smooth_passes=0,
    ),
}


def smoothstep(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3.0 - 2.0 * t)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    in_fbx, out_fbx, cfg_name = argv[0], argv[1], argv[2]
    cfg = CONFIGS[cfg_name]

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=in_fbx)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    act = next(a for a in bpy.data.actions
               if a.name.rsplit("|", 1)[-1] == cfg["take"])
    arm.animation_data.action = act
    scene = bpy.context.scene

    gn = {g.index: g.name for g in mesh.vertex_groups}
    target_groups = set(cfg["targets"])
    tidx = set()
    for v in mesh.data.vertices:
        for g in v.groups:
            if gn.get(g.group) in target_groups and g.weight >= 0.05:
                tidx.add(v.index)
                break

    def target_min():
        dg = bpy.context.evaluated_depsgraph_get()
        eo = mesh.evaluated_get(dg)
        em = eo.to_mesh()
        mw = eo.matrix_world
        mz = 1e9
        for v in em.vertices:
            if v.index in tidx:
                z = (mw @ v.co).z
                if z < mz:
                    mz = z
        eo.to_mesh_clear()
        return mz

    bones = cfg["bones"]
    f_lo, f_hi = cfg["window"]
    solved = {}   # frame -> {bone: Quaternion delta}
    report = {}
    # Warm start: each frame's solve starts from the previous frame's
    # solution. The pose is smooth in time, so the correction is too —
    # solving every frame cold lets the greedy axis choice flip between
    # frames, and any later smoothing then cancels opposing deltas
    # (measured: cold-solved + smoothed exports regressed to -0.12 on
    # odette/doha; warm-started deltas stay on one axis family).
    warm = {b: Quaternion((1, 0, 0, 0)) for b in bones}

    for f in range(f_lo, f_hi + 1):
        scene.frame_set(f)
        bpy.context.view_layer.update()
        orig = {b: arm.pose.bones[b].rotation_quaternion.copy() for b in bones}
        guard0 = None
        if cfg["guard"]:
            gb = cfg["guard"][0]
            guard0 = (arm.matrix_world @ arm.pose.bones[gb].head).copy()

        def set_bones(applied):
            for b in bones:
                arm.pose.bones[b].rotation_quaternion = orig[b] @ applied[b]
            bpy.context.view_layer.update()

        def guard_ok():
            if not cfg["guard"]:
                return True
            gb, dz, dxy = cfg["guard"]
            p = arm.matrix_world @ arm.pose.bones[gb].head
            return (p.z - guard0.z) <= dz and math.hypot(p.x - guard0.x, p.y - guard0.y) <= dxy

        applied = {b: warm[b].copy() for b in bones} if cfg["warm"] \
            else {b: Quaternion((1, 0, 0, 0)) for b in bones}
        set_bones(applied)
        before = target_min()
        best = before
        # "before" for the report is the UNEDITED min: recompute with the
        # identity delta applied.
        set_bones({b: Quaternion((1, 0, 0, 0)) for b in bones})
        unedited = target_min()
        set_bones(applied)
        if best < cfg["goal"]:
            for step_deg in (4, 2, 1, 0.5, 0.25):
                rounds = 0
                while best < cfg["goal"] and rounds < 60:
                    rounds += 1
                    improved = False
                    for b in bones:
                        if best >= cfg["goal"]:
                            break
                        for ax in range(3):
                            if best >= cfg["goal"]:
                                break
                            for sgn in (1, -1):
                                dq = Quaternion(
                                    Vector([1 if i == ax else 0 for i in range(3)]),
                                    math.radians(step_deg * sgn))
                                save = applied[b].copy()
                                applied[b] = applied[b] @ dq
                                set_bones(applied)
                                if not guard_ok():
                                    applied[b] = save
                                    set_bones(applied)
                                    continue
                                t = target_min()
                                if t > best + 0.0008:
                                    best = t
                                    improved = True
                                else:
                                    applied[b] = save
                                    set_bones(applied)
                    if not improved:
                        break
        solved[f] = applied
        warm = {b: applied[b].copy() for b in bones}
        report[f] = (round(unedited, 4), round(best, 4),
                     {b: round(math.degrees(applied[b].angle), 2) for b in bones})
        # restore the unedited pose before moving on
        for b in bones:
            arm.pose.bones[b].rotation_quaternion = orig[b]
        bpy.context.view_layer.update()
        print("SOLVED f%d before %.4f after %.4f angles %s" % (f, unedited, best, report[f][2]))

    # Warm-started deltas are already temporally smooth; no cross-frame
    # smoothing for them (it cancelled cold-solved deltas on odette/doha —
    # see the warm-start note). Cold-solved deltas (kai-a: the greedy axis
    # family is consistent across frames there) get the rotvec box filter
    # for as many passes as the config says. Then the window envelope.
    frames = list(range(f_lo, f_hi + 1))

    def to_rotvec(q):
        ang = q.angle
        if ang < 1e-9:
            return Vector((0, 0, 0))
        return Vector(q.axis) * ang

    def to_quat(rv):
        ang = rv.length
        if ang < 1e-9:
            return Quaternion((1, 0, 0, 0))
        return Quaternion(rv / ang, ang)

    rvs = {b: [to_rotvec(solved[f][b]) for f in frames] for b in bones}
    for b in bones:
        for _ in range(cfg["smooth_passes"]):
            src = rvs[b]
            out = []
            for i in range(len(src)):
                acc = src[i] * 2.0
                n = 2
                if i > 0:
                    acc += src[i - 1]
                    n += 1
                if i < len(src) - 1:
                    acc += src[i + 1]
                    n += 1
                out.append(acc / n)
            rvs[b] = out

    def envelope(f):
        w = smoothstep(cfg["feather_in"][0], cfg["feather_in"][1], f) \
            if cfg["feather_in"] else 1.0
        # feather_in is a ramp from the window start: at f_lo the weight is 0
        if cfg["feather_out"]:
            w *= 1.0 - smoothstep(cfg["feather_out"][0], cfg["feather_out"][1], f)
        return w

    # The un-edited rotation MUST be read from the action's fcurves, not from
    # the pose bone: after the solve phase's direct pose assignments, a pose
    # bone's evaluated rotation can lag its fcurve value (measured on
    # odette's CombatIdle: RightToeBase read (0.717, ...) in the pose while
    # its fcurve at the same frame held (0.989, ...) — keying pose-read
    # orig @ delta wrote a ~90-degree toe rotation into the take while the
    # foot, read correctly, keyed fine). The curves are the artifact being
    # edited; read and verify against them.
    fc_of = {}
    for fc in act.fcurves:
        for b in bones:
            if fc.data_path == 'pose.bones["%s"].rotation_quaternion' % b:
                fc_of[(b, fc.array_index)] = fc

    def curve_quat(b, f):
        if (b, 0) not in fc_of:
            return None
        return Quaternion((fc_of[(b, 0)].evaluate(f), fc_of[(b, 1)].evaluate(f),
                           fc_of[(b, 2)].evaluate(f), fc_of[(b, 3)].evaluate(f)))

    # Precompute every frame's original curve rotation BEFORE inserting any
    # key: some bones' curves are sparse (odette's toe has no keys near the
    # middle of CombatIdle), and once keys are inserted at earlier frames,
    # evaluating a later frame interpolates through the inserted keys — the
    # "original" read at that frame is already contaminated (measured: toe
    # read (0.717, ...) mid-loop vs the pristine (0.989, ...)).
    orig_curve = {f: {b: curve_quat(b, f) for b in bones}
                  for f in frames}

    for i, f in enumerate(frames):
        scene.frame_set(f)
        bpy.context.view_layer.update()
        w = envelope(f)
        for b in bones:
            pb = arm.pose.bones[b]
            orig_q = orig_curve[f][b] or pb.rotation_quaternion.copy()
            delta = to_quat(rvs[b][i] * w)
            want = orig_q @ delta
            pb.rotation_quaternion = want
            pb.keyframe_insert(data_path="rotation_quaternion", frame=f)
            got = curve_quat(b, f)
            if got is not None and max(abs(got[j] - want[j]) for j in range(4)) > 1e-3:
                print("KEYWARN f%d %s keyed %s want %s" % (
                    f, b, [round(x, 4) for x in got], [round(x, 4) for x in want]))
        print("KEYED f%d envelope %.3f" % (f, w))

    # In-session check of the KEYED result (what the bake will sample).
    for f in frames:
        scene.frame_set(f)
        bpy.context.view_layer.update()
        print("KEYEDCHECK f%d targetmin %.4f" % (f, target_min()))

    # ---- Export (strip_kai_remnants / repair_silas_hem discipline) ----
    for a in bpy.data.actions:
        if "|" in a.name:
            a.name = a.name.rsplit("|", 1)[-1]
    arm.data.pose_position = "POSE"
    bpy.context.view_layer.update()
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
    print("REPORT " + json.dumps({str(k): v for k, v in report.items()}))


if __name__ == "__main__":
    main()
