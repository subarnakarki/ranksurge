#!/usr/bin/env python3
"""Fill missing shared-library clips in a shipped hunter pack (QA fix-all,
STANCE GAPS class — plans/2026-12-15-qa-fix-all-gaps.md).

All Meshy web-library packs share the same 28-bone mixamorig armature and
the same library takes (identical frame ranges per clip name), but each
model's rest pose and proportions differ, so a take cannot be moved by
copying pose fcurves: the donor's DoubleCombo copied raw onto mags drove
her feet 0.45 of her height through the floor, while the same take on the
donor sits at -0.01..+0.01. The transfer here is a rest-relative
retarget, sampled on evaluated pose matrices:

  * for every donor frame and bone, the rest-relative armature-space
    rotation R_rel = donor_rest^-1 * donor_pose is computed;
  * the target bone's desired armature-space rotation is
    target_rest * R_rel — the donor's motion relative to its own rest,
    replayed on the target's rest;
  * the target pose is built down the hierarchy: each bone's armature
    translation follows the target's own rest offsets through its
    parent's desired rotation (the target's proportions, not the
    donor's), and its matrix_basis is solved from the desired matrix;
  * only the root (Hips) takes a location track: the donor root's
    rest-relative translation, scaled by the target/donor Hips
    rest-height ratio;
  * --retime F keys the sampled frames at 1 + (f - 1) * F (wren: her
    pack runs at 60 fps with the library takes at double frame counts).

--jump-scale K additionally scales the vertical component of the target's
own BasicJump Hips location track (deviation from its first key, along
the world-up direction expressed in Hips rest space) by K. Timing,
horizontal root tracks and all rotations are untouched.

Usage:
  blender -b --factory-startup -noaudio --python fill_clip_gaps.py -- \
      <target.fbx> <donor.fbx> <Clip1,Clip2,...> <out.fbx> \
      [--retime F] [--jump-scale K]

Prints a SUMMARY JSON line: before/after action inventories, the
retarget scale, and the jump-scale details.
"""

import bpy
import json
import sys
from mathutils import Matrix, Vector

HIPS = "mixamorig:Hips"

# Leaf-bone naming differs between the two pack generations: the web
# packs name the end bones mixamorig:*_End / *Middle4, the API packs name
# the same bones *End / *MiddleDistalEnd. They are weightless leaf bones;
# the alias lets a take cross between the generations.
BONE_ALIAS = {
    "mixamorig:HeadTop_End": "HeadEnd",
    "mixamorig:LeftHandMiddle4": "LeftMiddleDistalEnd",
    "mixamorig:RightHandMiddle4": "RightMiddleDistalEnd",
    "mixamorig:LeftToe_End": "LeftToesEnd",
    "mixamorig:RightToe_End": "RightToesEnd",
}
BONE_ALIAS.update({v: k for k, v in list(BONE_ALIAS.items())})


def clean(name):
    return name.rsplit("|", 1)[-1]


def import_fbx(path):
    before_obj = set(bpy.data.objects)
    before_act = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path)
    new_obj = [o for o in bpy.data.objects if o not in before_obj]
    new_act = [a for a in bpy.data.actions if a not in before_act]
    return new_obj, new_act


def hips_loc_at_first_key(action):
    vals = {}
    first = None
    for fc in action.fcurves:
        if fc.data_path == 'pose.bones["%s"].location' % HIPS:
            for kp in fc.keyframe_points:
                if first is None or kp.co[0] < first:
                    first = kp.co[0]
            vals[fc.array_index] = fc.evaluate(first)
    return Vector((vals.get(0, 0.0), vals.get(1, 0.0), vals.get(2, 0.0)))


