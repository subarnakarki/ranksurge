# QA fix-all — CLOTH class: cloth/garment geometry balloons and fused masses

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-cloth` (from `zara/qa-fix-all`
4246b12) · **Status:** fixes applied, **DO NOT MERGE** — coordinator merges
into `zara/qa-fix-all`; the integrated per-stance capture is the gate
(parent plan: `plans/2026-12-15-qa-fix-all.md`, class 5 + tavita in class 7).
Worker log with render paths: `~/workspace/your_files/qa-fix-cloth-log.md`.

Tool: `tools/models/repair_cloth_weights.py` (weight-only edits; bind pose,
topology and all clips untouched; export settings identical to
`repair_silas_hem.py`). Diagnosis method: Blender renders of the shipped
game FBX (front, Idle1/Attack/Walking/Running at 15%/55%), per-vertex
dominant-group and capsule-distance analysis, connected-component analysis,
and posed bounding-box measurements per candidate fix (each variant was
rendered and measured before the next was tried).

## Per model

### dex — jacket panel weighted to the hand (FIXED, weights)
- **Diagnosis (a) weights.** Dex has no cape in his portrait (jacket + rifle).
  The "huge flat black slab wing" is his jacket's right side/back panel:
  bucketed at bind, the RightHand-dominant verts cluster at x > 0.08,
  y > −0.05, z < 1.30 (~600 verts; a red-mark render of the v1 subset and a
  dominant-bone colour render of Idle2 both show the slab lit as
  RightHand). In Idle1/Idle2 the hand's rifle grip swings the panel out
  sideways into a flat wing; in Attack it drapes across his body.
- **Fix:** `panel2` — 397 verts with RightHand weight ≥ 0.4 in that bind
  region (and > 0.08 from the hand capsule, so glove/rifle-grip verts are
  untouched) have their Hand weight moved to Hips. V1 (`panel`, y > 0.02
  cut, 330 verts) missed the panel's side half and the slab survived it —
  measured, then superseded.
- **Also (idle-class extension):** his pack had no `Armature|BindPose`
  stack (crouch bind) — normalized with `normalize_stored_pose.py`
  (takes verified identical: 15 takes, spans/minz unchanged). Idle2
  removed from his rotation (back-arch stretch, span 1.722–2.306 vs 1.900
  rest); CombatIdle (crouch, minz −0.041) also dropped — he now idles on
  the base Idle take alone via `ApiNoVariants()` (base Idle measured
  standing/grounded: span 1.822–1.861, minz −0.009..+0.002).
- **After:** base-Idle and Attack renders show no slab in any stance; the
  panel hangs at his right hip; the remaining diagonal is the rifle.
- **Confirmation on integrated capture:** dex cells in Idle (base),
  CombatIdle, Attack, Walking show no wing/slab; rifle still in both hands.

### bao — sack sleeves are geometry; the face-cover was the arch (NO weight edit)
- **Diagnosis (b) geometry + pose.** His wide sleeves are modelled as
  wide sacks (bind sleeve region 0.22 × 0.26 × 0.52) and follow the
  forearm rigidly. The foreign-anchor hypothesis (Hips/Spine/leg weight
  on arm verts stretching the sleeve) was tested with the `sleeve` purge
  (1,259 verts): the posed sleeve bbox did not move at all (Idle1
  0.39 × 0.42, Attack 0.49 × 0.58 before and after), so the edit was
  **reverted** — his FBX carries only the stored-pose normalization.
  The "sleeve covers his face in idle" read is the Idle2 back-arch
  (arms flung up/back); in standing Idle1 his face is clear and the
  sleeves read as the portrait's wide gold sleeves.
- **Fix:** Idle2 removed from his rotation (`{Idle1, CombatIdle}`, the
  Tavita/Rin pattern; Idle1 measured standing/grounded, span
  1.859–1.871, minz −0.005..−0.002); pack normalized (no BindPose stack;
  takes verified identical).
- **Remaining:** in Attack the swinging sleeve is still a large sack —
  that is the modelled geometry; shrinking it needs a mesh edit or
  regen, flagged not done.
- **Confirmation:** bao idle cells never show the arch or a face-covering
  sleeve; attack sleeve accepted as modelled, or owner orders a mesh pass.

### calla — gown weighted to the shin bones (FIXED, weights)
- **Diagnosis (a) weights.** Her whole gown is dominant-weighted to the
  shin bones (7,652 verts RightLeg-dominant + 6,872 LeftLeg in the
  below-hip garment zone, plus foot/toe weight on the train). In the
  Attack crouch the two shins tear the gown open into a flat disc/sheet
  on the ground (posed width 1.52, depth 1.79 at the 55% sample).
- **Fix:** `skirt-blend` — loose-cloth verts (leg-chain ≥ 0.5, > 0.12
  from every leg capsule, below the hip line; 17,849 verts) have their
  leg-chain weight split half to Hips, half to the dominant side's
  UpLeg, feathered knee→hip. Variants measured first: pure thigh
  (silas pattern) left a back sheet; pure Hips speared the hem to
  min z −0.49 in Attack (pelvis pitch). The blend reads min z +0.05 in
  Attack (same as unmodified) with the gown hanging in compact folds,
  legs visible, no disc.
- **Also:** pack normalized (no BindPose stack; takes unchanged).
- **Confirmation:** calla Attack/Skill cells show a hanging gown, no
  ground disc, no below-floor hem; idle gown pools as a train, not a disc.

### odette — feather skirt weighted to toes/shins (FIXED, weights)
- **Diagnosis (a) weights.** Bind pose is correct (feather panels at her
  sides/back, legs separate and visible — not fused geometry). The
  tangled solid mass in poses comes from the skinning: 1,489 garment
  verts are dominant-weighted to RightToeBase, more to the shin chain —
  the feathers chase her feet and wrap her legs.
- **Fix:** `skirt-blend-train` — the skirt-blend transfer for 7,298
  loose-cloth verts, except verts below bind z 0.22 (the ground train)
  keep their original drive. Measured: pure thigh anchoring exploded
  the feathers sideways in Attack (width 1.34 but a tangled ball);
  blend-50 gave Idle min z −0.19 (train through floor); blend-train
  gives Idle −0.02, Attack −0.04, Walking +0.07, with feathers trailing
  behind/below the pelvis and both legs readable in every stance.
- **Also:** pack normalized (no BindPose stack; takes unchanged).
- **Confirmation:** odette cells show separate legs with feather panels
  trailing, no waist-to-ground solid mass, train resting on the ground.

### mina (Narae Seol) — robe split across both leg chains (FIXED, weights)
- **Diagnosis (a) weights.** Bind pose: robe panels front/side, legs
  separate. In poses the panels tent into a skin-toned cone over merged
  legs (idle) and a white sheet on her back (attack) because panel
  verts are split across both leg chains including feet (garment zone:
  UpLeg 1,540/1,010, Leg 1,002/844, Foot 342/213 dominant counts).
  Note the idle *pose* itself is the idle class's item (her "seated"
  cell was the crouch bind + Idle2 arch; the idle branch set her to
  ApiIdle1Only and normalized her pack on that branch — this branch's
  mina FBX carries the same normalization plus these weights, and is
  the file the coordinator should take for mina).
- **Fix:** `skirt-blend`, 2,775 loose-cloth verts (same rule as calla).
  Attack min z −0.08 (one-shot lunge residual, cf. silas's accepted
  −0.174); the back sheet is gone, robe hangs as panels, legs emerge.
  The idle cone is reduced but still reads in the seated-looking
  frames — what remains is the robe-over-bent-legs silhouette of the
  takes themselves, not a fused mass: panels now move with hips/thighs
  instead of stretching between her feet.
- **Confirmation:** mina cells (with the idle branch's rotation +
  normalization) show robe panels and separate legs; no cone, no sheet.

### silas — portrait-accurate floor-length coat (NO CHANGE; evidence)
- **Verdict: by design, verified.** His legs ARE modelled and complete
  under the coat (prior investigation), PR #147 repaired the hem
  weights, PR #155 normalized his stored pose (his pack is the only one
  of the seven that already carries the BindPose stack). Fresh
  multi-stance renders of the shipped FBX on this branch: in Idle1 his
  thigh and shin emerge through the coat's front split; in Walking a
  full leg strides out of the coat; in Attack the coat flares behind
  the crouch with legs visible under the hem. The QA strip's "solid
  cone" read is the dark floor-length coat at QA size in the two
  sampled frames, not glued weights — re-running the silas-hem
  selection finds no remaining shin/foot/toe weight on loose low cloth
  beyond what PR #147 already moved to the thighs.
- **Confirmation:** integrated capture's silas Walking/Attack rows are
  the evidence; if the owner still reads a cone at battle scale, the
  remaining lever is a coat mesh edit (slit/split), which is a
  modelling change, not weights — flagged, not done.

### tavita — two clubs (FIXED, registry — REVERSIBLE one-line change)
- **Diagnosis:** his model carries a complete in-mesh spiked club
  (1,768-vert component skinned to the Head bone, resting over his
  shoulder; weights repaired PR #151) AND the PR #140 `tavita-club`
  prop was built on top by `Hunter3D.BuildWeapon`, because tavita had
  no `ModeledWeapons` entry. Together they read as a huge black slab
  across his body plus a thin rod.
- **Fix (prominent, reversible):** `tavita-club` removed from
  `HunterModels.WeaponProps`, and tavita registered in
  `ModeledWeapons` (Head bone; tip (0.1229, 0.9766, −0.1966) measured
  on the shipped FBX — farthest point the bone carries; the gate's
  Head-bone reach reads 0.9848 of height vs this entry's 1.0037,
  inside the band). He now carries exactly one club: the in-mesh one.
  **To reverse:** re-add `"tavita-club"` to `WeaponProps` and delete
  the `ModeledWeapons["tavita"]` entry — the prop FBX, the PropTips
  entry, and the `war club` fallback code are all untouched.
- **Confirmation:** tavita captures show exactly one club (the spiked
  in-mesh club) in every stance; ModelQaTests modeled-weapon and prop
  reach tests pass with the new registration.

## Merge notes for the coordinator

- `HunterModels.cs` will conflict with the idle branch (expected):
  keep BOTH sides — idle rotations for their 7, this branch's bao/dex
  rotations, tavita `WeaponProps`/`ModeledWeapons` changes. This branch
  defines `ApiNoVariants()` with the same body as the idle branch's —
  keep one copy. `ApiNoIdle1()` here is redefined as an alias of it.
- FBXs: take this branch's files for dex, bao, calla, odette, mina
  (weight fixes + stored-pose normalization). For mina this supersedes
  the idle branch's normalized-only file (same normalization, plus the
  robe weights). Silas and tavita FBXs are untouched here.
- All five edited packs were normalized AFTER the weight edits; take
  lists and sampled spans/minz verified unchanged by normalization
  (bao/dex verified in full; method is the idle branch's byte patch).

## Local gate

`unity/ci` CoreTests / GameCheck / UgsCheck — see worker log for result.
