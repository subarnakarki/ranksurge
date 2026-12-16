# Stored-pose normalization — Haru and Ezra (2026-12-15)

> **CORRECTION (2026-12-16): the diagnosis and fix below were falsified
> in-engine.** Unity does not bind from the `Model` nodes' `Lcl` transforms —
> patching them changed nothing in the engine (CI, then a dedicated probe:
> §Correction at the end of this doc). The corrected mechanism (first
> AnimationStack evaluated at t=0) and the corrected two-phase fix are
> documented there and in the tool's docstring. The original text is kept
> unedited as the record of the first approach.

## Problem

Unity's prefab bind is each FBX's *stored pose* (the bone `Model` node
transforms), not the armature rest pose. PR #142's reconciliation
(`plans/2026-12-15-model-qa-gate.md`, "Reconciliation") settled that the
gate's in-engine readings are the truth, and that two packs' stored poses are
irregular:

- **Haru** — stored pose folded: percentile span −11.7% vs her own rest pose,
  where the roster's stored poses sit −1.4…−4.0 points from rest. Her rest
  proportions (body fraction 0.934) and full span (1.890) are normal and
  `Hunter3D` normalizes by full span, so she is *not* mis-sized on screen —
  but the gate's heights check, measuring the stored pose, reads her body
  fraction at 0.8295 against the roster's 0.967 median (−14.2%, band ±8%).
- **Ezra** — his stored pose is a lunge: a toe planted 0.076 below his idle
  ground. The game grounds him by that toe (`Hunter3D` grounds by the bind
  bounds), so his idle feet hover: gate grounding residual +0.0316 of height,
  just over the ±0.030 band. His idle itself is normally grounded (idle
  minimum −0.0176 against the stored ground).

Every other roster pack's stored pose sits close enough to rest that both
checks pass; these two are the outliers the reconciliation flagged for a
model-side fix.

## Diagnosis (measured on the shipped files, Blender)

Reading the shipped FBXs three ways — armature rest pose, undeformed
geometry, and the pose the importer leaves on the pose bones (= the stored
pose Unity binds) — the stored pose is *exactly* the pack's Attack clip at
frame 1 for both packs (identical bounds to 4 decimals):

| Pack | Reading | Height | Span (P99.5−P0.5) | Body fraction | Min |
|---|---|---|---|---|---|
| haru | rest / undeformed | 1.9000 | 1.7747 | 0.9341 | 0.0000 |
| haru | stored (= Attack @ f1) | 1.8899 | 1.5677 | **0.8295** | −0.0005 |
| ezra | rest / undeformed | 1.9000 | 1.8722 | 0.9853 | 0.0000 |
| ezra | stored (= Attack @ f1) | 1.8493 | 1.8056 | 0.9764 | **−0.0761** |

Why the exporter does this (Blender 4.2.3 `io_scene_fbx`, read at the source
and confirmed experimentally): the skin clusters' `TransformLink` matrices
and the `Pose`/`BindPose` element are written from the bones' **rest**
matrices (`fbx_object_matrix(rest=True)`), but the bone `Model` nodes'
`Lcl Translation/Rotation` — the transforms Unity builds the prefab's bone
hierarchy from, and the ones Blender's importer reconstructs as pose bones —
are written from the *evaluated pose at data-gather time*, which the
animation bake leaves at the first baked take's first frame. So every
Blender-merged pack binds at its first take's opening frame; for most of the
roster that frame is a near-rest stance (−1.4…−4.0 points of span), and for
Haru (deep crouch into her swing) and Ezra (lunge step) it is not.

Two exporter routes were tried and rejected experimentally:

- Export with the armature in `REST` pose position: the bind comes out as
  rest, but the bake samples the evaluated pose, so **every clip bakes as
  the rest pose** (per-clip vertex drift 0.5–2.4 m — the trap
  `repair_silas_hem.py` already documents).
- Reset the pose bones and export normally: the bake still leaves the
  first-take pose in the `Model` nodes — the bind comes out unchanged
  (0.8295). A no-bake export writes the rest bind but drops every take.

## Fix

`tools/models/normalize_stored_pose.py` (new, this PR) patches the shipped
FBX binaries **in place at the byte level**:

1. Import the pack in Blender, reset the pose bones to rest, and export a
   throwaway no-bake FBX — its bone `Model` nodes carry the rest-pose
   `Lcl Translation/Rotation` in FBX convention (verified: that file's
   stored reading is the rest pose, body fraction 0.9341, min 0.0000).
2. Parse both binaries; for every bone (`LimbNode`) `Model`, copy the rest
   `Lcl Translation` and `Lcl Rotation` values from the throwaway export
   into the shipped file's matching node, overwriting the float64 payloads
   at their recorded offsets. Nothing else is touched: geometry, skin
   clusters, the `BindPose` element, textures' companion data, and **every
   animation take are byte-identical**; file length is unchanged.
   (`Lcl Scaling` is left as shipped — it differs from the rest export only
   at the 1e-6 float-noise level and carries no pose.)

