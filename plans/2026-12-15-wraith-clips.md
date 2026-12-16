# Wraith authored clips — glide/sway pass for the floating robe

**Date:** 2026-12-15 · **Branch:** `zara/wraith-clips` (stacked on
`zara/drake-quadruped-audit`, PR #148 — the shared tool commits drop out of
this diff once #148 merges) · **Status:** done — PR open, awaiting in-engine
captures + independent review + device verdict

## Why

The drake audit (plans/2026-12-15-drake-quadruped-audit.md) screened every
monster pack for the Meshy humanoid-template defect proven on the wolves
(PR #141). The wraith is the last flagged pack: a generic 28-bone humanoid
template bent onto a **floating, limbless robe** body. The presentation is
milder than the quadrupeds' — Idle reads fine (a ghostly lean) — but Walking
bends the robe into a crescent (the leg-swing bones fold the robe's lower
half) and Attack stretches it horizontally into a smear (the biped lunge
drags the robe sideways). The QA gate's numbers pass it (the gate samples
Idle + Attack at 55% only; the sweep lists the wraith among healthy
monsters), so this is a defect the renders caught and the numbers didn't —
the per-clip numbers below pin down where it actually breaks.

Registry check: `MonsterModels` has **no `boss-wraith`** — regulars are
demon, drake, goblin, golem, orc, wolf, wraith; bosses are boss-ant,
boss-demon, boss-drake, boss-goblin, boss-golem, boss-orc, boss-wolf. Boss
wraith units (the Hollow Sun doubled-wraith pool) fall back through
`KeyFor` to the regular `wraith` model, so this one pack covers every
wraith appearance in the game.

## Diagnosis (render-proven, numbers per clip)

Skinning probe of the shipped pack (28-bone generic template; rest pose is
a correct floating wraith — hooded robe, clawed sleeves, tattered hem):
the robe's lower mass rides the **leg chains** (LeftLeg is the heaviest
group on the model, w=1941 — the back-left hem; LeftFoot/RightToeBase carry
the low hem at z≈0.3; the two sides are skinned asymmetrically), the
sleeves/claws ride the arm chains (LeftHand w=1521, RightHand w=1150), and
the hood rides Head/headfront. Every biped library clip therefore walks,
lunges and rears a body whose "legs" are its hem and whose "arms" are its
sleeves.

Gate quantities on the shipped pack (true rest bind — height 2.000; the
FBX importer leaves the armature posed by the active take, so the bind was
measured with pose/action cleared, matching how Unity bakes the prefab):
**drift −0.017, idle span 1.045, attack dip 0.686** — inside the gate's
bands, which is why the sweep passed it. The defect lives in the frames
and clips the gate never samples. Per-clip height span (÷ bind height,
sampled every 4 frames) on the shipped pack:

