# Difficulty: a steady climb, bosses as the peak, and better help after a loss

**Version 1.3** (2026-12-29): PR 2 fixed after its review.
**Version 1.2** (2026-12-29): PR 2 is built.
**Version 1.1** (2026-12-29): PR 1 is built. The pace is faster than first planned, chosen by Subarna from measured options.
**Version 1.0** (2026-12-29): plan only, asked for by Subarna after the game review.

**Goal.** No sudden wall in Chapter 4, a boss that is the hardest fight of its chapter, and a defeat screen that shows the upgrades
players miss. The pace becomes about day 4 / 9 / 14 for a
busy player who spends well (it was 7 / 16 / 30; Subarna was quoted 4 / 10 / 17 before the final tuning; see PR 1).

## What is wrong today

Measured with `agent-tools/balance-sim` on `main` at `7941a664`: 14 simulated free players of each kind, 36 days, 8 story fights a session.
**Spender** buys every useful upgrade. **Basic** only trains and auto-equips. The simulator retries more than a person would, so
its tries are a warning, not a forecast.

| | Spender | Basic |
|---|---|---|
| Chapters 1 to 3 | day 1, every fight won first time | day 1, a few losses at the end |
| First fight of Chapter 4 | 0% first-try wins, 7.1 tries | 0% first-try wins, 14.5 tries |
| Iron Colossus, the boss of Chapter 4 | 100% first-try wins | 100% first-try wins |
| Finishes Normal / Medium / Hard | day 6 / day 14 / 12 of 14 players | day 11 / 9 of 14 players / nobody |

**Why.** `Breach.Strength` is printed by `balance-sim calibrate`. Two of its settings cause both problems:

- Chapter 4 is the first chapter it tunes. Strength goes from 3.82 at 3-3 to 7.26 at 4-1.
- It aims for the third fight to be won 36% of the time and the boss 68%, so bosses are easier on purpose.

## What was tried

Five settings of the tool and two hand-smoothed tables, on scratch copies. The repository is unchanged.

| Change | Result |
|---|---|
| Tune from Chapter 2 or 3 instead | Worse on paper: strength jumps to about 11 at 2-1 or 8 at 3-1. The wall only moves earlier. Not played through |
| Climb evenly to Chapter 5, bosses hardest | Chapter 4 is smooth. A wall appears at 5-1: 9 tries, 28 for Basic |
| Climb evenly to Chapter 6 | The same wall, now at 6-1: 17 tries, 45 for Basic |
| **Climb evenly, then smooth Chapters 2 to 5 by hand** | **Best. No wall at 4-1 or 5-1, and the pace holds** |

The best one, table G:

| | Today | Table G |
|---|---|---|
| 4-1, average tries (Spender / Basic) | 7.1 / 14.5 | 1.0 / 1.4 |
| 5-1, average tries | 8.1 / 25.6 | 1.9 / 7.3 |
| 4-4 boss, first-try wins | 100% / 100% | 29% / 43% |
| Spender finishes Normal / Medium / Hard | day 6 / 14 / 12 of 14 players | day 6 / 13 / 13 of 14 players |
| Basic finishes Normal / Medium / Hard | day 11 / 9 of 14 / 0 | day 11 / 11 of 14 / 1 |
| Spender's losses in 36 days | 290 | 261 |

**Not good enough yet:** table G's bosses are too hard. The Crimson Warlord takes 9 tries, 28 for Basic. And no table helps
Basic finish Hard: that player is short of upgrades, which is what PR 2 is for. With 14 players, small differences are noise.

## PR 1: the climb and the boss peak (built)

**Two goals could not both be met.** Losses are what slow a player down. If bosses are won first time 5 times in 10 and the other
fights more often, a player with 16 story fights a day finishes Normal by day 3 or 4, not 7. Subarna was shown three measured
options and chose the middle one: bosses about 4 in 10 on Normal for a busy player, about 7 in 10 for one who plays half as much.

What changed:

1. `calibrate` now aims for how often a player wins each fight **the first time they reach it**: 52, 47, 42 and then 37% for the boss.
   It used to aim for a day, with the boss easiest.
