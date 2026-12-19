#!/usr/bin/env python3
"""Merge a Meshy API hunter pack into one game-ready FBX (Rank Surge import pipeline).

Replacement for the batch 1 merge/slim script, which was never committed (see
plans/2026-12-14-meshy-api-batch-import.md, v1.3). It reproduces the documented
behaviour of the original:

  1. Merge: the pack's rigged mesh plus every clip file (clips-a, clips-b,
     walking, running) into a single armature. The clip files carry their
     coordinate conversion on the armature object (a 90 degree X rotation);
     that rotation is applied into the rig so the rest poses match the rigged
     file exactly, and the object-level keys are dropped, so the exported
     model stands upright with an identity object transform.
  2. Bones renamed to the mixamorig: names the game's sockets and sway use.
  3. Slim: materials and images stripped, clip names normalized to the game's
     set (Attack, CombatIdle, Dead, DoubleCombo, HitReaction, Idle, Idle1,
     Idle2, RegularJump, Running, Skill1, Skill2, TripleCombo, Victory,
     Walking), and the sway mask painted into a "jiggle" vertex colour layer
     (red: chest, adult women only; green: hair; blue: skirt and loose cloth).
     As in batch 1 the mask comes from the distance to the body's bone
     capsules: each vertex is measured against the capsule chain of the body
     part it is skinned to (head, torso, arm or leg) and painted with that
     part's channel once it sits clear of the body, so the face, hands, feet
     and held weapons stay at zero.

Usage:
  blender -b --factory-startup -noaudio --python merge_hunter.py -- \
      <pack_dir> <out_fbx> [--chest-sway]

The pack dir holds rigged.fbx, clips-a.fbx, clips-b.fbx, walking.fbx,
running.fbx (the Meshy API pack layout). Prints a JSON summary on stdout.
"""

import bpy
import json
import os
import sys
from mathutils import Vector

# Meshy rig bone name -> game (mixamorig) bone name. headfront keeps its name:
# the Meshy rig's face bone is not a mixamo bone, and the shipped models keep it.
BONE_MAP = {
    "Hips": "mixamorig:Hips",
    "Spine": "mixamorig:Spine",
    "Chest": "mixamorig:Spine1",
    "UpperChest": "mixamorig:Spine2",
    "Neck": "mixamorig:Neck",
    "Head": "mixamorig:Head",
    "head_end": "mixamorig:HeadTop_End",
    "headfront": "headfront",
    "LeftShoulder": "mixamorig:LeftShoulder",
    "LeftUpperArm": "mixamorig:LeftArm",
    "LeftLowerArm": "mixamorig:LeftForeArm",
    "LeftHand": "mixamorig:LeftHand",
    "LeftHand_End": "mixamorig:LeftHandMiddle4",
    "RightShoulder": "mixamorig:RightShoulder",
    "RightUpperArm": "mixamorig:RightArm",
    "RightLowerArm": "mixamorig:RightForeArm",
    "RightHand": "mixamorig:RightHand",
    "RightHand_End": "mixamorig:RightHandMiddle4",
    "LeftUpperLeg": "mixamorig:LeftUpLeg",
    "LeftLowerLeg": "mixamorig:LeftLeg",
    "LeftFoot": "mixamorig:LeftFoot",
    "LeftToes": "mixamorig:LeftToeBase",
    "LeftToe_end": "mixamorig:LeftToe_End",
    "RightUpperLeg": "mixamorig:RightUpLeg",
    "RightLowerLeg": "mixamorig:RightLeg",
    "RightFoot": "mixamorig:RightFoot",
    "RightToes": "mixamorig:RightToeBase",
    "RightToe_end": "mixamorig:RightToe_End",
}

