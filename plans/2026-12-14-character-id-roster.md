# Character ID roster — the one canonical list

2026-12-14, after the mina/doha mix-up (their models were reported missing because the
check searched by display name). **Rule: the game ID is the only identifier.** Code, model
folders, Drive packs, spec docs and status reports all use the ID. Display names are for
the game's UI only. New Drive packs are named `hunter-<id>`; the three packs that still
carry a display name are mapped in the notes column and are not renamed (Drive is
Subarna's to organise).

## Hunters (37)

| ID | Display name | Rank | 3D model | Notes |
|---|---|---|---|---|
| kai | Kai | E–S | kai-e, kai-b, kai-c, kai-d, kai-a, kai-s | the player; model follows his rank |
| sera | Sera Vance | S | sera | API model |
| haru | Haru Kagami | S | haru | API model |
| eira | Eira Solberg | S | eira | |
| ezra | Ezra Vale | S | **none — importing** | verified pack in Drive (hunter-ezra) |
| mirelle | Mirelle Noctis | S | **none — importing** | verified pack in Drive (hunter-mirelle) |
| odette | Odette Lavigne | S | odette | API regen (leg fix, PR #98) |
| aya | Aya Fuyuno | A | aya | |
| yuna | Yuna Mori | A | yuna | |
| rin | Rin Asagiri | A | rin | |
| teo | Teo Marlow | A | teo | the cannon/bazooka man — not Ezra |
| diego | Diego Salcedo | A | diego | |
| silas | Silas Crane | A | silas | API model |
| hollis | Hollis Grange | A | **none — regenerating** | no Drive pack; API regen in the import PR |
| coralie | Coralie Vane | A | coralie | |
| calla | Calla Moreau | A | calla | |
| mina | Narae Seol | B | mina | ⚠ ID ≠ first name; Drive pack is hunter-narae |
| doha | Gunho Pyo | B | doha | ⚠ ID ≠ first name; Drive pack is hunter-gunho |
| ines | Ines Calder | B | ines | older-model path (Resources/Models/Ines) |
| suki | Suki Amano | B | suki | API model |
| lucien | Lucien Varga | B | lucien | Drive pack is hunter-lucien-fixed |
| anselm | Anselm Novak | B | anselm | API model |
| amara | Amara Delacroix | B | amara | |
| nadia | Nadia Haddad | B | nadia | API model |
| juno | Juno Okafor | B | juno | |
| wren | Wren Halloway | B | wren | |
| jax | Jax Rivera | C | jax | API model |
| dex | Dex Nakamura | C | dex | API regen v3 (leg fix, PR #98) |
| tavita | Tavita Leota | C | tavita | spiked club still missing from the model |
| kofi | Kofi Mensah | C | kofi | |
| corvin | Corvin Hale | C | corvin | |
| brigid | Brigid Haverty | C | brigid | |
| lio | Lio Hart | C | lio | |
| toma | Bram Okoro | D | toma | ⚠ ID ≠ display name |
| pip | Pip Lowell | D | pip | API model |
| bao | Bao Wen | D | bao | API model; generated mid-action pose, rig check owed |
| mags | Mags Delaney | D | mags | |

Model state read from `Assets/Ranksurge/Models/Hunters/` and `HunterModels` on 2026-12-14.
A hunter with no model shows their portrait as a flat card in battle — that fallback is
how a missing model presents, and it is a bug, not a design.

## Monsters and bosses

Monster IDs (GameData): `goblin`, `wolf`, `ant` (Hive Soldier), `golem`, `orc`, `demon`,
`wraith`, `drake`. A district boss is the same monster scaled up, with a boss name:

| District | Boss monster ID | Boss name |
|---|---|---|
| old-market | goblin | Goblin Warlord |
| harbor-7 | wolf | Moonfang Alpha |
| subway-9 | ant | Hive Knight |
| skyline | golem | Iron Colossus |
| red-spire | orc | Crimson Warlord |
| rift-core | demon | Rift Sovereign |
| hollow-sun | drake | Eclipse Wyrm |

Meshy API models are filed as `monster-<id>` and `boss-<id>` under `~/workspace/api-models/`
(boss-goblin was not generated; the regular goblin model serves Old Market).

## Not playable

- veyra — story character; portrait/cut-in art only, no hunter ID, no model.
