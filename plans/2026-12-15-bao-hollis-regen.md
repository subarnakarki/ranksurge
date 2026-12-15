# Regenerate Bao and Hollis in neutral stance (2026-12-15)

## Problem

The 2026-12-15 stance audit (`~/workspace/your_files/hunter-stance-audit.md`)
found **bao** and **hollis** were generated mid-action-pose, so the pose is
baked into the mesh and every idle in their packs inherits it:

- **bao** — every battle idle (Idle1, Idle2, CombatIdle) is a deep squat,
  heels raised; even the raw Idle is hunched. He only stands tall in Victory.
- **hollis** — Idle1/Idle are a forward-hunched stoop; CombatIdle is a full
  squat. Victory proves the rig can stand straight.

An idle-swap (PR #118/#121 style) cannot fix either: there is no upright idle
in their packs to swap to. The models must be regenerated from a neutral
standing source.

## Source images

Both portraits (`~/workspace/ranksurge-art/new/hunter-bao.png`,
`hunter-hollis.png`) are full-body but action-posed (Bao mid rope-dart swing,
legs in a wide fighting stance; Hollis two-handed hammer grip across the
body). Generating from them directly is what caused the current defect, so
each gets a **neutral full-body standing version** first (same character,
same outfit, relaxed upright stance, arms at sides / weapon held down),
reviewed for identity and complete legs before any Meshy spend:

- `~/workspace/api-models/bao-v2/bao-neutral.png` — Bao standing upright,
  rope dart held down in his right hand, rope in a short tidy coil (the
  portrait's frame-filling rope loop meshed into wild strands last time).
- `~/workspace/api-models/hollis-v2/hollis-neutral.png` — Hollis standing
  upright, sledgehammer held down at his side in one hand (his mesh carries
  the hammer in-hand; the game adds only a tip marker for modeled weapons
  and a code-built prop for the rest — same arrangement as the shipped pack).

## Meshy pipeline (per hunter, API pool)

Same recipe as the Ines regen (PR #125):

1. Image-to-3D from the neutral source: `meshy-t3-preview` + `meshy-7`,
   target 15,000 quads (20 cr).
2. Render-verify the unrigged model against the portrait: identity, anatomy,
   and a **neutral stance** — an action-posed result is rejected and
   regenerated (max 3 tries).
3. Rig: `unity_humanoid`, **1.9 m** — the height both shipped rigs used
   (Bao's shipped rig task confirms 1.9 m), so game scale is unchanged (5 cr).
4. Standard 13 clips `[0, 4, 8, 11, 12, 17, 18, 89, 92, 105, 178, 412, 466]`
   in two animation requests, 10 + 3 (39 cr). Download the skinned
   walking/running FBXs from the rig, not the armature-only variants.
5. Merge with `tools/models/merge_hunter.py` (no `--chest-sway` — adult male
   hunters): expect 28 bones, 15 clips.
6. Render-verify the merged FBX animated: **Idle1 must read as an upright
   standing idle**, plus Walking and Attack checks.

Expected spend: 64 cr per hunter (128 total) plus any rejected re-gens.

## Import

- Replace `unity/Assets/Ranksurge/Models/Hunters/<id>/<id>.fbx` with the
  merged FBX; re-extract `<id>-base.jpg` from the new GLB. The flat normal
  and metallic-smoothness maps are content-independent placeholders and stay.
- **Bao** carries his rope dart in-mesh (`ModeledWeapons` in
  `HunterModels.cs`): re-measure the tip on the new FBX
  (`measure_tip2.py`, farthest RightHand-skinned point) and update his entry
  if it moved. **Hollis** has no modeled-weapon entry — nothing to update.
- Both keep their `Api()` rig entries (same clip set and timings).
- Local gate: CoreTests, GameCheck, UgsCheck builds at 0 errors.

## Outcome

Both hunters regenerated first-try and imported on `zara/bao-hollis-regen`.

- **Bao** — gen `01a27aed-0d8d-76c4-b9fb-fac4a3e4cb34` (12,146 faces) from
  `bao-neutral.png`; rig `01a27aee-74f2-722f-8c7a-858de96f3852`; clips
  `01a27aef-2f22` (a) / `01a27aef-2eca` (b). Merged: **28 bones, 15 clips,
  21,764 tris**. Animated Idle1 render: **upright standing idle** (was a deep
  squat in every idle); Walking upright mid-stride. Rope-dart tip re-measured
  on the new FBX: (−0.0647, 0.4939, 0.3227) → **(0.1982, 0.3524, 0.0648)** —
  the dart now hangs from the coil in his hand instead of extending in the
  old swing pose.
- **Hollis** — gen `01a27aed-0dab-757f-936e-7ee07e3f6b26` (16,518 faces) from
  `hollis-neutral.png`; rig `01a27aee-74b8-708d-866a-b502809020ea`; clips
  `01a27aef-2e97` (a) / `01a27aef-2f69` (b). Merged: **28 bones, 15 clips,
  30,200 tris**. Animated Idle1 render: **upright standing idle** (was a
  forward-hunched stoop); Walking upright mid-stride. No modeled-weapon
  entry to update.
- Both unrigged models were render-verified against their portraits before
  rigging (identity, anatomy, neutral stance — front/back review renders in
  `~/workspace/api-models/<id>-v2/`). Both Attack renders show the shared
  clip's mid-swing pelvis dip — the roster-wide clip trait the audit already
  documents, not a baked stance.
- Base textures re-extracted from the new GLBs (2048×2048 JPEG, same as
  shipped); normal / metallic-smoothness placeholders unchanged.
- Credits: **128 spent** (64 per hunter: 20 gen + 5 rig + 39 clips, each
  confirmed in its task record), no re-gens needed. (Pool read 1,461 before
  this work and 3,945 after — it was topped up independently in between.)
- Local gate: CoreTests, GameCheck, UgsCheck — 0 errors each.
