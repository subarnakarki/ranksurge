# QA fix-all — DEAD-POSE follow-up (limb penetration)

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-deadpose` (from `zara/qa-fix-all`) ·
**Status:** in progress — **DO NOT MERGE** (qa-fix-all binding rules apply;
Subarna's device verdict is the final visual gate)

Follow-up to `plans/2026-12-15-qa-fix-all-residuals.md` §2a/2b/3b. That worker
ground-truthed the battle-coverage Dead flags: neither corpse sinks as a body
(root lifts correctly rejected); what remains is single-limb floor penetration
in the resting pose. Floor = z 0; all measurements Blender vertex-level
(`to_mesh()` evaluated, every frame of the named take).

## Items

1. **odette — Dead take**: true min −0.6338 at f88, persistent in final frames;
   ~1,100 below-floor verts are RightToeBase/RightFoot. Pose-edit the
   RightFoot/RightToeBase rotation track over the penetrating frame range so
   the foot rests ON the floor (≈0, toes flat), feathered in, fall preserved.
2. **kai-a — Dead take**: true min −0.2919 at f75; below-floor mass is one
   LeftLeg shin (283 verts). Same treatment on the offending leg-bone track.
3. **doha — ShieldPushLeft (judgment)**: shield rim (LeftForeArm/LeftHand
   verts) overshoots to −0.222 during f22–31. Reduce to −0.05…0 by adjusting
   the shield-arm track over that window ONLY if the plant read survives;
   otherwise revert and document. doha.fbx already carries the stored-pose
   normalization — export must preserve it (BindPose stack first, 17 takes
   identical names/ranges).

## Discipline

- Export follows `repair_silas_hem.py` / `strip_kai_remnants.py`: rename
  actions to bare clip names before export (no `Armature|` prefix gain),
  POSE position at export, merge_hunter FBX settings.
- Verify after export: take names + frame ranges identical, 28 bones,
  bind pose unchanged (for doha: BindPose stack still first).
- Measure before AND after at vertex level, every frame of each edited take;
  render resting poses before/after.

## Results

Tool: `tools/models/fix_dead_pose.py` (greedy per-frame pose solver, see its
docstring for the warm/cold modes and the ankle guard). All after-numbers
below are measured on the exported files (Blender `to_mesh()`, every frame
of the edited take). Export discipline verified for all three packs:
28 bones, bind-pose (REST) max vertex drift 0.000000–0.000001, every
non-edited take's per-frame min/max drift ≤ 0.0017 (bake resample noise),
take bare names + frame ranges identical to the shipped files.

### 1. odette — Dead — FIXED

- **Bones edited:** `mixamorig:RightFoot`, `mixamorig:RightToeBase`
  (rotation tracks only). **Window:** f56–90, envelope feather-in f56–64
  (smoothstep). Solver mode: warm-start. Peak deltas at the resting frames:
  RightFoot ≈ 96°, RightToeBase ≈ 42° — large because the penetrating mass
  is not the shoe: 1,374 verts are max-weighted to RightToeBase, including
  much of the feather skirt, and they hang up to 0.65 below the toe joint
  in the resting pose, so the foot/toe rotation carries the skirt with it.
  In the after-render the skirt fans above the floor around her legs
  instead of spearing through it (log renders).
- **Before:** min −0.6338 at f88; f80–90 mins −0.60…−0.63; 993–1,101 verts
  below floor per final frame (1,081 of them RightToeBase at f88).
- **After:** toe/foot verts at ≥ −0.003 in the solver's target set at
  f85–90 (keyed check); on the exported file, f70–90 have **1–4 verts**
  below floor per frame. The only persistent one is a single pre-existing
  `RightUpLeg` vert (index 11812, −0.069…−0.111 across f70–90) that was
  already below floor in the shipped file and is outside this item's
  foot/toe scope — the overall take min is now that vert (−0.0832 at f88),
  not the foot. Fall frames f1–55 are untouched (envelope starts at f56).
- Stored-pose normalization preserved: `normalize_stored_pose.py` re-run
  on the export — `Armature|BindPose` stack is first again, 15 takes.

### 2. kai-a — Dead — FIXED (with a documented trade-off)

- **Bones edited:** `mixamorig:LeftUpLeg`, `mixamorig:LeftLeg` (the
  penetrating verts are blended 0.33–0.61 UpLeg / 0.39–0.67 Leg — the
  residuals' max-group count named the shin, but a Leg-only edit needs a
  ~150° fold; splitting across the leg chain needs UpLeg ≈ 21–28° +
  Leg ≈ 14–24° per frame). **Window:** f43–90, feather-in f43–51.
  Solver mode: cold + rotvec smoothing (warm-start ratcheted to 57°/46° —
  rejected). Ankle guard held (LeftFoot head ≤ +0.30 z / 0.35 xy).
- **Before:** min −0.2919 at f75, −0.2251 at f90; 248–457 verts below
  floor per frame from f43 on.
- **After (exported file):** f50–90 mins between −0.049 (one transient
  f59 LeftFoot settle) and +0.010; final frames f85–90: −0.007…−0.001
  with 3–15 below verts, all of them the *right* leg's shallow ground
  contact — LeftLeg/LeftUpLeg below-count is 0 in the final frames.
  The feather ramp preserves the fall: f43–49 penetration shrinks
  −0.034 → −0.008 as the envelope grows instead of popping.
- **Trade-off (flagged for the coordinator/device gate):** the penetrating
  mass is the coat/shin underside blended across the knee, rigid with the
  leg — lifting it to the floor rotates the whole left leg, so in the
  resting renders the left leg rests bent with the boot raised (~0.2–0.3)
  rather than flat like the shipped pose. Numbers meet the item's spec
  (shin on the floor, fall preserved); if the raised-leg read is rejected
  on device, the remaining route is a silas-hem-class *weights* edit
  (move the coat flap off the leg chain), which is outside this item's
  pose-edit scope.

### 3. doha — ShieldPushLeft — FIXED (judgment item: plant read survives)

- **Bones edited:** `mixamorig:LeftArm`, `mixamorig:LeftForeArm`,
  `mixamorig:LeftHand` (shield-arm chain; the shield itself is
  ForeArm-weighted). **Window:** f18–35 envelope (in f18–22, out f31–35);
  the solver found zero correction needed outside f22–31 — exactly the
  plant window. Peak deltas at f27: Arm 25.9°, ForeArm 21.0°, Hand 17.3°.
- **Before:** plant window mins −0.077 (f22) … −0.2219 (f27) … −0.064
  (f31); 212 ForeArm + 44 Hand verts below floor at f27.
- **After (exported file):** plant window overall mins **−0.011…−0.018**
  (f22–31) — inside the −0.05…0 target band; at f27 the shield's
  below-floor count is 8 verts (was 256), min −0.0178. The remaining
  below-floor verts in the window are the take's pre-existing
  RightFoot/RightToeBase ground contact (−0.015 class, present in every
  frame, untouched).
- **Verdict: FIXED, not reverted.** Before/after renders at f27: the rim
  goes from visibly bulging under the floor plane to kissing it; the
  shield stays planted, the crouch and body line are unchanged, nothing
  lifts off the ground. The correction tilts the shield a few degrees
  back around the arm chain — the plant read survives.
- Stored-pose normalization preserved: `normalize_stored_pose.py` re-run
  on the export — `Armature|BindPose` stack first (byte-verified),
  17 takes identical names/ranges, 28 bones, bind drift 0.000000.

## Confirmation criteria (coordinator full check)

1. Fresh battle-coverage scan: odette/kai-a Dead final-frame mins should
   read ≈ −0.08 (single pre-existing UpLeg vert) / ≈ −0.01 instead of
   −0.328 / −0.223; doha ShieldPushLeft plant ≈ −0.02 instead of −0.154.
2. In-engine captures of the three resting poses (device verdict is the
   final visual gate — in particular kai-a's bent-leg rest, §2).
3. Local gate on this branch: CoreTests / GameCheck / UgsCheck build,
   0 errors (result in the worker log).
