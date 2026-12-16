# QA fix-all: Kai lower-rank in-mesh remnants + kai-c face (2026-12-15)

Follow-up to `plans/2026-12-15-kai-battle-weapon.md` (PR #158). #158 stripped the
detached remnant islands on kai-s/a/b, resized all six rank prop blades, and
added gold emissive. It explicitly left three fused remnants and one face
defect for a dedicated face-level pass. This is that pass.

## Diagnosis (measured on the shipped FBXs in this branch)

Island / bone / texture-colour analysis (Blender, bind pose, world frame;
face texture colour = base-map sample at each face's UV centroid):

| rank | remnant topology | evidence |
|---|---|---|
| kai-c | 1,393-vert island = right forearm end + gloved hand + dagger. Hand lives inside the island, so island deletion would take the hand. | In grip→tip axis coords the island is a dense blob (t ≤ 0, forearm/hand/grip) plus a clean thin tail (t 0.0–0.51, perp ≤ 0.10) — the blade. Textured render: a large pale-silver blade with gold runes hangs from the fist; peach fingers and black glove stay at t ≤ 0. |
| kai-d | Full sword fused into the 8,354-vert body island. | Blade forms a distinct spatial cluster (x −0.49…−0.28, z 0.47–0.71, y −0.27…−0.10), silver/grey low-saturation faces, joined to the fist by a sparse neck at x ≈ −0.28. Peach hand cluster sits at (−0.15, 0.82), clear of the gate. A hip sheath (separate costume) and wrist chain links are **not** the sword and are kept. |
| kai-e | The visible blade is its **own** 407-vert island (x −0.28…−0.13, y −0.36…0.00, z 0.50–0.80), weighted RightUpLeg 258 / RightHand 149 — a leg-weighted blade like kai-s's was, hanging in front of the legs. The 1,013-vert forearm+hand island has **no** blade extension (bbox y ≥ 0.01, z ≥ 0.76; blade-axis t ≤ 0.05). | #158's "forearm + hand + dagger are one island" describes the grip region; the blade proper is island-separable after all. Deleting the 407 island removes the blade; the fist/forearm island is untouched. |

kai-c face: the face texture is **not** blank and the UVs are not mis-mapped.
Textured Cycles renders show painted eyes/brows/mouth, and the metallic map is
~0 on the face (same as d/e). The defect is contrast: sampling the texels
around every skin face on the front of the head, kai-c's darkest-15% feature
texels average luminance **0.356 — the faintest features of all six ranks**
(d 0.297, s 0.299, a 0.308, e 0.319, b 0.342). On kai-c's very pale skin the
light grey-brown feature paint vanishes at battle distance / in URP light.
Smallest correct fix: a targeted repaint of `kai-c-base.jpg` that deepens only
the feature-range texels inside the exact UV triangles of the front-of-head
faces (mask rasterised from the mesh's own loop UVs), leaving skin, hair and
every other atlas region byte-identical outside the mask.

## Surgery — `tools/models/facelevel_kai_remnants.py`

Extends #158's export discipline exactly (action names de-prefixed to bare
clip names before export, materials/images stripped, all actions baked,
simplify 1.0, −Z/Y axes) so takes, bone count and clip ranges are unchanged —
verified by re-import diff per model, as #158 did.

- **kai-e:** delete the 407-vert blade island (identified by vert count +
  bbox + leg/hand weight mix, asserted before deletion).
- **kai-c:** seed-and-flood inside the 1,393-vert hand island only. Seeds =
  faces with centroid x < −0.40 (unambiguous blade tip). Flood across shared
  verts to faces passing the blade gate: centroid inside
  x[−0.50,−0.16] y[−0.32,0.16] z[0.42,0.80] **and** blade-coloured
  (luminance > 0.20 with saturation < 0.25, or the pale-gold rune paint).
  Black glove, peach skin and dark sleeve fail the colour test, so the flood
  stops at the grip. Grip/guard stub inside the fist is left — it is enclosed
  by the fist and by the equipped prop's own grip/guard.
- **kai-d:** same seed-and-flood inside the body island. Gate:
  x[−0.50,−0.20] y[−0.30,0.10] z[0.44,0.76], same colour test. The flood can
  only travel through blade-coloured faces, so torso/leg/hand geometry that
  merely touches the gate box is not reachable. Sheath and chain islands are
  outside the gate and untouched.

## Face repaint — `tools/models/repaint_kai_c_face.py`

Rasterises the UV triangles of kai-c's front-of-head faces (centroid z
1.50–1.76, front surface, |x − head centre| < 0.11) into a 2048² mask, feathers
it 2 px, and for masked texels with luminance in [0.18, 0.62] (the feature
paint range — excludes near-black hair and bright skin) multiplies RGB by
0.45 + 0.55·(lum−0.18)/0.44, deepening features toward the other ranks'
contrast. Skin texels (lum > 0.62) and everything outside the mask are
unchanged. Before/after: feature-texel darkest-15% mean and head close-up
renders.

## Proof / confirmation criteria (per rank)

- Vert/face counts before/after; deleted counts match the remnant only.
- Re-import diff: action names + frame ranges identical, 28 bones, bounds
  unchanged except where the remnant itself stuck out, jiggle-mask counts
  change only by the deleted verts' share.
- Textured renders (Cycles, shipped base map): full front, grip close-ups in
  Idle frame 1, Attack (frame 40) and Skill1 (frame 15) — one weapon in the
  fist region (the in-mesh blade gone), hand/fingers/forearm intact, no hole
  visible outside the fist.
- kai-c head close-up before/after the repaint: features readable, skin/hair
  unchanged.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors.
- In-engine captures and the owner's device verdict remain the final gate
  (AGENTS.md) — this branch does not merge to main.

## Re-verification of #158's s/a/b strips

- Re-audit all six ranks after this pass: hand-bone vert totals, island lists
  around both fists, and the kai-a detached gold chain loop at frame-right in
  attack that #158 noted — determine whether it is #158's instanced chain
  (equip behaviour, already handled) or a leftover in-mesh island; report,
  don't duplicate #158's work.

## As built (2026-12-15)

- **kai-c** — `facelevel_kai_remnants.py` mode c: seed-and-flood inside the
  1,393-vert hand island removed **714 faces / 487 verts**. The blade's tan
  reverse side needed a second colour rule (tan paint past t = 0.045 along
  the grip→tip axis); skin-like faces among the chosen are the blade's own
  gold rune paint (19), and the peach fingers/glove are intact in renders.
  RightHand-dominated verts 1,387 → **900** (bare-hand baseline range).
  Bounds: x −0.481… → −0.263…, y −0.299… → −0.223… (the remnant's extremes).
  Left in place: the guard cluster at the grip (t < 0.045), enclosed by the
  fist and sitting under the equipped prop's own guard.
- **kai-d** — mode d: flood inside the body island removed **86 faces /
  66 verts** — the sword blade proper (its cluster is only ~106 faces; the
  rest of the gate box is the guard/grip, kept). Bounds x −0.477… → −0.262…;
  RightHand 1,309 → 1,243 (only blade verts were RightHand-weighted; the
  hand itself is untouched, LeftHand unchanged). Hip sheath and wrist chain
  kept as costume.
- **kai-e** — mode e: the 407-vert blade island deleted whole (**461 faces /
  407 verts**). Bounds y −0.359… → −0.080… (the blade's forward hang);
  RightHand 1,742 → 1,593 = exactly the island's 149 RightHand verts.
  Forearm+hand island untouched; fist + chain wrap render clean.
- All three: re-import diff vs shipped files — **action names and frame
  ranges identical (16 clips each), 28 bones, jiggle-mask counts identical**
  (5362 / 4362 / 3011), so no jiggle verts were deleted.
- **kai-c face** — `repaint_kai_c_face.py` regenerated `kai-c-base.jpg`:
  24,846 texels changed, all inside the front-of-head UV mask; feature
  statistic (darkest-15% of skin-patch texels, same method before/after)
  0.292 → **0.244**, in the roster's range. Head close-ups before/after:
  brow/eye/mouth read clearly darker; skin tone and hair unchanged.
- Proof renders (Blender Cycles, shipped textures; in-engine captures remain
  the merge gate): `~/workspace/your_files/qa-fix-kai-remnants-renders/` —
  grip close-ups idle for c/d/e, full front for e, Attack (c, e) and Skill1
  (d) full poses, kai-c face front/side before/after. No blade in any pose;
  hands/forearms intact; no hole visible outside any fist.
- Local gate: CoreTests / GameCheck / UgsCheck — see branch log.

## Re-verification of #158's s/a/b strips (task 3)

Island/bone audit of the shipped s/a/b files in this branch:

- kai-s: RightHand 725 (bare baseline), no dagger island remains at either
  fist. LeftHand total 1,616 is the baked chain-link costume islands
  (dozens of small islands at the left wrist), kept by #158's design.
- kai-a: RightHand 610, no blade island at the fist; the strip's 1,546 verts
  stay gone. **The detached gold chain loop at frame-right in attack that
  #158 noted is not in-mesh**: the FBX contains no such island — it is the
  code-instanced 14-link chain from `BuildKaiWeapon` (equip behaviour,
  rendered only in-engine). #158's chain work (prop resize + emissive gold
  material) already covers its readability; whether the loop's *pose* in
  attack is right is an in-engine capture question, not a model defect.
  Nothing to duplicate here.
- kai-b: RightHand 679 (baseline), LeftHand 1,050 includes the 483-vert
  baked-chain island hanging along the left leg (costume, kept everywhere).
  No remnant at the weapon fist.
- All six ranks now: no in-mesh blade outside a fist; each rank's only
  dagger is the equipped prop (tip +0.926, gold emissive per #158).
