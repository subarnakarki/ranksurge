# Economy simulator plan

**Status: to do (not started).** Nothing here is built yet. Subarna asked for this plan as a to-do item on 2026-12-13.

**Version 1.0** · history:

- 1.0 (2026-12-13): first version. Subarna asked how long the story takes to finish; the honest answer needs this simulator, so Subarna asked for its plan as a to-do. Plan only.

## Why

Two questions can't be answered from the game's data alone today:

1. **How long does the story take?** The story is 28 battles: 7 districts (Old Market, Harbor 7, Subway Line 9, Skyline Towers, Red Spire, Rift Core, Hollow Sun) with 4 breaches each, ending at the Eclipse Wyrm in Hollow Sun (breach level 28). First clears are free, so energy never blocks the story directly. What blocks it is power: the later districts need stronger hunters, and getting stronger means replays (energy), expeditions, summons and upgrades. So "how long" really means "how many days until a typical player's team can win each district", and that depends on the whole economy.
2. **Are the numbers in the [balance and monetization plan](2026-12-12-balance-and-monetization.md) right?** Energy, refills, expeditions, Ladder tickets and crystal income were built with starting numbers (PRs #73 and #74). That plan says every number goes through a simulator before release, and the [improvement plan](2026-12-12-improvement-plan.md) has it as its top item.

## What it is

A program that plays the game as a typical player would, day by day, for 30 days (or any length), using the game's real rules code, and writes down everything that player earns, spends and reaches.

It lives in the Core code (`unity/Assets/Ranksurge/Scripts/Core/`), which has no Unity dependency, so it runs with plain `dotnet` in CI, like the rules tests, with no Unity license. It calls the same code the game uses (`Battle`, `Breach.Rewards`, `Energy`, `Expeditions`, `Missions`, `LoginRewards`, `Ladder`, `Recruit`, gear and upgrades), so a reward change in the game shows up in the simulator without copying numbers.

Battles are already fully decided by their setup and seed, so the simulator plays real Auto battles rather than guessing from power numbers.

## What it simulates

Each simulated day:

1. **Login:** claims the login calendar reward and the daily mission chest (free refill on day 7 and from the chest, as built).
2. **Sessions:** a set number of play sessions a day (profile setting, default 2). In each session the player:
   - **Pushes the story:** tries the next uncleared breach. A breach counts as winnable when the team wins at least 70% of 20 seeded Auto battles against it (threshold is a setting). A first clear is free and pays three times the base crystals.
   - **Farms when stuck:** if the next breach isn't winnable, spends energy on replays of the highest breach the team clears reliably, by Repeat on Auto, for gold, XP, gear, stones and cores. Replays pay no crystals, as built.
   - **Runs the Ladder:** uses the 5 free tickets (and extra tickets only in a spending profile).
   - **Sends expeditions:** once breach 4 is cleared, keeps the 3 slots busy with benched hunters, picking trip lengths that fit the time to the next session.
3. **Spending:** follows a simple, written-down policy: spend crystals on ten-pulls when it has 900; spend stat points, enhance and equip gear with the existing Auto-equip best, use Evolve stones, skill books and Echo cores on the team first. Refills only in a spending profile.
4. **Energy:** counts one point every 6 minutes up to the cap (100, +2 per Kai rank) between sessions, exactly as the phone does.
5. **Daily quest and missions:** completed when their conditions are met by the day's play, as in the game.

### Player profiles

| Profile | Sessions a day | Spends crystals on | Refills | Monthly pass |
|---|---|---|---|---|
| **Free, regular (main)** | 2 | Ten-pulls only | Free ones only | Off |
| Free, keen | 4 | Ten-pulls, extra Ladder tickets | Free ones plus the 50-crystal refill | Off |
| Light spender | 2 | As keen | Up to 2 a day | On (rules exist, switched off in the game) |

The free, regular player is the one every target is set against. The other two show how much paying or playing more speeds things up.

## What it reports

For each profile, one run, seeded so the same code gives the same report:

**Daily ledger (one row per day):** crystals in and out, gold, XP, Evolve stones, skill books, Ember/Frost/Storm cores, Echo shards, hunter shards, energy earned and spent, refills used, battles fought, ten-pulls made, Kai level, team power, furthest breach cleared.

**Summary:**

- **Days to each district** (the day its first breach is cleared) and **days to finish the story** (the Eclipse Wyrm cleared), which is the answer to "how long does it take".
- **Minutes of battle** to finish the story: each battle's events are turned into on-screen seconds at 2× using a pacing model ported from the old client's `pacing.ts` (Auto aims for 10 to 25 seconds a battle at 2×), plus cutscene lengths from `Story.cs`. Gives a "hours of play" figure next to "days".
- **Walls:** each breach where the player had to farm for more than a day before winning, with how long.
- **Ten-pulls per week** for a free player, and crystals per day by source (login, missions, daily quest, Ladder, first clears).
- **Material balance:** whether stones, books and cores run out or pile up, so an upgrade that's never affordable (or always affordable) shows.

Output: a Markdown summary and a CSV ledger, both kept as a CI artifact on every run, and the summary printed in the CI log.

## How it hooks into CI

- **Where:** a new console project, `unity/ci/EconomySim/EconomySim.csproj`, that compiles the Core folder (the same way `CoreTests` does) and runs the simulation. Run by hand with `dotnet run --project unity/ci/EconomySim -- --days 30 --profile free-regular`.
- **Which job:** a new step in the existing "C# rules tests and game compile check" job in `.github/workflows/unity.yml`, which already runs on PRs without a Unity license. It runs all three profiles and uploads the report as an artifact.
- **Guardrails:** a few tests in `CoreTests` run a shorter simulation and check the main numbers stay inside agreed bands, for example "a free, regular player finishes the story in X to Y days" and "gets A to B ten-pulls a week". The bands are set from the first real report together with Subarna's targets (questions below), not guessed now. A reward change that moves a number out of its band fails the PR, so the economy can't break quietly.
- **Time budget:** under about 60 seconds in CI. 30 days × 3 profiles with 20 seeded checks per new breach is a few thousand Auto battles, which the rules code runs well inside that. If it grows, the guardrail tests use fewer seeds and the full report runs only on main.
- **Builds:** the simulator is Core code and a CI project, so it never starts an APK build by itself.

## Settings to try (what-ifs)

Command-line options override the game's numbers for one run without changing the game, so a balance idea can be tried before anyone touches the code: energy regen and cap, replay cost, first-clear crystal multiplier, refill prices, expedition yields, the winnable threshold, sessions a day. The report lists every override at the top so a what-if is never mistaken for the real numbers.

## Order of work

1. **Engine and the free, regular player (M):** day loop, the play policy, seeded winnable checks, the ledger, the summary with days to each district and to the end of the story. First real answer to "how long does the story take".
2. **CI step and guardrails (S):** the console project in the C# job, the artifact, and guardrail tests once Subarna has picked targets.
3. **Other profiles, pacing minutes and what-ifs (S):** keen and spender profiles, battle minutes and cutscenes, command-line overrides.
4. **Tune (M, separate):** use the report to adjust energy, refills, expedition yields and crystal income, each change as its own decision here and in the balance plan.

Effort in all: about M, three PRs for steps 1 to 3. Tuning is its own work after that.

## Known limits

- It plays by a fixed policy, not like a real person. It shows whether the numbers work for a sensible player; playtests and analytics show what real players do.
- Summons are seeded, so one run has one luck line. The summary also gives the spread over 10 seeds for days to finish the story.
- Energy is counted on the phone today; when it moves to the server (backend plan) the rules stay the same, so the simulator doesn't change.

## Questions for Subarna (when this is picked up)

1. How many days should a free, regular player take to finish the Season 1 story?
2. How many free ten-pulls a week feels right?
3. Are the three player profiles right, and is two sessions a day the right picture of a regular player?
4. Should the guardrails block a PR, or only warn, while the numbers are still being tuned?
