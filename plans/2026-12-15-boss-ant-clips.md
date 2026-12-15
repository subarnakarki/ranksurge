# Boss-ant clip fix — boss-ant (and the minion ants) deform in every shipped clip

**Date:** 2026-12-15 · **Branch:** `zara/boss-ant-clips` (stacked on
`zara/wolf-model-fix`, PR #141 — this fix reuses its clip-authoring tool) ·
**Status:** done — PR opened, not merged (separate review follows)

## Symptom (QA gate sweep, PR #142)

The model QA sweep (`~/workspace/your_files/model-qa-sweep-2026-12-15.md`)
measured the shipped boss-ant pack against the gate's monster pose-sanity
formulas (`ModelQaTests.cs`, branch `zara/model-qa-gate`): idle ground drift
**−23.8%** of bind height (gate band ±10%), idle span **1.30×** bind (band
≤1.25×). Healthy monsters sit at drift −4.0%…+0.1%, span 1.05–1.13×. Per
PR #111 the regular ant unit renders this same model scaled down, so the
deformation shows for minion ants too.

## Diagnosis (measured, not guessed)

The gate formulas were re-run in Blender on the shipped pack
(`Assets/Ranksurge/Models/Monsters/boss-ant/boss-ant.fbx`) and reproduce the
sweep exactly — **drift −0.238, span 1.303, FAIL** — and the same script
reproduces the sweep's wolf (−0.465 / 1.729) and goblin (+0.001 / 1.053,
PASS) numbers, so the measurement itself is trustworthy. (Two measurement
traps were hit and fixed on the way: imported pose bones are quaternion-mode,
so a "bind pose" reset must zero every rotation channel without switching
modes, or the reset silently does nothing / kills the action fcurves.)

Per-clip bounds of the shipped pack at key frames (bind: height 2.80,
min z 0.00; renders in `~/workspace/ant-diag/`):

| Clip @ frame | Height | Min z | Read |
| --- | --- | --- | --- |
| Idle1 @ 29 (the gate's idle) | 3.65 | −0.61 | hunched, sunk 0.61 under its own ground |
| Idle @ 61 | 3.19 | −0.31 | sunk |
| Walking @ 16 | 3.01 | +0.05 | abdomen swung/puffed |
| Running @ 10 | 2.87 | +0.06 | near bind — the least deformed |
| Attack @ 32 (impact) | 3.65 | −0.27 | body flung diagonally, crest overhead |
| DoubleCombo @ 19 (impact) | 3.73 | −0.18 | stretched |
| TripleCombo @ 80 | 3.03 | −0.30 | sunk |
| HitReaction @ 10 | 4.25 | −0.71 | stretched to 1.5× bind height, sunk |
| Dead @ 60 | 1.76 | +0.12 | crushed to 63% of bind height |
| Victory @ 60 | 4.32 | −0.64 | stretched and sunk |
| Skill1 @ 16 | 3.02 | −0.34 | sunk |
| CombatIdle @ 30 | 3.31 | −0.46 | sunk |

**Root cause — same as the wolves, different body plan.** Meshy rigged the
boss-ant with the same 28-bone *humanoid* template (bones literally named
`Hips`, `Spine`, `LeftArm`, `LeftUpLeg`, …) and the pack shipped with
Meshy's humanoid library clips. One correction to the assumption this task
started from: the boss-ant is **not a quadruped and has no six-legged gait
to restore**. The generation art (`api-models/boss-ant/boss-ant-review.png`)
and the bind pose show an upright bipedal ant brute — head with crest and
antennae, clawed arms, digitigrade legs — carrying a large segmented
abdomen behind the pelvis. Only four limbs exist and only four are boned.
What the biped library clips do to it:

- The abdomen's mass blends across `Hips`/`Spine02`/`Spine01` (weight sums
  1148 / 641 / 411, almost no dominant vertices — it is a blended mass, not
  a rigid tail), so the library clips' pelvic rotations and deep crouches
  whip it around and drive it through the floor.
- Spine pitches authored for a human torso stretch the 2.8-unit body to
  1.30× its bind span in idle and up to 4.3 units tall in Victory.

**The skeleton itself is healthy** — this is not the fused-skinning case:
left/right vertex groups are cleanly mirrored (dominant-vertex counts
UpLeg 1356/1351, Leg 487/665, Foot 341/285, Hand 1161/1112), every one of
the 16,665 vertices is fully weighted (0 with total weight < 0.9), toes sit
at z 0.000 in bind. Meshy's API rigging offers only the `unity_humanoid`
template, so re-rigging would reproduce the same rig; the mesh, skeleton
and skin weights are all correct in rest pose — only the motion is wrong,
exactly the wolf situation.

## Fix

