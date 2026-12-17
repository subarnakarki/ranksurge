# Blender-session defect pass — Odette grounding, Bao attack sleeve, Anselm framing (2026-12-16)

Branch: `zara/blender-fixes-odette-bao-anselm` (fresh from main @ 07b6b79).
Out of scope (owned by PR #161, branch `zara/device-fix-bossorc-kai`): in-mesh
weapon rigidify sweep, boss-orc body/banner/polearm, Kai surge-wrap removal.
This branch does not touch those assets.

Method: a persistent headless Blender 4.2.3 session (localhost command
server, prototyped 2026-12-16 in `~/workspace/blender-lab/`) drives
inspection and repair iteration on COPIES of the three FBX files. Blender
renders/measurements are diagnostic only — per AGENTS.md, fixes are proven
by Unity in-engine captures (model-qa + battle-coverage) in this PR's
description, and the PR stays unmerged for the owner's device verdict.

## 1. Odette grounding (STILL BROKEN from PR #160)

Known (in-engine probe, plans/2026-12-15-qa-fix-all.md): skeleton pose and
bind agree between engines (foot bones match Blender to ~0.001; bindMin
-0.0002, bind height 190.0004 native). Unity's baked skinned lowest vert in
Idle1 reads -0.0942 m where Blender's evaluation of the same file reads
-0.0045 m — a ~9 cm divergence inside Unity's skinned-vertex data (cluster
bind / weight interpretation), constant at fracs 0 / 0.5 / 1 and immune to
foot/toe pose edits. CI gate: ModelQaTests.HuntersStandOnTheGround,
odette residual -0.046 vs band ±0.030 — the gate band is NOT to be bent.

This pass: dissect odette.fbx in the session — mesh inventory, per-vertex
influence counts and weight sums on the lowest verts, orphan/duplicate
vertex groups, bones vs clusters — and simulate Unity-side skinning
variants (influence truncation + renormalization) against the measured
-0.0942 m to identify the mechanism. If a Blender-side repair exists,
apply it to the repo asset and re-verify in Blender + CI. If the cause is
Unity-side only, record the measured findings here and in the PR so a
measured GroundOffset or engine fix can follow.

Findings (2026-12-16, persistent-session dissection of the shipped file —
all numbers from the file at main @ 07b6b79):

**Verdict: DIAGNOSED — the divergence is inside Unity's skinned-vertex
evaluation, not in the file's bind, weight, or animation data. No
Blender-side repair exists; nothing about this model's file is changed by
this PR.** Every file-side mechanism that could produce it was measured
and excluded:

- **Bind/cluster data is exact.** All 28 clusters' `TransformLink`
  matrices are byte-equivalent to the `BindPose` pose-node matrices
  (max deviation 0.0000 cm, every bone), and both equal the bone world
  matrices computed from the file's own Model hierarchy (file frame:
  Y-up, ×100 unit scale in the basis — the same ×100 the gate's comments
  describe). No stale or mismatched cluster bind.
- **Weights are clean.** All 16,061 verts covered by clusters; every
  vertex's weights sum to 1.000000 ± 0.000001; no orphan vertex groups
  (23 groups, all matching bones); no zero-weight verts.
- **Influence truncation is not it.** A hand-rolled LBS evaluator in the
  session (validated: reproduces the depsgraph evaluation exactly,
  Idle1 min −0.0045 / +0.0029 / −0.0045 at frames 1 / 29 / 57, vert 578)
  was re-run with Unity-style influence limits — top-4, top-2, top-1,
  with and without renormalization. The Idle1 minimum does not move
  (−0.0045 in all variants): the low verts carry ≤ 4 influences. Passing
  models carry MORE influences (Amara and Calla, both green in the gate,
  have 5- and 6-influence verts), so truncation cannot be the
  differentiator anyway.
- **Root-node animation is constant.** The `Armature` node's curves in
  Idle and Idle1 are flat (translation 0, rotation −90° X, scaling 100,
  2 keys each) — no hidden root dip. Bone scale curves are unit
  everywhere (only the Armature node carries the ×100).
- **Stack timing is sane.** All 16 stacks start at t=0; LocalStop values
  match Blender's frame counts at 30 fps (Idle1: 1.867 s = 56 frames).
  No duplicate or shadowing takes; one geometry, one skin, 28 clusters,
  one Pose with 30 nodes — structurally identical to the passing packs
  audited alongside (Sera, Amara, Calla).
