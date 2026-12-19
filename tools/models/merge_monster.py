#!/usr/bin/env python3
"""Merge a Meshy API monster/boss pack into one game-ready FBX (Rank Surge import pipeline).

The monster sibling of merge_hunter.py. Differences from the hunter pipeline, all
deliberate: the base is the pack's rigged.fbx (not a generation GLB); bones are NOT
renamed — the five generic-skeleton creatures (drake, wraith, boss-ant, boss-drake,
boss-wolf) don't share the hunters' mixamorig names, and they don't need to, because
each monster's clips were authored on its own rig and its controller is built from
its own FBX. No sway mask either: the jiggle system is hunter-only. Clip names go
through the same CLIP_MAP as the hunters.

Usage:
  blender -b --factory-startup -noaudio --python merge_monster.py -- \\
      <pack_dir> <out_fbx>

<pack_dir> holds rigged.fbx, walking.fbx, running.fbx, clips-a.fbx, clips-b.fbx.
Prints a JSON summary on stdout, including any clip bones missing from the rig.
"""

import bpy
import json
import os
import re
import sys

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
    "walking_man": "Walking",  # the rig task's bundled takes (24-bone rig, 2026-12-19)
    "running": "Running",
}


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
    return ["walking.fbx", "running.fbx", "clips-a.fbx", "clips-b.fbx"] + extra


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


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    pack_dir, out_fbx = argv[0], argv[1]
    # --weld <m>: merge vertices closer than <m> metres (see merge_hunter.py's --weld).
    weld = float(argv[argv.index("--weld") + 1]) if "--weld" in argv else 0.0

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.fps_base = 1.0

    # --- 1. the rigged file is the base; its own takes are not used ---------
    objs, acts = import_fbx(os.path.join(pack_dir, "rigged.fbx"))
    for a in acts:
        bpy.data.actions.remove(a)
    arm = next(o for o in objs if o.type == 'ARMATURE')
    mesh = next(o for o in objs if o.type == 'MESH')
    apply_object_rotation(arm)
    rig_bones = {b.name for b in arm.data.bones}

    # --- 2. gather the clips: walking/running from the rig, the rest bought --
    actions = []
    missing = {}
    for fn in clip_files(pack_dir):
        path = os.path.join(pack_dir, fn)
        if not os.path.exists(path):
            continue
        cobjs, cacts = import_fbx(path)
        for o in cobjs:
            bpy.data.objects.remove(o, do_unlink=True)
        for a in cacts:
            take = take_name(a.name)
            game = CLIP_MAP.get(take) or re.sub(r"[^A-Za-z0-9]", "", take)
            if any(x.name == game for x in actions):
                # The same take from a second file (clips-a/-b plus anim-*.fbx): keep the first, or the
                # repeat would export as "Walking.001".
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
                    # them in loses the whole clip at export.
                    a.fcurves.remove(fc)
            a.name = game
            a.use_fake_user = True
            actions.append(a)

    # --- 3. slim: strip materials and images --------------------------------
    mesh.data.materials.clear()
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        bpy.data.images.remove(img)

    # --- 3b. weld decimation seams (merge_hunter.py's --weld) ----------------
    welded = 0
    if weld > 0:
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(mesh.data)
        before = len(bm.verts)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld / max(mesh.matrix_world.to_scale()[0], 1e-9))
        welded = before - len(bm.verts)
        bm.to_mesh(mesh.data)
        bm.free()
        mesh.data.update()

    # --- 4. export (same settings as the hunter pipeline) --------------------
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
        bake_anim_simplify_factor=1.0,
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
    )

    me = mesh.data
    summary = {
        "out": out_fbx,
        "bones": len(rig_bones),
        "actions": {a.name: [round(a.frame_range[0], 1), round(a.frame_range[1], 1)] for a in actions},
        "tris": sum(p.loop_total - 2 for p in me.polygons),
        "missing_bones": missing,
        "welded": welded,
    }
    print("SUMMARY " + json.dumps(summary))


if __name__ == "__main__":
    main()
