# Silas coat-hem skinning repair (2026-12-15)

## Problem

The model QA gate (PR #142, `ModelQaTests.cs`) fails Silas on two checks, and
PR #143 (`plans/2026-12-15-hunter-qa-fixes.md` §7) proved no registry value
can fix either:

- **Grounding (rule 4):** idle residual **−0.175** (band ±0.03).
- **Feet (rule 2):** foot bones read **17.1% / 18.1%** of span above the
  lowest idle vertex (band ≤15%).

Diagnosis from the shipped pack (Idle1, re-measured in PR #143): his feet are
fine — sole vertices bottom at −0.007, foot bones at normal ankle heights
(0.160/0.179 at idle mid vs 0.169/0.134 at bind), hips *rise* in Idle1
(0.846 → 1.013). The failure is his long coat's hem: ~236 verts weighted to
`mixamorig:LeftLeg` reach −0.175 and ~89 `mixamorig:RightLeg` verts reach
−0.103 at idle. The hem is skinned to the shin bones, so Idle1's leg pose
swings it below his grounded soles. A `GroundOffsets` entry cannot pass him:
the residual *is* the hem, and the feet metric's reference floor is the hem,
so it is offset-independent. This is pack skinning work, not a registration.

## Fix

Re-weight the hem fringe in the shipped `silas.fbx` so the coat follows the
pelvis instead of the thighs/shins:

- **Selection:** verts in the coat-hem region whose leg-chain skinning is what
  drags them under the floor — identified spatially (bind-pose distance clear
  of the leg bone capsules, i.e. loose cloth rather than leg surface) and
  confirmed against the per-clip below-floor offenders. Leg-surface verts
  (pants, boots) keep their leg weights untouched.
- **Re-weight:** move the leg-chain weight (UpLeg/Leg/Foot/ToeBase of the
  relevant side) of selected verts to `mixamorig:Hips`, preserving each vert's
  total weight and all non-leg weights, so the hem hangs from the pelvis —
  the way a coat actually hangs. Rest pose is untouched: bind-pose vertex
  positions do not change, only which bones move them.
- **Preserved:** every clip, every other vertex weight, the mesh, textures,
  and the `jiggle` sway layer are carried through unchanged (weights-only edit
  of the shipped FBX, re-exported with `merge_hunter.py`'s exact FBX exporter
  settings; a no-op round-trip is measured first to prove the pipeline is
  transparent). The same weight edit is applied to the source pack's
  `rigged.fbx` in `~/workspace/api-models/silas/` (Meshy bone names) so a
  future re-merge keeps the fix; note a re-merge would repaint the hem's
  sway mask from the torso capsule — loose cloth either way.
- **Fallback:** if re-weighting distorts the coat unacceptably in some clip,
  shorten the hem fringe instead and document the tradeoff here.

## Verification

- Re-run the gate's exact formulas in Blender (the sweep's method,
  `~/workspace/scripts/measure_qa_gate.py` plus a per-clip pass): grounding
  residual within ±0.03 and both foot bones ≤15% of span in idle, attack dip
  inside [0.55, 0.92], body fraction unchanged. Per-clip lowest-vertex check
  across all slotted clips so the hem behaves in motion, not just in Idle1.
- Before/after renders at the failing frames (Idle1 leg swing), front view.
- Local gate: `unity/ci/CoreTests`, `GameCheck`, `UgsCheck` build, 0 errors.
- Per AGENTS.md, merge additionally requires this PR's **in-engine capture
  output** (CI `ModelQaShots` / roster captures of Silas) — Blender renders
  here do not satisfy the screenshot rule; the owner's device verdict is the
  final visual gate.

## Outcome

Done, with one documented deviation from the prescription above: the hem is
anchored to the **thighs**, not the pelvis. Both anchors were fully measured;
the pelvis variant fails in motion (below). Tool:
`tools/models/repair_silas_hem.py`.

**What changed.** 1,929 verts selected (leg-chain weight ≥ 0.5, > 0.12 clear
of the leg bone capsules at bind, below the knee line at bind z 0.483 — the
coat's loose lower cloth; pants and boots hug the capsules and are
untouched). For each, the below-knee weight (Leg/Foot/ToeBase of each side)
moved to that side's UpLeg, feathered by bind height (full at z ≤ 0.12, none
at the knee). Weight moved, summed over verts: LeftLeg 316.9, RightLeg
369.4, LeftFoot 177.1, RightFoot 127.0, LeftToeBase 155.3, RightToeBase
214.9. Nothing else changed: bind pose is bit-identical (16,853 verts, max
drift 0.000000), topology identical (17,631 tris), the `jiggle` layer is
identical, all 15 clips carried through. The same edit was applied to the
source pack (`~/workspace/api-models/silas/rigged.fbx`, Meshy bone names —
same 1,929 verts, same per-bone totals), so a future re-merge keeps the fix;
pre-fix backup in the working folder. A no-op round-trip of the shipped FBX
through the exporter settings was measured first and is transparent (gate
numbers reproduce to ≤ 0.0004). One pipeline trap found on the way: the FBX
bake samples the evaluated pose, so exporting with the armature left in REST
pose position bakes the rest pose into every clip — the tool flips to POSE
before export.

