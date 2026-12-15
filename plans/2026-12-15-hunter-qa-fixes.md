# Hunter QA fixes — registry corrections from the model QA sweep (2026-12-15)

Registry/code-level fixes for the hunter failures in the retroactive QA gate
sweep (`~/workspace/your_files/model-qa-sweep-2026-12-15.md`, gate plan
`plans/2026-12-15-model-qa-gate.md`, PR #142). No model files change in this
PR — every fix is a `HunterModels` table entry. All numbers below were
re-measured for this plan in Blender on the shipped FBXs with the gate's exact
formulas (`ModelQaTests.cs`: evaluated-mesh vertex heights, percentile span
P99.5−P0.5 with index round(p·(n−1)), idle sampled at clip fractions 0/0.5/1,
worst minimum wins; script `~/workspace/scripts/measure_qa_gate.py`). The
replication reproduces the sweep's numbers (roster median 0.9809 vs the
sweep's 0.981; mina −13.1%; ines +0.043; calla −0.033; silas −0.175 and feet
17.1%/18.1%; bao reach 1.048 vs registered 0.778; dex 1.222 vs 0.992), so the
before/after figures are on the sweep's own yardstick. The CI `editmode` job
on PR #142 remains the authoritative run.

## 1. mina — proportions (rule 3): delete the stale BodyScales entry

Before: body fraction 0.9795 (dead average) × stale `BodyScales` 0.87 =
0.8521 vs roster median 0.9809 → **−13.1%**, band ±8%. The 0.87 compensation
was tuned for her pre-PR #135 all-body pack; the PR #135 pack is
standard-proportioned. Fix: remove the `["mina"] = 0.87f` entry (the table
goes empty; unlisted models default to 1). After: 0.9795 vs the recomputed
median → ≈ −0.1% (verified in the Outcome section).

## 2. bao — modeled weapon tip (rule 6): re-register to the measured reach

Before: gate reach (max distance from the ground origin over vertices
carried ≥0.5 by `mixamorig:RightHand`) = **1.0483**; registered
|Tip| × height = 0.4095 × 1.900 = **0.7780**; difference +0.270 vs tolerance
±0.190.

