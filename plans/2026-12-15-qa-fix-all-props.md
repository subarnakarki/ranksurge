# QA fix-all — PROP GEOMETRY + EQUIP class

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-props` (from `zara/qa-fix-all`,
which already carries PR #159's capture-pipeline fix and PR #158's Kai blade
resize) · **Status:** in progress — **DO NOT MERGE.** Per-stance in-engine
validation on the coordinator's branch is the gate; the owner's device
verdict is final. Magenta in the inventory captures is a capture-harness
artifact (PR #159) — every item below is judged on geometry/equip only.

Method: every prop and model measured in Blender 4.2.3 (bounds, welded
loose-part islands, per-bone dominant weights, clip scale keys) and rendered
textured, face-on, before any edit. Numbers below are those measurements.

## 1. kai-blade-s — blade detached from grip

- **Diagnosis:** the prop is 6 welded islands. Blade island z +0.196…+0.926,
  guard/chain island z +0.193…+0.315, grip island z −0.388…+0.149. Gap of
  0.044–0.047 along the length axis between the grip top (+0.149) and the
  blade/guard bottom (+0.193). Face-on render shows the dagger in two
  floating pieces (blade+guard above, grip+ring below).
- **Fix:** `tools/models/repair_prop_gap.py` translates the grip island
  (all verts z < +0.17) by +0.055 z: grip top +0.204 overlaps the blade base
  +0.196 by 0.008; pommel rises to −0.333. Blade, guard, UVs and texture
  untouched; tip stays exactly +0.926 (PR #158 registration, `_tip` 0.92 in
  `Hunter3D.BuildKaiWeapon`, `KaiBladeReach` in ModelQaTests).
- **Confirmation:** re-measured bounds (tip +0.926, one connected span across
  the old gap), face-on before/after renders, ModelQaTests prop-reach test
  semantics preserved.

## 2. eira-glaive — pommel floats below the grip

- **Diagnosis:** 5 welded islands along the shaft (z). The butt segment
  (pommel diamond + cap) spans z −0.87…−0.606; the next shaft segment starts
  at −0.49 — a 0.116 air gap. Render shows the diamond pommel floating below
  the grip, exactly as inventoried.
- **Fix:** same tool: verts z < −0.55 (exactly that island) translate +0.13 z
  → −0.74…−0.476, overlapping the shaft segment by 0.014. Tip +2.03 and the
  PropTips entry unchanged; UVs/texture untouched.
- **Confirmation:** re-measured island spans (no gap), before/after renders.

## 3. lio-bow — bow reads as blob / thin line

- **Diagnosis:** the old prop is, face-on, a correct bow (welded: one limb
  island 1.30 span + a 21-vert string island; face-on render matches
  `weapon-refs/lio-bow.png`). But it is extremely flat (curve depth 0.154,
  thickness 0.07 over a 1.30 span) and its stored limb axis is Y, so the
  prop-alone capture framed it end-on (a blob) and in-game it presents
  edge-on (a thin line). Per the tasking, the prop is regenerated anyway.
- **Fix:** Meshy image-to-3D (API pool, 20 credits, task
  `01a27d15-3589-75b8-9f81-7bb3b3978907`) from `weapon-refs/lio-bow.png` —
  the clean single-bow reference (dark recurved limbs, gold tips, blue
  centre gem, string), chosen over a portrait crop because it is already an
  isolated weapon shot of Lio's bow. Generated GLB silhouette verified
  face-on against the reference BEFORE import (unmistakable bow, string
  included). Processed with `process_prop.py` in the old prop's exact
  registration: limbs along stored Y, span 1.30, grip at centre
  (grip 0.65 from the butt), so the PropTips entry (0.035, the stored-Z
  thickness max) still measures the new prop (new thickness max ≈ +0.033,
  inside the ±10% gate band).
- **Confirmation:** face-on render of the processed FBX vs the reference;
  re-measured bounds vs PropTips.

## 4. jax — detached mallet head in attack

- **Diagnosis:** in-mesh weapon (jax is a ModeledWeapon, LeftHand). Its one
  connected island (1,319 verts) spans the torch-mace at the left hand
  (x +0.217…+0.501, z 1.577…1.897, 1,031 verts dominant LeftHand) AND a
  chunk at the right thigh (x −0.501…−0.375, z 0.653…0.798) whose 219 verts
  are dominant-weighted to `mixamorig:RightUpLeg` — the kai-remnant disease:
  one weapon island skinned to two unrelated bones. In Attack the hand
  swings the mace away and the thigh chunk stays behind, floating mid-frame.
- **Fix:** `tools/models/repair_weapon_weights.py` (silas-hem exporter
  pattern): the island's RightUpLeg weight (231 verts incl. partial
  weights, 191.3 total) moves to LeftHand, total weight preserved, nothing
  else touched; bind pose bit-identical.
- **Confirmation:** post-fix weight audit (island dominant groups = LeftHand
  only), bind bounds unchanged, all 15 clips carried through.

## 5. hollis — sledgehammer ~2× oversized in attack

- **Diagnosis:** hollis was never registered as a ModeledWeapon, although his
  PR #108 API model carries a full in-mesh sledgehammer (island of 553
  verts: head at the ground, handle to his right hand). So the game ALSO
  equips the `hollis-sledgehammer` prop (1.54 long) on weaponR — two
  hammers. Worse, 343 of the in-mesh hammer's verts are dominant-weighted
  to `mixamorig:RightToeBase`: in Attack the in-mesh head flies with his
  foot while the prop swings with his hand — the combined arc reads as one
  ~2× hammer running out of frame. Ruled out: clip scaling (no bone scale
  keys in any of his 15 clips — all scale fcurves are flat 1.0) and prop
  size (prop tip +1.42 registered; 1.54 total ≈ 0.47× his height at u=1,
  in family with the other two-hand props).
- **Fix:** `tools/models/repair_weapon_weights.py`: the hammer island's
  RightToeBase weight moves to RightHand (389 verts incl. partial weights,
  326.4 total weight; bind bit-identical), and hollis is registered in
  `HunterModels.ModeledWeapons` (RightHand; tip 0.1615 / 0.4998 / −0.0491 —
  the gate's convention, the farthest point the hand bone carries from the
  ground origin, reach 1.0022 of his 1.9 height). The prop
  equip path no longer runs for him — one hammer, hand-swung.
- **Confirmation:** weight audit, tip registration vs the gate's modeled-
  weapon reach check, bind bounds unchanged.

## 6. doha (Gunho Pyo) — blade shape behind the shield

- **Diagnosis:** duplicate shield, same class as hollis. Doha's model
  carries a large in-mesh round shield (island of 1,221 verts, dominant
  LeftForeArm 1,072 / LeftHand 149 — the tortoise-shell shield in his
  portrait). He is not in ModeledWeapons, so `BuildWeapon`'s "tower shield"
  case also equips the rectangular `doha-shield` prop slab on the LeftHand
  holder; in idle the slab juts out from behind the round shield at the
  hand's angle — the inventoried "blade shape at a wrong angle" (magenta
  because of the harness artifact). His plan file already says the right
  hand stays empty and the Ultimate is shield-only.
- **Fix:** register doha in `HunterModels.ModeledWeapons` (bone
  LeftForeArm; tip −0.2494 / 0.9047 / 0.1331 of his 1.6 stored-pose height —
  the gate's convention, the farthest point the forearm bone carries from
  the ground origin: the shield's top rim vert (0.399, −0.213, 1.448),
  reach 1.5166). The
  prop is no longer equipped; the "tower shield" code case stays as the
  fallback for a build whose model is not the API pack.
- **Confirmation:** ModeledWeapons registration + the gate's modeled-weapon
  reach check semantics; no code path equips `doha-shield` for doha anymore
  (grep + BuildWeapon flow).

## 7. mags — skateboard never visible; magenta patch on her chest

- **Diagnosis:** the equip path DOES run (mags is not a ModeledWeapon;
  GameData weapon "Skateboard" → the `skateboard` case → `WeaponProp` on a
  BackHolder). The bug is in that case: it assigns
  `board.transform.localRotation = Quaternion.Euler(0, 0, 12)`, REPLACING
  the prefab root's authored rotation — the FBX importer's axis-conversion
  rotation that stands the deck upright (the rotational twin of the root-
  scale overwrite `WeaponProp` already guards against). Without it the
  deck's 1.10 length axis points along the holder's +Z (the model's
  forward): centred on the back-holder position 0.16u behind her spine, the
  deck spans 0.55u forward through her torso and its front end pokes out of
  her chest — the "magenta patch on her chest" (the prop in the harness's
  error shader) — while the rest is inside/behind her, so she "holds
  nothing". Her model texture is clean (textured Blender render of
  mags.fbx: no chest patch), so the patch is the board, not the model.
- **Fix:** compose the tilt with the authored rotation instead of replacing
  it: `board.transform.localRotation = authored * Quaternion.Euler(0,0,12)`.
  The deck then stands vertical on her back, tilted 12°, as designed.
  (Same overwrite pattern exists in the kofi spare-spear and juno drone
  cases — out of this class's scope, flagged in the fix log for the
  coordinator; drones are near-cubic so theirs is cosmetic, kofi's spare
  spear should get the same one-line compose.)
- **Confirmation:** code inspection + the composed rotation keeps the
  prefab's axis conversion (deck length on holder +Y); in-engine capture on
  the coordinator's branch is the visual proof.

## 8. coralie — harp "missing, replaced by a magenta blob"

- **Diagnosis:** harness-artifact-only, with evidence. The prop exists
  (`coralie-harp.fbx`, registered, PropTips 0.85), equips (coralie is not a
  ModeledWeapon; "harp" case → `WeaponProp` on weaponL), and is shaped like
  a harp: welded main island (9,150 verts) spans the full frame
  (0.166 × 0.733 × 0.90), and the face-on textured render is unmistakably
  her coral hand-harp (triangular frame, shells, strings side). The strip's
  "amorphous vertical mass" is that frame seen EDGE-ON (its plane is the
  stored Y–Z plane, 0.166 thick) through the magenta error shader — the
  same end-on framing that made lio-bow a "blob" in its prop cell.
- **Fix:** none to geometry or equip — none is warranted. Evidence renders
  (face-on + edge-on) are in the fix log. Residual risk, stated plainly:
  at battle distance the harp will still read thin from directly in front;
  that is the prop's real silhouette, not a defect found here.
- **Confirmation:** face-on render vs her portrait's harp; equip path
  traced in code (above).

## Gate

Local: `unity/ci` CoreTests / GameCheck / UgsCheck build, 0 errors.
In-engine per-stance captures happen on the coordinator's branch — this
branch is NOT merged.
