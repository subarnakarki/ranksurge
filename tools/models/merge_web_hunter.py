#!/usr/bin/env python3
"""Merge a Meshy WEB hunter pack into one game-ready FBX (Rank Surge import pipeline).

Sibling of merge_hunter.py (the API-pack merger): a web pack is a single animated
FBX carrying the whole clip library, so there is no multi-file merge and no bone
rename (the web mixamo export already uses the mixamorig: names; any unprefixed
Meshy names still go through the same BONE_MAP). Everything else matches the API
pipeline: materials and images stripped, clip names normalized to the game's set
(the generic library names via CLIP_MAP, hunter specials by stripping every
non-alphanumeric character, so Charm_Whip_Heart_Ultimate lands as
CharmWhipHeartUltimate), and the sway mask painted into the "jiggle" vertex colour
layer by merge_hunter.py's capsule method.

Usage:
  blender -b --factory-startup -noaudio --python merge_web_hunter.py -- \
      <animated.fbx> <out_fbx> [--chest-sway]

Prints a JSON summary on stdout.
"""

import re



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
    src_fbx, out_fbx = argv[0], argv[1]
    chest_sway = "--chest-sway" in argv

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0

    # --- 1. the single animated file is the base ----------------------------
    objs, acts = import_fbx(src_fbx)
    arm = next(o for o in objs if o.type == 'ARMATURE')
    mesh = next(o for o in objs if o.type == 'MESH')
    apply_object_rotation(arm)

    # --- 2. rename bones if any carry the unprefixed Meshy names ------------
    for old, new in BONE_MAP.items():
        bone = arm.data.bones.get(old)
        if bone is not None:
            bone.name = new
    for old, new in BONE_MAP.items():
        vg = mesh.vertex_groups.get(old)
        if vg is not None:
            vg.name = new
    for a in acts:
        for fc in a.fcurves:
            dp = fc.data_path
            if dp.startswith('pose.bones["'):
                name = dp.split('"')[1]
                if name in BONE_MAP:
                    fc.data_path = dp.replace('"%s"' % name, '"%s"' % BONE_MAP[name], 1)

    # --- 3. normalize clips: drop object keys, rename to the game set -------
    actions = []
    for a in acts:
        take = a.name.split("|")[-1]
        # CLIP_MAP covers the shared library; Skill_03 is web-only (the API set
        # stops at Skill_02) and the strip rule would leave it as "Skill03".
        game = CLIP_MAP.get(take) or ("Skill3" if take == "Skill_03" else re.sub(r"[^A-Za-z0-9]", "", take))
        for fc in list(a.fcurves):
            if not fc.data_path.startswith("pose.bones"):
                a.fcurves.remove(fc)
        a.name = game
        a.use_fake_user = True
        actions.append(a)

    # --- 4. slim: strip materials and images --------------------------------
    mesh.data.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)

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
        "rest_check": {},  # single-file pack: no cross-file rest poses to compare
        "mask_nonzero": {
            "r": sum(1 for c in colors if c[0] > 0.01),
            "g": sum(1 for c in colors if c[1] > 0.01),
            "b": sum(1 for c in colors if c[2] > 0.01),
        },
    }
    print("SUMMARY " + json.dumps(summary))


if __name__ == "__main__":
    main()