def inventory(actions):
    return {clean(a.name): [round(a.frame_range[0], 1), round(a.frame_range[1], 1)]
            for a in actions}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    target_fbx, donor_fbx, clips_csv, out_fbx = argv[0], argv[1], argv[2], argv[3]
    retime = 1.0
    jump_scale = None
    i = 4
    while i < len(argv):
        if argv[i] == "--retime":
            retime = float(argv[i + 1]); i += 2
        elif argv[i] == "--jump-scale":
            jump_scale = float(argv[i + 1]); i += 2
        else:
            i += 1
    want = [c for c in clips_csv.split(",") if c]

    bpy.ops.wm.read_factory_settings(use_empty=True)

    # --- donor: snapshot rest matrices and per-frame pose matrices --------
    d_objs, d_acts = import_fbx(donor_fbx)
    d_arm = next(o for o in d_objs if o.type == "ARMATURE")
    d_rest = {b.name: b.matrix_local.copy() for b in d_arm.data.bones}
    donor_hips_z = d_arm.data.bones[HIPS].head_local.z
    samples = {}
    for a in d_acts:
        nm = clean(a.name)
        if nm not in want:
            continue
        d_arm.animation_data_create()
        d_arm.animation_data.action = a
        a0, a1 = int(a.frame_range[0]), int(a.frame_range[1])
        frames = []
        for f in range(a0, a1 + 1):
            bpy.context.scene.frame_set(f)
            bpy.context.view_layer.update()
            frames.append((f, {pb.name: pb.matrix.copy() for pb in d_arm.pose.bones}))
        samples[nm] = frames
    for o in d_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    # Remove every donor action: a leftover would make the target's
    # same-named takes import with a ".001" suffix and corrupt their
    # cleaned names.
    for a in d_acts:
        bpy.data.actions.remove(a)

    # --- target -------------------------------------------------------------
    t_objs, t_acts = import_fbx(target_fbx)
    arm = next(o for o in t_objs if o.type == "ARMATURE")
    mesh = next(o for o in t_objs if o.type == "MESH")
    t_rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    loc_scale = arm.data.bones[HIPS].head_local.z / donor_hips_z if donor_hips_z else 1.0
    before = inventory(t_acts)
    parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
    order = []

    def walk(b):
        order.append(b.name)
        for c in b.children:
            walk(c)
    for b in arm.data.bones:
        if b.parent is None:
            walk(b)
    rest_local = {
        b.name: (t_rest[parent[b.name]].inverted() @ t_rest[b.name])
        if parent[b.name] else t_rest[b.name].copy()
        for b in arm.data.bones
    }

    filled = []
    for nm, frames in samples.items():
        act = bpy.data.actions.new("Armature|" + nm)
        act.use_fake_user = True
        if arm.animation_data is None:
            arm.animation_data_create()
        arm.animation_data.action = act
        for pb in arm.pose.bones:
            pb.rotation_mode = "QUATERNION"
        for f, mats in frames:
            kf = 1.0 + (f - 1) * retime
            posed = {}
            for bn in order:
                dn = bn if bn in d_rest else BONE_ALIAS.get(bn)
                if dn is None or dn not in mats:
                    # No donor counterpart: hold the bone at its rest basis.
                    pn = parent[bn]
                    posed[bn] = (posed[pn] @ rest_local[bn]) if pn else t_rest[bn]
                    pb = arm.pose.bones[bn]
                    pb.location = Vector((0, 0, 0))
                    pb.rotation_quaternion = (1, 0, 0, 0)
                    pb.scale = Vector((1, 1, 1))
                    pb.keyframe_insert("location", frame=kf)
                    pb.keyframe_insert("rotation_quaternion", frame=kf)
                    pb.keyframe_insert("scale", frame=kf)
                    continue
                r_rel = d_rest[dn].to_3x3().inverted() @ mats[dn].to_3x3()
                r_des = t_rest[bn].to_3x3() @ r_rel
                pn = parent[bn]
                if pn is None:
                    t_des = t_rest[bn].translation + \
                        (mats[bn].translation - d_rest[bn].translation) * loc_scale
                    m_des = Matrix.Translation(t_des) @ r_des.to_4x4()
                    basis = rest_local[bn].inverted() @ m_des
                else:
                    t_par = posed[pn].translation + posed[pn].to_3x3() @ rest_local[bn].translation
                    m_des = Matrix.Translation(t_par) @ r_des.to_4x4()
                    basis = rest_local[bn].inverted() @ (posed[pn].inverted() @ m_des)
                posed[bn] = m_des
                pb = arm.pose.bones[bn]
                loc, quat, _scale = basis.decompose()
                pb.location = loc if pn is None else Vector((0, 0, 0))
                pb.rotation_quaternion = quat
                pb.scale = Vector((1, 1, 1))
                pb.keyframe_insert("location", frame=kf)
                pb.keyframe_insert("rotation_quaternion", frame=kf)
                pb.keyframe_insert("scale", frame=kf)
        filled.append(nm)

    # --- BasicJump: scale the vertical root motion only --------------------
    jump_info = None
    if jump_scale is not None:
        act = next(a for a in t_acts if clean(a.name) == "BasicJump")
        bone = arm.data.bones[HIPS]
        rot = bone.matrix_local.to_3x3()
        up_local = (rot.transposed() @ Vector((0, 0, 1))).normalized()
        v0 = hips_loc_at_first_key(act)
        loc_fcs = {fc.array_index: fc for fc in act.fcurves
                   if fc.data_path == 'pose.bones["%s"].location' % HIPS}
        frames = sorted({kp.co[0] for fc in loc_fcs.values()
                         for kp in fc.keyframe_points})
        for f in frames:
            v = Vector((loc_fcs[i].evaluate(f) for i in range(3)))
            d = v - v0
            vert = up_local * d.dot(up_local)
            nv = v0 + (d - vert) + vert * jump_scale
            for idx, fc in loc_fcs.items():
                for kp in fc.keyframe_points:
                    if abs(kp.co[0] - f) < 1e-4:
                        kp.co[1] = nv[idx]
        for fc in loc_fcs.values():
            fc.update()
        jump_info = {"k": jump_scale, "up_local": [round(c, 4) for c in up_local],
                     "v0": [round(c, 4) for c in v0], "frames": len(frames)}

    # --- export (same settings as merge_hunter / repair_cloth_weights) -----
    # Normalize every action name to "Armature|<clip>" first: the FBX
    # exporter prefixes takes with the armature name twice, and FBX take
    # names cap at ~63 chars — calla's shipped names already carry four
    # "Armature|" prefixes, so an unrenamed export truncates her longest
    # clip names ("ArcheryShot" -> "ArcherySh"), which breaks the cleaned
    # name the game slots. Cleaned names are unchanged by the rename.
    for a in bpy.data.actions:
        a.name = "Armature|" + clean(a.name)
        a.use_fake_user = True
    target_idle = next(a for a in t_acts if clean(a.name) == "Idle")
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = target_idle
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
    after = inventory(list(bpy.data.actions))
    print("SUMMARY " + json.dumps({
        "target": target_fbx, "donor": donor_fbx, "filled": filled,
        "retime": retime, "loc_scale": round(loc_scale, 4),
        "jump": jump_info, "before": before, "after": after,
        "verts": len(mesh.data.vertices),
    }))


if __name__ == "__main__":
    main()
