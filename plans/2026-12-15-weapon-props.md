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
| doha | Tower shield | arm socket, not hand |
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
## Verified mapping (machine-checked 2026-12-15)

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
