# Stored-pose normalization — Silas (2026-12-15)

> Follow-up to `plans/2026-12-15-stored-pose-normalization.md` (Haru/Ezra,
> PR #153). This branch is based on PR #153's branch
> (`zara/stored-pose-normalization`), which is not yet merged; this PR's diff
> against that branch is this plan plus `silas/silas.fbx`. When PR #153
> merges, this PR retargets to main unchanged.

## Problem

With Haru and Ezra normalized, the model QA gate's two stored-pose checks
fail on **Silas** — the failures were there all along and masked, because
both tests assert in roster order and stop at the first failure, and
Haru (heights) and Ezra (grounding) stood in front of him. CI on PR #153's
branch (run 49694568655, the same code state as this branch's base) reads:

| Check | Band | Silas (CI) |
|---|---|---|
| `HunterHeightsSitWithTheRoster` — body fraction vs roster median 0.968 | ±8% | **0.867 (−10.4%)** |
| `HuntersStandOnTheGround` — idle residual, fraction of bind height | ±0.030 | **+0.0732** |

Same signature as Haru/Ezra: his prefab binds at his Attack clip's opening
frame (a lunging step), not at rest. The folded bind shrinks his percentile
span (heights) and plants the bind's lowest point well below his idle's
lowest point, so the game grounds him by that planted point and his idle
feet hover +0.073 of his height (~13 cm at his scale). He is last-but-one
in roster order (41st of 42; only Suki stands behind him), so these two
failures are the tail of the stored-pose queue for these tests.

## The defect class and its falsification history

Established across PR #142's reconciliation, PR #153, and the PR #154
probe (three CI runs); recorded in full in the Haru/Ezra plan:

1. **First diagnosis (falsified):** Unity binds from the bone `Model`
   nodes' `Lcl` transforms, so patching rest `Lcl` values into the file
   should re-bind the prefab at rest. PR #153 shipped that patch; CI read
   Haru/Ezra **byte-identical** to unpatched, and the probe's dumps of
   patched vs unpatched files were identical in Unity, every bone. The
   `Lcl` patch alone changes nothing in the engine.
2. **Established mechanism:** these FBXs carry no current-take pointer,
   the AnimationStacks sit in alphabetical order, and **Unity derives the
   prefab's bone transforms from the first stack evaluated at t=0** —
   `Attack`. The `BindPose` element and skin clusters *are* rest-derived
   and do drive skinning; they just do not set the hierarchy pose. The
   static `Lcl` values are the fallback for nodes a stack does not curve.
3. **Corrected fix (verified in CI, probe run 3):** insert an empty
   `Armature|BindPose` AnimationStack as the file's first stack (tool
   phase 2), over the phase-1 rest `Lcl` patch. With no curves in the
   first stack, t=0 falls back to the static `Lcl` transforms — rest.
   Haru's body fraction flipped 0.829 → 0.9365 and Ezra's grounding
   +0.0368 → −0.0093 in-engine.
4. **What a Blender sweep cannot see:** Blender's importer also leaves
   pose bones at the first take, but its *rest reading* comes from
   `Model`/`BindPose` — so rest-referenced Blender numbers (the whole
   2026-12-15 sweep, PR #143's registry fixes, PR #147's tuning) describe
   a pose the game never bound. Every stored-pose outlier so far was
   invisible to the sweep and visible only to the in-engine gate.

## Fix

Run `tools/models/normalize_stored_pose.py` (PR #153's tool, unchanged) on
`unity/Assets/Ranksurge/Models/Hunters/silas/silas.fbx`: phase 1 writes the
rest-pose `Lcl Translation/Rotation` payloads in place; phase 2 inserts the
empty `Armature|BindPose` stack as the first stack via the byte-exact FBX
re-writer. Proof standard, same as Haru/Ezra: geometry, skin clusters, the
`BindPose` element and **all 15 takes byte-identical**; the only byte
changes are the bone `Lcl` payloads and the inserted stack/layer/
connection/take records (Definitions counts +1/+1); file grows by the
inserted records only. The tool run on the shipped original must reproduce
the committed file byte for byte.

No mesh, texture, clip, weight, rest-pose, or registry change. Silas has
no `BodyScales` or `GroundOffsets` entry (both default), and none is
added. No Meshy work — **0 credits**.

Source-pack note: unlike Haru/Ezra, Silas has no byte-identical merged
output in `~/workspace/api-models/silas/` (that folder holds the pre-merge
sources: `rigged.fbx`, `clips-a/b.fbx`, …), so there is no source copy to
keep in sync. A full re-merge through `merge_hunter.py` would reintroduce
a first-take bind; re-running this tool on the merged file is the standing
remedy, as with Haru/Ezra.

## The hem interaction (PR #147) — what must be measured

PR #147 re-weighted Silas's coat hem (1,929 loose-cloth verts: below-knee
leg-chain weight moved to the same-side UpLeg, feathered by bind height)
and tuned it against the **rest-referenced** Blender numbers: idle
grounding +0.0032, feet 8.5%/9.6%, with one accepted residual tradeoff —
in the deepest lunge frames of one-shot clips the thigh-rigid coat panel
sweeps below the floor line (worst: Attack at 75%, −0.174; Dead −0.387,
a corpse pose). Those numbers were all measured against the rest floor.

The bind change does not touch the hem itself: clips and skin bindposes
are byte-identical, and clip curves are absolute local transforms, so the
hem's motion in root space cannot change. What changes is the **floor
reference** — `Hunter3D` and the gate both ground by the bind bounds:

- Under the current Attack bind, the bind's lowest point sits ~0.13 m
  below the rest floor (derived from the CI residual; to be measured
  exactly). The game therefore raises the whole model by that much: his
  idle hovers (+0.073 — the visible defect), and the Attack-75% hem sweep
  is incidentally masked by the same raise.
- Under the rest bind, the floor is the rest floor — exactly the
  reference PR #147 measured and accepted against. Idle lands at the
  repaired +0.0032, and the hem's worst sweeps take the full published
  values (−0.174 at Attack 75%).

So the question is empirical, not assumed: measure the hem verts' lowest
point in **every clip, every frame**, in root space (bind-independent),
and report the worst clearance against **both** floors — old (Attack
bind) and new (rest bind) — plus the idle/Attack gate samples. Verdict
options: the repair *holds* (in-game behaviour becomes what PR #147
published), *needs re-tuning* under the new bind, or is *unaffected*.
The measurements land in the Outcome section below before this PR is
reviewed; if re-tuning were needed it would be a separate change, not
folded into this one.

## Verification

- **Byte diff** (parser-level, original vs patched): confined to bone
  `Model` `Lcl Translation/Rotation` payloads + the inserted phase-2
  records; geometry, clusters, `BindPose`, and all 15 takes byte-identical;
  round-tripping the untouched original through the re-writer reproduces
  it byte for byte.
- **Blender replication** of the gate formulas (supporting evidence):
  stored pose = Attack @ f1 confirmed for this pack; body fraction and
  grounding residual before (stored bind) reproducing the CI readings,
  after (rest bind) inside both bands; feet and dip (bind-independent)
  unchanged.
- **Hem pass** as designed above.
- **Local gate:** CoreTests / GameCheck / UgsCheck build, 0 errors.
- **CI (the verdict):** this PR's edit-mode run must no longer fail on
  Silas in `HunterHeightsSitWithTheRoster` or `HuntersStandOnTheGround`,
  and must name whoever those tests fail on next, if anyone (Suki is the
  only model behind Silas in roster order; the two pre-existing weapon
  failures — Anselm's modeled tip, Toma's gauntlets prop — are separate
  tests and predate this work).

## Merge checklist (AGENTS.md)

- [x] Local gate: CoreTests / GameCheck / UgsCheck build, 0 errors.
- [x] CI edit-mode job — Silas heights and grounding flipped in-engine
      (both tests pass outright; see Outcome §CI).
- [ ] In-engine screenshots of Silas (idle + attack) attached to the PR
      from the capture run — **no screenshots, no merge**.
- [ ] Owner's device verdict is the final visual gate.

## Outcome

### Diagnosis confirmed for this pack

Blender, shipped file: the pose the importer leaves on the pose bones is
**exactly** Attack @ frame 1 (min −0.13019, height 1.90739, percentile span
1.70026 — identical to the fourth decimal with Attack explicitly sampled at
its first frame). Rest reads min −0.0000001, height 1.90000, span 1.85823.
Blender's stored-pose gate replication reads body fraction 0.8914 and
grounding +0.0700 against CI's 0.867 / +0.0732: same pose, same verdict —
the residual gap is Unity's importer-side curve reduction at t=0 (its bind
sits slightly deeper in the crouch; the bind *minimum* agrees to ~0.0002,
−0.13019 vs the ≈−0.130 the CI residual implies). The after-state is a
static rest pose, the quantity the two pipelines agreed on to ~0.002 for
Haru/Ezra, so the rest readings below are the prediction CI verifies.

### Byte diff (parser-level, offset-normalized)

Original 4,135,932 bytes → patched 4,136,492 (**+560**, the inserted
records — the same delta as Haru/Ezra). Round-tripping the untouched
original through the tool's re-writer reproduces it byte for byte. Of the
5,340 `Objects` children, 5,312 re-emit byte-identically; the only changed
subtrees are the **28 bone `Model`s** (phase-1 `Lcl` payloads, asserted
equal to an independent no-bake rest export's values; no other property —
including `Lcl Scaling` — differs on any bone), and the only additions are
the `Armature|BindPose` AnimationStack and AnimationLayer. **Geometry, all
Deformer (skin cluster) subtrees, the `Pose`/`BindPose` element, and all
15 AnimationStack subtrees are byte-identical.** Connections: all 6,657
originals preserved verbatim, +1 (layer→stack). Takes node: the `BindPose`
entry inserted after `Current`, all 16 original entries preserved in
order. Definitions counts: AnimationStack/AnimationLayer 15→16, nothing
else. The tool reproduces the committed file byte for byte from the
shipped original (md5 b6ef9195…), and re-running it on the patched file is
a no-op. The patched file imports in Blender with the same 15 actions and
16,853 verts, rest readings unchanged.

### Gate replication (Blender; CI is the verdict)

| Check | Band | Before (stored bind) | After (rest bind) |
|---|---|---|---|
| Body fraction (vs CI median 0.968) | ±8% | 0.8914 Blender / **0.867 CI** | **0.9780** (+1.0%) |
| Grounding residual | ±0.030 | +0.0700 Blender / **+0.0732 CI** | **+0.0017** |
| Feet L / R in idle | ≤ 15% | 0.0851 / 0.0957 | unchanged (bind-independent) |
| Attack dip @55% | [0.55, 0.92] | 0.7174 | unchanged (bind-independent) |

### Hem interaction — verdict: the PR #147 repair HOLDS, no re-tuning

The hem vert set was recovered with the repair tool's own selection logic:
**exactly 1,929 verts**, the set PR #147 re-weighted. Every clip was
sampled at **every frame** (plus the six fractions of PR #147's method).
The hem's root-space motion cannot change under this fix — weights,
clips and skin bindposes are byte-identical (above) — so the table states
each clip's worst hem point once, against both floors: the old Attack
bind (floor at −0.13019) the game grounds by today, and the rest bind
(floor at 0.00000) it grounds by after this fix.

| Clip | Worst hem (root space) | vs old floor | vs new floor |
|---|---|---|---|
| Idle | +0.0072 | +0.137 | +0.007 |
| Idle1 | +0.0364 | +0.167 | +0.036 |
| Idle2 | +0.0402 | +0.170 | +0.040 |
| CombatIdle | −0.1066 @f12 | +0.024 | −0.107 |
| Victory | +0.0048 | +0.135 | +0.005 |
| Walking (hem) | +0.0479 | +0.178 | +0.048 |
| Running (hem) | +0.0399 | +0.170 | +0.040 |
| HitReaction | −0.0563 @f5 | +0.074 | −0.056 |
| Attack | −0.1819 @f5; −0.1737 @75% | −0.052; −0.044 | −0.182; −0.174 |
| Skill1 | −0.1683 @f16 | −0.038 | −0.168 |
| Skill2 | −0.1976 @f11 | −0.067 | −0.198 |
| DoubleCombo | −0.2316 @f27 | −0.101 | −0.232 |
| TripleCombo | −0.2106 @f31 | −0.080 | −0.211 |
| RegularJump | −0.2794 @f9 | −0.149 | −0.279 |
| Dead | −0.3867 @f50 | −0.257 | −0.387 |

Cross-check against PR #147's published (rest-referenced) numbers at the
shared sample points: Attack @75% −0.1737 vs −0.174, Dead −0.3867 vs
−0.387, Skill1 @55% −0.1560 vs −0.156, CombatIdle −0.1066 vs −0.106 —
the repair's measurements reproduce to the third decimal. The denser
every-frame sampling finds slightly deeper transient points the six-
fraction sampling missed (Attack −0.1819 in the opening crouch at f5,
DoubleCombo −0.2316, RegularJump −0.2794 in its crouch wind-up) — same
phenomenon, same clips, a few frames long.

Reading of the table:

- **Standing idles — the repair's home ground — are clean under both
  floors.** In Idle1 the hem never comes within 3.6 cm of the floor; the
  idle's lowest point is a sole vertex (+0.0010 every-frame, +0.0032 at
  the gate's samples). Under the new bind his feet are the floor
  reference in game, exactly as PR #147 intended; under the old bind the
  same idle hovered +0.073 of height (the gate failure, ~13 cm of float).
- **The one-shot sweeps take exactly their published depths.** Every
  number PR #147 measured and accepted was rest-referenced; the rest
  bind makes the game's floor the rest floor, so the accepted tradeoff
  (thigh-rigid coat panel sweeping the floor for a few frames in deep
  lunges, worst published −0.174 at Attack 75%) presents as measured —
  no deeper. What the old bind did was mask ~0.13 of those sweeps with
  the same raise that floated his idle; that masking was never part of
  the repair's design, and buying it back would mean keeping the hover.
- **Dead (−0.387)** is the corpse pose, coat under the body, as
  documented in PR #147; unchanged in root space.

So: the hem repair was tuned against the rest floor all along, and this
fix moves the game's floor to the rest floor. The repair holds as
published; nothing about the new bind pushes any clip past the envelope
PR #147 measured, and no re-tuning is folded into this PR.

### Local gate

CoreTests / GameCheck / UgsCheck build, **0 errors** (1 pre-existing
warning each in GameCheck/UgsCheck, as in prior runs).

### CI (PR #155, unity run 49697566257 — the verdict)

**`HunterHeightsSitWithTheRoster` and `HuntersStandOnTheGround` both
PASS.** Silas no longer fails either test, and — the knock-on question —
**nobody fails next**: Suki, the only model behind Silas in roster order
(42nd of 42), is inside both bands in-engine, so both tests go fully
green and the stored-pose queue for them is empty. The Blender point
estimates for Silas's new readings (fraction 0.9780, residual +0.0017)
stand as the prediction; the gate prints values only on failure, and
there is no failure to print. `AttacksDipLikeTheSharedClip`,
`FeetReachTheGroundInIdle`, `HunterClipsCompleteAndSlotted` and the
monster test also pass.

The edit-mode job as a whole is still red on exactly the two failures
that predate this work, with readings **identical** to PR #153's run
(and to all three probe runs before it):

- `ModeledWeaponsReachTheirRegisteredTips` — anselm weapon reaches
  0.014, registered 0.007.
- `WeaponPropsMeasureAtTheirRegisteredReach` — toma-gauntlets tip at
  0.400, registered 1.55.

Those are separate defects (a modeled-weapon tip registration and a
weapon-prop scale), untouched by this change and by PR #153; they are
the remaining edit-mode queue.
