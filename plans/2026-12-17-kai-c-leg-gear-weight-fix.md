# Kai-C leg-gear weight fix — 2026-12-17

## Owner direction

2026-12-17 11:19 ET, after the Kai-E diagnosis (PR #169): "Check Kai-C
the same way." Kai-C was flagged during the Kai-E pass as carrying a
similar-magnitude LeftHand weight mass over its left-leg neighbourhood
(105.7 summed weight vs kai-e's 116.5; kai-d 65.0, kai-s 42.1).

## Diagnosis (Blender, shipped `kai-c.fbx` at main `e67b326`)

**Verdict: deformed — the same weight-bleed family as Kai-E, on
different anatomy.** Kai-E's slab was body surface; Kai-C's body surface
is clean, and the bleed lives on six small gear islands worn over the
left leg and hip.

- Body island (9,037 verts): **zero** verts with LeftHand weight >= 0.10
  sitting more than 0.15 m from the hand segment (same for RightHand).
  No body-surface bleed.
- The LeftHand >= 0.10 graph is fragmented (43 components) because most
  of the mass is the weapon: dozens of LeftHand-dominant chain-link
  islands (17–24 verts each) descending the left side at x ~ +0.43 from
  the fist to z ~ 0.59, plus the fist/forearm islands. Those are the
  chain-dagger working as designed and are NOT touched.
- The bleed: six non-body islands whose verts are plurality-dominated
  by leg/hips bones yet carry heavy LeftHand / LeftForeArm minority
  blends — gear panels/straps over the left thigh, shin and hip:

  | island (verts) | plurality bone | LH sum | LFA sum | bind location |
  |---|---|---|---|---|
  | 150 | LeftUpLeg (103/150) | 54.7 | 0.0 | left thigh, z 0.69–0.87 |
  | 99 | LeftLeg (45/99) | 33.8 | 0.0 | left shin, z 0.49–0.61 |
  | 138 | Hips (86/138) | 1.5 | 24.7 | left hip, z 0.91–1.04 |
  | 64 | LeftUpLeg (64/64) | 13.6 | 0.0 | left thigh, z 0.76–0.81 |
  | 28 | LeftUpLeg (18/28) | 11.6 | 0.0 | left thigh, z 0.71–0.81 |
  | 36 | LeftUpLeg (19/36) | 0.0 | 8.9 | left hip, z 0.96–0.99 |

  Total LeftHand+LeftForeArm stripped: ~148.8 over 515 verts.
- Motion proof (intra-island edge stretch vs the take's first frame,
  evaluated in Blender): at bind the left fist rests against the thigh,
  so the panels sit in place; CombatIdle and Idle1 stay <= ~1.3x and
  the defect hides. In **Attack f27/f29** (fist raised overhead, hand
  at z ~ 1.6–1.7 while the leg stays at z ~ 0.47) the blends tear the
  panels: stretch peaks **16.6x** (n=64, mean 4.1), **15.3x** (n=138),
  **13.5x** (n=36), **12.0x** (n=150), **3.5x** (n=28), and the shin
  panel (n=99) is pulled semi-rigidly off the leg — centroid z 0.51 ->
  1.09, stretch 2.2x. The BEFORE renders show the panels as a dark
  sheet streaking from the raised hands down the back of the leg.
- Why distance gates fail here, same as Kai-E: the fist hangs ON the
  thigh at bind, so the gear islands' nearest segment is a finger bone
  (LeftMiddleDistalEnd) — proximity says "hand", plurality dominance
  and island identity say "leg gear". Island-level connectivity is
  the separator.

## Fix

`tools/models/repair_kai_c_leg_gear.py` (weight-only; bind pose,
topology, UVs and clips untouched), adapting `repair_kai_e_thigh.py`:

1. Build mesh islands (edge-connected components over all verts).
2. Select a non-body island iff its plurality dominant bone is a
   leg/hips bone (LeftUpLeg / LeftLeg / LeftFoot / Hips) AND its
   summed LeftHand+LeftForeArm weight is >= 5.0. Measured selection:
   exactly the six islands above (515 verts); the tool asserts this
   set and aborts on any drift. Chain links (LeftHand-dominant), the
   fist/forearm islands (arm-dominant), the right weapon island
   (RightHand-dominant) and a Hips belt island at 4.2 are excluded by
   the same rule.
3. For selected verts: remove LeftHand and LeftForeArm weights,
   renormalize the remainder; verts left with no weights are assigned
   to the pelvis/left-leg chain (Hips/UpLeg/Leg/Foot) by inverse
   segment distance. (Kai-E's tool used the leg chain only; Kai-C's
   set includes two hip panels, so Hips joins the re-home chain.)
4. Export with the established protocol from `repair_kai_e_thigh.py`
   (actions renamed to bare clip names first, materials/images
   stripped, all actions baked, simplify 1.0, -Z/Y axes).

## Evidence

Before/after Blender renders (textured, same camera per pair):
CombatIdle front, Attack f29 side + front, Idle1 front — in the PR
description, side by side, latest images only.

Acceptance numbers (re-measured on the exported FBX):

- Round trip: 14,374 verts, 28 bones, all 16 actions with identical
  names and frame ranges; bind vertex positions **bit-identical**
  (max abs delta 0.0) and bind bounds unchanged.
- The six islands' LeftHand+LeftForeArm sums are now 0.0.
- Attack f27/f29 intra-island stretch after the fix: n=150 max 1.21x,
  n=64 max 1.16x, n=28 max 1.00x, n=99 max 1.29x with its centroid back
  on the shin (z ~ 0.58, tracking the leg); the two hip panels keep a
  small single-edge peak (n=138 max 2.48x / mean 1.17, n=36 max 2.92x /
  mean 1.50) from their remaining Hips-vs-UpLeg split as the pelvis
  twists — they stay on the hip (centroid z ~ 0.85 vs the hand's 1.69)
  and no longer tear.
- AFTER renders show both legs and all gear intact in every stance
  sampled; the chain still hangs and swings from the left fist.

No design change: `plans/hunters/` and `GameData.cs` need no updates —
Kai-C's look, weapon and description are unchanged; this is a
rig-weight repair only.
