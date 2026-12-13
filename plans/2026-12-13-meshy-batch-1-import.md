# Meshy batch 1 import

**Version 1.0** · history:

- 1.0 (2026-12-13): first version, from Subarna's import brief for batch 1 (bao, eira, calla, amara, pip, teo, toma, lio). Steps 1 to 5 planned; step 6 (lighting) waits on the rest of Subarna's message. The FBX/GLB zips are on Subarna's machine and not yet in a place the build can read.

## What Subarna asked for

Import 8 finished, animated Meshy hunters: **bao, eira, calla, amara, pip, teo, toma, lio**. Each zip (`Meshy_AI_<name>_*.zip`) holds one FBX with every animation (Mixamo skeleton, With Skin, 30 fps), with `*_animate.glb` as the backup. Plan and DECISIONS line first, then one PR, merged only when CI is green.

Five of the eight replace models already in the game (eira, pip, teo, lio, and toma, whose folder is `Bram`). Bao, Calla and Amara get 3D models for the first time.

## Files: where they have to be

The zips are in `~/workspace/browser_downloads/` on Subarna's computer, which the build session can't read. Any of these works:

- upload the 8 zips (or just the 8 FBX files) to the `ranksurge` Google Drive folder, in a `meshy-batch-1` subfolder; or
- attach them in the task thread.

Nothing is guessed or rebuilt from the older models in the meantime.

## Step 1: import and scale

- Source FBX files go in `unity/Assets/Ranksurge/Models/Hunters/<name>/<name>.fbx`, as asked.
- The game loads hunters with `Resources.Load`, which only sees `Resources/` folders. So `HunterModelSetup` generates a small prefab per hunter in `Resources/Models/<Folder>/` that points at the FBX; Unity pulls the FBX and textures in through that reference. The old FBX in `Resources/Models/<Folder>/` for the five replaced hunters is removed in the same PR.
- Importer: Humanoid avatar created from the model, 30 fps clips, textures as before (base, normal, metallic-smoothness, downscaled to Kai's sizes).
- Scale: same rule as Kai since PR #44 and plan 2.0 of the [hunter 3D models plan](2026-12-11-hunter-3d-models.md): normalized from renderer bounds to the hunter unit height, `Hunter3D.BodyScale = 1.0`, feet on the ground, no inner yaw (Mixamo +Z plus the root turn faces the enemies).
- Size check: each FBX "30K quad" export with all clips is measured first. Git LFS isn't set up, so anything over about 10 MB is slimmed in Blender (unused clips dropped, keyframes resampled) the way PR #56 did it, and the size is listed in the PR.

## Step 2: animator rules

The generated AnimatorController follows these rules for every hunter:

- Attack, combo, skill and ultimate states play **once**: `loopTime` and `loopPose` off, never looped.
- Root rotation is baked into the pose ("Root Transform Rotation: Bake Into Pose, Based Upon Original"), so a clip can't leave the hunter turned. A clip only spins if the move itself is a spin skill.
- Every one-shot ends facing the enemy and blends back to Idle (about 0.2 s, exit time at the clip's end).
- An edit-mode test checks each controller: only Idle, Walk and Run loop, and every other state has a transition back to Idle.

## Step 3: clip map

| FBX clip | Animator state | Plays |
|---|---|---|
| Idle, Idle1, Idle2, Idle3, CombatIdle | Idle (random pick from the set each cycle) | loops |
| Walking | Walk | loops |
| Running | Run | loops |
| Attack | Basic | once |
| DoubleCombo, TripleCombo, WeaponCombo | Combo1 to 3 (variety on basic attacks) | once |
| Skill1, Skill2, Skill3 | Skill1 to 3 | once |
| Ultimate | Ultimate | once |
| HitReaction | Hit | once |
| Dead | Death (holds last frame) | once |
| Victory | Victory (played on a battle win) | once |

Ultimates named by Subarna: **Eira** uses her custom Frost Glaive Blizzard, **Pip** uses Sword Judgment, **Teo** and **Toma** use Charged Ground Slam. The others use the clip named Ultimate in their FBX.

Skill-slot mapping: each hunter's skill slots map to Skill1 to Skill3 in order, and hits and effects are re-timed to each new clip's impact frame in `HunterModels` (measured from the clip, as in PR #56). Clip names are read from the files once they arrive; any clip missing from a file is listed in the PR instead of borrowed from another hunter.

## Step 4: weapons in hand

Meshy dropped most held weapons. Every hunter gets a socketed weapon so they visibly hold it:

- Sockets on the right hand, left hand and back (the hand sockets exist today; a `back` socket on Spine2 is added).
- Weapons are built in code the way Kai's chain blade is (`Hunter3D.BuildKaiWeapon`), one builder per weapon type, coloured from the hunter's key colour and the Moonlit palette, sized in world units:
  - Eira: frost glaive (right hand)
  - Pip: dagger (right hand)
  - Lio: bow (left hand), quiver on the back
  - Teo and Toma: gauntlets on both hands
  - Calla: needles fanned in the right hand
  - Bao: rope dart (dart in the right hand, rope coil at the hip)
  - Amara: atomizer bottle (left hand)
- If an FBX already carries its weapon, the code weapon is skipped for that hunter.
- Diego (swords), Coralie (staff), Corvin (gun) and Brigid (axe) were named too; their weapon builders are added now so they're ready, and attached when their models arrive in a later batch.

## Step 5: jiggle and sway

- Meshy's Mixamo rig has 24 body bones and nothing for hair, chest or cloth, so there is nothing to jiggle yet. Short bone chains are added in Blender before import: hair (2 to 3 chains), skirt or coat tails where the model has them, and for female hunters two chest bones. Vertices are weighted to the new bones by region with a smooth falloff, so the body itself doesn't change.
- A small `SpringBone` component in the game (no package needed) drives those chains: stiffness, damping and a gravity pull, reacting to the body's movement during run, attack and hit. Settings stay subtle, with a hard cap on how far any bone can swing.
- Female hunters (eira, calla, amara): chest, hair and skirt or cloth. Male hunters (bao, pip, teo, toma, lio): hair and cloth only.
- Springs pause when the hunter is off screen and run at a fixed step, so they cost little on a phone.

## Step 6: lighting

Subarna asked to fix the gold wash: a neutral key light and a capped rim, and more that hasn't come through yet. This step is written in once the rest of the message arrives.

## Checks before merge

- `dotnet build ci/GameCheck` and `dotnet test ci/CoreTests` locally, then CI: C# rules and compile check, Unity edit-mode tests (with the new animator test), Test Results.
- Merge only when CI is green, then the APK link and a test checklist (each hunter idles, attacks once and returns to idle facing the enemy, holds a weapon, hair and cloth move a little, no spin, sizes match Kai).
