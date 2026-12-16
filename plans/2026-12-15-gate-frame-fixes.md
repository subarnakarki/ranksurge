# QA gate frame fixes: modeled-weapon reach + weapon-prop tips (2026-12-15)

Two implementation bugs in `ModelQaTests`, ground-truthed by the anselm/toma
investigation. The models, props, and registry values are all correct — this
PR changes only the two tests. No tolerance band moves, no tip is
re-registered, no model or prop file is touched.

## Bug 1 — `ModeledWeaponsReachTheirRegisteredTips` reads the wrong frame

The merged formula (PR #142) reads `sharedMesh.vertices` assuming Y-up
storage: it takes the model's floor and height from `v.y` and measures reach
in that frame. But every hunter pack stores its geometry **Z-up**: height is
the stored **Z** extent, stored Y is front-to-back depth, and the −90° X
rotation that makes the model Y-up in the scene lives on the node transforms,
which Unity applies to the GameObject — not to the verts. So the gate used
each model's depth as its height and its back face as its ground.

Anselm under the merged formula: height (depth) 0.98666, reach 1.38434,
registered 0.69581 (= tip magnitude × the depth "height"), diff 0.68853 vs
tolerance 0.09867 — a hard fail. And because the test asserts inline, it
aborts at Anselm (first in iteration order): the other 12 modeled-weapon
hunters were never evaluated in CI at all.

### The authored frame (what the registry documents)

`HunterModels.ModeledWeapon.Tip` is "(right, up, forward) as a fraction of
the model's height, feet at 0", and the bao/dex comments define the reach as
"the farthest point the hand bone carries **from the ground origin**". In
stored coordinates that frame is:

- up = stored Z; ground = that axis' minimum over the model's verts;
- height = stored Z extent;
- reach = max over verts the weapon bone carries (weight ≥ 0.5) of the
  distance from the ground origin — right and depth coordinates taken from
  the file origin (in these packs the file origin and the depth centre plane
  coincide; both readings reproduce identically);
- registered = `Tip.magnitude × height`; tolerance `TipBand × height`
  (unchanged, 0.10).

Reproduced from the shipped FBXs (raw binary parse of the Vertices arrays +
skin clusters, weight ≥ 0.5 — the same inputs Unity's `sharedMesh` /
`boneWeights` expose):

| hunter | height (Z) | reach | registered | diff | tol |
|---|---|---|---|---|---|
| anselm | 1.90000 | 1.38174 | 1.33992 | 0.0418 | 0.190 |
| bao | 1.90000 | 1.04834 | 1.04831 | 0.0000 | 0.190 |
| dex | 1.90000 | 1.22232 | 1.22241 | 0.0001 | 0.190 |
| haru | 1.90000 | 1.52746 | 1.63676 | 0.1093 | 0.190 |
| ines | 1.70000 | 1.80426 | 1.80435 | 0.0001 | 0.170 |
| jax | 1.90000 | 1.95599 | 1.93718 | 0.0188 | 0.190 |
| mina | 1.90000 | 1.76124 | 1.76117 | 0.0001 | 0.190 |
| nadia | 1.90000 | 1.93689 | 1.89572 | 0.0412 | 0.190 |
| odette | 1.90000 | 1.82956 | 1.82762 | 0.0019 | 0.190 |
| pip | 1.90000 | 1.53289 | 1.53294 | 0.0000 | 0.190 |
| sera | 1.90000 | 1.47899 | 1.47836 | 0.0006 | 0.190 |
| silas | 1.90000 | 1.91528 | 1.89658 | 0.0187 | 0.190 |
| suki | 1.90000 | 1.99642 | 1.99641 | 0.0000 | 0.190 |

All 13 pass with the existing registry values. (The investigation's quoted
anselm numbers — reach 1.38174, registered 1.33992, diff 0.0418 — reproduce
to the digit; bao/dex diffs ~0.0000 confirm PR #143's re-registrations were
measured in exactly this frame.)

### Fix

- Measure in the authored frame above: floor/height from stored Z over the
  whole model, reach as the distance from the ground origin.
- Fault-tolerant: collect every hunter's failure and report them all by
  name at the end (the `Measure` pipeline's pattern), so one failure can
  never mask the rest again.

## Bug 2 — `WeaponPropsMeasureAtTheirRegisteredReach` generalises Kai's tip

The check asserts **every** prop's `bounds.max.y` ∈ 1.55 ± 10% — but 1.55 is
Kai's blades' registered tip (`Hunter3D.BuildKaiWeapon`), not a universal
prop reach. Toma-gauntlets are a fist cap with verified extent +0.40
(plans/2026-12-15-weapon-props.md, PR #140): CI's "failure" value
0.400007784 **is** the on-spec tip. Most other props fail identically
(teo-gauntlets +0.46, juno-drone 0.30 span, kofi-spear passes only by luck
at +1.60).

### Fix

- The 1.55 ± 10% check (and its pommel check) is scoped to `kai-blade-*`
  props only. The chain link keeps its existing size check.
- Every other prop is asserted against its **own** registered tip ± 10%
  (`BladeBand`, unchanged), from a per-prop table in code. Source: the
  verified-lengths table in plans/2026-12-15-weapon-props.md (PR #140,
  independently re-verified there). The gate measures `bounds.max.y` of the
  instantiated prefab; props are stored with the grip at the origin and the
  length axis on **stored Z**, which the importer's node rotation maps to
  world Y at net scale 1 (proven on Kai's blades; toma's CI reading
  0.400007784 vs stored +0.4000). So for a prop whose plan entry gives a
  grip split, the registered tip is the split's + side. Where the plan
  gives a size rather than a tip extent, the derivation is:

| prop | registered | derivation |
|---|---|---|
| kofi-spear | 1.60 | split −0.50 / +1.60 |
| toma-gauntlets | 0.40 | split −0.02 / +0.40 (fist cap) |
| teo-gauntlets | 0.46 | split −0.02 / +0.46 |
| lio-bow | 0.035 | plan gives a size: span 1.30 along the limb axis (stored Y, ±0.65). `bounds.max.y` reads the out-of-plane axis (stored Z): shipped extent +0.035, half the centred limb thickness |
| doha-shield | 0.725 | slab height 1.05 with split −0.325 / +0.725 on the height axis (stored Z): the gate reads the split's + side, not the 1.05 total |
| aya-lance | 2.30 | split −0.85 / +2.30 |
| yuna-katana | 1.37 | split −0.14 / +1.37 |
| rin-daggers | 0.71 | split −0.14 / +0.71 |
| eira-glaive | 2.03 | split −0.87 / +2.03 |
| diego-hookswords | 1.10 | split −0.20 / +1.10 |
| tavita-club | 1.40 | split −0.10 / +1.40 |
| lucien-revolvers | 0.43 | split −0.02 / +0.43 |
| hollis-sledgehammer | 1.42 | split −0.12 / +1.42 |
| ezra-boomerang | 0.57 | split −0.05 / +0.57 |
| corvin-rifle | 1.15 | split −0.05 / +1.15 |
| mirelle-whip | 1.05 | verified outcome split −0.10 / +1.05 (the target table's "~0.50 across" was the coil size, not the shipped length-axis extent) |
| coralie-harp | 0.85 | frame height 0.85 with split −0.05 / +0.85 |
| amara-atomizer | 0.35 | split −0.03 / +0.35 |
| calla-needles | 0.58 | split −0.04 / +0.58 |
| brigid-foamcannon | 1.00 | split −0.05 / +1.00 |
| juno-drone | 0.043 | plan gives a size: rotor span 0.30 (stored X/Y, ±0.15). `bounds.max.y` reads the body height on stored Z: shipped extent +0.043 |
| mags-skateboard | 0.55 | deck size 1.10 with split −0.55 / +0.55 along the deck axis, which the file stores on Z: the gate reads the + half (grip centred) |
| wren-picks | 0.55 | split −0.03 / +0.55 |

- Fault-tolerant here too: all props are measured and every failure is
  reported by name.

## Verification

- Local reproduction above (raw FBX parse) for the reach frame; prop table
  cross-checked against the shipped FBXs' stored extents.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors.

## Outcome (CI, 2026-12-15)

- Branch run 49698516020 (edit-mode job): **208 tests, 206 passed.** Both
  fixed tests pass outright — `ModeledWeaponsReachTheirRegisteredTips` and
  `WeaponPropsMeasureAtTheirRegisteredReach` are not in the failure list.
  (One framing note: Unity's importer hands `sharedMesh` the verts at
  0.01× the file's stored values — Anselm's height reads 0.019 in-engine —
  but both checks are ratios against quantities from the same verts, so
  the frame fix is unaffected. Main's failing Anselm reading under the old
  formula, reach 0.014 vs registered 0.007, is the local reproduction
  × 0.01, digit for digit.)
- The run's only 2 failures are **pre-existing on main and untouched by
  this PR**: main at this branch's base commit (run 49696521437) fails 4 —
  the same two Silas readings, bit-identical, plus the two tests fixed
  here. The Silas findings, for a separate model-side look (his pack
  changed in the hem/stored-pose work; nothing in this PR touches his
  model or those two tests):
  - `HunterHeightsSitWithTheRoster`: silas body fraction 0.867 vs roster
    median 0.968 (−0.104, band ±0.08).
  - `HuntersStandOnTheGround`: silas idle feet sit +0.073 of his height
    off the ground (band ±0.030).
  At the previous main head the heights/grounding failures were Haru and
  Ezra; PR #153's stored-pose normalization cleared those two, and the
  gate now surfaces Silas instead — the fault-tolerant-by-name pattern
  working as intended in the Measure-based tests.