# The 24-bone rig Meshy's rigging returns as of 2026-12-19 (plans/2026-12-19-meshy-models-new-art.md):
# the spine runs Hips > Spine02 > Spine01 > Spine, so its "Spine" is the chest (mixamorig:Spine2) and
# cannot share BONE_MAP's "Spine" entry. Used instead of BONE_MAP when the rig has a Spine02 bone.
BONE_MAP_24 = {
    "Hips": "mixamorig:Hips",
    "Spine02": "mixamorig:Spine",
    "Spine01": "mixamorig:Spine1",
    "Spine": "mixamorig:Spine2",
    "neck": "mixamorig:Neck",
    "Head": "mixamorig:Head",
    "head_end": "mixamorig:HeadTop_End",
    "headfront": "headfront",
    "LeftShoulder": "mixamorig:LeftShoulder",
    "LeftArm": "mixamorig:LeftArm",
    "LeftForeArm": "mixamorig:LeftForeArm",
    "LeftHand": "mixamorig:LeftHand",
    "RightShoulder": "mixamorig:RightShoulder",
    "RightArm": "mixamorig:RightArm",
    "RightForeArm": "mixamorig:RightForeArm",
    "RightHand": "mixamorig:RightHand",
    "LeftUpLeg": "mixamorig:LeftUpLeg",
    "LeftLeg": "mixamorig:LeftLeg",
    "LeftFoot": "mixamorig:LeftFoot",
    "LeftToeBase": "mixamorig:LeftToeBase",
    "RightUpLeg": "mixamorig:RightUpLeg",
    "RightLeg": "mixamorig:RightLeg",
    "RightFoot": "mixamorig:RightFoot",
    "RightToeBase": "mixamorig:RightToeBase",
}

# Meshy clip take name -> game clip name (the API batch's shared library).
CLIP_MAP = {
    "Attack": "Attack",
    "Combat_Stance": "CombatIdle",
    "Dead": "Dead",
    "Double_Combo_Attack": "DoubleCombo",
    "Hit_Reaction": "HitReaction",
    "Idle": "Idle",
    "Idle_02": "Idle1",
    "Idle_03": "Idle2",
    "Regular_Jump": "RegularJump",
    "Running": "Running",
    "Skill_01": "Skill1",
    "Skill_02": "Skill2",
    "Triple_Combo_Attack": "TripleCombo",
    "victory": "Victory",
    "Walking": "Walking",
    "walking_man": "Walking",  # the rig task's bundled takes (24-bone rig)
    "running": "Running",
}

CLIP_FILES = ["clips-a.fbx", "clips-b.fbx", "walking.fbx", "running.fbx"]


def smoothstep(a, b, x):
    if x <= a:
        return 0.0
    if x >= b:
        return 1.0
    t = (x - a) / (b - a)
    return t * t * (3.0 - 2.0 * t)


def seg_dist(p, a, b):
    ab = b - a
    denom = ab.length_squared
    t = 0.0 if denom == 0 else max(0.0, min(1.0, (p - a).dot(ab) / denom))
    return (p - (a + ab * t)).length


def take_name(action_name):
    """The clip's take from an imported action name. Packs from one multi-clip
    animate request name actions "...|<Take>"; the CLI's one-file-per-action
    downloads (anim-<Take>.fbx, plans/2026-12-19-meshy-models-new-art.md) name
    them "...|<Take>|baselayer", so a trailing layer name is skipped."""
    parts = action_name.split("|")
    while len(parts) > 1 and parts[-1].lower() in ("baselayer", "base layer"):
        parts.pop()
    return parts[-1]


def clip_files(pack_dir):
    """CLIP_FILES plus any per-action anim-*.fbx files in the pack."""
    extra = sorted(f for f in os.listdir(pack_dir) if f.startswith("anim-") and f.endswith(".fbx"))
    return list(CLIP_FILES) + extra


def import_fbx(path):
    before_obj = set(bpy.data.objects)
    before_act = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path)
    new_obj = [o for o in bpy.data.objects if o not in before_obj]
    new_act = [a for a in bpy.data.actions if a not in before_act]
    return new_obj, new_act


def apply_object_rotation(arm):
    """Bake the armature object's rotation into the rig (rest pose + poses)."""
    if all(abs(v) < 1e-6 for v in arm.rotation_euler) and arm.rotation_mode == 'XYZ':
        return
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)


