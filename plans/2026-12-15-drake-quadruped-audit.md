# Drake quadruped audit — Starfall Drake + Eclipse Wyrm (boss-drake)

**Date:** 2026-12-15 · **Branch:** `zara/drake-quadruped-audit` · **Status:** done — PR open, awaiting independent review + device verdict

## Why

PR #141 proved the two wolves shipped with Meshy's humanoid *library* clips on
a humanoid template skeleton bent into a quadruped: the rest pose is a correct
wolf, but any playing clip folds the body upright into a blob. The drake is the
other quadruped-bodied monster on a Meshy rig, and the wolf plan flagged it for
the same audit. This plan covers `drake` (Starfall Drake) and `boss-drake`
(the Hollow Sun boss, Eclipse Wyrm — `GameData` Hollow Sun `bossMonsterId` is
`drake`, so its boss model key is `boss-drake`).

## Diagnosis (render-proven, not guessed)

Renders of the shipped packs (`Assets/Ranksurge/Models/Monsters/drake/drake.fbx`,
`boss-drake/boss-drake.fbx`) with `~/workspace/scripts/render_unit.py`, plus
skeleton/skin probes (`~/workspace/drake-diag/`). Both packs carry the same
28-bone humanoid template as the wolves (`Hips`, `Spine`, `LeftArm`,
`LeftUpLeg`, …) and the same humanoid library clip set (identical clip names
and frame counts: Idle 121, Attack 85, DoubleCombo 86, TripleCombo 131,
Victory 257, …). The generation GLBs and rigged rest poses are correct
creatures — the defect is in the motion, exactly as with the wolves.

**`drake` — DEFECTIVE.** The generated model is a winged quadruped (four legs,
horizontal body, wings folded/raised, long tail). Under the library clips:

| Pose | Result |
| --- | --- |
| Rest pose / generation review render | Proper horizontal quadruped drake |
| Idle mid-frame | Body pitched up diagonally, rearing |
| Walking mid-frame | Body reared ~45°, front legs dangling — a biped gait |
| Attack impact (f32) | Tangled airborne knot: body inverted, legs splayed, tail whipped over the top |
| DoubleCombo (f19) | Rearing biped stance, tail looped in a ring beneath |
| Victory (f129) | Standing upright like a biped, tail looped over the head in a full ring (the tail rides a chain the clip raises like an arm) |

**`boss-drake` — DEFECTIVE.** The Eclipse Wyrm model is a serpent: upright
S-curved torso, two arms, wings, and a long coiled tail instead of legs. Its
upright torso tolerates the biped idles better than the drake's (no blob), but
the action clips thrash it:

| Pose | Result |
| --- | --- |
| Rest pose | Correct wyrm: coiled tail, torso raised, eclipse disc behind the head (part of the model, per the source art) |
| Attack impact (f32) | Body stretched horizontally into a sprawled knot, torso elongated |
| DoubleCombo (f19) | Torso corkscrewed sideways, tail lashed diagonally |
| TripleCombo (f23) | Torso twisted, tail looped across the body |
| Victory (f129) | One arm raised in the biped victory pose, body stretched tall |

## Screening of the other monster packs

Skeleton first (a pack is suspect only if the generic template is bent to a
non-biped body), then renders for the suspects:

| Pack | Skeleton | Body | Verdict |
| --- | --- | --- | --- |
| demon, goblin, golem, orc + boss-demon, boss-goblin, boss-golem, boss-orc | Proper humanoid (Spine/Chest/UpperChest/UpperArm/LowerLeg names) | Biped | **Clean** — humanoid clips are correct for them |
| wolf, boss-wolf | Generic template | Quadruped | Defective — fixed in PR #141 |
| drake, boss-drake | Generic template | Quadruped / serpent | **Defective — fixed here** |
| wraith | Generic template | Floating robe, no limbs | **Same mechanism, milder** — Idle reads fine (ghostly lean), Walking bends the robe into a crescent, Attack stretches it horizontally into a smear. Not fixed here; needs its own authored-clip pass (follow-up below) |
| boss-ant | Generic template | Semi-upright insectoid (rearing thorax, trailing abdomen, arms with blade claws) | **Screened, no defect** — the body is semi-upright by design, so the biped clips read as rears and lunges, not folds (renders: `~/workspace/drake-diag/screen/`) |

