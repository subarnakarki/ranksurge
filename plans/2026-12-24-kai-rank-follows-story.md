# Kai's rank follows the story

**Version 1.0** (2026-12-24): first version.

Owner's instruction (2026-12-24): "I want to make sure that his level ups in the game match the story. So update the
level ups in the game. So that it matches the dialogue and how the stories are written, because currently he goes from
E rank to the next rank after the first battle."

## The problem

Kai had two ranks. His card and badge waited for the boss (`GameData.KaiPortraitRank`), but his licence rank came from
his level (`GameData.RankOf`): D at level 10, C at 20 and so on. The tutorial lifts him from level 1 to 10 right after
Old Market 1, so the game announced D rank, and swapped his 3D model and blade, three fights before the Goblin Warlord.

## The rule

Kai has one rank, and only bosses beaten for the first time on Normal raise it. Level never does.

| Rank | Boss that must fall |
|---|---|
| E | none (start) |
| D | Goblin Warlord, Old Market |
| C | Moonfang Alpha, Harbor 7 |
| B | Hive Knight, Subway Line 9 |
| A | Iron Colossus, Skyline Towers |
| A | Crimson Warlord and Rift Sovereign keep him at A |
| S | Eclipse Wyrm, Hollow Sun |

This is the table in the [Kai rank plan](2026-12-19-kai-boss-inherited-ranks.md), and the same bosses that teach him
his inherited moves (`KaiKit`).

## Work

1. `GameData.KaiRank(cleared)` replaces both `RankOf(level)` and `KaiPortraitRank(level, cleared)`. Everything reads it:
   card, badge, 3D model, blade, star layers, team screen, home panel, energy cap (+2 a rank).
2. The "Rank up: E → D" row on the result screen now shows on the boss's first clear, just before the ending scene.
   Repeat runs can never rank him up, so their rank-up row goes.
3. The tutorial step after Old Market 1 stays, with the same Sigil, gold and level 1 to 10 boost, because the stage
   strengths of 2026-12-23 were tuned with it. It is now called a level up, and Kai says he is still E rank until the
   boss falls.
4. The home panel showed other hunters a rank worked out from their level. It now shows their real rank.

Unchanged: the save format, the tutorial's saved step and reward names, and the `first_rankup` analytics event.

## Existing players

Nothing is lost. Kai's rank is worked out again from the bosses beaten, so someone who levelled ahead of the story sees a
lower rank until they beat the boss, and someone who beat bosses at a low level sees a higher one. The energy cap moves
by 2 per rank, 10 at most.

## Not in this change

- The early-A portrait and model for chapters 5 and 6 (agreed 2026-12-24). The one A look still shows the Crimson
  Warlord's sash and the Rift Sovereign's violet light early.
- The new cutscene scripts.
