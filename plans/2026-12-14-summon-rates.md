# Summoning Rift rates and pity: mainstream gacha norms

**Version 1.2** · history:

- 1.2 (2026-12-14): merged to main on Subarna's go (PR 94, merge fac5ecc). PR 93 takes a small merge of `Recruit.cs` before it can merge.
- 1.1 (2026-12-14): built in PR 94. 10,000-pull simulation (seed 20261214): base draw S 1.11%, A 5.15%; with pity S 1.81% (78 forced), all within tolerance.
- 1.0 (2026-12-14): first version, from Subarna's brief to bring the Summoning Rift rates and the S-rank pity in line with mainstream gacha games. One PR, merged only on Subarna's explicit go.

## Goal

Lower the S and A rates and lengthen the S-rank pity so S hunters feel rare, while keeping the odds published on the Summoning Rift screen exactly true. Nobody's pity progress is lost or reset.

## The change

| Rank | Old | New |
|---|---|---|
| S | 1.5% | **1.0%** |
| A | 7% | **5.0%** |
| B | 21.5% | **20.0%** |
| C | 40% | **40.0%** |
| D | 30% | **34.0%** |
| S-rank pity | 50 calls | **80 calls** |

The new rates sum to exactly 100%. For reference, Genshin and Honkai: Star Rail run 0.6% with pity at 90, and Arknights runs 2% with pity at about 99, so 1.0% with pity at 80 sits in the middle.

The brief read the old pity as 48 calls. The code's threshold is 50; the screen counts down ("guaranteed within N calls") from the player's current pity, so a save two calls in shows 48.

## Design

1. **One source of truth.** `Ranksurge.Core.Recruit` holds the odds table (`Odds`) and the pity threshold (`SRankGuarantee`). The roll, the pity check, the Summoning Rift screen's odds line, its pity countdown and bar, and the summon coach card all read these two values. The screen already reads them, so no screen hard-codes a number; the odds line changes to one decimal place so it reads 1.0%, 5.0%, 20.0%, 40.0%, 34.0%, matching the table.
2. **Pity carries over unchanged.** The save stores pity as calls since the last S (`PlayerSave.pity`), not as a share of the threshold, so a player at 30 calls stays at 30 and now sees 50 calls to go (30/80) instead of 20 (30/50). No migration and no save version change. Every existing pity value is below 50 and so below 80, so nobody gets an S out of the change itself.
3. **Unchanged.** Duplicates and star-ups, shard conversion, costs (100 single, 900 for ten), the pools, and the first-run guide's free pull guarantee (`tutorialSummonGuaranteed` in PR 93, a separate flag that sets a minimum rank for that one pull and is not a rate) all stay as they are. The S-rank ticket from the Day 7 login reward is not a pull and is unaffected.
4. **The old TypeScript slice** (`packages/battle`) is a frozen prototype the game no longer runs. It keeps its old numbers; the Unity rules are the source of truth.

## Effective rate with pity

With a 1.0% base S rate and a hard pity at 80, the expected calls per S are (1 − 0.99^80) / 0.01 ≈ 55.3, so the effective S rate including pity is about 1.81%. The tolerance checks apply to the base-rate draw (no pity), which must match 1.0% and 5.0%. The rate with pity is reported separately and checked against the 1.81% expectation.

## Tests

- The odds sum to exactly 100 and match the table.
- Pity: a run with no natural S always gets an S on the 80th call, never later, and the counter resets.
- A save at pity 30 keeps 30 through save, load and migrate, and shows 50 calls to go.
- 10,000-pull simulation: base draw S and A rates within ±0.3 and ±0.65 percentage points of 1.0% and 5.0% (about three standard deviations); the rate with pity within ±0.4 points of 1.81%. The output goes in the PR description.

## Out of scope

No change to costs, pools, duplicate or shard rules, the tutorial guarantee, or any other currency.
