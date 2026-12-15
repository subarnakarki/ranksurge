# Wolf model fix — Breach Wolf (and Moonfang Alpha) render as collapsed blobs

**Date:** 2026-12-15 · **Branch:** `zara/wolf-model-fix` · **Status:** done — PR opened, not merged (separate review follows)

## Symptom (Subarna, device screenshot, Old Market 1-3)

Two Lv 3 Breach Wolves render as dark reddish-brown hunched **cloak-shaped
blobs** — no visible head, legs or tail — with a flat red smear at ground
level beneath one of them. The goblin and every hunter in the same shot
render correctly, so the defect is wolf-specific.
Screenshot: `~/workspace/user/files/1797371677281_3_aagh.jpeg`.

## Diagnosis (render-proven, not guessed)

Renders of the shipped packs (`Assets/Ranksurge/Models/Monsters/wolf/wolf.fbx`,
`boss-wolf/boss-wolf.fbx`) with `~/workspace/scripts/render_unit.py`:

| Pose | Result |
| --- | --- |
| Raw generation GLB (`api-models/monster-wolf/monster-wolf.glb`) | Proper quadruped wolf: horizontal body, head, 4 legs, tail, ember cracks, chain collar — matches `monster-art/boss-wolf.png` |
| Rigged rest pose (`api-models/monster-wolf/rigged.fbx`) | Proper horizontal wolf, textured, standing on all fours |
| Shipped pack, **Idle1** mid-frame | Folded upright into a vertical cloak-like mass, tail hanging as a fin |
| Shipped pack, **Walking** mid-frame | Same vertical fold |
| Shipped pack, **Attack** mid-frame | Same vertical fold, one leg sticking out horizontally |

**Root cause — biped clips on a quadruped.** Meshy's rigger fitted the wolf
with the 28-bone *humanoid* template (bones literally named `Hips`, `Spine`,
`LeftArm`, `LeftForeArm`, `LeftHand`, `LeftUpLeg`, … — the raw
`api-models/monster-wolf/rigged.fbx` already carries this skeleton, so the
defect originates at the rigging step, not the pack merge). The skeleton was
bent to conform to the wolf's body (spine along the back, "arm" chains along
the rear body, "leg" chains on the front legs), so the rest pose is a correct
wolf — but every clip in the pack is from Meshy's humanoid animation library
(`Attack`, `Idle`, `Walking`, … authored for an upright biped). The moment
any clip plays, the bones rotate as a biped's: the spine stands vertical and
the body folds up into the cloak blob from the screenshot. The game always
plays a clip (idle rotation included), so the wolf is *never* seen in its
correct rest pose.

Secondary observations:

- The flat red smear in the screenshot is the sculpted rock base slab from
  the source art, which is part of the mesh (both wolves have it by design —
  flagged in `plans/2026-12-15-monster-minions-import.md` as a device-verdict
  item, not part of this defect).
- `boss-wolf` (Moonfang Alpha) carries the **same** humanoid skeleton and the
  same humanoid clip library, so it has the same defect. Its skinning map
  differs in detail (no `Spine*` vertex groups at all; body mass rides on
  `Hips`/`headfront`/shoulder groups), so its clips are authored against its
  own rig measurements, not copied from the regular wolf's.
- The PR #110 import plan recorded the wolf as "render-verified (Idle pose)…
  deformation is coherent" — that check evidently did not cover animated
  frames across the clip set. This fix re-verifies **every** clip at multiple
  frames before import (below).
- Meshy's API rigging only offers the `unity_humanoid` skeleton template
  (connector doc), and the web rigger force-fit the same template — so
  re-rigging through Meshy would reproduce the defect. This is the same
  quadruped limitation that made Meshy refuse the ant outright; the wolf
  failed silently instead of refusing.
- `Monster3D.cs` / `MonsterModels.cs` registration is **not** implicated:
  Generic rig, bounds-based height normalization and ground offset work the
  same for the (correct) goblin; the wolf's normalized height is right —
  only its animated shape is wrong.

## Fix

Keep the good parts — the generated meshes, textures, the conforming
skeletons and their skin weights are all correct in rest pose. Replace only
the motion: author quadruped clips directly on each wolf's own skeleton in
Blender (procedural keyframing driven by measured bone roles — see
`tools/models/author_quadruped_clips.py`), then rebuild both packs through
the repo's own `tools/models/merge_monster.py`, so the export settings, axis
conversion and clip names are byte-for-byte the pipeline's own.

Clips authored per wolf (game names after `CLIP_MAP`): `Idle`, `Idle1`,
`Idle2`, `CombatIdle`, `Walking`, `Running`, `Attack`, `DoubleCombo`,
`TripleCombo`, `HitReaction`, `Dead`, `Victory`, `Skill1`, `Skill2`,
`RegularJump` — the same 15 takes the shipped packs carry. Bite impacts are
placed on the frames `MonsterModels.ImpactDelay` already assumes
(Attack ≈ f32 @30 fps, DoubleCombo first hit ≈ f19, TripleCombo ≈ f23), so
no code or timing changes are needed.

Bone roles are **measured per rig** before authoring (weighted vertex-group
centroids + single-bone rotation probe renders), because the two wolves'
skinning maps differ. Probe renders: `~/workspace/wolf-diag/`.

## Verification

- Every clip of both rebuilt packs rendered from the *merged* FBX (not the
  authoring file) at its key frames (idle holds, gait mid-strides, impact
  frames, jump apex, death hold, howl) and eyeballed against the source
  art: wolf stays horizontal, head/legs/tail readable in all of them.
  Animated bounds now read height ≈2.0 / minz ≈0, against the shipped
  pack's 3.46 / −0.93. Two authoring bugs were caught by this rendering and
  fixed on the way: Blender pose bones default to quaternion rotation
  (probes measured nothing until set to XYZ), and the Hips bone's location
  axes are rotated relative to the world, so clip root offsets are
  converted through a measured basis matrix (the first Dead take
  "descended" upward before that fix).
- Before/after sheets saved for Subarna (paths in the PR description).
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with 0 errors
  (`DOTNET_ROOT=~/workspace/.dotnet`).
- No code changes: `MonsterModels`, `MonsterModelSetup`, `MonsterModel3D`
  untouched; clip names, bone count (28) and tris unchanged, so the existing
  `.meta` importer configuration and generated controllers stay valid.
- Meshy credits spent: **0** (no regeneration — the fix is clip authoring).

## Out of scope / follow-ups

- The drake is the other quadruped-bodied monster on a Meshy rig; it was not
  part of this report and is not touched here. Worth the same clip audit
  separately.
- Device verdict remains Subarna's gate for the in-game read (and for the
  rock-base question noted above).
