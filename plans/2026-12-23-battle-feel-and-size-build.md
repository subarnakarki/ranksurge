# Battle feel, build size and minion sizes: the build

**Version 1.0** (2026-12-23): Subarna picked items 2 to 7 of the three reviews ([feel](2026-12-23-battle-feel-review.md),
[size](2026-12-23-build-size-review.md), [performance](2026-12-23-performance-review.md)) and asked for smaller ant and wolf
minions, "and any others that need it". The 8 failing tests on `main` come after this merges, as Subarna asked.

**Status:** code written; WebGL previews are in [art/minion-sizes-2026-12-23](art/minion-sizes-2026-12-23). Not yet seen in Unity: needs CI, in-engine captures, a review by a different agent, and Subarna's phone.

## What changes

| Part | Change |
|---|---|
| 2D art | Cut-ins, loading banner, monster and boss paintings: ASTC 4x4 on Android (most ship uncompressed today) |
| Model textures | Hunter base maps ASTC 8x8 at 2048 (option A). Monster and weapon base maps ASTC 6x6 at 1024. Metallic and normal maps at 512 |
| Music | Both loops are computed on a background thread at start; only the clip is made on the main thread |
| Performance readout | Hidden. Tap the version text in Settings seven times. Shows frame times, longest freeze per screen, CPU/GPU time, collections, memory |
| Group moves | Claw, ice, petals, spirit and acid now play on every target, 0.08 s apart |
| Combat text | Numbers sit above status pills and rise 150 px; pills wait 0.35 s and stack; text lasts longer at 2x and 3x |
| Knock-outs | The fall starts on the killing blow. The next turn starts 0.5 s after the attacker is home; bosses and the last kill still hold |
| Settings | Screen shake Off / Half / Full, Reduce flashing, Vibration |
| Hit weight | One table (`Core/BattleFeel.cs`) sets stop, shake, knock and vibration by result. Shakes no longer add up |
| Painted stages | The painting moves with the shake, with 3% spare size, limited to 1.5% of the screen |
| Tether Storm | 1.1 s becomes 0.55 s, starting 0.15 s early |
| Small fixes | Stuck bloom, Surge Hook's pull fighting the knock-back, bigger first frame of the hit spark |

## Minion sizes

Every regular monster was scaled to the same 3.3 **height**. A long four-legged body scaled to that height gets very long:
the wolf minion was longer than the wolf boss. Measured from the FBX bind pose at battle scale (metres; bulk is the cube root
of width x height x length):

| Minion | Scale | Height | Length | Bulk | Its boss (height, length, bulk) |
|---|---|---|---|---|---|
| Breach Wolf | 0.60 | 3.30 to 1.98 | 7.13 to 4.28 | 3.74 to 2.24 | 5.30, 6.53, 4.39 |
| Hive Soldier (`ant`) | 0.65 | 3.30 to 2.15 | 5.23 to 3.40 | 4.04 to 2.63 | 5.30, 4.86, 4.54 |
| Canal Lurker | 0.75 | 3.30 to 2.48 | 5.16 to 3.87 | 3.17 to 2.38 | none of its own |
| Drake | 0.80 | 3.30 to 2.64 | 3.54 to 2.83 | 3.59 to 2.87 | 6.89, 7.51, 6.67 |
| Golem | 0.90 | 3.30 to 2.97 | 2.89 to 2.60 | 3.15 to 2.84 | 5.30, 1.60, 3.38 |

**Changed 2026-12-24:** at 0.60 the wolf reached a hunter's hip (Subarna: "wolf is so tiny now"). It is now 0.80: height 2.64,
bulk 2.99, length 5.70, of which 3.59 is body and the rest tail. Lengths are compared without the wolf's tail; height and bulk
still count it. After the biggest enemy, smaller ones now stand in front of bigger ones, so the wolf hides nobody. Previews at
battle scale: [before and after](art/wolf-size-2026-12-24.jpg), not in-engine.

The rule: every minion is less bulky than the least bulky boss (Demon, 3.11) and shorter than every boss in its longest
direction. The other 16 already pass and keep their size. Bosses and Echoes do not change. This is a size in battle only: the
models, stats and descriptions are the same, so no design text needs an edit.

## Left out on purpose

- The awakened gold portrait: skipping it when a unit is built only moves its freeze to the ultimate's cut-in.
- The 24 flat metallic/normal pairs at 32: at 512 they already pack to almost nothing in the APK.
- Play Asset Delivery (`splitApplicationBinary`), chain and slam lead times, misses, shorter repeat cut-ins: separate picks.

## Checks

1. Local gate: CoreTests, GameCheck, UgsCheck with 0 errors. `Editor/` scripts are not compiled by it. They were
   checked once against a Unity 2021 editor package (no errors in the changed lines); CI is the first compile on Unity 6.
2. New tests: `BattleFeelTests` (weights, text times, frame statistics, group effects), minion size tests in `BattleLayoutTests`
   and, against the real models, `MonsterModelTests`.
3. In-engine captures before merge: every hunter, monster and weapon (textures), the five minions beside bosses, round portraits
   and cut-ins, and painted stage edges during the largest shake.
4. On the phone: hit weight over ten minutes, vibration strength, readability at 3x, texture softness on faces and bosses.
