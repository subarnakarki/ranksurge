# Monster clip completion — demon, boss-demon, boss-orc, golem, boss-golem (2026-12-15)

## Symptom

The model QA gate sweep (`~/workspace/your_files/model-qa-sweep-2026-12-15.md`,
PR #142) found five monster packs whose shipped FBXs are missing clips the
controller builder looks up. `MonsterModelSetup`'s one-shot builder skips a
missing clip *silently* (the PR #134 failure mode), so:

- **demon, boss-demon** ship with only Idle / Running / Walking — no Attack,
  DoubleCombo, TripleCombo, HitReaction, Dead, Victory, or idle variants at
  all. In game the demon idles while "attacking" and cannot play a death.
- **boss-orc** has HitReaction, Idle, RegularJump, Running, Victory, Walking —
  no Attack, DoubleCombo, TripleCombo, Dead, or idle variants: no attack or
  death states.
- **golem, boss-golem** are missing HitReaction and Victory (and RegularJump —
  see the expected set below).

## Expected set

The gate's clips-complete standard for monsters (`plans/2026-12-15-model-qa-gate.md`,
rule 5): the slot clips `Attack` / `DoubleCombo` / `TripleCombo`
(`MonsterModels.SlotClip`), the idle variants `Idle1` / `Idle2` / `CombatIdle`
(`MonsterModels.Idles`), and the fixed-name clips `Idle`, `HitReaction`,
`Dead`, `Running`, `Walking`, `Victory`. The healthy packs (orc, boss-goblin,
wraith, …) ship exactly the 15-take standard library set — those 12 plus
`RegularJump`, `Skill1`, `Skill2` — all from the same two Meshy clip tasks per
model (clips-a: 10 actions, clips-b: 3 actions) plus the rig's Walking/Running.
This fix restores the full 15 in every pack, matching the healthy siblings
take for take, frame range for frame range.

## Diagnosis — the clips exist; the merges were partial

Blender inventory (headless, `list_actions.py`) of the shipped FBXs vs the
source packs in `~/workspace/api-models/`:

| pack (api-models dir) | shipped clips | source pack takes |
|---|---|---|
| demon (`monster-demon`) | Idle, Running, Walking | clips-a 10 + clips-b 3 + Walking + Running = 15 |
| boss-demon (`boss-demon`) | Idle, Running, Walking | 15 |
| boss-orc (`boss-orc`) | HitReaction, Idle, RegularJump, Running, Victory, Walking | 15 |
| golem (`monster-golem`) | 12 (all of clips-a + Walking + Running) | 15 |
| boss-golem (`boss-golem`) | 12 | 15 |

Every source pack is complete, with frame ranges identical to the healthy
packs (Attack 1–85, DoubleCombo 1–86, TripleCombo 1–131, Dead 1–90,
HitReaction 1–50, Victory 1–257, Idle 1–121, …). No Meshy generation is
needed and no rig task needs re-running. **Meshy credits: 0 (API pool
untouched).**

The clips were lost at *merge* time, by the FBX exporter, and the merge's own
summary recorded it: the clip files carry curves for five leaf "End" bones
(`HeadEnd`, `LeftMiddleDistalEnd`, `LeftToesEnd`, `RightMiddleDistalEnd`,
`RightToesEnd`) that the rigged exports don't have (noted as harmless in
`plans/2026-12-14-monster-model-import.md` — the bones carry no skin weight).
They are not harmless at export: Blender 4.2's FBX exporter
(`fbx_animations` → `validate_actions`) silently skips any non-active action
whose fcurve paths do not all resolve on the armature, and an "End" bone
path does not resolve. Per pack, the merge summary's `missing_bones` map
predicts the shipped gaps exactly:

- demon, boss-demon: every clips-a and clips-b action carries End curves →
  all dropped; only the exporter's unvalidated active action (Idle) and the
  rig's own Walking/Running survived.
- golem, boss-golem: only the clips-b actions carry End curves → exactly
  HitReaction / RegularJump / Victory missing.
- boss-orc: only the clips-a actions carry them → all of clips-a dropped
  except the active Idle; clips-b survived whole.

(Verified experimentally: a stock re-merge of monster-demon reproduces the
3-action shipped file byte-size-exact in structure, while monster-orc —
whose clips carry no unresolvable paths for its rig — re-merges to all 15.)

