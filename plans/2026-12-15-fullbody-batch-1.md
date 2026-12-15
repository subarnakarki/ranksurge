# Full-length regeneration batch 1 — Brigid, Corvin, Dex, Ezra, Kofi, Lucien, Teo

2026-12-15. Subarna's instruction: "Generate new portrait for anyone that doesn't have a full
length and then generate models." The portrait audit (all 43 portraits viewed) found these seven
cropped at the waist or mid-thigh; their shipped models carry the crop. Each hunter below got a
new full-length portrait (identity/outfit preserved, legs and footwear extended in the house
style), then a full Meshy API regeneration from that portrait. The original portrait files are
untouched; the extended portraits live outside the repo at
`~/workspace/api-models/<id>-v2/portrait-fullbody.png`.

Pipeline per hunter (the established API route): image-to-3d (meshy-t3-preview + meshy-7, 15,000
quad target) → unrigged render check (identity + complete legs, front and back) → rig
(unity_humanoid, 1.9 m, same template as the shipped API packs) → the standard 13 library actions
in two batches (10 + 3) → `tools/models/merge_hunter.py` (28 bones / 15 clips expected) →
animated render checks of Idle1 (standing, feet planted), Walking (real stride) and Attack.
Brigid merged with `--chest-sway` (she is in `ChestSwayIds`); the other six did not need it.

## Per hunter

### brigid — source portrait cropped at the waist (firefighter)
- New portrait: PASS — same face/helmet/turnout coat and cannon, red trousers and black boots
  extended. Meshy gen `01a27af2-4b52-726f-a1f1-958419272e02` passed the unrigged check first try.
- Rig `01a27af6-322a-72b9-ae3b-4e2475888db1`; clips `01a27af9-bae2-71d1-98a9-cc28ac5f7133` +
  `01a27af9-c4dd-7655-8f7f-916140999127`. Merged: 28 bones, 15 clips, 30,035 tris.
- Poses: Idle1 standing with feet planted and the cannon held low; Walking a real stride;
  Attack the shared library swing. PASS.

### corvin — source portrait cropped mid-thigh
- New portrait: PASS — goggles, vial bandolier and long coat kept, trousers and boots extended.
  Gen `01a27af2-6888-7096-bea2-68856814ea07`, first-try pass.
- Rig `01a27af6-3894-71fc-b246-985499ca0933`; clips `01a27af9-cbaf-7207-b5c8-ace4db846bf1` +
  `01a27af9-d273-71bd-a5a2-32e4b1253789`. Merged: 28 bones, 15 clips, 30,956 tris.
- Poses: Idle1 standing planted; Walking stride; Attack library lunge. PASS.

### dex — source portrait cropped at the waist
- New portrait: PASS — blond soldier, rifle now carried in both hands in front (the old art and
  model slung it on his back), cargo trousers and boots extended.
  Gen `01a27af2-7f05-70d0-8386-fc9c670ab158`, first-try pass.
- Rig `01a27af6-3ef6-723d-b95b-76a17fdcc051`; clips `01a27af9-d87c-708c-9e0d-e49096e93b2c` +
  `01a27af9-e2b2-7511-9ea8-002f30f3070b`. Merged: 28 bones, 15 clips, 29,701 tris.
- Poses: Walking stride and Attack lunge PASS. Idle1 is the library leg-stretch (one leg folded
  up, held by the hand) — the same read the stance audit flagged on his old pack, which is why
  his rig entry stays `ApiNoIdle1()` and Idle1 never plays for him.
- Weapon tip re-measured on the new pack: the muzzle is the farthest LeftHand-weighted vertex,
  marker-render verified at the barrel end. `ModeledWeapon` updated from the old back-slung
  RightShoulder point to `("mixamorig:LeftHand", -0.1834, 0.4558, 0.1761)`.

### ezra — source portrait cropped mid-thigh
- New portrait: PASS — silver hair, white coat and crescent blade kept, trousers and boots
  extended. Gen `01a27af2-997d-73e1-9bc1-cb3d852e930b`, first-try pass.
- Rig `01a27af6-4496-74f9-9c46-e4afaa41d3c7`; clips `01a27af9-ebb4-7023-990d-875e9893bcd1` +
  `01a27af9-f416-7133-a241-0de3febc7a0c`. Merged: 28 bones, 15 clips, 29,592 tris.
- Poses: Idle1 standing on both feet; Walking stride; Attack library lunge. PASS. His rig entry
  already matched the standard API values exactly, so it is unchanged.

