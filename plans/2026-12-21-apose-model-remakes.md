# A-pose model remakes: import of the 17 regenerated hunters (2026-12-21)

**Version 1.1** (2026-12-21, as-built). Outcome: **15 of the 17 remakes ship in
this PR; amara and ezra are held out** (stretch gate — see Validation). Odette
ships with a weight repair and one flagged gate regression (see Validation).
Everything below the Scope section is the v1.0 plan as written before the work,
with the as-built corrections folded in.

**Version 1.0** (2026-12-21). The remake batch commissioned by
[2026-12-21-apose-audit.md](2026-12-21-apose-audit.md) is generated: Subarna made the
A-pose and weapon sheets, the models were built with Meshy MCP `multi_image_to_3d`
from the split front/side/back views (quad topology, 15,000 target polycount, Unity
humanoid rig at 1.9 m), and Subarna reviewed the rigged GLBs in Drive and approved
them ("Looks good", 2026-12-21). This plan is the import: what replaces what, how
weapons are delivered, how the batch is validated, and what is knowingly left
unverified. Owner direction for this PR: build it, have a different agent review it,
address the findings, and merge.

## Scope

17 hunters, all remakes of hunters already in the game, same designs (fidelity
remakes — no design change intended): odette, mina, kofi, aya, dex, corvin, teo,
amara, pip, brigid, haru, tavita, nadia, doha, lio, jax, ezra.

Per hunter the source pack (kept outside the repo, `~/workspace/apose-remakes/models/<id>/`)
holds a rigged FBX/GLB, 13 single-action clip FBXs (the standard action set
[0, 4, 8, 11, 12, 17, 18, 89, 92, 105, 178, 412, 466]), and the rig task's bundled
walking/running takes (delivered as ZIP archives containing one FBX each). 16 hunters
also have a separately generated weapon (`<id>-weapon.fbx/glb`); teo has none — his
gauntlets are part of his model.

## File mapping (mirrors the shipped layout exactly)

The repo stores each rig hunter as ONE merged FBX plus three texture files, and no
`.meta` files are tracked anywhere under `unity/Assets` (import settings come from
editor AssetPostprocessors), so overwrite-in-place at the same paths is the correct
pattern and there are no GUIDs to preserve:

| New asset | Lands at |
|---|---|
| Merged model (rigged mesh + 15 takes) | `unity/Assets/Ranksurge/Models/Hunters/<id>/<id>.fbx` |
| Base colour 2048² from the generation | `.../Hunters/<id>/<id>-base.jpg` |
| Normal map | `.../Hunters/<id>/<id>-normal.png` |
| Metallic-smoothness map | `.../Hunters/<id>/<id>-metallic-smoothness.png` |
| Fitted weapon prop + its base map | `unity/Assets/Ranksurge/Models/Weapons/<prop>.fbx` + `<prop>-base.jpg` |

Merge: stage a pack dir per hunter (`rigged.fbx`, the 13 clip files as `anim-*.fbx`,
`walking.fbx`/`running.fbx` extracted from their ZIPs) and run
`tools/models/merge_hunter.py` on Blender 4.2.3 — the same tool and version the
shipped packs went through (4.4+ freezes clips at export). `--chest-sway` for the
`ChestSwayIds` members in this batch: amara, aya, brigid, mina, nadia, odette.
The clip takes check out against the shipped library before merging: for odette the
13 actions are Idle 121, Attack 85, Dead 90, Idle_02 57, Idle_03 129, Skill_01 33,
Skill_02 40, Combat_Stance 51, Double_Combo 86, Triple_Combo 131, Hit_Reaction 50,
victory 257, Regular_Jump 57 frames at 30 fps, plus Walking 32 and Running 20 from
the rig task — the same 15 takes at the same lengths as the shipped odette/liv FBXs.

Textures: the generation produced only a base colour map (2048², embedded in the
rigged GLB/FBX). The old normal and metallic-smoothness maps cannot be reused — the
remakes have completely new UVs. Shipped odette's own normal map is flat
(128,128,255) and her metallic-smoothness is flat (0,0,0,128), so the remakes ship
the same flat maps at 1024²: no invented detail, and the same material response the
current odette already ships with. Recorded as a known limit below.

