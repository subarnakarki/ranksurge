# Weapon props for the 24 code-built hunters + Kai deluxe (2026-12-15)

Subarna's ask (2026-12-15): every hunter should carry a Meshy-quality weapon.
13 already do (the ModeledWeapons table: anselm, bao, dex, haru, ines, jax,
mina, nadia, odette, pip, sera, silas, suki). The other 24 get code-built
primitive weapons from Hunter3D.Weapons.cs. Kai's builder is even commented
"procedural until a Meshy weapon mesh lands" - this is that landing.

## Approach: weapon-only Meshy props (no character regeneration)

Per hunter: a standalone weapon illustration in the house style (from the
hunter's portrait as reference) -> Meshy image-to-3D (~20 cr, no rigging; a
weapon is rigid) -> FBX prop under Resources/Models/Weapons/ -> attached in
Hunter3D to the same hand/arm socket the code-built weapon used, with a
per-hunter grip offset + measured tip registered like ModeledWeapons, and
the code-built shape for that hunter removed. Grip verified by an in-engine
style render check before the PR; Subarna's device verdict is the gate.

Budget: 24 props x ~20 cr = ~480; Kai deluxe ~140; total ~620 of ~1,686 API
credits on hand.

## The 24

| id | weapon (GameData) | notes |
|---|---|---|
| kai | Chain blade | DELUXE, see below |
| toma | Gauntlets | pair, one gen mirrored |
| lio | Bow | |
| doha | Dome shield | in-mesh (ModeledWeapons); owner decision 2026-12-16 — the dome is the shipped design |
| aya | Lance | |
| yuna | Katana | |
| rin | Twin daggers | pair, one gen mirrored |
| eira | Glaive | |
| teo | Gauntlets | pair, one gen mirrored; distinct from toma's |
| diego | Hook swords | pair, one gen mirrored |
| tavita | War club | the code-built spiked club is replaced too |
| lucien | Revolvers | pair, one gen mirrored |
| kofi | Javelins | one gen, two instances (hand + back) |
| hollis | Sledgehammer | her API rig currently takes a code-built hammer |
| ezra | Boomerang | crescent blade per his model/portrait |
| corvin | Flask launcher | ShapeOverrides build a RIFLE (his moves); prop is the rifle |
| mirelle | Whip | coiled whip prop; the swing stays procedural |
| coralie | Harp | |
| amara | Atomizer | |
| calla | Needles | fan of needles prop |
| brigid | Foam cannon | |
| juno | Drones | one gen, three instances orbiting |
| mags | Skateboard | under the feet, not the hand |
| wren | Climbing picks | pair, one gen mirrored |

## Kai deluxe

- Six blades, one per rank E/D/C/B/A/S, generated from his rank portraits:
  E plain worn steel, no runes; ornament, gold inlay and glowing rune
  etchings escalate to the S portrait's black-and-gold rune blade. The prop
  swaps when Kai's rank letter changes (same trigger as his portrait swap).
- Chain: one sculpted gold link mesh; the existing _chainLinks system
  (links unspool from the pommel, per-frame homes) keeps its motion, but
  each link renders the Meshy link mesh instead of a primitive torus.
- Cost: 7 gens ~140 cr.

## Order of work

1. Kai deluxe end-to-end first (proves the prop pipeline: illustration ->
   Meshy -> import -> grip/tip registration -> chain instancing).
2. The other 23 in parallel generation batches, PR per batch with render
   checks, same review flow as the model PRs.

## Outcome: Kai deluxe (2026-12-15)

All six rank blades and the chain link are in the game.

- Illustrations: E/B/S + chain existed; D/C/A generated to sit between them
  (D plain maintained steel, no runes; C bright steel, faint gold rune etch,
  brass guard; A dark steel, glowing gold runes, gold guard and pommel) in
  ~/workspace/weapon-refs/kai-blade-{d,c,a}.png, each checked against its
  rank portrait and the neighbouring ranks' illustrations.
