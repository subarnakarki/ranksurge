# Model QA gate — numeric checks, in-engine screenshots, and a roster sweep

Version 1.1 (2026-12-15). History: 1.0 — first version: the gate design, the
threshold calibration, the capture tooling, the merge checklist, and the
retroactive sweep of every current model. 1.1 — calibration revised against
the sweep's measurements: the proportions check now measures the body
fraction the runtime's bounds normalization actually renders (see
Calibration), the attack-dip band is set from the roster's 55%-sample range,
and the monster pose bands are recorded.

> **Since 2026-12-23** CI no longer runs captures (`capture.yml` is gone, see
> [the plan](2026-12-23-remove-capture-jobs.md)). A model PR attaches rendered previews instead. `ModelQaShots` can still be
> run by hand from a Unity editor (Test Runner, Play Mode); its sheets land in `capture/model-qa/`.

## Why this exists

Every model defect found on 2026-12-15 was caught by Subarna's phone, not by
any check that ran before merge:

- Kai's S-rank dagger rendered at ~1 cm in the built player — the weapon FBXs
  declare centimetre units over metre-scale vertices, so Unity stores the
  geometry at 0.01× under a 100× root scale, and the runtime overwrote that
  root scale (PR #133). Blender reads the FBX values at face value, so every
  Blender-side check passed.
- Kai's regenerated packs dropped his slotted clips (ChargedGroundSlam,
  WeaponCombo, ShieldPushLeft). `HunterModelSetup.OneShot` skips a missing
  clip *silently*, so Kai shipped with no Ultimate state at E/D/C/B/S and no
  Skill at B/S. The one edit-mode test that asserts controller states caught
  it in CI (PR #134) — after it had already merged.
- Fused garment masses shipped for Odette, Anselm, Haru and Mina (PRs #132,
  #135): legs modeled as one solid cone, readable only in renders nobody was
  required to produce.
- Scale outliers shipped: Mina at +15% and Odette at +11% over the roster
  (stance audit, `~/workspace/your_files/hunter-stance-audit.md`).
- Anselm shipped floating, then sunk — grounding was eyeballed, never
  measured (PR #123, PR #135).
- Kofi's lightning spear dissolved to shards during generation (PR #128) and
  the breach wolf renders as a collapsed blob (fix in flight on
  `zara/wolf-model-fix`).

The pattern: verification happened in Blender, but the game breaks models in
Unity — importer units, controller slot mapping, runtime normalization. The
gate therefore checks the *imported* assets, in the editor, numerically, and
requires in-engine screenshots for the classes numbers cannot judge
(identity, garment anatomy). The canonical rule list is the Model QA section
of `AGENTS.md` (branch `zara/agent-rule-files`); this plan implements it and
does not restate it — where a rule and a check disagree, `AGENTS.md` wins.

## The gate

### Numeric checks — `ModelQaTests` (Unity edit-mode, CI `editmode` job)

New file `unity/Assets/Ranksurge/Tests/EditMode/ModelQaTests.cs`, following
the `HunterModelTests` pattern (generated assets built in `OneTimeSetUp` via
`HunterModelSetup.Apply()` / `MonsterModelSetup.Apply()` /
`WeaponPropSetup.Apply()`). Poses are measured by instantiating the generated
prefab, sampling clips with `AnimationClip.SampleAnimation`, and baking the
skinned meshes (`SkinnedMeshRenderer.BakeMesh`) — the same numbers the
runtime's bounds normalization sees, not Blender's.

| AGENTS rule | Check | Applies to |
|---|---|---|
| 5 — clips complete | Every clip named in the rig table (3 slot clips + every listed idle) exists among the FBX's imported clips, and the fixed-name clips the controller builder looks up (`Idle`, `HitReaction`, `Dead`, `Running`, `Walking`, `Victory`) exist too; the generated controller has Idle, Basic, Skill, Ultimate, Hit, Death, Run, Walk, Victory states, each one-shot state holding the clip the table names | 42 hunter rigs (36 hunters + Kai's 6 rank models) |
| 5 — clips complete | Same, against the standard monster set (`Attack` / `DoubleCombo` / `TripleCombo`, `MonsterModels.Idles`, `HitReaction`, `Dead`, `Running`, `Walking`, `Victory`) and the monster controller's states | 14 monsters |
| 3 — proportions | Body fraction — bind-pose percentile span (0.5th–99.5th of baked vertex heights) over full bounds span — × `BodyScales`, within ±8% of the roster median. This is the quantity the runtime renders: `Hunter3D` scales every model so its full bounds hit the unit height, so on-screen body size is body fraction × `BodyScales` | 42 hunter rigs |
| 4 — grounding | In the standing idle, (animated lowest vertex − bind-pose lowest vertex) + the model's `GroundOffsets` entry stays within ±0.03 model units — no float, no sink | 42 hunter rigs |
| 2 — anatomy in motion | Attack-mid height ÷ idle height inside [0.55, 0.92] (the shared Attack dip, rule 11; far below is a collapse, far above means the wrong clip is slotted or the pose cannot articulate) | 42 hunter rigs |
| 8 — quadruped pose sanity | In the standing idle, the lowest vertex drifts no more than ±10% of bind height from its bind-pose ground, and the idle span stays within ±25% of the bind span; attack height ratio within [0.5, 1.1] | 14 monsters |
| 2 — anatomy in motion | Both foot bones (`*LeftFoot`, `*RightFoot`) rest within 15% of body span above the model's lowest vertex in the standing idle — catches folded shins (Ines) and truncated legs (Pip), whose feet never reach the ground | 42 hunter rigs |
| 6 — weapon presence | For every `ModeledWeapons` entry, the named bone exists in the prefab and carries skinned vertices whose farthest reach matches the registered tip within 0.10 × model height | 13 modeled-weapon hunters |
| 7 — weapon prop scale | For every `WeaponProps` entry, the generated prefab's baked bounds × its authored root scale: Kai's blades measure 1.55 ± 10% along +Y from the grip origin (the registered reach in `Hunter3D.BuildKaiWeapon`); the chain link's largest dimension lands in [0.05, 0.30] | 7 props |
| 9 — registration | Base texture present and at least 512 px in both dimensions for every hunter and monster prefab (extends the existing non-null/≤2048 assertions) | 42 hunter rigs, 14 monsters |

What the numbers deliberately do **not** claim: identity (rule 1) and the
fused-garment read (rule 2) are visual. Odette's cone reads a body fraction
of 0.963 (−1.8% — dead average) and passes every number in this gate; she is
caught by the screenshot rule, not by a number. The plan says so rather than
pretending a threshold covers her.

### Calibration (measured, not guessed)

- **Height band ±8%.** `Hunter3D` normalizes every model to the same bounds
  height (`s = height × BodyScale / native`), so raw model height cancels;
  what renders differently is the body fraction — how much of the bounds is
  body. Measured at bind over the current roster, body fraction × `BodyScales`
  clusters −4.8%…+1.1% around the 0.981 median. The one outlier is Mina at
  −13.1%: her PR #135 pack is standard-proportioned (fraction 0.979) but the
  `BodyScales = 0.87` compensation tuned for her old all-body pack was never
  reverted, so she now renders ~13% short. ±8% sits between the cluster edge
  and that failure. (The stance audit's +15% for the old Mina pack is the
  same mechanism read from the other side: bounds that are almost all body.)
- **Grounding ±0.03.** Anselm's un-compensated idle float measured +0.035
  model units (stance audit hem −0.212 vs the FBX origin 0.247 above his
  soles; `HunterModels` records the same figure). His shipped compensation is
  `GroundOffsets = −0.02`, leaving +0.015 — inside ±0.03, while the
  un-compensated defect (0.035) is outside it. The sweep below re-measures
  every model's residual under this formula before the threshold is trusted.
- **Attack dip [0.55, 0.92].** AGENTS rule 11 records the shared Attack clip
  bottoming the roster at 0.66–0.76 of idle height at the clip's lowest
  point; sampled at 55% of the clip (this gate's sample), the current roster
  reads 0.61–0.87. The band keeps headroom both ways and still fails a
  collapse toward the floor and a pose that cannot articulate (~1.0).
- **Monster pose bands (drift ±10% of bind height, span ±25%).** The seven
  healthy monsters drift −4.0%…+0.1% in idle with spans 1.05–1.13× bind. The
  four collapsed ones — wolf (−46.5%, 1.73×), boss-ant (−23.8%, 1.30×),
  boss-wolf (−20.6%, 1.36×), drake (−18.5%, 1.35×) — sit far outside both
  bands; the thresholds sit in the empty middle.
- **Foot bones ≤15% of span.** A standing humanoid's foot bones sit at ankle
  height, ~4–8% of span. Ines's folded shins held her feet at knee height
  (~45%); Pip's truncated mesh has no feet at the ground at all.
- **Prop reach ±10%.** The blades were sculpted to the registered 1.55 reach;
  the PR #133 failure mode measures 0.0155 (100× off), so any tolerance in
  this range separates sculpting slack from the unit bug by two orders of
  magnitude.

### Reconciliation (first CI run, 49671315132 — gate vs Blender sweep)

The gate's first full CI run disagreed with the Blender sweep on three
hunters. All three were re-measured from the FBX files (raw binary parse +
Blender, both bind readings) and reconciled; the Blender replication of the
in-engine pipeline reproduces CI's numbers exactly (heights median 0.9672
vs CI 0.968; Haru 0.8295 vs CI 0.829), so the readings below are settled.

- **The prefabs are ~100× the sweep's scale.** Every hunter FBX stores metre
  geometry under ×100 node scales with `UnitScaleFactor` 1. Blender's
  importer cancels the ×100; Unity keeps it, so in-engine absolute numbers
  are centimetre-scale. Every check that compares an absolute value against
  a metre-calibrated band is broken by that factor; ratio checks (heights,
  dip, feet, all monster checks) are unaffected — which is why the monster
  failures matched the sweep exactly.
- **Bind ≠ rest.** Unity's prefab bind is the file's *stored pose*; the
  sweep measured the armature *rest pose*. The stored poses sit −1.4…−4.0
  points of percentile span from rest across the roster, and their lowest
  points sit off the rest ground by up to ±0.076 m. Any check whose
  reference is the bind (heights, grounding) reads a different quantity in
  each pipeline.
- **Haru (heights, CI 0.829) — the gate is right, the pack is irregular.**
  Her stored pose is folded: percentile span −11.7% vs her own rest pose,
  where the roster's stored poses sit −1.4…−4.0 points from rest. Her full
  span (1.890) and rest proportions (0.934) are normal and `Hunter3D`
  normalizes by full span, so she is not mis-sized on screen. Verdict: a
  stored-pose irregularity in the shipped pack — flagged for a model-side
  fix (re-export with a neutral bind) or acceptance as a known
  irregularity. Formula and ±8% band unchanged; on the in-engine quantity
  the roster clusters −6.9%…+2.0% around the 0.967 median, with Haru
  (−14.2%) and Mina (−13.2%, the known stale `BodyScales`) the only
  failures, in a clean gap below Silas (−6.9%).
- **Amara (grounding, CI −1.888) — gate bug, fixed.** −1.888 native units
  is −0.011 of her height, mid-roster: the absolute ±0.03 band was ~100×
  too tight in-engine (Amara is simply first in iteration order). The
  grounding check is now unit-free (residual ÷ bind height, offset added
  first in native units exactly as `Hunter3D` adds it) and the band is
  recalibrated to **±0.030 of height** from the measured in-engine
  distribution: the roster's idle settle clusters −0.0275…+0.0196 (long
  hems dip in idle roster-wide — the normal look), with Silas's hem at
  −0.0428 and Ezra at +0.0316 the outliers beyond the band. Ezra's is a
  stored-pose artifact of the same class as Haru's: his stored pose plants
  a toe 0.076 m below his idle ground (idle feet measured at −0.0176 m,
  normally grounded), so the game grounds him by the toe and his idle
  hovers — a model-side stored-pose fix, not a band problem. Note the
  rest-pose sweep's grounding failures do not transfer to this quantity:
  Calla (−0.0023) and Ines (+0.0004) sit dead centre in-engine.
- **Anselm (weapon reach, CI 3.059 vs registered 121.650) — gate bug,
  fixed.** The check mixed frames: the registered side took its height
  from the baked instance (~×100 space) while the reach pushed raw verts
  through the renderer's world matrix (a third transform). The registry
  data is correct — in the authored geometry frame Anselm's reach is
  1.382 vs registered 1.340 (diff 0.042, inside the ±0.190 tolerance),
  reproduced independently twice. The check now measures entirely in the
  authored frame (raw verts; that frame's own floor and height). Verified
  for all 13 modeled-weapon hunters under the fixed formula: 11 pass; the
  only failures are Bao (0.270) and Dex (0.231) — the known stale tips
  PR #143 re-registers (its values were derived under this same
  authored-frame, from-origin definition, so the two PRs agree).
- **Registry units finding (not fixed here — collides with PR #143).**
  `HunterModels.GroundOffsets` values are metre-denominated (Anselm
  −0.02; PR #143 adds Ines −0.043, Calla +0.02), but both consumers —
  `Hunter3D` (`(−bounds.min.y + GroundOffset) × s` over native bounds)
  and this gate — work in native prefab units, so as shipped the offsets
  are ~100× too small to register: Anselm's compensation has never
  actually compensated in-game (his in-engine residual is the
  un-compensated +0.0196 of height). In native units the documented
  intents are ≈ −2.0 (Anselm), −4.3 (Ines), +2.0 (Calla) — and on the
  in-engine quantity Ines and Calla need no offset at all (see above).
  Recommend folding the unit conversion into PR #143 or a follow-up;
  this branch does not touch `HunterModels.cs`.

### In-engine screenshots — `ModelQaShots` (capture workflow)

`CaptureTests` gains a `ModelQaShots` play-mode test (category `Capture`, so
the existing `capture.yml` job runs it): for **every** hunter rig model
(Kai at all six ranks), every monster, and every weapon prop, it renders —
through the game's own view classes (`Hunter3D` / `MonsterModel3D` at
`BattleScreen` heights, front view, battle framing) — an idle frame and the
Basic attack at its impact frame, and composites each pair side by side with
the model's portrait art (`Art` names: `<id>-cutin`, `kai-<rank>-cutin`,
`monster-<id>` / `<id>-boss`). Output goes to `capture/model-qa/<id>.jpg`
plus a `model-qa.txt` index; `capture.yml` publishes the folder to the
captures branch with the other artifacts and now also triggers on monster
model and weapon prop changes. A model PR author attaches the changed
models' sheets to the PR (or links the captures-branch copies) — see the
checklist. Rendering *all* models every run is deliberate: it removes the
"which models changed" bookkeeping, and the full set doubles as the
regression record.

### Merge checklist (for every model PR)

The canonical rules are `AGENTS.md` → Model QA (rules 1–11). Mechanically, a
model PR is mergeable only when:

1. The CI `editmode` job is green — `ModelQaTests` included. A red QA check
   is a finding to fix in the model or the registration, never a test to
   weaken (rule 5).
2. In-engine screenshots of every changed model (idle + attack, front view,
   battle scale, beside its portrait art) are attached to the PR or linked
   from the captures branch — **no screenshots, no merge** (Subarna's rule,
   2026-12-15).
3. The reviewer confirms identity by game ID against the portrait art
   (rule 1) and anatomy in both poses (rule 2) from those screenshots.
4. Quadrupeds (rule 8) additionally show pose renders across *all* clips
   before import and the in-engine captures after.
5. Subarna's device verdict remains the final visual gate; green checks and
   screenshots do not call a model done.

## Retroactive sweep

The same measurements, run over every current model on `main` (b6b4555) with
Blender (evaluated-mesh bounds — the stance audit's method, extended with
vertex percentiles, foot-bone positions and prop unit factors), written up in
`~/workspace/your_files/model-qa-sweep-2026-12-15.md` with a render of every
failing model (Blender renders of the shipped FBX, labelled as such; the
in-engine sheets follow from the capture run on this PR). The wolf is
expected to fail — its fix is already in flight on `zara/wolf-model-fix` and
is **not** part of this PR. No model is fixed here; failures are findings for
their own PRs.

## Out of scope

- Fixing any model (wolf included), the weapon-props build-out
  (`zara/weapon-props`), and `AGENTS.md` itself (`zara/agent-rule-files`).
- Changing any existing test's assertions; `ModelQaTests` is additive.
