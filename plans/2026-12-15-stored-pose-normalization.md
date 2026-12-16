# Stored-pose normalization — Haru and Ezra (2026-12-15)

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

## Merge checklist (AGENTS.md)

- [ ] Local gate: CoreTests / GameCheck / UgsCheck build, 0 errors.
- [ ] CI edit-mode job (the gate itself) — Haru heights and Ezra grounding
      are the two readings this PR exists to turn green.
- [ ] In-engine screenshots of both models (idle + attack) attached to the
      PR from the capture run — **no screenshots, no merge**.
- [ ] Owner's device verdict is the final visual gate.