Same approach as PR #141: keep mesh, textures, skeleton and skin weights;
replace only the motion. Author clips procedurally in Blender on the
boss-ant's own skeleton, with bone roles **measured** per rig (the wolf
tool's probe method), then rebuild the pack through the repo's own
`tools/models/merge_monster.py`. The tool
(`tools/models/author_quadruped_clips.py`) gains an `ant` profile: its own
measured driver table (spine/head pitch, claw-arm swing/fold, leg
swing/fold) and clip designs matched to this body plan — **Hips rotation
stays at zero in every clip** (abdomen stability), Hips location excursions
stay small, spine pitches stay ≤ ~0.1 rad outside attacks. No tripod gait:
the rig has no third leg pair to gait with.

All 15 takes, at the shipped packs' exact frame counts (30 fps): Idle 121,
Idle1 57, Idle2 129, CombatIdle 51, Walking 32, Running 20, Attack 85,
DoubleCombo 86, TripleCombo 131, HitReaction 50, Dead 90, Victory 257,
Skill1 33, Skill2 40, RegularJump 57. Impact frames stay where
`MonsterModels.ImpactDelay` already assumes them (Attack f32,
DoubleCombo first hit f19, TripleCombo first hit f23), so no code or
timing changes are needed. Idle1 — the clip the gate samples — is authored
near bind on purpose: minimal sway, no crouch.

## Verification

- Gate formulas re-run on the rebuilt pack: drift and span must land in
  the healthy band (drift ≥ −4%, span ≤ 1.13×), attack dip inside
  [0.5, 1.1].
- Every clip of the rebuilt pack rendered from the *merged* FBX at key
  frames (idle holds, gait mid-strides, impact frames, death hold) and
  eyeballed: upright brute, abdomen trailing clear of the floor, claws
  readable.
- Before/after sheet saved for Subarna next to the wolf sheets
  (`~/workspace/ant-fix-renders/`).
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with 0 errors
  (`DOTNET_ROOT=~/workspace/.dotnet`).
- No code changes: `MonsterModels`, `MonsterModelSetup`, `MonsterModel3D`
  untouched; clip names, bone count (28) and tris unchanged, so the
  existing `.meta` importer configuration and generated controllers stay
  valid. The regular ant inherits the fix automatically (same model,
  PR #111).
- Meshy credits spent: **0** (no regeneration — clip authoring only).

## Out of scope / follow-ups

- Device verdict remains Subarna's gate for the in-game read.
- The drake's pose collapse (sweep: −18.5% / 1.35×) is the same class and
  is being audited separately; demon/boss-demon/boss-orc/golem clip
  *completeness* failures are a different defect (missing takes, not bad
  motion) and are not touched here.

## Outcome

- **Drivers measured** on the ant rig (all 12 resolved, distinct bones):
  torso_pitch → Spine02 (0.474), body_pitch → Spine (0.428), head_pitch →
  Head (0.349), snout → headfront (0.067), arm_l/r → LeftArm/RightArm
  (1.014/1.004), claw_l/r → LeftForeArm/RightForeArm (0.566/0.549),
  swing_l/r → LeftUpLeg/RightUpLeg (1.232), fold_l/r → LeftLeg/RightLeg
  (0.962/0.965). Table: `~/workspace/ant-pack/boss-ant-drivers.json`.
- **Gate formulas on the rebuilt pack: drift +0.000, span 1.000×,
  attack dip 1.000 — PASS**, dead centre of the healthy band (was −0.238 /
  1.303× / 0.683). Per-frame bounds across all 15 clips stay at height
  2.67–2.86 with min z ≥ −0.04 outside the death hold (shipped: heights to
  4.32, min z to −0.71). RegularJump's apex is genuinely airborne
  (min z +0.27).
- **Every clip render-verified** from the merged FBX at key frames
  (renders: `~/workspace/ant-diag/new-ant-*.png`): upright brute in all of
  them, abdomen trailing level and clear of the floor, claw swipes land on
  the registered impact frames, gait mid-strides read as a heavy biped
  stride. Dead is a slumped collapse — head hung, legs folded, claws
  tucked; its lowest point sits ~0.2 into the ground plane, which reads as
  the corpse resting on the floor rather than deformation (the gate does
  not sample Dead; device verdict is the final call).
- Before/after sheet: `~/workspace/ant-fix-renders/boss-ant-before-after.png`.
- Pack invariants: 28 bones, 33,290 tris, 16,665 verts — identical to the
  shipped pack; all 15 clip names and frame counts identical;
  `merge_monster.py` reported no missing bones; `.meta` untouched.
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with **0 errors**.
  Unity edit-mode tests run in CI on the PR (the PR #142 gate suite is
  expected to flip boss-ant from red to green there once both land).
- Meshy credits spent: **0**.