| Clip | Span range | Worst frame | Read |
| --- | --- | --- | --- |
| Attack | 0.77–**1.41** | f25 | Stretches into a horizontal smear (render: f32 is an unrecognizable streak) |
| DoubleCombo | 1.00–**1.40** | f41 | Same smear mechanism |
| TripleCombo | 0.86–**1.35** | f45 | Stretched/twisted |
| Idle2 | 1.14–**1.51** | f25 | Biped "look around" take stands the robe up and stretches it |
| Victory | 1.15–**1.41** | f57 | Biped arm-raise victory whips the robe tall |
| RegularJump | 0.93–**1.37** | f17 | Biped crouch-jump folds then stretches the robe |
| Skill1 | 0.93–**1.30** | f9 | Biped swipe twists the robe |
| HitReaction | 1.10–**1.29** | f13 | Recoil stretches the robe |
| Walking | 1.01–1.14 | — | Height numbers understate it: the fold is lateral — renders show the robe bent into a **crescent** (f16) |
| Idle / Idle1 / CombatIdle | 1.07–1.16 | — | Read fine (the audit's "ghostly lean") |

Renders: `~/workspace/wraith-diag/old-wraith-*.png` (Idle 61, Walking 16,
Attack 32/53, DoubleCombo 19, TripleCombo 23, Victory 129, Running 10,
Dead 90, Idle2 65).

## Fix (the PR #141 / #145 / #148 approach)

Keep the mesh, texture, conforming skeleton and skin weights (correct in
rest pose). Replace only the motion: author body-plan-correct clips
directly on the wraith's own skeleton in Blender with
`tools/models/author_quadruped_clips.py` extended by a **`wraith` profile**,
then rebuild through `tools/models/merge_monster.py` so export settings,
clip names and frame counts are the pipeline's own. Impacts stay on the
frames `MonsterModels.ImpactDelay` already assumes (Attack f32,
DoubleCombo first hit f19, TripleCombo f23 @30 fps) — **no code changes**.

Body plan for the clips: a floating robe has no legs and no gait. Locomotion
is a **glide** — hover bob, a gentle forward lean, robe sway and hem ripple
driven by the bones that actually carry the robe's lower mass. The attack
may lunge and elongate (a wraith stretching toward its target reads as a
wraith), but the mass must stay a coherent robe silhouette — no horizontal
smear, no crescent fold.

## Verification

- Every clip of the rebuilt pack rendered from the *merged* FBX at key
  frames and eyeballed.
- Gate formulas (`ModelQaTests.MonstersStayGroundedAndArticulated`,
  replicated in Blender): idle drift and span, attack height ratio — inside
  the healthy-monster band (drift ≥ −4%, span ≤ 1.13× bind).
- `merge_monster.py` summary: 28 bones, all 15 actions at exactly the
  shipped frame counts, `missing_bones: {}`.
- Before/after sheet in the wolf-fix pattern.
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with 0 errors.
- Meshy credits: 0 expected (clip authoring only, no regeneration).
- Per repo rule 8 / AGENTS.md, in-engine captures (this PR's CI capture
  job) and Subarna's device verdict remain the final gate — **no merge
  without them**.

## Outcome (as built)

**Drivers** — `wraith` profile in `author_quadruped_clips.py`, measured on
the wraith's own rig, 12 of 13 resolved: body_pitch (Hips, 0.458),
front_pitch (Spine, 0.278), head_pitch (Head, 0.270), sway (Spine, 0.277),
hem_l (LeftLeg, 0.669), hem_r (RightLeg, 0.740), hem_fwd_l (LeftLeg,
0.489), hem_fwd_r (RightLeg, 0.619), sleeve_l (LeftArm, 0.294), sleeve_r
(RightArm, 0.311), sleeve_up_l (LeftArm, 0.438), sleeve_up_r (RightArm,
0.349). `snout` dropped at the 0.05 borderline — the headfront group is
the bone's own verts, so rotating it barely moves its centroid (the same
phenomenon as the drake's dropped hind_r); hood motion rides the Head
bone instead, and no design depended on snout alone. Note the measured
asymmetry: on the left arm, reach-forward and raise are opposite ends of
one swing axis; on the right arm they are the same direction — the clip
designs were rendered with that, not against it.

**Clip designs** — idles are a slow hover (hips bob, sway, phase-offset
hem ripple); Combat_Stance leans in with claws half-raised; Walking and
Running are **glides** (forward lean, bob, hem streaming back with a
ripple, no leg motion at all); Attack is a hood lunge + right claw rake on
f32; DoubleCombo is a left claw rake on f19 then a hood lunge on f58;
TripleCombo lunges on f23/f52 then rises, spreads both sleeves and
plunges; Hit_Reaction recoils with a hood snap; Dead sinks and pools
(hips −0.17, hem spread ±0.20 — tuned down from a −0.30 first pass whose
hem pooled 0.24 m through the floor); victory rises tall with sleeves
spread; Skill_01 is a double claw rake; Skill_02 a rear-back soul scream
blasting forward; Regular_Jump is an upward surge with the hem flaring.

**Verification (done)**

- `merge_monster.py` summary for the rebuilt pack: 28 bones, all 15
  actions at exactly the shipped frame counts, `missing_bones: {}`,
  39,147 tris / 19,895 verts — identical to the shipped pack (mesh,
  texture, skeleton and skin weights untouched; only the motion changed).
- Gate formulas on the merged FBX: **drift −0.003, idle span 0.997,
  attack dip 1.002** — dead centre of the healthy band (drift ≥ −0.04,
  span ≤ 1.13×). Per-clip spans now stay within 0.93–1.03 for every clip
  except Running (0.86–0.92 — the deep-lean fast glide) and Dead (hem
  pools to −0.064 drift at the hold — a corpse resting into the floor,
  the boss-ant precedent; the gate does not sample Dead).
- Every clip of the rebuilt pack rendered from the *merged* FBX at key
  frames (20 frames: all idles, both glide phases, run, attack
  windup/impact/recovery, both combo impacts, the triple finisher, hit,
  death hold, victory, both skills, jump apex) and eyeballed: the robe
  stays a coherent robe in all of them — glide without a crescent, lunge
  without a smear. Renders: `~/workspace/wraith-diag/new-wraith-*.png`.
- Before/after sheet: `~/workspace/wraith-fix-renders/wraith-before-after.png`
  (Idle / Walking / Attack, shipped vs authored).
- Local gate: `CoreTests`, `GameCheck`, `UgsCheck` build with 0 errors.
- No code changes: `MonsterModels`, `MonsterModelSetup`, `MonsterModel3D`
  untouched; clip names, bone count (28) and frame counts unchanged.
- Meshy credits: **0** (no regeneration — clip authoring only).
- Per AGENTS.md, in-engine captures (this PR's CI capture job) and
  Subarna's device verdict remain the final gate — the PR must not merge
  on these Blender renders.

## Notes

- The `ant` profile (PR #145) extended the same tool independently, and
  the drake branch has since merged current main, reconciling all four
  earlier profiles (wolf/drake/wyrm/ant) into one PROFILES/BUILDERS
  table. This branch is based on that reconciled tip, and the `wraith`
  profile slots into the same table — the branch's tool diff against its
  base is wraith-only (verified: three hunks), and the resolved tool
  re-runs measure mode to the identical driver table used for the build.