def rest_matrix_map(arm):
    return {b.name: b.matrix_local.copy() for b in arm.data.bones}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    pack_dir, out_fbx = argv[0], argv[1]
    chest_sway = "--chest-sway" in argv
    # --weld <m>: merge vertices closer than <m> metres before the sway mask is painted. For meshes
    # decimated without welding their UV seams first, which opens hairline gaps along every seam
    # (plans/2026-12-19-meshy-models-new-art.md). The merged vertex keeps one side's weights; both
    # sides sat within a few millimetres of each other, so their weights already agree.
    weld = float(argv[argv.index("--weld") + 1]) if "--weld" in argv else 0.0

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0

    # --- 1. the rigged mesh is the base -------------------------------------
    objs, acts = import_fbx(os.path.join(pack_dir, "rigged.fbx"))
    for a in acts:  # the rigged file ships no clips; drop anything it carried
        bpy.data.actions.remove(a)
    arm = next(o for o in objs if o.type == 'ARMATURE')
    mesh = next(o for o in objs if o.type == 'MESH')
    apply_object_rotation(arm)
    base_rest = rest_matrix_map(arm)

    # --- 2. pull the clips off every clip file ------------------------------
    kept = {}  # take name -> action
    rest_check = {}
    for fname in clip_files(pack_dir):
        path = os.path.join(pack_dir, fname)
        if not os.path.exists(path):
            continue
        objs, acts = import_fbx(path)
        carm = next((o for o in objs if o.type == 'ARMATURE'), None)
        if carm is not None:
            apply_object_rotation(carm)
            diffs = []
            for name, m in rest_matrix_map(carm).items():
                bm = base_rest.get(name)
                if bm is None:
                    diffs.append(name + ":missing")
                    continue
                d = max(abs(m[i][j] - bm[i][j]) for i in range(4) for j in range(4))
                if d > 1e-3:
                    diffs.append("%s:%.4f" % (name, d))
            rest_check[fname] = diffs
        for a in acts:
            take = take_name(a.name)
            a.use_fake_user = True
            if take in kept:
                bpy.data.actions.remove(a)
            else:
                kept[take] = a
        for o in objs:
            bpy.data.objects.remove(o, do_unlink=True)

    # --- 3. rename bones (armature, vertex groups, action paths) ------------
    global BONE_MAP
    if arm.data.bones.get("Spine02") is not None:
        BONE_MAP = BONE_MAP_24
    for old, new in BONE_MAP.items():
        bone = arm.data.bones.get(old)
        if bone is not None:
            bone.name = new
    for old, new in BONE_MAP.items():
        vg = mesh.vertex_groups.get(old)
        if vg is not None:
            vg.name = new
    for a in kept.values():
        for fc in a.fcurves:
            dp = fc.data_path
            if dp.startswith('pose.bones["'):
                name = dp.split('"')[1]
                if name in BONE_MAP:
                    fc.data_path = dp.replace('"%s"' % name, '"%s"' % BONE_MAP[name], 1)

    # --- 4. normalize clips: drop object keys, rename to the game set -------
    rig_bones = {b.name for b in arm.data.bones}
    missing = {}
    actions = []
    for take, a in kept.items():
        game = CLIP_MAP.get(take)
        if game is None:
            bpy.data.actions.remove(a)
            continue
        bones = {fc.data_path.split('"')[1] for fc in a.fcurves if 'pose.bones["' in fc.data_path}
        absent = sorted(bones - rig_bones)
        if absent:
            missing[game] = absent
        for fc in list(a.fcurves):
            if not fc.data_path.startswith("pose.bones"):
                a.fcurves.remove(fc)
            elif fc.data_path.split('"')[1] not in rig_bones:
                # Curves for bones the rig does not have (the clip files'
                # leaf "End" bones) can never bind — and Blender's FBX
                # exporter silently drops any non-active action whose
                # paths do not all resolve on the armature, so leaving
                # them in loses the whole clip at export. Same guard as
                # merge_monster.py; the names checked here are post-rename
                # (section 3), which is what the exporter resolves.
                a.fcurves.remove(fc)
        # Name each action with the bare clip name: the FBX exporter prefixes
        # takes with the armature's name, so the take lands as "Armature|<clip>"
        # like the shipped models, and Unity's CleanName keeps "<clip>".
        a.name = game
        actions.append(a)

    # --- 5. slim: strip materials and images --------------------------------
    mesh.data.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)

    # --- 5b. weld decimation seams --------------------------------------------
    welded = 0
    if weld > 0:
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(mesh.data)
        before = len(bm.verts)
        # The rigged FBX imports in centimetres under a 0.01 object scale: convert metres to mesh units.
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld / max(mesh.matrix_world.to_scale()[0], 1e-9))
        welded = before - len(bm.verts)
        bm.to_mesh(mesh.data)
        bm.free()
        mesh.data.update()

    # --- 6. sway mask into the "jiggle" vertex colours ----------------------
    # Each vertex is measured against the capsule chain of the body part it is
    # skinned to (its dominant vertex group): the head bone paints hair
    # (green), the torso, arm and leg chains paint loose cloth (blue), graded
    # by how far the vertex sits from the chain, so body-hugging areas stay at
    # zero. Hands, feet and toes take no channel, which keeps held weapons
    # clean. Hair blended onto neighbouring bones still counts: any vert
    # carrying real head-bone weight takes the hair channel from its distance
    # to the head bone itself.
    bones = {b.name: (b.head_local, b.tail_local) for b in arm.data.bones}
    me = mesh.data
    group_of = {g.index: g.name for g in mesh.vertex_groups}

    def chain(*names):
        pts = []
        for n in names:
            if n in bones:
                pts.append(bones[n][0])
        if names and names[-1] in bones:
            pts.append(bones[names[-1]][1])
        return [(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]

    def chain_dist(p, segs):
        return min(seg_dist(p, a, b) for a, b in segs) if segs else 9.9

    CHAINS = {
        "head": chain("mixamorig:Neck", "mixamorig:Head", "mixamorig:HeadTop_End"),
        "torso": chain("mixamorig:Hips", "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2"),
        "armL": chain("mixamorig:LeftShoulder", "mixamorig:LeftArm", "mixamorig:LeftForeArm", "mixamorig:LeftHand"),
        "armR": chain("mixamorig:RightShoulder", "mixamorig:RightArm", "mixamorig:RightForeArm", "mixamorig:RightHand"),
        "legL": chain("mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:LeftFoot", "mixamorig:LeftToeBase"),
        "legR": chain("mixamorig:RightUpLeg", "mixamorig:RightLeg", "mixamorig:RightFoot", "mixamorig:RightToeBase"),
    }
    PART_OF = {}
    for n in ("mixamorig:Head", "mixamorig:HeadTop_End", "headfront"):
        PART_OF[n] = "head"
    for n in ("mixamorig:Hips", "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2", "mixamorig:Neck"):
        PART_OF[n] = "torso"
    for n in ("mixamorig:LeftShoulder", "mixamorig:LeftArm", "mixamorig:LeftForeArm"):
        PART_OF[n] = "armL"
    for n in ("mixamorig:RightShoulder", "mixamorig:RightArm", "mixamorig:RightForeArm"):
        PART_OF[n] = "armR"
    PART_OF["mixamorig:LeftUpLeg"] = "legL"
    PART_OF["mixamorig:RightUpLeg"] = "legR"
    HAIR_SET = {"mixamorig:Head", "mixamorig:HeadTop_End", "headfront"}
    CHEST_SET = {"mixamorig:Spine1", "mixamorig:Spine2"}
    HAND_SET = {"mixamorig:LeftHand", "mixamorig:RightHand",
                "mixamorig:LeftHandMiddle4", "mixamorig:RightHandMiddle4"}
    # Per-part ramps on the distance from the part's capsule chain: the torso
    # sits further from its axis than the limbs sit from theirs. Hair is
    # measured against the head bone alone, with the ramp starting just
    # outside the head itself (half the head bone's length plus a margin).
    head_len = 0.0
    if "mixamorig:Head" in bones:
        a, b = bones["mixamorig:Head"]
        head_len = (b - a).length
    RAMP = {"head": (0.5 * head_len + 0.035, 0.5 * head_len + 0.125),
            "torso": (0.16, 0.30), "armL": (0.13, 0.22),
            "armR": (0.13, 0.22), "legL": (0.13, 0.22), "legR": (0.13, 0.22)}
    knee_z = None
    if "mixamorig:LeftLeg" in bones and "mixamorig:RightLeg" in bones:
        knee_z = 0.5 * (bones["mixamorig:LeftLeg"][0].z + bones["mixamorig:RightLeg"][0].z)
    head_seg = bones.get("mixamorig:Head")
    colors = []
    for v in me.vertices:
        best_name, best_w = None, -1.0
        head_w = 0.0
        for g in v.groups:
            gname = group_of[g.group]
            if gname in HAIR_SET:
                head_w += g.weight
            if g.weight > best_w:
                best_name, best_w = gname, g.weight
        r = g = bch = 0.0
        part = PART_OF.get(best_name)
        if part is not None:
            if part == "head" and head_seg is not None:
                d = seg_dist(v.co, *head_seg)
            else:
                d = chain_dist(v.co, CHAINS[part])
            lo, hi = RAMP[part]
            if part == "head":
                g = smoothstep(lo, hi, d)
            else:
                bch = smoothstep(lo, hi, d)
                if part in ("legL", "legR") and knee_z is not None:
                    # Loose cloth hangs around the hips and thighs; below the
                    # knees the model's legs and boots take over.
                    bch *= smoothstep(knee_z - 0.30, knee_z + 0.02, v.co.z)
        if head_w >= 0.05 and best_name not in HAND_SET and head_seg is not None:
            lo, hi = RAMP["head"]
            g = max(g, smoothstep(lo, hi, seg_dist(v.co, *head_seg)))
        if chest_sway and best_name in CHEST_SET and bch > 0.0:
            a, _b = bones[best_name]
            if v.co.y < a.y:  # the model faces -Y in Blender space
                r = 0.25 * bch
        colors.append((r, g, bch))
    if "jiggle" in me.color_attributes:
        me.color_attributes.remove(me.color_attributes["jiggle"])
    ca = me.color_attributes.new(name="jiggle", type='BYTE_COLOR', domain='CORNER')
    for loop in me.loops:
        r, g, bch = colors[loop.vertex_index]
        ca.data[loop.index].color = (r, g, bch, 1.0)
    me.color_attributes.active_color = ca

    # --- 7. export -----------------------------------------------------------
    # The FBX exporter's all-actions bake only visits objects that carry
    # animation data, so give the armature some and park it on Idle.
    if arm.animation_data is None:
        arm.animation_data_create()
    idle = next((a for a in actions if a.name == "Idle"), actions[0] if actions else None)
    if idle is not None:
        arm.animation_data.action = idle
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=1.0,  # Blender's default; reproduces the shipped models' key layout
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
    )

    summary = {
        "out": out_fbx,
        "bones": [b.name for b in arm.data.bones],
        "actions": {a.name: [round(a.frame_range[0], 1), round(a.frame_range[1], 1)] for a in actions},
        "verts": len(me.vertices),
        "tris": sum(p.loop_total - 2 for p in me.polygons),
        "welded": welded,
        "rest_check": rest_check,
        "missing_bones": missing,
        "mask_nonzero": {
            "r": sum(1 for c in colors if c[0] > 0.01),
            "g": sum(1 for c in colors if c[1] > 0.01),
            "b": sum(1 for c in colors if c[2] > 0.01),
        },
    }
    print("SUMMARY " + json.dumps(summary))


if __name__ == "__main__":
    main()
