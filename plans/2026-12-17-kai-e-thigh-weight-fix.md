# Kai-E thigh weight fix — 2026-12-17

## Owner report

Device testing, 2026-12-17 10:47 ET, on the APK built from main `c25eff7`:
"Kai's E-rank model is also deformed."

## Diagnosis (Blender, shipped `kai-e.fbx` at main `e67b326`)

The deformity is a **weight bleed on the left thigh**, not bad geometry:

- In bind/rest pose the model is clean (proportions, face, scarf all match
  `hunter-kai-e.png`). In posed renders it tears apart:
  - **CombatIdle (front)**: the left leg balloons into a giant dark sheet
    that crosses the body.
  - **Attack f29 (side)**: the left leg stretches into a blade-like plane
    roughly two body-lengths long, running from the raised hands to the
    rear boot.
- Root cause, measured: Meshy's rigger assigned a **slab of the left
  thigh's front surface** (278 verts dominated by the bone; 615 verts
  carrying LeftHand weight >= 0.10; bind bbox of the dominant set
  x [+0.07,+0.23], y [+0.06,+0.25], z [0.54,0.89] — hip-to-knee front
  panel, including the knee-pad surround) to `mixamorig:LeftHand`. At
  bind the fist hangs directly against the thigh, so the slab sits in
  place and stills look fine; the moment the left hand leaves the thigh
  (guard pose, attack raise), the slab is dragged with it and the leg
  surface rips into the sheet.
- The slab is a separate edge-connected component of the LeftHand-weighted
  graph (components over verts with LeftHand weight >= 0.10):
  [615 slab, 575 fist, 23 + 2 hand fringe]. The fist component's median
  distance to the hand segment is 0.037 m (dominant-vert census) vs the
  slab component's 0.210 m at the >= 0.10 threshold; the two fringe
  components sit at the fist (centroid z 0.89–0.91) and are kept.
- Controls: kai-d and kai-s do not show the sheet in the same poses. The
  kai-blade-e prop is in family with the other ranks (1.381 m longest
  edge vs 1.24–1.38 across ranks) — not a prop problem. Ground offsets /
  body scales do not involve kai (no table entries). CombatIdle/Dead
  ground residuals match the sibling ranks.
- Same defect family as the Dex jacket-panel fix in
  `tools/models/repair_cloth_weights.py` (a cloth panel weighted to a hand
  swinging out into a flat slab), but there the spatial gate worked; here
  the fist rests on the thigh at bind, so distance gates cannot separate
  fist from slab — connectivity can.
- Note for a later pass (NOT this PR): kai-c carries a similar-magnitude
  LeftHand weight mass over its left-leg neighbourhood (105.7 summed
  weight vs kai-e's 116.5; kai-d 65.0, kai-s 42.1). It was not reported
  and is not touched here; flagging for the owner's call.

## Fix

`tools/models/repair_kai_e_thigh.py` (weight-only; bind pose, topology,
UVs and clips untouched):

1. Build edge-connected components over verts with LeftHand weight >= 0.10.
2. The fist component is the one containing the vert nearest the LeftHand
   bone midpoint — never selected.
3. Select every other component whose median distance to the LeftHand
   segment is > 0.075 m and whose centroid z < 0.95 (the thigh slab).
4. For selected verts: remove LeftHand and LeftForeArm weights,
   renormalize the remainder; verts left with no weights are assigned to
   the left leg chain (UpLeg/Leg/Foot) by inverse segment distance.
5. Export with the established protocol from `strip_kai_remnants.py`
   (actions renamed to bare clip names first, materials/images stripped,
   all actions baked, simplify 1.0, -Z/Y axes, armature left in pose
   position).

## Evidence

Before/after Blender renders (textured, same camera per pair):
CombatIdle front, Attack f29 side + front, Idle1 front — in the PR
description, side by side, latest images only.

Acceptance numbers (re-measured on the exported FBX): action names and
frame ranges identical to the shipped file, 28 bones, 15,618 verts,
bind bounds unchanged; the LeftHand-dominant component census shows the
slab gone (fist component only, plus the two small hand components);
Attack/CombatIdle renders show both legs intact in every stance sampled.

No design change: `plans/hunters/` and `GameData.cs` need no updates —
Kai-E's look, weapon and description are unchanged; this is a rig-weight
repair only.