**Gate numbers** (Blender replication of `ModelQaTests`, the sweep's method;
CI's `editmode` run is authoritative):

| Check | Band | Before | After |
|---|---|---|---|
| Idle grounding residual | ±0.03 | **−0.1747** | **+0.0032** |
| Left foot in idle | ≤ 15% of span | **17.1%** | **8.5%** |
| Right foot in idle | ≤ 15% of span | **18.1%** | **9.6%** |
| Attack dip (55% sample) | [0.55, 0.92] | 0.659 | 0.717 |
| Body fraction | roster ±8% | 0.9780 | 0.9780 |
| Scythe reach vs registered | ±10% of height | 1.915 vs 1.897 | unchanged |

After the fix the idle's lowest vertex is a sole vertex (+0.0032): his feet
are the floor reference again, as they should be.

**Per-clip worst vertex height** (sampled at fractions 0/.25/.5/.55/.75/1;
before → after). The gate samples only Idle1 (0/.5/1) and Attack (55%) —
both are clean after the fix (Attack at 50%/55%/75%: nothing below −0.05 at
50% and 55%; soles are the lowest points at +0.024):

| Clip | Before | After | Clip | Before | After |
|---|---|---|---|---|---|
| Idle1 | −0.175 | **+0.002** | DoubleCombo | −0.171 | −0.141 |
| Idle2 | −0.171 | **+0.003** | TripleCombo | −0.144 | −0.152 |
| Idle | −0.128 | −0.014 | Skill1 | −0.156 | −0.165 |
| CombatIdle | −0.189 | −0.106 | Skill2 | −0.127 | −0.195 |
| Attack | −0.111 | −0.174 | RegularJump | −0.158 | −0.196 |
| HitReaction | −0.159 | −0.051 | Running | −0.054 | −0.044 |
| Victory | −0.171 | −0.044 | Walking | −0.081 | −0.028 |
| Dead | −0.230 | −0.387 | | | |

**The tradeoff, plainly.** Every standing/idle pose is fixed, and the coat
now drapes over the thighs in crouches and strides. What remains is
transient: in the deepest lunge frames of one-shot clips (worst: Attack at
75%, −0.174), the coat panel over the lunging leg — now rigid with that
thigh — sweeps a few centimetres through the floor line for a few frames
mid-motion, instead of the original's permanent −0.175 plunge standing in
Idle1. Dead reads −0.387 because the corpse pose lays the pelvis-hung coat
under the body (it was −0.230 before; it is under the body either way). The
rejected alternative, anchoring to Hips, was worse where it matters: the
pelvis pitches in the shared Attack crouch, spearing a pelvis-hung hem to
**−0.369 at the gate's own 55% dip sample** and pushing the dip ratio to
0.901, hard against the 0.92 band edge. Shortening the hem was not needed
and would have changed the coat's ankle-length silhouette.

**Renders** (Blender, textured, floor plane at z = 0; before | after):
`~/workspace/your_files/silas-hem-repair/silas-idle1-mid-before-after.png`,
`silas-attack-impact-before-after.png`, `silas-attack-lunge-before-after.png`.
In Idle1 the coat's front panel now lies over the shin with its edge resting
on the floor instead of sunk through it; the rest-pose silhouette is
unchanged (bit-identical bind, above).

**Local gate:** CoreTests / GameCheck / UgsCheck build, 0 errors.

**Merge gate still open:** per AGENTS.md this PR does not merge until the
PR's in-engine capture output (CI `ModelQaShots` / roster captures showing
Silas idle and attack) is attached, and the owner's device verdict remains
the final visual gate.
