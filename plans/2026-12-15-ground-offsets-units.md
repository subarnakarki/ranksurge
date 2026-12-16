# GroundOffsets units fix — metre entries in a native-unit table (2026-12-15)

The QA gate reconciliation (`plans/2026-12-15-model-qa-gate.md`, PR #142)
found a units error in `HunterModels.GroundOffsets` and deferred it because
it collided with PR #143. This plan is the follow-up it recommended. No model
files change — only registry values, their comments, and the one test
assertion that pins Anselm's value.

## The error

`GroundOffsets` values are metre-denominated, but both consumers work in the
prefabs' **native units**:

- `Hunter3D` grounds a model with
  `localPosition.y = (−bounds.min.y + GroundOffsetOf(id)) × s`, where
  `bounds` are the instantiated prefab's renderer bounds. Every hunter FBX
  stores metre geometry under ×100 node scales with `UnitScaleFactor` 1;
  Blender's importer cancels the ×100, Unity keeps it, so in-engine bounds
  are centimetre-scale (a 1.73 m hunter measures ≈173 native units tall).
- The QA gate adds the offset the same way, in native units, before
  dividing by the native bind height (`ModelQaTests.HuntersStandOnTheGround`,
  band ±0.030 of height).

So the shipped entries (−0.02, −0.043, +0.02) are ~100× too small to
register: they move a model by 0.02–0.04 *native* units, i.e. ~0.0002 of its
height. Anselm's compensation has never actually compensated in game.

## Verification (re-measured for this plan)

Anselm's FBX in Blender (unit-cancelling import): height **1.7314 m**
(→ ≈173.1 native units in-engine), stored-pose lowest point −0.0238 m.
Sampling his standing idles against that stored pose reproduces the
reconciliation's CI figure exactly:

| Pose | frame-1 lowest residual | as fraction of height |
|---|---|---|
| Idle1 | +0.0340 m | **+0.0196** (CI: +0.0196) |
| Idle2 | +0.0340 m | **+0.0196** |
| Idle | +0.0187 m | +0.0108 |

The batch-B plan's rest-pose reading of the same float was +0.035 m — the
two pipelines agree on the delta; only the registry's units were wrong.

## The fix

### anselm — convert the documented intent: −0.02 m → −2.0 native

Batch B (`plans/2026-12-15-model-fixes-batch-b.md`) measured the
standing-idle hem floating +0.035 m above the bind grounding and chose
−0.02 m on purpose: frame-1 hem lands at +0.015 and the lowest hem over the
standing idles reaches ≈0.00…−0.016 — cloth resting on the floor. Fully
cancelling the frame-1 float (−0.035) was rejected there because it sinks
the robe's sway points over the clips. The intent is sound; only the units
were wrong. In native units the same intent is −0.02 × 100 = **−2.0**.

Gate agreement after the fix: residual = (+3.40 native float − 2.0) /
173.1 ≈ **+0.008 of height**, inside the ±0.030 band — and, for the first
time, the compensation actually applies in game (frame-1 hem ≈ +0.014 m
instead of +0.034 m).

### ines, calla — remove the entries (non-defects in-engine)

PR #143 added `ines = −0.043` and `calla = +0.02` from the Blender sweep.
The reconciliation's in-engine (stored-pose) measurements — the quantity the
game and the gate actually ground by — put both dead centre with **no**
offset: Ines +0.0004 of height, Calla −0.0023, against the ±0.030 band.
Their sweep failures were rest-pose artifacts (the sweep measured the
armature rest pose; the game grounds by the file's stored pose). The
entries are no-ops today, but they are metre-scale landmines: anyone
"fixing" them ×100 later would sink Ines by −4.3 native (−0.025 of height,
near the band edge) and lift Calla by +2.0 for defects that do not exist
in-engine. Remove both; `GroundOffsetOf` returns the default 0, which is
what they effectively already were.

Gate agreement after removal: Ines +0.0004, Calla −0.0023 — dead centre.

### Test assertion

`HunterModelTests.StanceAuditFixesStayApplied` pins Anselm's offset; it
moves from −0.02f to −2.0f with the derivation cited. Same assertion,
corrected constant — the property it guards (Anselm keeps his measured
grounding nudge) is unchanged. No other entry in either table changes, and
no gate threshold moves.

## Outcome

Done as specified. `HunterModels.GroundOffsets` now holds exactly one entry,
`anselm = -2.0f` (native units; derivation in the code comment and above),
with a table-header comment stating the units rule so the next entry is
written in the right scale. The Ines and Calla entries are removed, with the
reason recorded in a comment where they stood. `GroundOffsetOf`'s doc
summary now says "native units (~cm in-engine, NOT metres)" instead of the
ambiguous "the model's own units". The pinning assertion in
`HunterModelTests.StanceAuditFixesStayApplied` moves to −2.0f with the
units correction cited. No other table entry, consumer, or gate threshold
changed.

Verification: the Blender replication in the Verification section
reproduces the reconciliation's CI residual for Anselm exactly (+0.0196 of
height), and the post-fix gate arithmetic is Anselm +0.008, Ines +0.0004,
Calla −0.0023 — all inside the ±0.030 band, Anselm's now with the
compensation genuinely applied. Local gate: CoreTests, GameCheck and
UgsCheck all build with **0 errors**. The CI `editmode` job on this PR is
the authoritative run for the gate checks themselves.