2. Chapters 2 and 3 climb evenly to Chapter 4. Their bosses get the strength of two fights earlier: at full strength, the Chapter 3
   boss took Basic 9 tries.
3. The new table and suggested Power are in `Breach.cs`. Nothing was edited by hand.
4. A test: no Normal fight is more than 1.5 times as strong as the last ordinary fight before it.

Measured with 60 players of each kind over 36 days, before and after:

| | Before | After |
|---|---|---|
| 4-1, average tries (Spender / Basic) | 7.4 / 19.2 | 1.9 / 5.0 |
| 5-1, average tries | 8.4 / 27.2 | 1.9 / 5.5 |
| Hardest Normal fight, average tries | 12.9 / 27.2 | 3.7 / 10.1 |
| Normal bosses from Chapter 4, first-try wins | 78% / 84% | 41% / 29% |
| Other Normal fights from Chapter 4, first-try wins | 19% / 12% | 50% / 33% |
| Spender finishes Normal / Medium / Hard | day 7 / 15 / 29 | day 4 / 9 / 14 |
| Spender with half the fights | day 7 / 16 / 27 | day 5 / 9 / 16 |
| Basic finishes Medium, Hard (of 60) | 29, 1 | 60, 37 |
| Losses in 36 days | 327 / 429 | 130 / 346 |
| Crystals earned in 36 days, first clears | 20,511 / 19,266 | 20,616 / 20,271 |

Days are for the players who finished. Crystals arrive sooner, but the total is about the same. The boss is the hardest fight of
its chapter on average, not in every single chapter.

## PR 2: help after a loss (built)

The defeat page suggested a shield, a healer, a type, better gear or one level of training. It never mentioned two of the
strongest upgrades.

1. Two new suggestions: **Enhance** a worn piece and **Upgrade** a skill, with a skill book when there is one. Picking one and
   tapping the main button pays for it and starts the fight again, as training already did.
2. Free changes come first. Then the upgrades the player can pay for now, the most added Power first.
3. One suggestion can buy several levels, up to a quarter of the player's gold, or a single level that costs more. The row says exactly what it buys and costs.
4. Never a win rate or odds (Subarna, 2026-12-24).
5. A paid suggestion is never picked in advance, so the main button spends nothing the player did not choose.
6. No skill the current oath forbids is suggested. Speed and crit gear counts, at the worth auto-equip gives it.

**Changed from the first plan.** The page before a fight does not get the paid suggestions: its button acts at once without
asking, so it offers only free changes. And ranking by Power *per gold* was tried first and dropped: it kept suggesting tiny
cheap upgrades and left most of the gold unused.

Measured with 60 players who buy upgrades only when the defeat page suggests one (they choose team, gear and stat points as Basic does), 36 days, on PR 1's table:

| | Training only | With the new suggestions |
|---|---|---|
| Finishes Hard | 46 of 60 | 60 of 60 |
| Finishes Normal / Medium / Hard | day 6 / 18 / 29 | day 5 / 12 / 19 |
| Losses | 340 | 211 |

Both columns buy several levels at once. The old page bought one level at a time, and did a little worse still.

## Order and risk

PR 1, then PR 2. Each gets a review by a different agent, and CoreTests, GameCheck and UgsCheck with 0 errors, before merging.

- **Existing accounts** keep every clear. Early fights they have not cleared get easier and bosses harder, so the release note says so.
- **Rewards do not change**, so crystal income should hold. The `journey` run checks it.

## Later, each with its own plan

- **A signature move for each boss.** It changes how hard bosses are, so `calibrate` runs again after it.
- **Stronger Goblin and Wolf Echoes**, the two weakest of 56 units tested at the same level.
- **Weak hunters** (Pip, Rowan, Mags, Bao, Dex), and Vitality, still Kai's best stat.
- **Test-player events sent off the phone**, with the privacy policy.

## Answered by Subarna, 2026-12-29

Bosses as the hardest fights: yes, at about 5 in 10. When that turned out not to fit the 7 / 16 / 30 pace: the middle option above.