All five rigs are the 28-bone `unity_humanoid` template (per
`monster-rig-tasks.json`) and the models are bipeds — the library clips are
authored on these rigs, unlike the quadruped packs (wolf/drake/ant), which
this change does not touch.

Impact timing needs no code change: `MonsterModels.ImpactDelay` (Basic
1.07 s ≈ frame 32, Skill 0.63 s, Ultimate 0.77 s at 30 fps) was measured on
these same library clips, and the restored takes are those clips.

## Fix

1. **`tools/models/merge_monster.py`**: when gathering a clip, also drop
   fcurves whose bone is absent from the rig (the merge already drops
   non-`pose.bones` curves and already computes the absent set for its
   summary). The dropped curves could never bind; leaving them in is what
   made the exporter discard the whole action. This fixes the tool for every
   future monster merge, not just these five packs.
2. **Re-merge the five packs** with the fixed tool:

```
blender -b --factory-startup -noaudio --python tools/models/merge_monster.py -- \
    <api-models pack dir> unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx
```

No game code, no `.meta`, no test changes. The pre-existing clips in each
shipped FBX come from these same source takes, so they stay frame-identical
(verified below); only the missing takes are added.

## Verification

- Merged output inventory: 15 actions per pack, names and frame ranges equal
  to the healthy-pack table; merge summary `missing_bones` shows only the
  known harmless leaf "End" bone curves noted in
  `plans/2026-12-14-monster-model-import.md`.
- Mesh unchanged: tri count of each merged FBX equals the shipped FBX's.
- Pre-existing clips unchanged: Idle / Running / Walking (and clips-a or
  clips-b subsets where shipped) keep their exact frame ranges.
- Renders from the *merged* FBXs at key frames — Attack impact (≈f32),
  DoubleCombo, TripleCombo, HitReaction, Dead final hold, Victory — eyeballed
  for coherence (biped stays a biped; no fold, no spin).
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors. The
  authoritative clips-complete check is the CI `editmode` job
  (`ModelQaTests`, PR #142) once that lands; this PR's own CI runs the
  existing monster tests.

## Outcome (2026-12-15)

Done as planned. All five packs re-merged with the fixed tool; every merged
FBX re-imports with the full 15 actions at the healthy frame ranges (Attack
1–85, DoubleCombo 1–86, TripleCombo 1–131, Dead 1–90, HitReaction 1–50,
Victory 1–257, Idle 1–121, Idle1 1–57, Idle2 1–129, CombatIdle 1–51,
RegularJump 1–57, Skill1 1–33, Skill2 1–40, Running 1–20, Walking 1–32).
Meshes unchanged — tri counts equal the shipped FBXs exactly (demon 34,471;
boss-demon 33,516; boss-orc 30,988; golem 29,808; boss-golem 32,317) — and
every previously shipped clip keeps its exact frame range. Clips added:
demon and boss-demon +12 each (all but Idle/Running/Walking), boss-orc +9
(Attack, CombatIdle, Dead, DoubleCombo, Idle1, Idle2, Skill1, Skill2,
TripleCombo), golem and boss-golem +3 each (HitReaction, RegularJump,
Victory). No action IDs were requested and no rig tasks were re-run — the
Meshy library takes were already in the packs; **credits spent: 0 (API pool
untouched)**.

Render verification (Blender clay renders of the *merged* FBXs,
`~/workspace/monster-clip-fix-renders/`): Attack at the f32 impact frame,
DoubleCombo f19, TripleCombo f23, HitReaction f25, Dead f90 final hold,
Victory f100, RegularJump f28, CombatIdle f25 — every restored clip poses
its model as a coherent biped (demon lunging with claws and wings spread,
collapsed on its side in Dead; boss-orc mid weapon-swing, flat in Dead;
golems flinching and raising both fists in Victory). No folds, no spins.

Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors.

Follow-up worth its own change: `merge_hunter.py` has the same latent trap —
it strips non-`pose.bones` curves but not absent-bone curves, so a hunter
pack whose clips carry End-bone curves for a rig that lacks them would lose
actions the same silent way. Not touched here (no hunter pack is known to be
affected; the roster is clip-complete per the sweep).

## Merge gate

Per `AGENTS.md` ("no screenshots, no merge"), this PR must not merge until
in-engine screenshots of the five models (idle + attack) are attached — the
capture workflow's `ModelQaShots` output (PR #142) or this PR's capture run
provides them. Blender renders in this plan's verification do not satisfy
that rule; Subarna's device verdict remains the final visual gate.
