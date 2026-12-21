# Ranksurge: a district's own minions

**Version 1.0** · history:

- 1.0 (2026-12-21): written from Subarna's ask ("Create a gemini prompt to generate some new minions for stages on the moa. Currently we have minions from one area.im another. I dont like that. We need 2-3 new ones for each stage"). 21 new minion designs, 3 per district, and one Gemini prompt each ([prompts](art/minion-prompts.md)). Nothing in the game changes until Subarna has painted them.

## The problem

Each district draws its regular enemies from a pool in `GameData.Districts`. Today the same eight monsters are shared across the map:

| District | Rank | Boss | Pool today | Shared with |
|---|---|---|---|---|
| Old Market | E | Goblin Warlord | goblin, wolf | wolf in Harbor 7 and Subway Line 9; goblin in Harbor 7 |
| Harbor 7 | D | Moonfang Alpha | wolf, goblin, ant | goblin from Old Market; ant from Subway Line 9 |
| Subway Line 9 | C | Hive Knight | ant, wolf | wolf from Harbor 7; ant also in Harbor 7 and Skyline |
| Skyline Towers | B | Iron Colossus | golem, ant | ant from Subway Line 9; golem also in Red Spire |
| Red Spire | A | Crimson Warlord | orc, golem | golem from Skyline Towers; orc also in Rift Core |
| Rift Core | S | Rift Sovereign | demon, orc | orc from Red Spire |
| Hollow Sun | SS | Eclipse Wyrm | wraith, drake | none |

## The plan

- **Each existing monster stays in its boss's district only.** The goblin stays in Old Market with the Goblin Warlord, the wolf in Harbor 7 with the Moonfang Alpha, the ant in Subway Line 9 with the Hive Knight, the golem in Skyline Towers with the Iron Colossus, the orc in Red Spire with the Crimson Warlord, the imp in Rift Core with the Rift Sovereign, and the wraith and drake in the Hollow Sun. This is a default: say so if any of them should go.
- **Every district gets 3 new minions of its own** that fit its place and its boss, so a pool becomes the boss's kin plus three (Hollow Sun: its two plus three). Subarna asked for 2 to 3; dropping the third of any district still leaves 3 kinds there.
- **Types are spread out:** across the 21, Ember 3, Frost 3, Storm 3, Venom 3, Umbral 3, Charm 2, Radiant 2, Surge 2. Each district mixes at least three types, so a team built for one type doesn't clear the map. Radiant and Umbral show up in Harbor 7 (the black-sun core smugglers), Skyline Towers, Rift Core and the Hollow Sun, where the story ties them to the black sun.
- **Built to rig:** every design stands upright on two legs. The 3D rules (AGENTS.md rule 8) flag four-legged models as high risk: the ant could never be rigged and the wolf collapsed. Each prompt asks for a calm neutral pose with the limbs clear of the body, because the painting is the Meshy source and Meshy's rigger refuses action poses.

## The 21 minions