## Rig table fixes (HunterModels.cs)

Four rig entries name takes that exist only in the old web packs and are NOT in the
standard library the new packs carry. Per the 2026-12-19 Kai-rank precedent they move
to the standard slots (Attack C(1.07, 2.80), DoubleCombo C(0.63, 2.83), TripleCombo
C(0.77, 4.33)):

| Hunter | Was | Becomes |
|---|---|---|
| amara | Skill slot SpellCast; idles Idle1, Idle3, CombatIdle | ApiNoIdle2 pattern (Idle1, CombatIdle) |
| aya | idles Idle1, Idle3, CombatIdle | ApiNoIdle2 pattern |
| lio | Skill slot ArcheryShot; idles Idle1, Idle3, CombatIdle | ApiNoIdle2 pattern |
| doha | Skill/Ult slots WeaponCombo / ShieldPushLeft; no idles | ApiNoVariants pattern (no idles, standard slots) |

The other 13 already use ApiNoIdle2 / ApiIdle1Only / ApiNoVariants, which reference
only takes the new packs carry.

## Weapons

One weapon per hunter (AGENTS.md rule 12). The audit plan's step 4 sends every
weapon through `fit_prop.py` into a prop. Where a hunter's shipped delivery has
extra parts a plain held prop would silently drop (Kofi's back spare, Lio's quiver,
left-hand/forearm mounts), the prop replaces the existing registered prop in place
instead of moving the hunter to HeldProps — the delivery stays identical, only the
prop mesh is new. Those five are deviations from the audit plan's letter, recorded
here:

| Route | Hunters | Detail |
|---|---|---|
| Registered prop replaced in place (same name, same registered tip) | kofi-spear 1.60, aya-lance 2.30, amara-atomizer 0.35, doha-shield 0.725 | Refit with `fit_prop.py` at the registered tip and the shipped grip split (kofi grip 0.238, aya 0.270, amara 0.079, doha 0.310 of length). doha also leaves ModeledWeapons so his "dome shield" case equips the prop on the left forearm as designed. |
| lio-bow replaced in place | lio | The bow is hand-fit, not a tip prop (span 1.30 along the stored limb axis; `PropTips` reads its out-of-plane thickness 0.031). The new bow is scaled/oriented to the shipped bow's stored bounds and grip, verified numerically against them. |
| Prop re-added, shape case already attempts it | tavita-club 1.40, brigid-foamcannon 1.00, corvin-rifle 1.15 | These names were removed from `WeaponProps` in the 2026-12-17 regen when the weapons went in-mesh. The new models are weaponless (checked in the renders), so the props return: name back in `WeaponProps` and `ModelQaTests.PropTips` at the historical verified tips from [2026-12-15-weapon-props.md](2026-12-15-weapon-props.md), grip splits as recorded there; ModeledWeapons entries removed. (ezra-boomerang was planned here too; ezra's remake is held out, so his boomerang stays in-mesh — see Validation.) |
| HeldProps conversion | dex, haru, jax, mina, nadia, odette, pip | Their shape cases build code-part weapons and attempt no prop. New fitted props registered in `WeaponProps`, `HeldProps` and `PropTips`: dex-rifle, haru-greatsword, jax-staff, mina-staff, nadia-lantern, odette-fan(s), pip-dagger. Tips sized from the hunter specs (dex's rifle ~1.4 m, haru's greatsword ~1.7 m, jax's and mina's staves ~their own height) on the prop convention (grip at origin, +Y to the tip, u = 1 at 3.3 units tall). ModeledWeapons entries removed. |
| Stays in-mesh | teo | Gauntlets are worn, part of the model. His ModeledWeapon tip is re-measured on the new FBX (farthest point the named bone carries from the ground origin, as a fraction of model height). |

Mina note: leaving ModeledWeapons retires the code-built staff crystal/vines
(`BuildNaraeStaffTop`); her generated staff prop carries its own crystal top —
verified in the weapon render before the conversion stands.

As-built additions to the pipeline, found during the work:

- **Take preservation.** The stretch gate's compare fails on ANY take a shipped
  pack carries that its replacement lacks — including the 1-frame `BindPose`
  take every shipped pack has and `merge_hunter.py` does not write, and retired
  takes (aya's Idle3/ReapingSwing/Skill3/WeaponCombo, doha's
  ShieldPushLeft/WeaponCombo, lio's ArcheryShot/Idle3/Skill3/WeaponCombo). A
  post-process (`add_takes.py`, lab tool) adds a rest-pose BindPose take to every
  merged file and copies the retired takes from the old packs onto the new rigs
  (curves for bones the new rig lacks stripped, as merge_hunter does), so no
  take is lost. The rig-table retirements above stand — those takes are in the
  files but no longer slotted.
- **Brigid's tank.** Her remade model carries its own back tank, and her
  "foam cannon" case builds a code tank unconditionally — the case now breaks
  after the prop equips, so she carries one tank, not two.

## Validation (owner's merge gate)

- Blender renders of every merged FBX (the shipped file, with its base texture):
  front, side, back at rest, plus one Attack-clip pose. Each render checked by eye
  for identity against the hunter's portrait (`Resources/Art/<id>-cutin.png`),
  anatomy, and obvious rig failure.
- Numeric knee containment per hunter on the merged FBX: distance from each knee
  bone head (mixamorig:LeftLeg / RightLeg) to the nearest knee-region mesh vertex
  (weights on the adjacent leg bones, near the knee's height). The Kai-E lesson:
  healthy siblings measured 0.023–0.052; a reading over ~0.06 is flagged.
- Weapons: every weapon GLB rendered alone and checked it reads as its named
  object; fitted props verified numerically (imported bounds against the
  registered tip, the AGENTS.md rule 7 check) and rendered in the grip.
- Before/after: the shipped (old) FBX and the new FBX rendered from the same
  cameras, composited into one labeled sheet per hunter, committed under
  `plans/art/apose-remakes/` and embedded in the PR.
- Stretch gate: `tools/models/stretch_check.py` roster-measure on the 17 new FBXs;
  scores compared with the audit's table for the old models. `stretch_known.json`
  entries for these hunters are lowered to the new scores where the remakes beat
  them (never raised).
- Odette's `GroundOffsets` entry (+0.091) was derived from her old model's Idle1
  dip; it is re-derived from the new FBX's Blender-side idle minimum and updated
  with the measurement recorded, per the table's own convention (the CI gate's
  in-engine reading arbitrates).
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
  (DOTNET_ROOT=~/workspace/.dotnet, TMPDIR=~/workspace/.tmp).

## Validation results (as built)

Renders: every shipped model's merged FBX rendered front/side/back at rest plus
an Attack pose, checked against its portrait — identity matches for all 15;
the faults the audit named are gone (odette's fan arm is no longer baked raised
and her train hangs behind her legs; mina/kofi/dex no longer tear in idle).
All 15 models are weaponless in the renders except teo (gauntlets worn), which
is what the weapon plan assumes. Sheets: `plans/art/apose-remakes/`.

Knee containment (metres, Left/Right; healthy sibling range 0.023–0.052,
Kai-E failure 0.19–0.24): odette 0.030/0.026, mina 0.032/0.026, kofi
0.031/0.028, aya 0.034/0.028, dex 0.048/0.044, corvin 0.011/0.007, teo
0.015/0.010, pip 0.049/0.047, brigid 0.061/0.052, haru 0.046/0.030, tavita
0.056/0.054, nadia 0.035/0.035, doha 0.059/0.054, lio 0.048/0.031, jax
0.005/0.012. None near the failure range. Brigid's left reading (0.061) sits a
hair over the ~0.06 flag line — her turnout pants are the knee-region surface
there; her renders show both knees correctly placed. Tavita and doha read
0.054–0.059 (heavy builds/armour), inside the flag line.

Stretch (roster measure, in-game clips at 4 bones; old → new): odette
564 → 1469 (after the weight repair below), mina 6105 → 1739, kofi
9776 → 241, aya 5966 → 1514, dex 5715 → 262, corvin 5361 → 888, teo
4658 → 702, pip 4092 → 799, brigid 4058 → 904, haru 2530 → 752, tavita
2107 → 558, nadia 2040 → 518, doha 2035 → 396, lio 1904 → 614, jax
1357 → 1161. `stretch_known.json` updated: entries for hunters now under the
1500 limit removed; aya (1514) and mina (1739) lowered to their new scores.
The roster check passes for every shipped hunter. The PR compare gate
(all clips, head ≤ base × 1.05 + 25, no lost takes) passes for 14 of 15.

**Odette — flagged.** Her unrepaired merge scored 5876 in-game; the
`repair_rig_weights.py` relax step (ring=3, smooth=20, rounds=24 — the Liv
precedent, weight-only) brought her to 1469 in-game, under the roster limit,
and her knees/renders are unchanged by it. But the compare gate still fails
on her alone: all-clips 1140 → 2687 against an allowed 1222, because her old
model was the roster's cleanest by this metric (its real faults — the baked
raised fan arm and the train ballooning between her legs — are pose faults
the metric never captured, and both are fixed in the remake). The excess
sits in the feather train, ~1425 of it in clips the game never plays for her
(Skill2, Idle2, Running, Walking, RegularJump). She ships with this flag at
the top of the PR rather than being held out, because the remake fixes the
exact deformities the owner named and every in-game measure passes.

**Held out — amara and ezra.** Amara's remake scores 6252 in-game unrepaired
and 4659 after the same relax repair — still past her `stretch_known.json`
cap (4221 × 1.05 + 25 = 4457); the remainder is her wide sleeves, which the
repair tool holds fixed by design, and the known-list rule forbids raising
her entry to pass. Ezra's remake scores 1865 in-game (1699 after repair)
against the 1500 limit, and fails the compare gate too (all-clips 2293 →
3199 against 2433). Both keep their shipped models, rig entries and
ModeledWeapons entries untouched; their remake packs stay in the lab for a
future fix. Amara's atomizer prop refit (identical registered tip/split)
ships — it is independent of her model.

Weapons: all 16 generated weapons rendered and read as their named objects
(odette's is a single fan → one per hand; mina's staff carries its own
crystal top; lio's generation also held a quiver, dropped — his code quiver
is unchanged; nadia's is the lantern on its hook staff). Fitted splits
measured on re-import match every registered tip (see the weapon-props
addendum). Grip composites (prop bone-parented at the game's u = height/3.3
scale, length along the hand bone) rendered for haru, kofi and odette and
sit plausibly in the fist.

Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors.

## Known limits

- **No in-engine captures exist for this PR.** Unity on this VM is license-blocked,
  as previous PRs have stated; Blender renders and the numeric checks above are
  what this PR carries, CI's edit-mode model gate runs the in-engine measurements,
  and the owner's device verdict remains the final visual gate — nothing here is
  called done or perfected on renders alone.
- Flat normal and metallic-smoothness maps (see Textures): the generation produced
  no PBR maps and the old ones do not fit the new UVs.
- Held-prop conversions put the prop in the right hand (the HeldProps convention);
  for hunters whose in-mesh weapon sat in the left hand (dex's rifle support hand,
  jax's mace hand, nadia's lantern, odette's lower fan) the hand changes. One weapon
  per hunter is preserved; the swap is visible and recorded here rather than hidden.

## Independent review (2026-12-21)

Reviewed by a different agent than the author: verdict **clean-with-nits** — no
blockers, no should-fix items; file scope, registration consistency, rig slots,
take lists (spot-measured in Blender), stretch bookkeeping, the brigid case and
the local gate all verified independently. The four nits were addressed in a
follow-up commit: the stale 2026-12-17 comment above `WeaponProps` no longer
claims corvin/brigid are in `ModeledWeapons`; the now-dead
`Hunter3D.BuildNaraeStaffTop` (and its shaft constants) were removed since mina
equips the mina-staff prop, which carries its own crystal; `stretch_known.json`
regained its trailing newline; and aya/lio gained the per-hunter spec addenda
above (kofi was already covered in `new-hunters.md`).
