# Review fixes — Core rules (2026-12-15)

From the full game review Subarna asked for on 2026-12-15 (reports:
`game-review-numbers.md`, `game-review-polish.md`). This PR fixes the four Core-side
findings. Game-side findings (cutscene bosses, Ines Victory, monster attack sync,
breach-sheet tier-bonus note) go in a follow-up PR.

## 1. Surge Sigils were unobtainable — rank-ups blocked

`Progression.KaiRankUpCost` charges 1+2+3+4+5 = **15 sigils** across E→S, but the only
grant in the game was the tutorial's one-time +1 (which exactly pays the scripted E→D).
No shop, mission, drop or reward granted more, so Kai could never rank past D.

**Fix:** a district boss **first clear on Medium or Hard pays +1 Surge Sigil**
(`FinishBreach`, alongside the Evolve-stone block; surfaced as `BreachOutcome.sigils`
and a result-panel row). 7 districts × 2 tiers = 14, plus the tutorial's 1 = exactly
the 15 the full rank path costs. Sigils become the tiers' unique chase reward (they
pay no per-stage crystals after PR #112), and each rank-up still also needs its gold.

## 2. Ladder loss penalties were inverted

`Ladder` rivals paid win 10/20/32 (Easy/Even/Hard) but charged loss 12/8/4 — losing
hurt least exactly where winning paid most, so Hard strictly dominated and Easy was a
trap (−1 EV per fight at a 50% win rate). **Fix:** loss points mirror the win ladder:
**4/8/12**. EV at 50% becomes +3/+6/+10 — reward still rises with the risk taken.

## 3. Training discarded banked XP

`Progression.Train` bought a level with gold and set `xp = 0`, silently deleting XP
the unit had already earned toward that level. **Fix:** banked XP carries over the
purchased level (hunters and Echoes). The next `GainXp` settles it normally.

## 4. Salvage refunded ~91% of enhance spend at +10

`Gear.SalvageValue`'s enhance term used the *last* step's cost × level × 0.5, which
grows quadratically and approaches the full amount ever spent (91% at +10, worse
beyond) — salvaging was nearly free enhancement. **Fix:** the term is **50% of the
total enhance spend** (the sum of every step's `EnhanceCost`), the rate the 0.5
factor always implied.

## Tests

New `ReviewFixTests.cs`: sigil grants (Medium/Hard boss first clears only, not
Normal, not replays; tutorial 1 + 14 tier sigils = the 15 the rank path costs),
Ladder loss ladder 4/8/12 with rising win ladder intact, Train keeps banked XP,
salvage equals base + 50% of total enhance spend.