| District | Id | Name | Type | Role | Idea |
|---|---|---|---|---|---|
| Old Market | `lantern-thief` | Lantern Thief | Ember | ranged damage | A wiry goblin that loots the bazaar's paper lanterns and throws them as fire bombs. |
| Old Market | `canal-grig` | Canal Grig | Venom | poison damage | A frog-like goblin cousin that crawls out of the bazaar canals and spits poison. |
| Old Market | `stallbreaker` | Stallbreaker | Surge | tank | A big goblin bruiser wearing the smashed market stalls as armor. |
| Harbor 7 | `tide-drowner` | Tide Drowner | Frost | tank and slow | A drowned dockworker the breach pulled back out of the cold harbor, crusted with sea ice. |
| Harbor 7 | `core-smuggler` | Core Smuggler | Umbral | debuff (Mark) | A smuggler who carried the black-sun breach cores too long and now serves the Hollow Sun. |
| Harbor 7 | `wolfkin-raider` | Wolfkin Raider | Storm | fast damage | One of the Moonfang Alpha's pack that learned to stand on two legs to raid the container stacks. |
| Subway Line 9 | `hive-drone` | Hive Drone | Venom | ranged poison | A winged worker of the hive that patrols the tunnels and stings from a distance. |
| Subway Line 9 | `resin-husk` | Resin Husk | Charm | control (lost turns) | A commuter the hive sealed in glowing resin, whose sweet spores make hunters lose their turn. |
| Subway Line 9 | `cinder-borer` | Cinder Borer | Ember | damage | A digger beetle that chews new tunnels toward the city centre with red-hot mandibles. |
| Skyline Towers | `pane-sentinel` | Pane Sentinel | Radiant | support (Blind) | A slim guardian built from the towers' mirrored windows that flashes the city lights into hunters' eyes. |
| Skyline Towers | `girder-stalker` | Girder Stalker | Storm | fast damage | Loose steel from the bending towers that walks on its own, sparking with storm current. |
| Skyline Towers | `vent-gargoyle` | Vent Gargoyle | Ember | damage | A stone gargoyle off a tower ledge whose chest is a hot rooftop exhaust vent. |
| Red Spire | `spire-reveler` | Spire Reveler | Charm | control (lost turns) | A guest of the Spire's clubs who never stopped dancing after the breach climbed out of the basement; her gaze charms. |
| Red Spire | `shardsick-rogue` | Shardsick Rogue | Venom | poison damage | A rogue guild hunter who fought for the Spire and let its red crystal into his blood. |
| Red Spire | `shardbound-guard` | Shardbound Guard | Storm | tank | A guild guard sealed inside red crystal that grew over his plate armor, humming with storm. |
| Rift Core | `rift-herald` | Rift Herald | Umbral | debuff (Mark) | One of Veyra's heralds who walked into the first breach ten years ago and came back hollow. |
| Rift Core | `door-warden` | Door Warden | Frost | tank | A guardian of the first door whose body is a frozen doorway into the rift. |
| Rift Core | `lost-echo` | Lost Echo | Surge | damage | The Echo of a hunter who fell in the first breach ten years ago, still fighting the same battle. |
| Hollow Sun | `corona-acolyte` | Corona Acolyte | Radiant | healer (Blind) | A cultist of the black sun's corona whose light blinds hunters and mends the other monsters. |
| Hollow Sun | `starglass-watcher` | Starglass Watcher | Frost | ranged damage | The old observatory's telescope come to life, firing cold starlight through its lens. |
| Hollow Sun | `eclipse-knight` | Eclipse Knight | Umbral | tank | A knight the black sun took, in armor that swallows the light. |

New pools once they are in the game (ids in `GameData.Districts`):

- **Old Market:** goblin, lantern-thief, canal-grig, stallbreaker
- **Harbor 7:** wolf, tide-drowner, core-smuggler, wolfkin-raider
- **Subway Line 9:** ant, hive-drone, resin-husk, cinder-borer
- **Skyline Towers:** golem, pane-sentinel, girder-stalker, vent-gargoyle
- **Red Spire:** orc, spire-reveler, shardsick-rogue, shardbound-guard
- **Rift Core:** demon, rift-herald, door-warden, lost-echo
- **Hollow Sun:** wraith, drake, corona-acolyte, starglass-watcher, eclipse-knight

## The prompts

All 21 are in [art/minion-prompts.md](art/minion-prompts.md), copy-ready, each saved as `monster-<id>.png`. Each is the subject, then the Rank Surge art style block word for word, with nothing after it ([style.md](art/style.md) 1.4): dark painterly in the subject, plain light-gray background for the cut-out, standing three-quarter view facing left.

## After the paintings (not started)

1. Subarna paints the 21 in Gemini and sends them.
2. Each painting goes through `tools/art/import_art.py`, then Meshy image-to-3D, rig and clips the same way as the [monster minions import](2026-12-15-monster-minions-import.md). That import cost about 65 credits a monster, so all 21 come to about 1,400 Meshy credits, which waits for Subarna's yes.
3. Each minion gets stats and a basic plus one skill fitting its role and type in `GameData.Monsters`, an `AffinityOf` entry, and its own Echo.
4. The pools change as listed above. Old Market's blurb loses its "breach wolves prowl the canals" line for the canal grigs.
5. Model QA as for every model: in-engine idle and attack captures beside the painting before merge.
