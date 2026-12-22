# Custom rigs for the eight monsters Meshy's rigger refused (2026-12-22)

**Goal.** Rig, animate and ship the eight held-out designs from the per-stage batches
(`plans/2026-12-21-monster-ch{2,3,5,6,7}-batch.md`). The designs are approved; the owner asked for all of them in PR #208
(this replaces "one PR per chapter" for this batch), not merged until the owner has reviewed them on device.

| Order | Monster | Key | Chapter pool | Affinity | Height | Stat donor |
|---|---|---|---|---|---|---|
| 1 | Bilge Serpent | `serpent` | Harbor 7 | Venom | 1.9 | wolf |
| 2 | Anchorback Crab | `anchorback` | Harbor 7 | Frost | 1.6 | goblin |
| 3 | Tunnel Broodling | `broodling` | Subway Line 9 | Storm | 1.3 | ant |
| 4 | Hive Soldier | `hive-soldier` | none: replaces the regular `ant`'s model | Storm (unchanged) | 1.3 | none (ant unchanged) |
| 5 | Spire Emberwing | `emberwing` | Red Spire | Storm | 1.25 | orc |
| 6 | Rift Shardling | `shardling` | Rift Core | Storm | 1.3 | demon |
| 7 | Breach Maw | `breachmaw` | Rift Core | Venom | 1.8 | demon |
| 8 | Starfall Whelp | `whelp` | Hollow Sun | Ember | 1.9 | drake |

Stats, skills and glows are the ones those chapter plans already set. No new difficulty numbers.

## Method

1. **Source.** The original Meshy generations (task IDs in the chapter plans), exported to GLB with Meshy's convert
   endpoint (1 credit each, format only).
2. **Skeleton.** Joints placed by hand from each limb's traced centre line (`agent-tools/custom_rigs.py`).
3. **Weights.** Each vertex goes to its nearest bone, stray patches are returned to the limb they sit on, then weights are
   blended along the surface only, so neighbouring limbs that do not touch in the mesh cannot pull each other. Shells and
   rock stay rigid. At most 4 bones per vertex, as Unity skins.
4. **Clips.** The 15 standard takes at 30 fps with the shipped names. Impact frames follow `MonsterModels.ImpactDelay`:
   Attack 32, DoubleCombo 19, TripleCombo 23. Feet are planted by a two-bone solve. One-shots start and end on Idle frame 1.
5. **Checks.** `agent-tools/check_custom_monster.py`: takes, joint containment, stretch (`tools/models/stretch_check.py`),
   grounding, loop seams, one-shot return, and the `ModelQaTests` monster bands. Stills of every take, front and side.
6. **Integration.** FBX and texture in `Models/Monsters/<key>/`, `MonsterModels`, `GameData` (monster, `AffinityOf`,
   pool), card art cut from the approved preview, tests updated to the new count.

## Exceptions

- **Rift Shardling hovers.** It has no legs, so its idle floats above the ground on purpose. It is exempt from the
  z = 0 rule at Idle frame 1 and must still pass `ModelQaTests`' 10% band.
- **Breach Maw** stays planted: Walking and Running writhe in place.
- **Anchorback Crab has eight walking legs**, four a side, not the six in the rig notes. All eight are rigged.
- **Bilge Serpent's tail ends in a hoop**, as generated. A repair made the mesh worse, so the hoop stays, rigid, on the ground.
- **Tunnel Broodling's** short middle limbs end in stubs, and **Breach Maw** sits on its floating rock, both as generated.

## Deaths and their effects (owner, 2026-12-22)

The owner asked for better deaths than a standard fall, unique for each boss; then that bosses must not "just flop over", with
proper visual effects, dramatic for bosses.

- Every one of the 28 models has its own Dead take (`agent-tools/monster_deaths.py`). No other take changed. Stretch stays
  within `stretch_check.py`'s limits for all of them.
- Bosses: Goblin Warlord is flung skyward by his own cleaver and bursts; Moonfang Alpha howls, leaps and burns away in mid-air;
  Hive Knight swells and bursts; Iron Colossus's core overloads on one knee; Crimson Warlord dies on his feet; Rift Sovereign
  implodes; Eclipse Wyrm is devoured by the black sun in its chest.
- A boss's Dead clip plays at 1x, not 1.6x (`MonsterModels.DeathSpeed`): 2.2 s before the dissolve instead of 1.4 s.
- `SkillFx.Deaths.cs` times effects to each clip's frames. The web viewer reads the same table.
- `spark`, the skill effect key of the Rivetling, Orrery Sentinel, Emberwing and Shardling, had no effect and fell back to a
  sword slash. It is now lightning.

## Result

All eight pass `check_custom_monster.py`. `CoreTests` 220 passed; `GameCheck` and `UgsCheck` 0 errors. Stills:
`plans/art/monster-custom-rigs/`. **Still open:** Unity edit-mode tests, in-engine captures, and the owner's device verdict.
The Starfall Drake faces sideways in all of its clips; it shipped that way and is unchanged here.