### kofi — source portrait cropped at the thighs
- New portrait: PASS — dreads, cream tracksuit and sneakers kept and completed.
  Gen `01a27af2-aef5-7789-a88c-aa9c179fc445`, first-try pass.
- Rig `01a27af6-49a7-70ef-9169-d153456f7de9`; clips `01a27af9-fc14-7736-b9a1-e57c8a06a927` +
  `01a27afa-069c-72f4-aa06-aedf0d114dd3`. Merged: 28 bones, 15 clips, 30,614 tris.
- Poses: Idle1 standing; Walking a clear stride; Attack spear lunge. PASS. Note: his lightning
  spear mostly dissolved into the Meshy generation (an energy effect in the portrait) — a few
  small shards ride near his hand and hip in the idles; the spear reads as fragments, not a
  solid weapon.

### lucien — source portrait cropped mid-thigh
- New portrait: PASS — blond gunslinger, suit and twin revolvers kept, legs and shoes extended.
  Gen `01a27af2-c405-75a7-aa5a-100f9273273f`, first-try pass.
- Rig `01a27af6-5159-73df-9d8f-29c346248951`; clips `01a27afa-0df3-744c-a4e2-45426647117e` +
  `01a27afa-145f-7080-97dd-0abd154973c8`. Merged: 28 bones, 15 clips, 27,571 tris.
- Poses: Idle1 standing with a revolver in each hand; Walking stride; Attack lunge. PASS. His
  old entry had no idle rotation at all; the API entry gives him {Idle1, Idle2, CombatIdle}.

### teo — source portrait cropped at the waist
- New portrait: PASS — bandana, beard, white lab coat, crescent blade and gauntlets kept, cargo
  trousers and boots extended.
- Both Meshy generations (`01a27af2-e48a-73fd-88e5-2bdb9ced0b80`, then
  `01a27af5-f57f-7388-a4cd-0eea59e1973d`) carried a floating fragment of the portrait's
  background telescope beside his head. Fixed deterministically instead of regenerating again:
  a Blender voxel-cluster pass on try 2 found exactly two clusters — the body (26,770 tris) and
  the floater (1,886 tris at head height) — and the floater's vertices were deleted
  (`teo-clean.glb`, render-verified clean). The rig ran from the cleaned GLB.
- Rig `01a27afd-a6a6-71b5-8b0d-d32613d9ecb8`; clips `01a27aff-0253-7069-a179-d3a9bf764967` +
  `01a27aff-095b-7246-b4ce-6f8d71ee3c59`. One merge fix: this rig's basic-animation FBXs name
  their takes `Armature|Walking|BaseLayer` / `Armature|Running|BaseLayer`, which
  `merge_hunter.py` (it keys on the last `|` segment) dropped; the two takes were renamed to
  the standard form and the pack re-merged. Final: 28 bones, 15 clips, 26,770 tris.
- Poses: Idle1 standing planted; Walking stride; Attack library lunge; no floater in any
  frame. PASS.

## Rig table changes (HunterModels.cs)

The five former web hunters (brigid, corvin, kofi, lucien, teo) move to the standard `Api()`
entry: their web packs' custom clips (ChargedAxeChop, RifleCharge, FastLightning,
CowboyQuickDrawShooting, WeaponCombo, Idle3) do not exist in the API packs. One named loss:
Teo's ultimate slot was `ChargedGroundSlam`, one of the ultimates Subarna named — the API
animation library has no such clip, so his ultimate becomes the standard `TripleCombo` (same as
the other API hunters). Ezra's entry already equalled `Api()` and is untouched; Dex keeps
`ApiNoIdle1()`. No other code references the dropped clip names (grep-verified).

## Textures

Each pack's `<id>-base.jpg` is the new generation's own 2048×2048 base colour. The six former
web hunters (brigid, corvin, ezra, kofi, lucien, teo) also get the standard placeholder
`<id>-normal.png` / `<id>-metallic-smoothness.png` (flat normal, neutral metallic-smoothness —
the same files the earlier API replacements carry, e.g. haru/suki), because their old maps are
keyed to the old web meshes' UVs and would be wrong on the new meshes. Dex already carried the
placeholders.

## Credits (Meshy API pool)

Per hunter: gen 20 + rig 5 + clips 39 = 64; Teo cost one extra gen (+20). Total batch spend:
**468 credits**. Balance after the batch (and Subarna's top-up): **2,836**.
