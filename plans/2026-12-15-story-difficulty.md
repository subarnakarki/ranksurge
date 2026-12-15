# Story difficulty: Normal, Medium and Hard

Version 1.1 · 2026-12-15

History
- 1.1 (2026-12-15): Shipped in PR #112 (merged by Subarna). Review changes in that PR: Medium and Hard
  first clears pay no crystals, with a one-time 900-crystal bonus for sealing each of those tiers (Zara);
  cloud sync scores and describes tier progress; the result panel can drop to one loot row so the unlock
  row never pushes Echo binding into the buttons. Energy cost by tier and an easier-start level curve
  were left for after playtesting.
- 1.0 (2026-12-15): Subarna asked: "Let's work on different difficulties for the sotry now. Once.
  Player clears story once, another difficulties unlocks for medium difficulty and once they do
  that, then hard difficulty is available. Each has.stronger monsters then the last". Then:
  "Placement pr is merged. Start this now", and "have a subagent review for balancing" once it is
  built. One PR, plan first. Reward scaling below is the default; Subarna can change it.

## What the player gets

- **Three tiers of the same story.** Normal is the story as it is today (28 breaches, 7 districts).
- **Medium unlocks** the moment the Eclipse Wyrm (Hollow Sun boss, breach 28) is first cleared on
  Normal. **Hard unlocks** when the Eclipse Wyrm is first cleared on Medium.
- **Each tier is its own run** from Old Market 1-1: its own sealed breaches, districts opening in
  order, and first-clear rewards. Normal progress is untouched.
- **Stronger monsters each tier.** Every breach fights at its Normal level **+10 on Medium** and
  **+20 on Hard**, so Medium's Hollow Sun boss is level 38 and Hard's is level 48 (Normal's is 28).
  Same monsters and line-ups as Normal, so the painted stages and placement all still fit.
- **Rewards scale with the tier (default).** Gold, XP, gear item level and gear growth use the
  tier's higher level. First-clear crystals pay on **Normal only** (review change, Zara 2026-12-15:
  paying the Normal value on all three tiers would have tripled the campaign faucet from the
  approved 18,816 to 56,448 crystals — ~62 ten-pulls — and gutted the summon chase; Medium and Hard
  pay in gold, XP, higher-level gear and Evolve stones instead), and replays still pay no crystals.
  Sealing a whole Medium or Hard tier pays a one-time bonus of 900 crystals
  (`Difficulties.TierCompletionCrystals` — one 10-pull), so the all-tiers total is at most 20,616.
  Boss first clears still add +1 Evolve stone on each tier.
- **Energy is the same** as Normal: first clears are free, replays cost the stage's usual energy.
- **Story scenes play on Normal only**; Medium and Hard go straight to the fight.

## Where you pick the tier

- **Kaelport world map:** a glass bar under the top bar with three segments, Normal, Medium and
  Hard, and a new custom `sys-difficulty` icon (three rising blades). The selected tier glows in its
  colour (Normal teal, Medium gold, Hard red). A locked tier shows a lock; tapping it explains what
  opens it ("Clear Hollow Sun on Normal to unlock Medium").
- The choice is saved, so the map, district pins (sealed count per tier), route maps, breach sheet,
  battle, result panel and auto-repeat all follow it.
- **District route map:** the title reads "Old Market · Medium", breach labels show the tier's
  level, and the breach sheet says the tier next to the enemy level.
- **Unlock moment:** the result panel shows a toast "Medium unlocked: stronger monsters, bigger
  rewards" (or Hard) after the win that opens it.
- **Home "Next breach" button** keeps following Normal until the story is done, then follows the
  selected tier's next uncleared breach.

## How it is built

- `Core/Difficulty.cs`: `enum Difficulty { Normal, Medium, Hard }` and a static `Difficulties` with
  `LevelOffset` (0, 10, 20), `Cleared(s, tier)`, `Unlocked(s, tier)`, `Selected(s)` (falls back to
  Normal if a save names a locked tier), `Select(s, tier)` and display names.
- `PlayerSave`: new `clearedMedium`, `clearedHard` and `tier` ints (old saves load as 0 = Normal);
  sanitized like `cleared`.
- `Breach.Enemies(district, breach, tier)` adds the offset to each monster's level (same seed, same
  line-up). `GameData.BreachLevel` is unchanged; `Difficulties.Level(d, b, tier)` gives the fight
  level.
- `Progression.IsBreachOpen / IsBreachCleared / TeamSetup / FinishBreach / RepeatBreach /
  RunsAffordable` and `Energy.CostFor` take a `Difficulty tier = Normal` argument, so every
  existing caller (and the story, tutorial and missions, which key off Normal) is unchanged.
- `FinishBreach` advances that tier's counter, pays rewards from the tier level (first-clear
  crystals Normal-only; a tier-sealing win above Normal adds the 900-crystal tier bonus), and sets
  `BreachOutcome.tierUnlocked` when the win opens the next tier.
  `districtCleared` (which drives the district ending scene) stays Normal only.
- UI: `WorldMapScreen` (tier bar, pins), `MapScreen` (title, nodes, `BreachSheet`, repeat),
  `BattleScreen`, `ResultPanel`, `RepeatResult` and `HomeScreen` pass the selected tier.
- Tests in `DifficultyTests`: unlock order, independent progress per tier, enemy levels per tier, rewards
  (no crystals above Normal, gold and XP from tier level, tier bonus on sealing), tier unlock flag,
  locked tier refused, old save loads as Normal.
- After the build, a reviewer subagent checks the balance (Subarna's ask) before merge.

## Not in this version

- Tier-specific achievements, new monsters per tier and Echo binding at the tier's level.