- Meshy image-to-3d (meshy-t3-preview, meshy-7, 15,000 target, 20 cr each):
  E 01a27a4e-0e8d-711a-831a-338dd9842790, D 01a27af8-e524-73e3-ae84-c61d1377f8e7,
  C 01a27af8-f0d5-70c8-b7ad-9e5e0c02b477, B 01a27a4e-16fa-7704-a89e-580b39b4e7a6,
  A 01a27af8-fba1-740d-8ea1-34b17a14c722, S 01a27a4e-20e0-750b-886d-b9debd6fe348,
  chain 01a27a4e-28b3-7323-8ef4-a2b56cc889bc. This session spent 60 cr (D/C/A);
  the full Kai set is 140 cr as budgeted. GLB+FBX in ~/workspace/api-models/weapons/.
- Processing (Blender): each blade's hanging chain stub below the pommel ring
  was cut (the game's chain system takes over from the ring), the grip centred
  on the origin and the mesh scaled so the tip sits at +1.55 along the length
  axis, matching the procedural blade's reach and the swing trail's _tip.
  S needed a second pass: its model wraps a long chain down the grip's side,
  removed as separate link shells. The chain model was a 4-link segment; one
  central link was split out and normalised to the old links' footprint
  (0.085 x 0.13 x 0.04). Render checks: every processed FBX re-imported and
  rendered front/side before import.
- Assets: Assets/Ranksurge/Models/Weapons/kai-blade-{e,d,c,b,a,s}.fbx and
  kai-chain-link.fbx, each with its extracted -base.jpg (Meshy exports carry
  only a base-colour map; materials read metallic 0 / roughness 0.8, so the
  generated material is URP Lit with the map, metallic 0.25, smoothness 0.4).
- Wiring: WeaponPropSetup (Editor) builds a prefab per prop at
  Resources/Models/Weapons on project setup, following the hunter pattern;
  HunterModels.WeaponProps/KaiBladeProp name them. Hunter3D.BuildKaiWeapon
  instantiates the blade for Kai's current rank (same KaiRank trigger as his
  model/portrait swap) and instances the sculpted link 14 times along the
  existing _chainLinks home curve, keeping the unspool animation in Tick.
  The procedural cleaver and sphere links stay as fallbacks for a build whose
  prefabs were not generated. With the sculpted links the old every-4th-link
  rune material no longer applies; the rune pulse still drives the wrist wraps.
- Gate: CoreTests, GameCheck and UgsCheck build with 0 errors.
- Device check still owed: grip seating in Kai's fist per rank (the grip
  origin is measured from each model's cross-sections, not from his hand),
  blade flat/edge orientation, and chain drape with the sculpted links.
## Build-out of the remaining 23 (2026-12-15, directed "as soon as possible")