Applied to `haru/haru.fbx` and `ezra/ezra.fbx`. The byte-identical merge
outputs in the source packs (`~/workspace/api-models/haru-v2/haru-merged.fbx`,
`ezra-v2/ezra-merged.fbx`, md5-verified identical to the shipped files) are
patched with the same output so the source tree stays in sync. Note a full
re-merge through `merge_hunter.py` would reintroduce a first-take bind
(pipeline behaviour above); re-running this tool on the merged file is the
standing remedy, and it is idempotent (a normalized file's stored pose *is*
rest, so a second run rewrites the same values).

No mesh, texture, clip, rest-pose, or registry change. No Meshy work —
**0 credits**.

## Verification (gate formulas, Blender replication of `ModelQaTests`)

The gate measures the *stored* pose for bind and samples the rig's first
idle on the same instance (pose bones start at the stored pose, exactly as
the prefab's bones do); the replication mirrors that sequence. Before →
after:

| Check | Band | Haru before | Haru after |
|---|---|---|---|
| Stored span vs rest span | roster −1.4…−4.0 pts (rest = 0) | −11.7 pts | **0.0 pts (stored = rest)** |
| Body fraction vs roster median | ±8% | 0.8295 (−14.2%) | **0.9341 (−3.4%)** |

| Check | Band | Ezra before | Ezra after |
|---|---|---|---|
| Stored lowest point vs idle ground | — | toe −0.0761 below | **stored min = rest min (0.0000)** |
| Grounding residual ((idleMin − bindMin) / bindHeight) | ±0.030 | +0.0316 | **−0.0093** |

Plus, per pack: clip inventory and frame ranges unchanged (all 15 takes);
the byte diff is confined to bone `Model` `Lcl Translation/Rotation`
payloads (parser-verified: haru 747 bytes across 28 bones, ezra 735 bytes
across 28 bones, 0 bytes outside those payloads, file lengths unchanged);
tri/vert counts unchanged (haru 33,077 tris / 17,221 verts; ezra 29,592
tris / 16,146 verts); idle renders before/after at battle scale showing
Haru visually identical and Ezra's idle sitting on the ground plane instead
of hovering above it.

## Outcome (measured after the patch)

Gate replication re-run on the patched files (after-state replication
starts the pose bones at the new rest bind, mirroring the prefab; Blender's
importer itself always leaves them at the first take, so the bind reading
is taken from the patched file's `Model` values, which the byte diff proves
are the rest values):

- Roster median body fraction unchanged at 0.9673 (42 models).
- Haru: bind = rest (height 1.9000, body fraction 0.9340 → **−3.44%** vs
  median, inside ±8%); idle minimum unchanged at −0.0250 (the idle's lowest
  verts ride keyed bones, so the clip itself is untouched by the bind);
  grounding residual −0.0132 (was −0.0130, inside ±0.030 throughout);
  attack dip ratio 0.827 and idle foot-height shares identical before/after.
- Ezra: bind = rest (min **0.0000** — the planted toe is gone; height
  1.9000; body fraction 0.9853 → +1.87% vs median); idle minimum unchanged
  at −0.0176; grounding residual **−0.0093** (was +0.0317 in replication /
  +0.0316 in CI), inside ±0.030; dip 0.710 and foot shares identical.
- Before-state replication reproduced the CI readings exactly (haru
  0.8295 / −14.24%, roster median 0.9673, ezra residual +0.0317, idle min
  −0.0176), so the after-state numbers are on the same scale as the gate.
- Renders (Idle1 mid-frame, floor placed at the bind's lowest point, the
  way the game grounds the prefab): Haru before/after visually identical;
  Ezra before shows both boots floating with detached shadows, after shows
  the planted boot on the floor.

## Correction (2026-12-16): the Lcl diagnosis was falsified in-engine

### What CI showed

PR #153 as first pushed (the `Lcl` byte-patch alone) failed the gate with the
readings **unmoved**: Haru body fraction 0.829 vs roster median 0.968
(−0.1437, band ±8%), Ezra grounding +0.0368 (band ±0.030). The Blender
replication above had predicted 0.9340 and −0.0093. The replication's "after"
bind was inferred from the patched `Model` values, never measured on a
re-import — Blender's importer reconstructs the pose from `Model` nodes, so
the replication measured Blender's bind source, not Unity's.

### The probe (PR #154, scratch branch, never merged)

A temporary edit-mode test (`StoredPoseProbeTests`) dumped, for both packs,
in the same CI run as the gate: the imported prefab's bone local transforms,
the `SkinnedMeshRenderer` bindposes, the gate's own bind quantities, and the
bone transforms after sampling Attack and Idle1 at t=0. Three runs:

1. **Patched files (PR #153 state)** — bind quantities reproduce the gate
   exactly (Haru frac 0.8287, Ezra bind min −7.6128 ≈ the −0.0761 planted
   toe). The prefab's pose is the Attack pose: its Hips transform is
   *identical* to sampling the Attack clip at t=0 (position exact, rotation
   0.0–1.5°), and the baked bind span/min match Blender's raw evaluation of
   Attack frame 1 (frac 0.8295). It matches neither the patched `Lcl` values
   (rest) nor Idle1 at t=0 (Hips rotation 55° away).
2. **Unpatched files (main)** — the entire probe dump is **byte-identical**
   to run 1: every bone local, every bindpose, every quantity. The `Lcl`
   patch changes nothing in Unity, at all. (This also settles the
   +0.0316 → +0.0368 Ezra drift between the reconciliation-era reading and
   PR #153's: same code, only the `Lcl` bytes differ, readings identical —
   the drift was code-state between branches, not the patch.)
3. **Fix candidates (below)** — both binds flip to rest (next section).

### The corrected mechanism

**Unity derives the imported prefab's bone transforms from the FBX's first
AnimationStack evaluated at t=0.** These files carry no current-take pointer
(the `Takes` node's `Current` is empty), the stacks sit in alphabetical
order, and the first stack is `Attack` — so both packs bind at their Attack
clip's opening frame. The `BindPose` element and the skin clusters *are*
written from rest and *do* drive the `SkinnedMeshRenderer` bindposes (the
probe's bindposes are rest-derived, and skinning is correct in game) — they
just do not set the hierarchy pose. The static `Lcl` values are what the
evaluation falls back to for nodes a stack does not curve — which is the
lever the corrected fix uses. (Blender's importer shows the same
first-take behaviour — the original plan even noted it "always leaves the
pose bones at the first take" — while its *rest-pose reading* of the file
comes from `Model`/`BindPose`. The two importers read different elements;
the first version of this plan conflated them.)

### The corrected fix (tool, two phases)

`tools/models/normalize_stored_pose.py` now does both:

1. **Phase 1 (unchanged from PR #153):** rest `Lcl Translation/Rotation`
   payloads patched in place. Inert on its own in Unity — but it is the
   fallback pose phase 2 exposes, so it stays.
2. **Phase 2 (new):** an empty `Armature|BindPose` AnimationStack is
   inserted as the file's first stack (with its AnimationLayer, a
   layer→stack connection, a zero-length `Takes` entry, and the
   Definitions counts bumped), via a byte-exact FBX re-writer: every
   property payload is copied verbatim, only absolute node end offsets are
   recomputed, and round-tripping an untouched file reproduces it byte for
   byte (asserted in the tool's development and re-verified on both packs).
   With no curve nodes in the first stack, the t=0 evaluation falls back
   to the static `Lcl` transforms — the rest pose from phase 1. The 15 real
   takes are byte-identical; geometry, clusters and `BindPose` are
   byte-identical; the file grows by 560 bytes (the new stack/layer/
   connection/take records). The empty stack imports as an empty extra
   clip named `BindPose`; no controller references it (verified: clip
   completeness/slotting tests pass, and Blender still imports both packs
   with identical vert counts and identical 15 actions/frame ranges).
   The tool run on the shipped originals reproduces the CI-verified files
   byte for byte (haru md5 91c9e343…, ezra a2ffc090…), and the
   `api-models` source packs are patched with the same outputs.

### In-engine verification (probe run 3, CI — the verdict that counts)

| Check | Band | Before (CI) | After (CI) |
|---|---|---|---|
| Haru bind height | rest = 190.00 | 189.42 | **190.0018** |
| Haru body fraction vs roster median 0.968 | ±8% | 0.829 (−14.4%) | **0.9365 (−3.3%)** |
| Ezra bind lowest point | — | −7.6128 (toe planted) | **+0.0011** |
| Ezra bind height | rest = 190.00 | 184.93 | **189.9989** |
| Ezra grounding residual | ±0.030 | +0.0368 | **−0.0093** (implied by bind min 0.0011 and the unchanged idle min; the gate's assert no longer names Ezra) |

In that run's gate, `HunterHeightsSitWithTheRoster` and
`HuntersStandOnTheGround` no longer fail on Haru or Ezra. Both tests still
fail — on **Silas**, whose failures were there all along and masked: the
tests assert in roster order and stop at the first failure, and Haru/Ezra
stood in front of him. Silas reads body fraction 0.867 (−10.4%) and
grounding +0.073 in the same run — the same stored-pose signature (his
bind is presumably his own Attack opening frame, compounded by the hem
weights PR #147 tuned against that bind). **Silas is not fixed here**; he
is the follow-up, and merging this PR unmasks his two failures on main
until that follow-up lands. The run's other two failures
(`ModeledWeaponsReachTheirRegisteredTips` on Anselm,
`WeaponPropsMeasureAtTheirRegisteredReach` on toma-gauntlets) are
unchanged across all three probe runs and predate this work.

## Merge checklist (AGENTS.md)

- [ ] Local gate: CoreTests / GameCheck / UgsCheck build, 0 errors.
- [x] CI edit-mode job (the gate itself) — Haru heights and Ezra grounding
      flipped in-engine (probe run 3, above; the PR's own CI run on the
      final branch state is the confirmation of record).
- [ ] In-engine screenshots of both models (idle + attack) attached to the
      PR from the capture run — **no screenshots, no merge**.
- [ ] Owner's device verdict is the final visual gate.
