# Difficulty: a steady climb, bosses as the peak, and better help after a loss

**Version 1.0** (2026-12-29): plan only, asked for by Subarna after the game review. Nothing is built.

**Goal.** No sudden wall in Chapter 4, a boss that is the hardest fight of its chapter, and a defeat screen that shows the upgrades
players miss. The agreed pace stays: Normal by about day 7, Medium 16, Hard 30.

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

## PR 1: the climb and the boss peak

1. In `agent-tools/balance-sim/Calibrate.cs`: a ramp for Chapters 2 to 5 of Normal that rises within each chapter as well as between them, so the
   tool prints the whole table and nobody edits it by hand. Start from table G's values:

   | Normal | Fight 1 | Fight 2 | Fight 3 | Boss |
   |---|---|---|---|---|
   | Chapter 1 | 1.00 | 1.00 | 1.00 | 1.00 |
   | Chapter 2 | 1.50 | 1.60 | 1.70 | 1.70 |
   | Chapter 3 | 2.20 | 2.40 | 2.60 | 2.60 |
   | Chapter 4 | 3.30 | 3.60 | 3.90 | 3.80, lower to test |
   | Chapter 5 | 4.80 | 5.20 | 5.60 | 5.10, lower to test |

2. Win targets for the tuned chapters: about 0.8, 0.7, 0.6 and then **0.5 for the boss** (today 0.6, 0.48, 0.36, 0.68).
3. Run `calibrate` with 24 players, then `journey` with at least 40 of each kind, and put the new table and suggested Power in `Breach.cs`.
4. A new test in `BalanceTests.cs`: no fight's strength is more than 1.5 times the fight before it within Normal, except bosses.

**Done when**, in the simulator: no Normal fight averages more than 5 tries for Spender or 12 for Basic; in Chapters 4 to 7 the
boss's first-try rate is the lowest of its chapter, between 35 and 55%; Spender finishes Normal, Medium and Hard near day 7, 16 and 30.

## PR 2: help after a loss

`TeamAdvice` suggests a shield, a healer, a type, better gear or training. It never mentions two of the strongest upgrades.

1. Two new suggestions: **Enhance** (the worn piece that gains most for its gold) and **Skill** (a skill book first, then gold). Only
   when the player can afford it, and it can be done from the button, as Train is today.
2. Order after a loss: free fixes first (swap, gear), then whichever paid upgrade adds most Power for its gold.
3. The same suggestions on the page before a fight when the team is under the suggested Power.
4. Never a win rate or odds (Subarna, 2026-12-24).
5. Tests in `TeamAdviceTests.cs`: each suggestion appears when it applies, never when it is unaffordable or at its limit, and tapping it
   changes the save once.
6. A third simulated player who only does what the defeat screen says. **Done when** that player finishes Hard within 36 days at least
   half the time.

## Order and risk

PR 1, then PR 2. Each gets a review by a different agent, and CoreTests, GameCheck and UgsCheck with 0 errors, before merging.

- **Existing accounts** keep every clear. Early fights they have not cleared get easier and bosses harder, so the release note says so.
- **Rewards do not change**, so crystal income should hold. The `journey` run checks it.

## Later, each with its own plan

- **A signature move for each boss.** It changes how hard bosses are, so `calibrate` runs again after it.
- **Stronger Goblin and Wolf Echoes**, the two weakest of 56 units tested at the same level.
- **Weak hunters** (Pip, Rowan, Mags, Bao, Dex), and Vitality, still Kai's best stat.
- **Test-player events sent off the phone**, with the privacy policy.

## Question for Subarna

On 2026-12-23 you agreed that bosses should be won on the first try about 7 times in 10. Making bosses the peak means about **5 in 10**. Is
that right? A loss costs no energy the first time through.
