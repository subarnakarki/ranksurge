# The 13 new hunters join the game

**Version 1.0** · history:

- 1.0 (2026-12-20): first version, from Subarna's ask to "start importing them into the game and make sure to add a lot of special effects for S ranks and a few for the A ranks", after the 13 Meshy models were built, lightened and rigged (task thread "Plan new hunter types").

## What Subarna asked for

- The 13 hunters of [radiant-umbral-hunters.md](hunters/radiant-umbral-hunters.md) and [noelle.md](hunters/noelle.md) join the game: Liv, Estelle, Nikolai, Oren, Tamsin (Radiant), Isolde, Anton, Jola, Malik, Rowan (Umbral), Brix, Kiri (Storm) and Noelle (Frost). That brings the roster to 50.
- Lots of special effects for the S ranks (Liv, Isolde), a few for the A ranks (Estelle, Anton, Brix, Noelle).
- He asked whether all of them already have ability icons. Answer: the five Radiant hunters' 15 abilities were painted in the icon revamp (sheet 10). The other 24 abilities had none.

## PRs

| PR | What | Depends on |
|---|---|---|
| 1 | Data, kits, battle rules, portraits, round framing, recruit pools, stand-in icons for 24 abilities, icon sheets 11 and 12 | nothing |
| 2 | Battle effects: signature effects for the S and A ranks, plus effects for every new effect key | PR 1 |
| 3 | 3D models, battle clips, weapon props, in-engine captures | PR 1, the clips spend, Blender 4.2 |

Until PR 3 lands, the new hunters fight as their painted cards, like every hunter before its model.

## PR 1: joining

- **Kits** follow the specs. New Unity-side kit extras on `SkillDef` and `StatusApply`, each used only by these hunters:
  - `hits`: Tamsin's Burst Mode strikes three times.
  - `allyMeter`, `selfMeter`: Nikolai's Open the Sack fills the team's turn meters 15%, Brix's Christmas Eve Express fills his own 30%.
  - `markedBonus`: Jola's Nine Lives Rend deals 50% more to a Marked target.
  - `chainChance`, `chainShare`: Brix's Runner Slash has a 25% chance to arc 40% of the hit to a second enemy.
  - `StatusApply.ifMarked`: Anton's Coal and Iron stuns only a Marked target.
  - `StatusApply.bossChance`: Kiri's Kite Cyclone always stuns, bosses 50%.
  - `StatusApply.oneFoe`: Oren's Harbor Beacon shields the team and Blinds the chosen enemy.
- **Two renames** forced by the content tests:
  - Anton's Skill "Naughty List" becomes **Naughty Mark**, because Noelle's Skill already has that name and abilities share icons by name.
  - Malik's title "Shadow Collector" becomes **Dusk Collector**, because "shadow" is a banned borrowed term in names.
- **Portraits:** each hunter's `<id>-portrait.jpg` from Drive becomes `<id>-cutin.png` (721 x 956, 3:4, the whole figure kept, like Kai's rank portraits). Eyes and chin measured on each portrait, in `Art.cs` and `tools/art/framing.json`.
- **Recruit pools:** S liv, isolde; A estelle, anton, brix, noelle; B nikolai, jola, kiri; C oren, malik; D tamsin, rowan.
- **Icons:** 24 procedural stand-ins (`tools/icons/make_icons.py`) until Subarna paints sheets 11 and 12 ([icon-sheets.md](art/icon-sheets.md)). Sheet 12 has 8 tiles; tiles 9 to 16 are left empty.
- **Tests:** roster count 50, kits complete, recruitable and typed, unique skill names, and one test per kit extra.

## PR 2: effects

- **S ranks (lots):** Liv and Isolde get a signature effect on all three abilities, a larger, longer ultimate with a screen tint, and a standing aura while they are on the field (candle motes and a halo glow for Liv, drifting indigo threads for Isolde).
- **A ranks (a few):** Estelle, Anton, Brix and Noelle get a signature ultimate effect and a small aura flare when they use their ultimate.
- B, C and D hunters use effects built for their keys from the shared kit (flash, umbral mark, gift sack, lens beam, nine lives), without signatures or auras.

## PR 3: models

Pipeline as in [2026-12-19-meshy-models-new-art.md](2026-12-19-meshy-models-new-art.md), with the Meshy remesh standing in for the Blender decimation:

- Source models: Meshy multi-image from each hunter's front, side and back cuts, lightened by Meshy remesh to 30,000 triangles and rigged at 1.75 m (24-bone skeleton). Weapons: separate Meshy multi-image models from the weapon sheet's front and side, lightened to 8,000 triangles. Files in the project folder `ranksurge-meshy/<id>/meshy/`.
- Battle clips: the standard 13-action library per hunter, about 39 Meshy credits each (507 for all 13), on Subarna's yes.
- Merge with `tools/models/merge_hunter.py` on Blender 4.2, props fitted with `tools/models/fit_prop.py`, then the usual gate: stretch check, `HunterModelTests`, in-engine captures, Subarna's device verdict.
