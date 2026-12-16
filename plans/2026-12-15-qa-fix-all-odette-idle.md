# Odette idle grounding — qa-fix-all CI follow-up (2026-12-16)

CI on the integrated branch failed ModelQaTests.HuntersStandOnTheGround:
"odette idle feet sit -0.046 of its height off the ground" (band ±0.030).
Coordinator probe on the shipped FBX: her feet are grounded (+0.037...+0.068);
the penetrating mass is the feather-skirt train max-weighted to
RightToeBase (1,374 verts hanging ~0.65 m below the toe joint — the same
mass the dead-pose pass corrected in her Dead take), pushed through the
floor by the idle takes' toe pitch. Measured foot/toe-weighted minima on
the shipped file: Idle -0.0408, Idle1 -0.0272, CombatIdle -0.0920.

## Fix

Pose-level counter-rotation via tools/models/fix_dead_pose.py, new configs
odetteidle / odetteidle1 / odettecombatidle (bones RightFoot/RightToeBase +
LeftFoot/LeftToeBase, warm start, goal -0.005, NO envelope feather — the
takes loop, and the solved deltas are constant per take so the seam is
continuous). Solved deltas: CombatIdle Foot 8.94° + ToeBase 5.66°;
Idle and Idle1 Foot 4.0°. Each export re-normalized with
normalize_stored_pose.py (BindPose stack preserved; 28 bones, 15 takes,
frame ranges unchanged).

## Tool bug found and fixed on the way

The first CombatIdle export carried a ~90° toe rotation at mid-take
frames. Root cause, measured: RightToeBase's rotation curves in
CombatIdle are SPARSE (no keys near f23), so once the keyframe loop
inserted keys at earlier frames, evaluating a later frame interpolated
through the inserted keys and the "original" read was already
contaminated (toe read (0.717, ...) mid-loop vs the pristine
(0.989, ...)); a pose-bone read has the same problem after the solve
phase's direct assignments. The tool now reads each bone's original
rotation from the action's fcurves, precomputed for ALL frames before
any key is inserted, and warns (KEYWARN) if a keyed value differs from
orig @ delta. The earlier Dead/ShieldPushLeft exports were verified on
the exported files themselves and stand. Details in the tool docstring.

## Verification (exported file, fresh Blender session, per-frame)

| take | target-bone min before | after | non-target vert drift |
|---|---|---|---|
| Idle | -0.0408 | -0.0045 | 0.0000 |
| Idle1 | -0.0272 | -0.0050 | 0.0001 |
| CombatIdle | -0.0920 | +0.0101 | 0.0002 |
| all 12 other takes | — | unchanged | 0.0000 (Victory 0.0020 round-trip noise) |

Dead is byte-equivalent in behaviour (free-vert drift 0.0000; the
dead-pose fix is preserved). CI (ModelQaTests) is the arbiter for the
in-engine grounding residual.