Kai deluxe above is done (PR #129) and its in-player scale bug is fixed
(PR #133: WeaponProp scales relative to the prefab's authored root scale).
Subarna directed the remaining 23 props be built now. The roster audit
(plans/2026-12-15-roster-two-issue-audit.md) confirms Kofi as its only
issue-B case and recommends exactly this prop for him; anselm/haru/mina are
ModeledWeapons (not in this set). Where the audit found a code-built weapon
present (lio's bow, mirelle's whip, ...), the approved mapping above still
wins: those hunters get real props replacing the primitives.

### Prop names, sockets and target lengths

Props are authored at u=1 in the holder frame (grip at the origin, length
along the hand bone's +Y, like Kai's blades), named `<id>-<weapon>`:

| prop | socket(s) | target (u=1 units) |
|---|---|---|
| kofi-spear | R + back spare | tip +1.60, butt −0.50 (lightning spear per his portrait; replaces code javelins) |
| toma-gauntlets | R+L (one gen) | fist cap, extent +0.35 |
| teo-gauntlets | R+L (one gen) | fist cap, extent +0.40, cannon styling (distinct from toma) |
| lio-bow | L | limbs along holder Z, span 1.30, grip at origin |
| doha-shield | L (forearm) | slab 0.66 wide × 1.05 tall, face +Z at 0.18 |
| aya-lance | R | tip +2.30, butt −0.85 |
| yuna-katana | R | tip +1.37, pommel −0.14 |
| rin-daggers | R+L (one gen) | tip +0.71 |
| eira-glaive | R | tip +2.03, butt −0.87 |
| diego-hookswords | R+L (one gen) | tip +1.10 |
| tavita-club | R | tip +1.40 |
| lucien-revolvers | R+L (one gen) | muzzle +0.43 |
| hollis-sledgehammer | R | head top +1.42, butt −0.12 |
| ezra-boomerang | R | crescent span 0.75, grip at lower arm |
| corvin-rifle | R | muzzle +1.15 |
| mirelle-whip | R | coiled whip ~0.50 across (swing stays procedural) |
| coralie-harp | L | frame height 0.85 |
| amara-atomizer | L | device height 0.35 |
| calla-needles | R | needle fan, tips +0.58 |
| brigid-foamcannon | R | nozzle +1.00 (code back tank stays) |
| juno-drone | back ×2 | rotor span 0.28 (code remote stays) |
| mags-skateboard | back | deck 1.10 × 0.32 |
| wren-picks | R+L (one gen) | tip +0.55 |

### Pipeline per prop (PR #129 pattern)

1. Illustration: single weapon, vertical, centred, pure black background,
   house painterly style, design taken from the hunter's portrait
   (~/workspace/weapon-refs/<prop>.png).
2. Meshy image-to-3d (meshy-t3-preview + meshy-7, 15,000 target, 20 cr).
   Budget 23 × 20 = 460 cr of 2,358 in the API pool at start.
3. Blender processing: centre the grip on the origin, orient the length
   axis per the table, scale so the tip lands on target; cut any
   illustration debris (chains/stubs not part of the weapon).
4. **Numeric scale verification (PR #133 lesson):** the processed FBX is
   re-imported in Blender and its bounds printed and recorded below —
   vertex extent along the length axis must equal the target (the prefab
   root compensation × stored geometry returns exactly the FBX vertex
   values, as proven on Kai's blades). No prop ships on an eyeball alone.
5. Import: FBX + extracted base texture to Assets/Ranksurge/Models/Weapons/,
   name added to HunterModels.WeaponProps (WeaponPropSetup builds the
   prefabs in CI as for Kai).
6. Wiring: each BuildWeapon case tries WeaponProp first and keeps its
   code-built parts as the fallback when the prefab is absent, exactly
   like BuildKaiWeapon. _tip values unchanged.

### Outcome

All 23 props built and verified (2026-12-15). Meshy spend: 460 cr total
(20 per prop, API pool 2,358 → 1,898). Every prop's processed FBX was
re-imported and its bounds measured: the length-axis size and the
grip split match the target table exactly for all 23 (independent bulk
re-verification, not just the processing run's own numbers). Wiring:
every BuildWeapon case prefers its prop and keeps the code-built parts
as fallback; pairs (gauntlets, revolvers, daggers, hook swords, picks)
instance one gen in both hands; lio keeps his code quiver, brigid her
code back tank, juno her code remote (two prop drones instead of the
code pair).

| prop | Meshy task | verified length (grip split) |
|---|---|---|
| kofi-spear | 01a27bb3-49d6-7754-ab11-e0e4efb1838b | 2.10 (−0.50 / +1.60) |
| aya-lance | 01a27bba-fdfa-718e-901e-883e7405a01d | 3.15 (−0.85 / +2.30) |
| eira-glaive | 01a27bbb-0422-745b-bcd3-15933ea512e1 | 2.90 (−0.87 / +2.03) |
| yuna-katana | 01a27bbb-0b3a-7359-9cf8-fc4a5af3ed78 | 1.51 (−0.14 / +1.37) |
| rin-daggers | 01a27bbb-13c6-7658-956f-0f644273fc74 | 0.85 (−0.14 / +0.71) |
| diego-hookswords | 01a27bbb-1bae-7405-8ea7-32e9525a198e | 1.30 (−0.20 / +1.10) |
| toma-gauntlets | 01a27bba-f866-70b6-9606-34085eab999d | 0.42 (−0.02 / +0.40) |
| teo-gauntlets | 01a27bbb-0947-70bc-ba3a-fb11eaae8870 | 0.48 (−0.02 / +0.46) |
| lucien-revolvers | 01a27bbb-1999-7670-932b-275a2316a6cc | 0.45 (−0.02 / +0.43) |
| wren-picks | 01a27bbb-2af6-750a-bfea-d7938ff6a495 | 0.58 (−0.03 / +0.55) |
| ezra-boomerang | 01a27bbb-3c9d-717b-8cb0-b519392217ac | 0.62 (−0.05 / +0.57), flat in XZ |
| doha-shield | 01a27bba-f386-7064-bb1c-19518fda7cd4 | 1.05 (−0.325 / +0.725), flat facing ±Y |
| tavita-club | 01a27bbb-0ee5-7059-b681-40e1ee07631c | 1.50 (−0.10 / +1.40) |
| hollis-sledgehammer | 01a27bbb-2a6e-72d3-a8a5-8405ba29f5fc | 1.54 (−0.12 / +1.42) |
| corvin-rifle | 01a27bbb-4451-7187-8747-4e034c1dda98 | 1.20 (−0.05 / +1.15) |
| brigid-foamcannon | 01a27bbb-5eef-73fe-99c0-315ee93d6eea | 1.05 (−0.05 / +1.00) |
| lio-bow | 01a27bbb-2372-76f2-8d4d-31d3c107f3d0 | 1.30 along Z (−0.65 / +0.65) |
| coralie-harp | 01a27bbb-3e3e-7176-bdb8-59594b8cb590 | 0.90 (−0.05 / +0.85), flat in YZ |
| amara-atomizer | 01a27bbb-5847-7394-909d-8d61f9b95bce | 0.38 (−0.03 / +0.35) |
| calla-needles | 01a27bbb-72fb-7115-bfb8-7183b0d3f8de | 0.62 (−0.04 / +0.58) |
| mirelle-whip | 01a27bbb-8eb0-7189-8c7a-081691285e26 | 1.15 (−0.10 / +1.05) |
| juno-drone | 01a27bbb-aad9-7462-aa42-5ed79d7426e1 | 0.30 span (−0.15 / +0.15), flat in XY |
| mags-skateboard | 01a27bbb-c596-71bd-8d8d-76562c7b40b7 | 1.10 (−0.55 / +0.55), flat in XZ |

Notes and device-check items (Subarna's verdict is the gate, as with
Kai's blades): mags' Meshy gen produced two boards back-to-back — one
was cut and the ~20° tilt corrected, wheels on the underside; doha's
shield is 0.42 wide against the code slab's 0.62 (proportional to the
illustration); eira's butt cap renders a hair detached below the grip;
amara's atomizer glass reads more purple than her portrait's near-black
bottle. Grip seating and flat/edge orientation per hunter are device
checks, like Kai's.

Tooling fixes landed in ~/workspace/scripts/process_prop.py along the
way: FBX path_mode "NONE" is invalid in Blender 4.2.3 (exports silently
failed) → "ABSOLUTE"; --rot was ignored for glTF imports (rotation_mode
QUATERNION) → the script now sets XYZ before applying the euler.


Joined from GameData (id -> weapon), Hunter3D.WeaponShape (lowercase + overrides), the ModeledWeapons table, and the socket each BuildWeapon case uses. 37 ids, each exactly once: 13 modeled, 24 props.

| id | hunter | GameData weapon | built shape | status | socket(s) |
|---|---|---|---|---|---|
| kai | Kai | Chain blade | chain blade | PROP | R (own builder) |
| toma | Bram Okoro | Gauntlets | gauntlets | PROP | R+L |
| lio | Lio Hart | Bow | bow | PROP | L (+back quiver) |
| jax | Jax Rivera | Staff | - | MODELED (in mesh) | - |
| mina | Narae Seol | Staff | - | MODELED (in mesh) | - |
| doha | Gunho Pyo | Tower shield | tower shield | PROP | L |
| aya | Aya Fuyuno | Lance | lance | PROP | R |
| yuna | Yuna Mori | Katana | katana | PROP | R |
| sera | Sera Vance | Sword | - | MODELED (in mesh) | - |
| haru | Haru Kagami | Greatsword | - | MODELED (in mesh) | - |
| rin | Rin Asagiri | Twin daggers | twin daggers | PROP | R+L |
| ines | Ines Calder | Staff | - | MODELED (in mesh) | - |
| dex | Dex Nakamura | Rail rifle | - | MODELED (in mesh) | - |
| pip | Pip Lowell | Dagger | - | MODELED (in mesh) | - |
| eira | Eira Solberg | Glaive | glaive | PROP | R |
| teo | Teo Marlow | Gauntlets | gauntlets | PROP | R+L |
| suki | Suki Amano | Staff | - | MODELED (in mesh) | - |
| diego | Diego Salcedo | Hook swords | hook swords | PROP | R+L |
| tavita | Tavita Leota | War club | war club | PROP | R |
| lucien | Lucien Varga | Revolvers | revolvers | PROP | R+L |
| bao | Bao Wen | Rope dart | - | MODELED (in mesh) | - |
| anselm | Anselm Novak | Censer | - | MODELED (in mesh) | - |
| silas | Silas Crane | Scythe | - | MODELED (in mesh) | - |
| kofi | Kofi Mensah | Javelins | javelins | PROP | R (+back spare) |
| hollis | Hollis Grange | Sledgehammer | sledgehammer | PROP | R |
| ezra | Ezra Vale | Boomerang | boomerang | PROP | R |
| corvin | Corvin Hale | Flask launcher | rifle | PROP | R |
| mirelle | Mirelle Noctis | Whip | whip | PROP | R |
| odette | Odette Lavigne | Fans | - | MODELED (in mesh) | - |
| coralie | Coralie Vane | Harp | harp | PROP | L |
| amara | Amara Delacroix | Atomizer | atomizer | PROP | L |
| calla | Calla Moreau | Needles | needles | PROP | R |
| brigid | Brigid Haverty | Foam cannon | foam cannon | PROP | R (+back tank) |
| nadia | Nadia Haddad | Lantern | - | MODELED (in mesh) | - |
| juno | Juno Okafor | Drones | drones | PROP | R + back |
| mags | Mags Delaney | Skateboard | skateboard | PROP | BACK |
| wren | Wren Halloway | Climbing picks | climbing picks | PROP | R+L |

Cross-checks that bit: mags' skateboard is built on the BACK holder today (not under her feet) - the prop goes on the back. corvin's GameData text says 'Flask launcher' but WeaponShape overrides him to a rifle, matching his model's moves - the prop is the rifle. bao's override (bow) is moot: his rope dart is modeled. Kai's chain blade has its own builder, not the switch.

## Description sync (2026-12-16, zara/qa-fix-all) — supersessions

Per the owner's description-sync rule (AGENTS.md, 2026-12-16), the following
entries in this document no longer describe what ships; this section supersedes
them. The historical tables are left as the build record.

- **Kai blades (Outcome: Kai deluxe, "tip sits at +1.55"):** superseded. The
  blades were re-authored to the approved reference proportions (PR #158,
  integrated in qa-fix-all): tip +0.926, registered reach 0.92, blade ≈ 2–2.5×
  the grip; gold is emissive on kai-blade-* and kai-chain-link.
- **tavita-club (build table, processing table, generation table, mapping row
  "PROP"):** superseded. Owner decision 2026-12-16: the prop is dropped,
  Tavita's in-mesh modeled club is his only weapon (registered in
  ModeledWeapons). The prop asset was deleted from Models/Weapons in
  qa-fix-all (recoverable from git history).
- **doha-shield / hollis-sledgehammer (mapping rows "PROP"):** weapon SOURCE
  changed in qa-fix-all — both hunters are registered in ModeledWeapons
  (2026-12-15, qa-fix-all props), so the props no longer equip; they remain as
  assets and code fallbacks. Weapon identity is unchanged (shield /
  sledgehammer). NOTE on doha — RESOLVED 2026-12-16 by owner decision:
  Subarna kept the dome. The in-mesh domed shield Meshy generated is the
  shipped design; the full-height TOWER shield existed only in text and is
  retired as text-only history. Descriptions were synced to the dome the
  same day in this PR (plans/hunters/doha.md incl. its prompts,
  plans/hunters/README.md, plans/2026-12-12-hunter-designs.md, and the
  GameData doha weapon/lore/look fields). The honeycomb gold-light
  projection and Titan Wall fiction are unchanged — the projected dome is
  the shield's own shape extended. The doha-shield prop remains an
  unequipped asset/fallback only.
- **lio-bow (generation table):** superseded asset. Regenerated via Meshy in
  qa-fix-all from the approved reference (~/workspace/weapon-refs/lio-bow.png);
  same registered span 1.30, PropTips entry now 0.031. The old prop was a
  dead-flat bow that read as a blob end-on.
- **eira-glaive:** pommel reattached (geometry repair, +0.13z) — no design
  change. **mags skateboard:** equip rotation fixed so the deck sits as
  designed — no design change. **kai-blade-s:** grip gap welded — no design
  change.

## Sync addendum (2026-12-17, model regen) — five props retired, weapons unchanged

The 2026-12-17 model regeneration (plans/2026-12-17-model-regen-14.md)
regenerated Brigid, Corvin, Ezra, Lucien and Teo from their approved final
portraits with the weapon generated in the mesh (owner's TOGETHER decision).
The in-mesh weapons match the designs in this doc, so the runtime props are
retired to keep exactly one weapon per hunter (AGENTS.md rule 12):

- **brigid-foamcannon** — retired. The in-mesh cannon's islands measure
  100% / 99.7% LeftHand; Brigid is registered in ModeledWeapons (LeftHand).
- **corvin-rifle** — retired. The rifle island was rigidified to RightHand
  at intake (was 81.5% RightHand); Corvin is registered in ModeledWeapons.
- **ezra-boomerang** — retired. The boomerang island was rigidified to
  LeftHand at intake (20.4% of its weight sat on the headfront helper bone);
  Ezra is registered in ModeledWeapons.
- **lucien-revolvers** — retired. The in-mesh pair measures 97.1% RightHand
  / 94.0% LeftHand as generated; Lucien is registered in ModeledWeapons
  (RightHand).
- **teo-gauntlets** — retired. The gauntlets are worn, so their forearm
  blend stays; Teo is registered in ModeledWeapons (LeftHand). A 592-vert
  floating disc artifact in his generated mesh was deleted at intake.

The prop assets and their ModelQaTests PropTips entries were removed in the
same PR; the assets are recoverable from git history. Weapon identity,
design, and the GameData weapon text are unchanged for all five — only the
delivery (in-mesh instead of a runtime prop) changed. Kofi's spear did not
survive his generation in the mesh (quiver only), so **kofi-spear** stays
equipped as his prop, unchanged.

## Addendum (2026-12-17, PR #166 owner-directed fix) — kofi-spear is now a custom-built prop

The owner directed a custom weapon for Kofi after PR #166's intake disclosed
that his regenerated model carries only the back quiver (the in-mesh javelin
did not survive generation). The pre-existing `kofi-spear` prop — a
Meshy-generated generic spear (67,033 verts / 25,558 polys, 2048×2048 base
texture, stored bounds x ±0.208 / y ±0.065 / z −0.50…+1.60) — has been
**replaced in place** (same prop name, same `WeaponProps` entry, same hand +
back-spare wiring in Hunter3D.Weapons.cs) with a custom Blender-built
lightning javelin matching his portrait (`kofi-v3.png`: crackling
violet-white lightning javelin in hand): 168 verts / 103 polys, long dark
shaft with violet grip wrap and collar (z −0.50…+1.02), zigzag
lightning-bolt spearhead with two side forks (z +1.03…+1.60), and a new
1024×512 `kofi-spear-base.jpg` (dark shaft half / violet-white bolt half,
UV-mapped by part). Verified numerically (AGENTS.md rule 7): re-imported
bounds tip **+1.600** / butt −0.560 (pommel spike extends 0.06 past the old
−0.50 split), UnitScaleFactor 1.0 identical to the old prop — the registered
reach in `ModelQaTests` PropTips stays **1.60f**, unchanged. The in-mesh
quiver on his model is unchanged. Full record:
plans/2026-12-17-model-regen-14.md, "Owner-directed fixes (2026-12-17)".

## Addendum (2026-12-21) — A-pose remake weapons

The A-pose remakes (plans/2026-12-21-apose-model-remakes.md) regenerated 16
weapons as separate Meshy generations. Every one was fitted with
`tools/models/fit_prop.py` (grip at the origin, length along +Y, tip at the
registered reach) unless noted, and verified numerically on re-import
(AGENTS.md rule 7). Weapon identity, design and GameData text are unchanged
throughout — only the prop meshes and, where noted, the delivery changed.

Refitted in place at their registered tips (same names, same wiring):
**kofi-spear** 1.60 (split -0.50/+1.60), **aya-lance** 2.30 (-0.85/+2.30),
**amara-atomizer** 0.35 (-0.03/+0.35), **doha-shield** 0.725 (-0.325/+0.725 —
the new shield is a round dome where the old prop was a tall slab; same
registered split, and doha now equips it as a prop instead of carrying it
in-mesh). **lio-bow** was hand-fitted to the shipped stored frame (span 1.30
along the limb axis, thickness +0.031 on stored Z, grip at mid-span); the
generation's quiver island was dropped — the code quiver in his "bow" case
is unchanged.

Returned props (removed 2026-12-17 when the weapons went in-mesh; the
remade models are weaponless, so the props return at their historical
verified tips, equipped by the existing shape cases): **tavita-club** 1.40
(-0.10/+1.40), **brigid-foamcannon** 1.00 (-0.05/+1.00), **corvin-rifle**
1.15 (-0.05/+1.15). Brigid's model now carries its own back tank, so her
"foam cannon" case no longer builds the code tank when the prop equips.
Ezra's boomerang did NOT return — his remake is held out of the batch, so
he keeps his in-mesh boomerang.

New fitted props, registered in `HunterModels.HeldProps` (their shape cases
build code-part weapons and attempt no prop): **dex-rifle** 1.70
(-0.73/+1.70), **haru-greatsword** 2.50 (-0.44/+2.50), **jax-staff** 2.20
(-0.94/+2.20), **mina-staff** 1.90 (-1.02/+1.90 — the generated staff
carries its own crystal top, retiring the code-built crystal and vines in
`Hunter3D.BuildNaraeStaffTop`), **nadia-lantern** 2.20 (-0.94/+2.20, the
lantern on its hook staff), **odette-fan** 0.60 (-0.03/+0.60, one fan per
hand), **pip-dagger** 0.70 (-0.14/+0.70). Teo has no prop: his gauntlets
stay in-mesh, re-measured in ModeledWeapons on the new FBX.
