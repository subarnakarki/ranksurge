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