- **No bone-level mis-evaluation reproduces it.** LBS variants with the
  toe bones held at rest, feet+toes at rest, toes following the feet, or
  hips held at rest move the Idle1 minimum to at worst −0.019 m — none
  approaches −0.0942 m.
- **No correctly-skinned pose of this file reaches −0.0942 m.** A full
  scan of all 15 takes × every frame gives an Idle1 take-minimum of
  −0.0050 m; the only takes that reach −0.09 are Attack/Dead/Skill
  mid-motion frames, which the gate does not sample for grounding.

What Unity reads instead is a CONSTANT −9.4228 native at fracs 0 / 0.5 / 1
while the true Idle1 minimum varies (−0.0045 / +0.0029 / −0.0045) — the
signature of a fixed offset applied to some vertex subset inside Unity's
bake, not of pose data. (The superficial resemblance to Blender's Attack
frame-1 minimum, −0.0914 m, is a coincidence of magnitude: different
verts, different take.)

**Follow-up (named, measured, for a later PR — not applied here):** the
in-engine diagnostic the PR #160 plan already called for — a one-off
probe that identifies the lowest vertex and its dominant bone in the
baked prefab — then either a bind repair for that bone's cluster in
engine terms, or a measured `GroundOffsets` entry for odette of
**+9.42 native units**, which zeroes the Idle1 residual
(−9.4228 / 190.0004 = −0.0496 → ~0.000, band ±0.030 untouched). The gate
band is not bent by this PR; ModelQaTests.HuntersStandOnTheGround stays
red on odette until that follow-up lands.

## 2. Bao attack sleeve

