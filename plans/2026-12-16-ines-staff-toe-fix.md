# 2026-12-16 — Ines staff: residual RightToeBase weight (follow-up to PR #161)

Owner direction (2026-12-16 21:16 ET): "Merge #162 and queue the Ines toe
fix." PR #162 is merged (main `a92b47d`); this is the queued follow-up.

## The defect

The Blender verification audit of PR #161 (comment on PR #161) measured one
item that did not fully verify. PR #161's staff fold zeroed the three leg
bones it targeted on Ines's staff island (983 verts, identified by its
leg-weight signature):

| bone | total weight before #161 | on main after #161 |
|---|---|---|
| `mixamorig:RightLeg` | 138.3 | 0 |
| `mixamorig:RightUpLeg` | 59.5 | 0 |
| `mixamorig:RightFoot` | 17.5 | 0 |
| `mixamorig:RightHand` | 677.1 | 892.4 |

But the island still carries **`mixamorig:RightToeBase` weight totaling
4.3769 across 57 verts, max 0.115 per vert** — byte-identical to the
pre-#161 file. The fold was never aimed at the toe bone. Under the strict
reading of the bent-weapon defect class (a rigid weapon carried by ONE
bone), any leg-chain weight on the staff is a leftover of the same defect:
the toe end of the leg chain can still drag those 57 verts when the foot
articulates.

## Fix

Weights-only edit to `unity/Assets/Ranksurge/Models/Hunters/ines/ines.fbx`,
same pattern as PR #161's weapon repairs:

1. Before touching anything, dump the staff island's FULL weight profile
   on current main — every bone with nonzero total weight on the 983
   verts. The toe may not be the only leftover; the fix is sized by the
   dump, not by the audit's leg-only breakdown.
2. Fold ALL non-`RightHand` weight on the staff island into
   `mixamorig:RightHand` and renormalize each vert to sum 1.0, so the
   island ends 100% RightHand-weighted with zero split verts. (Not just
   the toe: whatever the full profile shows goes.)
3. Export with the repo's established settings (POSE position, Idle
   action selected, bake all actions, simplify 1.0 — the
   `repair_weapon_weights.py` / `rigidify_weapon.py` pattern), then
   restore the `Armature|BindPose` first stack with
   `tools/models/normalize_stored_pose.py` if the shipped file carries
   one. Bind pose, topology, UVs, textures and clips are untouched.

## Verification (Blender, per the owner's 2026-12-16 direction)

The hosted capture CI takes too long (owner, 2026-12-16: "just use
blender to verify"), so verification for this pass is Blender-based, in
the persistent session, using the audit's established methods:

- Full weight profile after the fix: RightHand only; leg-chain total
  (both legs, incl. toes) = 0; split verts on the island = 0.
- Non-rigidity metric (weapon vert distance from the RightHand bone's
  rigid-transform prediction) scanned over the Attack take: report max
  deviation, expected ~0.00000.
- Labeled before/after renders of Ines in Attack (front + side),
  embedded in the PR description.
- Local gate: `unity/ci/CoreTests`, `GameCheck`, `UgsCheck` build with
  0 errors.

Blender verification is diagnostic evidence, not the visual gate: the
owner's device verdict on the shipped build remains final, as with
PR #161/#162.

## Results (2026-12-16, persistent Blender session)

The full-profile dump found more than the toe — the island carried a
`RightForeArm` blend the leg-only audit never looked for:

| bone | total before | total after |
|---|---|---|
| `mixamorig:RightHand` | 892.4225 | **983.0000** |
| `mixamorig:RightForeArm` | 86.2006 (302 verts, max 0.5314) | **0** |
| `mixamorig:RightToeBase` | 4.3769 (57 verts, max 0.1152) | **0** |

366 verts changed. After the fix, on the exported file itself: 1 bone on
the island, leg-chain total 0.000000, split verts 0, min RightHand weight
1.0000. Non-rigidity over the Attack take: **0.28929 max deviation
(frame 49) → 0.00000**. Rest-pose evaluated-vertex delta vs the shipped
file: 0.000000 across all 14,825 verts — geometry, bind, topology and
clips untouched (same 15 takes; the shipped file has no
`Armature|BindPose` stack, so `normalize_stored_pose.py` did not apply).
Local gate (builds): CoreTests, GameCheck and UgsCheck all build with
0 errors. The CoreTests test execution did not complete locally — the
vstest testhost failed to connect on this VM at both the 90s default and
a 600s extended timeout, so the run aborted without executing tests;
test execution is left to CI.

## Descriptions

No design change: the fix removes a skinning leftover and brings the
model in line with the existing spec (Ines's staff is a one-hand rigid
prop in `plans/hunters/` and `GameData.cs`). No description updates are
needed; the PR states this explicitly per the description-sync rule.
