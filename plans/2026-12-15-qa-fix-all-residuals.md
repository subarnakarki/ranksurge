# QA fix-all — HUNTER RESIDUALS (battle-coverage scan follow-up)

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-residuals` (from `zara/qa-fix-all`) ·
**Status:** complete as scoped — **DO NOT MERGE** (qa-fix-all binding rules apply;
Subarna's device verdict is the final visual gate)

Evidence base: captures branch `pr-157/111-battle-coverage/battle-coverage/deformation-scan.txt`
+ per-character sheets. All numbers below are Blender vertex-level measurements
(evaluated `to_mesh()` per frame, every frame of the named take — denser than the
scan's every-10-frames sampling), floor = z 0 in pack space. Calibration warning
honoured: every flag was re-proven at vertex level before any model change.

## 1. doha (Gunho Pyo) — stored pose, PR #153 class — FIXED

- **Measurement:** shipped FBX had **no** `Armature|BindPose` stack (byte scan).
  First stack = `Attack`; its t=0 evaluated height is **1.3832** (min z 0.0028)
  vs rest-pose height **1.6000** (min z 0.0000) — the bind sat **13.6 % low**,
  which is why the scan's span ranges for doha start at ~1.11–1.17 instead of
  ~1.0 (Idle 1.109–1.132, Idle2 up to 1.586 at its arm-raise peak, Victory
  1.169–1.458). 28 bones. The api-models source
  (`~/workspace/api-models/doha-v2/doha-merged.fbx`) was byte-identical to the
  shipped FBX (md5 `fb31d4b6…`), i.e. the same file generation.
- **Fix:** `tools/models/normalize_stored_pose.py` on the shipped FBX
  (28/28 bones patched to rest Lcl, empty `Armature|BindPose` stack inserted as
  the file's **first** AnimationStack — verified by byte offset: BindPose now
  precedes Attack). The normalized file was also written over the identical
  api-models source so a future re-merge starts from the fixed generation.
  No other file touched; doha's ModeledWeapon (shield) registration in
  `HunterModels.cs` is unchanged, as instructed.
- **Verification:** all **17 takes identical** before/after (names and frame
  ranges: Attack 1–85 … Victory 1–257, WeaponCombo 1–111); bone count 28;
  after-render of the bind is the upright rest stance (height 1.60, feet at 0)
  vs the before-render's crouched Attack-opening pose (height 1.38).
  Confirmation criterion for CI/device: doha's gate body fraction and the
  coverage-scan span ranges should now start at ~1.0 like the normalized
  packs (silas/odette pattern); in-engine capture is the coordinator's
  full-check step, not run here.

## 2. Dead takes — lowest-point drift

Reference corpse (doha Dead, unflagged, final frame f90): vertex z histogram
starts at bin 0.0 (1,510 verts in 0.0–0.1), bulk 0.0–0.3, **1** vertex below 0.
That is what "corpse resting on the floor" measures like.

### 2a. odette Dead — drift −0.328 — NOT whole-body sink; no root lift

- Dense scan (90 frames): true min z **−0.6338 at f88**, and the final-10
  frames stay at −0.60…−0.63 — not a transient.
- But the below-floor mass is **one body part**: at f88, all 1,100 verts below
  0 are `RightToeBase` (1,081) + RightFoot/RightLeg (19). The toe/foot forms a
  smooth gradient −0.0…−0.63 under the hips (toe tip at (0.23, −0.14, −0.63)).
- The corpse itself rests **higher** than the reference: histogram bulk
  0.1–0.4 (bins: 0.1: 1,869; 0.2: 6,244; 0.3: 4,726), p25 **+0.223**, median
  +0.279, max +0.775. Hips head z 0.29 at rest in the take.
- **Verdict:** the scan's −0.328 is a single-part (right toe/foot) floor
  penetration, not a sunk corpse. The prescribed root lift (+0.63) is
  **rejected on measurement**: it would raise the resting bulk to
  0.73–1.03 and float the corpse ~0.6 above the floor — a worse defect.
  No FBX change. **Residual flagged for follow-up (out of this item's
  root-lift scope):** a Dead-take RightFoot/RightToeBase pose edit; needs its
  own validated curve-edit tooling, not a root translation.

### 2b. kai-a Dead — drift −0.223 — NOT whole-body sink; no root lift

- Dense scan: true min z **−0.2919 at f75**; final frame (f90) min −0.2251.
- Below-floor mass at f90: 283 verts, all `LeftLeg` (264) + `LeftUpLeg` (19) —
  one shin. Corpse bulk rests exactly like the doha reference: histogram
  starts at bin 0.0 (1,003 verts), bulk 0.1–0.3, p5 **+0.069** (doha: +0.073),
  median +0.193.
- **Verdict:** same class as odette — a single-shin penetration (−0.29 peak)
  on a correctly resting corpse. Root lift (+0.29) rejected: it would float
  the resting bottom surface (p5) to ~+0.36. No FBX change. Residual flagged
  as the same follow-up class as 2a (Dead-take limb pose edit).

### 2c. silas Dead — drift −0.204 — coat/hem only; body rests; no change

- Dense scan: min z **−0.3866 at f50** — mid-fall, while he is still kneeling
  (render, f50): the documented hem sweep (PRs #147/#155, −0.387 transient —
  reproduced here to the third decimal). Lowest-300 at f50 are UpLeg-weighted
  (the coat hem's known weighting), p5 already +0.009.
- Final corpse (f90): min −0.2297, but p1 **−0.047**, p5 **+0.062**, median
  +0.298 — the body rests on the floor; the −0.23 minimum is again
  UpLeg-weighted hem verts at the far leg end (−0.15, −1.36).
- **Verdict (per the item's own caveat):** body rests correctly, only the
  coat dips. Documented, **nothing changed**.

## 3. Drift eyeball items

### 3a. kai-c ChargedGroundSlam — drift −0.196, span 1.598 — ARTIFACT / by-design contact; no change

- Vertex-level per-frame min z over all 91 frames: baseline **−0.02**
  throughout; the slam contact (f55–61) dips to **−0.083** for ~7 frames and
  recovers. At the worst frame only 57 verts are below −0.05 and p1 is
  −0.005 — a foot/knee ground contact in a kneeling slam (render f58: knee
  and foot planted, coat sweeping), i.e. ~5 % of his 1.80 rest height, not
  the scan's −0.196.
- No root translation exists to lock or remove: the armature object location
  is (0,0,0) on every frame; the dip is the Hips bone's pose crouch
  (head z 0.88 → 0.50 at contact → 0.88), which is the slam itself. In battle
  `HunterRootLock` additionally swallows root motion by design (rule 10).
- The scan's larger relative figure is not reproduced at vertex level in
  absolute terms; it is a denominator effect (kai-c, like doha, has no
  BindPose stack, so the scan's bind reference is a posed frame — kai-c's
  stored Attack t=0 sits at min z +0.019 with height 1.559 vs rest 1.800).
  **Note for the coordinator:** kai-c's own stored pose is the same class as
  item 1 but was **not** in this worker's items — flagged, not fixed.
- **Verdict:** take is fine in battle presentation. No change.

### 3b. doha ShieldPushLeft — drift −0.154 — shield-plant contact; no change

- Per-frame min z (72 frames): ~−0.004 baseline; the push (f22–31) drives
  the lowest point to **−0.222 at f27**, recovering to ~0 by f33.
- Attribution at f27: the below-floor verts are `LeftForeArm`/`LeftHand`-
  weighted — the in-mesh **shield rim** — plus 56 RightFoot/RightToeBase
  verts. Body percentiles at f27: p1 −0.058, p5 +0.085, median +0.552 — he is
  standing/crouching, not sinking; armature location (0,0,0) throughout
  (no root track; Hips head z dips 0.76 → 0.60 as the crouch of the push).
- Render f27: he is crouched behind the shield with its rim planted on the
  ground line — the −0.22 is the rim's overshoot below the floor plane
  during the 10-frame plant, i.e. a shield-ground contact, presented in
  battle exactly as a shield push (it is doha's slotted Skill2 clip;
  `HunterRootLock` covers root motion, and there is none in the raw take).
- **Verdict:** lowest-point dip during a push, as the item hypothesised;
  not root drift and not a deformation. No change. (The rim overshoot
  magnitude is recorded here honestly: 0.22 for ~8 frames at the plant.)

## Confirmation criteria (coordinator full check)

1. doha: fresh battle-coverage scan — span ranges start ~1.0; gate body
   fraction in band. In-engine idle/attack captures upright, shield equipped.
2. odette / kai-a / silas Dead: unchanged files (md5-verified vs
   `zara/qa-fix-all`); verdicts above stand on the archived renders.
3. kai-c slam / doha push: unchanged files; verdicts stand on renders.
4. Local gate on this branch: CoreTests / GameCheck / UgsCheck build, 0 errors
   (run before push; result in the worker log).