Known (PR #160): the sleeve defect is modelled geometry, not weights — the
idle arch was removed; in Attack the sleeve remains a large modelled sack.
This pass: inspect bao.fbx in the Attack pose in the session, identify the
sleeve vert island/region and its weights, and repair the geometry so the
sleeve follows the arm in Attack without breaking Idle (shared mesh —
verify both poses, plus the other takes that move the arm).

Findings and fix (2026-12-16, persistent-session measurement of the
shipped file):

**Verdict: FIXED (the modelled L/R asymmetry) — in-engine capture +
owner device verdict still to confirm.**

- The sack is the RIGHT sleeve's excess over the left, not a skinning
  blow-up: posed radii never inflate beyond bind (Attack f47 p90 0.144 R
  vs 0.114 L; Idle1 p90 0.145 R vs 0.098 L). At bind, RightForeArm-
  dominant cloth reaches radius 0.162 from the forearm axis where the
  left caps at 0.108; the cuff region (axial t 0.75–1.0) p90 is 0.136 R
  vs 0.098 L (+39%). Both cuffs are open boundary loops of near-identical
  size (14 verts, ~0.14 × 0.16 m) — the right sleeve is not sealed; it is
  a wider tube, and in the Attack elbow flexion that tube presents
  broadside and swallows the hand, the "large modelled sack" of the
  PR #160 remaining list.
- Repair: `tools/models/repair_bao_sleeve.py` — a radial cap, not a
  re-model. Cloth verts around the right Arm/ForeArm segments whose
  radius exceeds the LEFT sleeve's p90 profile at the same axial t
  (profile built from dominant verts only; ×1.06 tolerance) are pulled
  toward the axis, keeping 25% of the excess so fold variance survives;
  the pull feathers over radius 0.070–0.090 and chain weight, so flesh
  and split-weight boundaries are untouched. Hand-dominant verts (the
  hand and the in-mesh rope dart) are excluded. Export in the repo's
  discipline (bare clip names, POSE position, merge_hunter settings),
  then `normalize_stored_pose.py` restored the BindPose stack
  (28 bones patched, stack inserted).
- Measured result on the exported file (fresh session): 310 verts moved,
  max displacement 0.061 m, mean 0.039 m. Right sleeve p90 radius
  0.114 → 0.092 (left: 0.095 — parity); the single remaining 0.162 vert
  sits at the cuff mouth (t = 1.0) inside the elbow-end cap region both
  sleeves share. Left sleeve byte-identical profile (0.095 / 0.108).
  Vertices 13,121 → 13,121; all 15 takes present and identical in span;
  per-take minimum-z scan (every 3rd frame) unchanged to ≤ 0.0003 m —
  grounding and every other pose are untouched. Weights and topology
  were not edited; only vertex positions moved.
- Residual, stated plainly: both sleeves remain wide martial-arts
  sleeves (the left is the accepted reference), so in deep elbow flexion
  the right sleeve still reads broad — what changed is that it is no
  longer the roster-outlier sack it was. The portrait's fitted jacket
  sleeves are a pre-existing regen divergence on BOTH arms; closing it
  would be a regen/redesign with description sync, out of this PR's
  scope. No description change: the fix brings the model back toward
  its shipped design, it does not change the design.

## 3. Anselm framing

Known (PR #160 audit classes 4/6): Anselm read hunched/sunk and small/low
in the QA frame; his in-engine sink was traced to crouch-bind-derived
prefab bounds and stored-pose normalization was the applied direction.
This pass: determine whether any model-side cause remains (stored pose,
bind bounds, stray geometry inflating bounds) vs a capture-side framing
choice. Fix the model-side cause if one exists; if the cause is
capture-side only, document the measurement here and in the PR.

Findings (2026-12-16, session measurement of the shipped file):

**Verdict: DIAGNOSED — no model-side cause remains on current main; the
framing behaviour is capture-side. Anselm's asset is not changed by this
PR.**

- Bind/stored pose is clean: rest bounds exactly 1.900 tall, grounded at
  0.000, centred at x/y 0.000; the `Armature|BindPose` stack is present
  (16 stacks), so the stored-pose normalization from PR #160 is in the
  shipped file. Raw geometry bounds match the rest evaluation exactly.
- Standing idle (Idle1, his registered idle) measures height 1.922–1.926
  (+1.2% over bind — mid-roster behaviour), min z +0.010 before his
  registered −2.0 native GroundOffset (in-engine residual +0.008, inside
  the gate band, per the HunterModels registry comment). The historical
  sink (crouch-bind-derived prefab bounds) is therefore already fixed by
  the normalization + offset; nothing model-side is left to repair there.
- What makes his capture cells read tight/shifted is WIDTH, and the width
  is his design: Idle1 spans x −0.818..+0.732 (1.54 m). The extreme verts
  are his robe hem (leg-weighted cloth, bind x already ±0.62..0.71) and
  shoulder/hood cloth (1,045 verts forward of y +0.45) — present
  identically at bind, and portrait-accurate: the cutin shows the same
  broad heavy robe and swung censer. No stray verts, no bounds-inflating
  debris (percentile span / full span = 0.963–0.971 across rest and
  idles, roster-normal).
- The capture pipeline frames every hunter with one fixed height-driven
  camera (ModelQaShots `RenderCell(BattleScreen.AllyHeight)`; battle
  coverage is body-framed the same way). A legitimately 1.54 m-wide
  silhouette in a cell framed for the roster's ~1.1 m widths reads tight
  and off-centre. That is a capture-framing property, not a model defect:
  widening the frame for wide models belongs to the capture code, which
  is out of this PR's scope. If the owner wants it, the follow-up is a
  capture-side change (frame on max(height, width) for the QA cells, as
  the weapon-prop cells already do), not a model edit.

## Verification

1. Local gate: `unity/ci` CoreTests / GameCheck / UgsCheck, 0 errors.
2. CI on the PR: edit-mode suite incl. ModelQaTests.
3. Captures on this branch (model-qa + battle-coverage): in-engine
   before/after screenshots of every changed model (idle + attack, front,
   battle scale, next to portrait), labeled, in the PR description.
4. PR left UNMERGED for the owner's device verdict.

## Status (2026-12-16 evening)

PR #162 opened unmerged. Local gate green (0 errors ×3). On the PR, the
C# rules tests + game compile check job passed; both workflow runs
(unity 49917300468, capture 49917294168) were then canceled by the owner,
so the edit-mode suite and this branch's in-engine captures are still
pending a re-run. The PR description carries the BEFORE in-engine Bao
cells (pr-157/115, the batch merged as #160) and marks the AFTER cells
PENDING — the sleeve fix is not in-engine-proven until that capture run
lands, and the owner's device verdict remains the final gate.