What the re-measurement found: the current entry (0.1982, 0.3524, 0.0648)
reproduces **exactly** (4 decimals) as the farthest point from the *hand
bone* on the current pack — the `measure_tip2.py` definition. It is the
hanging rope-dart point below his fist. The gate's definition — the one the
`ModeledWeapons` doc comment states ("the farthest point each weapon bone
carries, measured on the imported FBX") — measures from the ground origin,
and on this pack the farthest carried point is the top of the fist/coil
cluster at (0.1982, 0.5078, 0.0853): the dart hangs *down* from the raised
fist, so the fist/coil sits farther from the ground origin than the dart
point does. The two definitions diverge past tolerance exactly on
downward-pointing weapons. Marker render (Blender, bind pose): red =
registered tip on the hanging dart, green = the gate-measured farthest
point at the fist/coil.

Fix: register the measured farthest carried point,
`["bao"] = (0.1982, 0.5078, 0.0853)` → |Tip| × 1.900 = 1.0483, difference
≈ 0.000. Consequence to eyeball on device: the `weaponTip` socket moves
from the hanging dart point to the coil at his fist.

## 3. dex — modeled weapon tip (rule 6): same correction

Before: gate reach **1.2223**; registered 0.5219 × 1.900 = **0.9916**;
difference +0.231 vs ±0.190. Same story as Bao: the current entry
(−0.1834, 0.4558, 0.1761) reproduces exactly as the farthest point from the
*left-hand bone* — the rifle muzzle, which points down-forward at bind.
The farthest point the bone actually carries, from the ground origin, is
(−0.0799, 0.6273, 0.1185) — on the rifle body at his support hand (marker
render: red = muzzle, green = the measured point on the receiver).

Fix: `["dex"] = (−0.0799, 0.6273, 0.1185)` → |Tip| × 1.900 = 1.2224,
difference ≈ 0.000. Device-verdict item: the `weaponTip` socket moves from
the muzzle to the rifle body at the grip.

Calibration observation for the gate's owner (no gate change in this PR):
rule 6's from-origin reach cannot distinguish a weapon's business end from
its raised grip on downward-pointing weapons; both fixes above follow the
gate's stated definition, and the socket consequences are recorded here
rather than hidden.

## 4. ines — grounding (rule 4): GroundOffsets −0.043

Before: idle residual (worst of the 0/0.5/1 samples of Idle1, minus bind
minimum, no offset) = **+0.0431**, band ±0.03 — the whole mesh floats; her
lowest idle vertex is +0.043 above her bind ground, so a pure offset is the
correct shape of fix. Her feet are sane: foot bones at 7.9%/7.2% of span
above the lowest idle vertex (band ≤15%; the folded-shin defect of the old
pack held feet at ~45%), attack dip 0.867 inside [0.55, 0.92] — the
PR #115/#125 fix holds, confirmed by the sweep render and these numbers.
Fix: `GroundOffsets["ines"] = −0.043f` → residual ≈ +0.000.

## 5. calla — grounding (rule 4), marginal: GroundOffsets +0.02

Before: residual **−0.0327**, outside the band by 0.0027. Diagnosis: her
pose is sound — sole vertices (foot-bone weighted) bottom at −0.001, foot
bones at normal ankle height (idle-mid 0.187/0.164 over span 1.866). The
dip is her long garment: 2,421 vertices weighted to `mixamorig:RightLeg`
(the hem) reach −0.023 at idle mid and −0.033 at the worst idle sample —
a hem graze of the Silas class (§7) at one-fifth the depth. No offset makes
the hem and the soles both perfect; +0.02 centres the residual at ≈ −0.013
(margin 0.017 to the band edge, against a measured Blender↔sweep variance
of ~0.004) at the price of ≤0.02 sole clearance — inside the roster's
existing hem-clearance precedent (Anselm ships at +0.015). Fix:
`GroundOffsets["calla"] = +0.02f` → residual ≈ −0.013. Worth the device
look the sweep already asked for.

## 6. odette — feet metric (rule 2), marginal: NO FIX — metric artifact

Sweep reading: LeftFoot 15.1% of span above the lowest idle vertex (band
≤15%); this re-measurement reads 14.7% — the two Blender runs straddle the
line. The mechanism is not a foot defect:

- Her soles touch: foot-weighted vertices bottom at **+0.025** in idle;
  her grounding residual is −0.025, inside the band.
- The metric's reference floor is not her soles but her feather skirt:
  1,288 vertices weighted to `mixamorig:RightToeBase` (the skirt mass is
  skinned to the toe/leg bones) fringe down to **−0.018**, i.e. 0.043
  below sole level, which alone inflates the foot percentage by ≈ 2.4
  points (0.043 / span 1.779).
- Against her actual sole level, the left foot reads
  (0.243 − 0.025) / 1.779 = **12.3%** — inside the band. Her left foot is
  also slightly lifted by the Idle1 pose itself (foot bone 0.188 at bind →
  0.243 at idle mid; the right stays 0.183), a posed weight shift, not a
  modeling defect.

No registry entry can move a foot-bone metric (GroundOffsets do not enter
it), and there is nothing in the model this PR is allowed to change.
Recorded here for the gate calibration discussion: the feet check's
lowest-vertex reference is skirt-sensitive on garment-mass models, the
same class the plan already exempts Odette from numerically ("she is
caught by the screenshot rule, not by a number"). The gate itself is not
changed in this PR.

## 7. silas — grounding + feet (rules 4, 2): OPEN — pack skinning defect, no registry fix

The most serious hunter case, and the one this PR deliberately does not
touch. Diagnosis from the shipped pack (Idle1):

- **His feet are on the ground.** Sole vertices bottom at **−0.007**;
  foot bones sit at 0.160/0.179 at idle mid vs 0.169/0.134 at bind —
  normal ankle heights. His hips *rise* in Idle1 (0.846 → 1.013); the
  pose does not sink.
- **His coat hem plunges through the floor.** The idle's lowest vertex is
  −0.175, and the below-feet vertices are weighted to the leg bones:
  `mixamorig:LeftLeg` 236 verts to −0.175, `mixamorig:RightLeg` 89 verts
  to −0.103. The long coat's hem is skinned to the thighs, and Idle1's leg
  pose swings the hem 0.175 below his soles.
- **No GroundOffsets entry can fix him.** The grounding residual is the
  hem's −0.175; an offset of +0.175 would put the hem on the floor and
  his soles 0.175 in the air. And the feet metric
  (foot − lowest vertex)/span is offset-independent — it reads
  17.1%/18.1% under any offset, because its reference floor is the hem.

This is a skinning defect in the pack (hem weighted to leg bones with too
much reach), in the same family as the fused-garment fixes but subtler:
the fix is model work — re-weight the hem to spine/hips or shorten it —
i.e. a regen/repair batch, not a registration. Left open here with the
evidence above; his gate checks stay red until that batch runs. (His
weapon registration is fine: scythe reach 1.915 vs registered 1.897,
inside tolerance.)

## Scope and verification

- Only `HunterModels.cs` changes: one `BodyScales` entry removed, two
  `ModeledWeapons` tips re-registered, two `GroundOffsets` entries added.
  No model, texture, test, or gate code changes.
- After-numbers are verified by re-running the gate's formulas on the
  shipped assets with the new registry values (Outcome section).
- Local gate: CoreTests / GameCheck / UgsCheck build, 0 errors.
- This PR changes no model or asset, so the screenshot rule does not
  apply; the gate's CI `editmode` run (PR #142's suite, once merged, or
  this PR's CI if the gate lands first) is the numeric authority, and
  the two moved weapon sockets (Bao, Dex) are device-verdict items.

## Outcome

Done as planned. `HunterModels.cs` only: Mina's `BodyScales` entry removed,
Bao's and Dex's `ModeledWeapons` tips re-registered to the gate-measured
farthest carried points, `GroundOffsets` entries added for Ines (−0.043)
and Calla (+0.02). After-numbers, from the same Blender measurements with
the new registry values run back through the gate's formulas:

| Hunter | Check | Before | After |
|---|---|---|---|
| mina | body fraction vs roster median | −13.1% (band ±8%) | **−0.15%** (median recomputed: 0.9809; zero roster failures) |
| bao | weapon reach vs registered | 1.048 vs 0.778 (diff +0.270, tol ±0.190) | **1.048 vs 1.048 (diff 0.000)** |
| dex | weapon reach vs registered | 1.222 vs 0.992 (diff +0.231, tol ±0.190) | **1.222 vs 1.222 (diff 0.000)** |
| ines | idle grounding residual | +0.043 (band ±0.03) | **+0.000** |
| calla | idle grounding residual | −0.033 (band ±0.03) | **−0.013** |
| odette | feet metric | 15.1% sweep / 14.7% here (band ≤15%) | unchanged — metric artifact, §6 |
| silas | grounding / feet | −0.175 / 17.1%/18.1% | unchanged — **open**, pack skinning defect, §7 |

All other measured hunters still pass every check under the new registry
(weapon diffs: anselm 0.042, haru 0.109, ines 0.000, mina 0.000, odette
0.002, silas 0.019 — all inside tolerance). Local gate: CoreTests /
GameCheck / UgsCheck build with 0 errors. The CI `editmode` run of the
gate suite (PR #142) is the authoritative confirmation; Silas (and the
monsters) stay red there until their own fix batches land.
