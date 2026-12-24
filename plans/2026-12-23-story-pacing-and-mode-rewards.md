# Story pacing, Ladder and Expedition rewards, Surge Sigils

Version 2.0, 2026-12-23. 2.0: built, with the measured result below. 1.1: what Surge Sigils buy. The owner agreed the targets.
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

## What was built, and what it measured

Item 1 changed on the way: raising enemy levels alone still ended on day 6, because gold, XP and gear rose with them. So:

- Enemies start each difficulty where the last one ended (+28 and +56 levels). Rewards keep the old +10 and +20.
- Each of the 84 stages has its own strength (`Breach.Strength`), found by simulating players and asking what they can beat on
  the day the stage should fall. **Gear stats were left alone**: weaker gear would have hurt every account.
- Levels need more XP and gold the higher they are. First stages of a district have a third enemy, except the very first fight.
- The breach sheet shows a suggested team Power beside the player's own.

| Simulated free player | Normal | Medium | Hard | First-try boss wins |
|---|---|---|---|---|
| Plays 8 story fights a session, spends well (14 accounts, 36 days) | day 7 | day 14 | day 30, 12 of 14 finished | about 6 or 7 in 10 |

The third stage of a district is the wall: about 5 to 10 tries in the simulator, which keeps retrying instead of growing first.
A player who never wears gear does not finish Normal in 36 days. A real player is not a simulator: watch the first testers.

- **Ladder**, checked on saves from Normal 2 to the end of Hard: Easy won 85 to 99%, Even 66 to 85%, Hard 28 to 48%. Rivals
  now share the team's speed and critical chance and carry a larger share against higher teams. Weekly reward: 30, 60, 100, 150 or
  200 crystals for Bronze to Surge, paid when the week ends if at least one fight was fought.
- **Kai's points** (second pass): Strength 6 attack, Vitality 20 health and 1 defence, Agility 0.55 speed and 0.25% critical. At
  the end of Medium the gap between the best and worst pick fell from 31 enemy levels to 15, out of about 128.
- **Expeditions** and shard shop crates follow the best level cleared on any difficulty.

**For the release note:** existing accounts keep every clear but meet stronger enemies in stages they have not cleared, Kai's
Vitality is weaker, and each player can take Kai's points back once for free.