## Fix (as built — the PR #141 approach)

Keep the meshes, textures, conforming skeletons and skin weights (all correct
in rest pose). Replace only the motion: author body-plan-correct clips
directly on each pack's own skeleton in Blender, then rebuild through
`tools/models/merge_monster.py` so export settings, clip names and frame
counts are the pipeline's own. Bite impacts stay on the frames
`MonsterModels.ImpactDelay` already assumes (Attack f32, DoubleCombo first
hit f19, TripleCombo f23 @30 fps) — **no code changes**.

Tooling: `tools/models/author_quadruped_clips.py` — the tool PR #141 added
for the wolves (PR #141 has since merged) — is extended here with two
profiles, because the drakes' bone roles differ from the wolves' (roles are
*measured* per rig by the tool's measure mode, never assumed from names):

- **`drake` profile** — quadruped drivers (body/head pitch, front-leg swing +
  fold, hind steps, raised-wing flap, tail sway). Measured skinning map:
  UpLeg chains = front legs; RightLeg/RightFoot chain runs under the body to
  the hind foot + tail base; the raised wing rides the RightArm chain; the
  folded wing + tail ride the LeftArm/LeftHand chain.
- **`wyrm` profile** (boss-drake) — serpent drivers (body/head pitch, lateral
  sway for slither, claw swipes on the real arms, wing flap via shoulders,
  tail sway/lift on the leg chains that run down the tail coil).

Clips authored per pack (library take names, shipped frame counts): Idle,
Idle_02, Idle_03, Combat_Stance, Walking, Running, Attack,
Double_Combo_Attack, Triple_Combo_Attack, Hit_Reaction, Dead, victory,
Skill_01, Skill_02, Regular_Jump — the same 15 takes the shipped packs carry.
The gait takes are exported as the pack's `walking.fbx`/`running.fbx`, so
`merge_monster.py` picks them up exactly where it used to pick up Meshy's.

Measured-driver notes (measure mode output, both rigs):

- `drake`: 13/14 drivers resolved. `hind_r` fell below threshold (the
  RightFoot vertex group *is* the foot, so its own bone barely moves its
  centroid); the right-hind step rides the `rear` driver inverted instead.
  The Dead pose was tuned after the first render pass (deeper hips drop,
  gentler RightFoot twist).
- `wyrm`: all 11 drivers resolved at good strength (tail sway 1.18 m/rad —
  the tail coil is the wyrm's most expressive chain, as designed).

## Verification (done)

- Every clip of both rebuilt packs rendered from the *merged* FBX at key
  frames (18 frames per pack: rest, idles, combat stance, both gaits, all
  three attack impact frames, both skills, jump, hit reaction, death,
  victory) and eyeballed. All read as the correct creature: quadruped gait
  with diagonal leg phases for the drake, slither-sway for the wyrm, bites
  on the impact frames, no folds, no biped rearing, no tail rings.
- `merge_monster.py` summaries for both packs: 28 bones, all 15 actions at
  exactly the shipped frame counts, `missing_bones: {}`.
- Before/after sheets in the wolf-fix pattern: `~/workspace/drake-fix-renders/drake-before-after.png`
  and `boss-drake-before-after.png` (BEFORE shipped vs AFTER authored:
  idle, attack, walking).
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with 0 errors.
- No code changes: `MonsterModels`, `MonsterModelSetup`, `MonsterModel3D`
  untouched; clip names, bone count (28) and frame counts unchanged.
- Meshy credits: **0** (no regeneration — clip authoring only).
- Per repo rule 8, in-engine captures and Subarna's device verdict remain
  the final gate (CI capture job on this PR + device check).

## Out of scope / follow-ups

- **Wraith**: same defect mechanism, milder presentation. Recommend the same
  authored-clip treatment as its own change (its robe body needs glide/sway
  clips, not gaits).
- Device verdict remains Subarna's gate for the in-game read.
