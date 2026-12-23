# Story pacing, Ladder and Expedition rewards, Surge Sigils

Version 1.1, 2026-12-23. 1.1: what Surge Sigils buy. The owner agreed the targets below. Nothing is built yet, and no setting has been tested.
Evidence: findings 1 to 3 of the [balance review](2026-12-23-balance-review.md).

## Targets

A free player: two sessions a day, wears gear, trains, summons with what the game gives.

| Difficulty | Finished today (simulated) | Target | Should need |
|---|---|---|---|
| Normal | day 2 | about day 7 | learning the game; a few boss losses |
| Medium | day 4 | about day 16 | gear and trained hunters |
| Hard | day 6 | about day 30 | stars, skill upgrades and the right team |

Boss stages: won on the first try about 7 times in 10 (10 in 10 today).

## Work

1. **Pacing.** Start each difficulty where the last one ended (enemy level offsets near +28 and +56 instead of +10 and +20,
   `Core/Difficulty.cs`), and weaken gear stats, because higher enemy levels alone still finished on day 6. Tune with
   `agent-tools/balance-sim`; do not ship until the simulated days are near the targets.
2. **Ladder.** Rivals already scale with the team, so difficulty stays. Add a small weekly reward for the rank reached,
   Bronze to Surge (`Core/Ladder.cs`).
3. **Expeditions.** Rewards stop growing after Normal, because `Expeditions.Level` counts Normal clears only. Let Medium and
   Hard clears raise them.
4. **Surge Sigils.** Today nothing after the tutorial spends them (`Core/Save.cs:391`), and the story never ties them to Kai.
   - Each sigil gives one owned hunter, Kai included, a permanent +1% attack or +1% health, whichever the player picks.
   - At most 5 sigils on one hunter.
   - Two free refunds for each player in total. A refund returns every sigil on one hunter. There are no more after the second.
   - The tutorial's first Kai rank-up stays as it is. Sigils players already hold are kept.
   - Check the 5-sigil limit in the simulator with item 1. The save gains new fields, so old saves must load unchanged.
5. **After launch:** an endless tower that opens after Normal, with a one-time reward per floor.

## Rules

- Players keep every stage they have cleared. Weaker gear changes existing accounts, so the release note says so.
- Check crystal income after items 2 to 4 with the simulator: more rewards must not undo the pacing.
