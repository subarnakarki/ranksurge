# Ranksurge first 10 minutes: guided tutorial flow

**Version 1.3** · history:

- 1.3 (2026-12-14): merged to main on Subarna's go (PR 93, merge 68c680f). The final CI capture finished the guide in 2:56 with all nine events in order.
- 1.2 (2026-12-14): CI capture of the full guide: all nine events in order, finished in 2:31 with AutoPlay taps, free pull gave one A. Prompts that point at a bottom button (team-up, rank-up) now sit at the top of the screen so the button stays visible.
- 1.1 (2026-12-14): built in PR 93. Stage 1 needs no energy waiver (first clears are already free), so the pacing asset has none. Added a Settings > About line with the time the guide took, a capture test that plays the whole guide and records tutorial.mp4 and the event log, and routing in the game layer (`TutorialFlow.Route`).
- 1.0 (2026-12-14): first version, from Subarna's brief for a guided first-10-minutes flow. One PR, merged only on Subarna's explicit go.

## Goal

A fresh install plays, wins, summons, builds a team, clears a stage, ranks Kai up and sees what comes next, all inside 10 minutes, with exactly one obvious next action at every moment. It works end to end with no voice clips and with whatever Kai and Sera models the game has.

## The flow

| Time | Step (`tutorialStep`) | What the player does | Event when it ends |
|---|---|---|---|
| 0:00–0:30 | 0 `Prologue` | The game opens straight into the Prologue cutscene. No title tap, no menus. Skip is visible. Voice plays if `Resources/Voice` has clips, otherwise the subtitles run silently. | `first_boot` on the first launch, `prologue_start`, `prologue_complete` |
| 0:30–2:00 | 1 `PrologueBattle` | A fight with pre-built Kai and Sera against two goblins at Old Market. AUTO and Retreat are hidden. One prompt at a time: tap Kai's skill (only that button works), then Sera's ultimate (charged at the start, only that button works), then free play to the win. The fight can't be lost: allies never drop below 1 HP. | `first_battle_win` |
| 2:00–3:30 | 2 `FirstSummon` | One free 10-pull with the full reveal. With `tutorialSummonGuaranteed` on, at least one card is A rank or better. | `first_summon` |
| 3:30–6:00 | 3 `TeamUp` then 4 `Stage1` | One button, "Auto-equip best", puts the best new hunter on the team (in place of the weakest non-Kai slot) and equips the best gear on everyone. Then "Fight" opens Old Market 1 with the player's own team. Stage 1 costs no energy, as every first clear already does. A loss offers Retry and stays on this step. | `team_edited`, `stage1_clear` |
| 6:00–9:00 | 5 `RankUp` | The rank-up screen opens with the Surge Sigil and gold granted for Kai E→D. One button ranks Kai to D (level 10) on the spot. | `first_rankup` |
| 9:00–10:00 | 6 `Hook` then 7 `Done` | The Old Market map opens with the Goblin Warlord shown as a dark silhouette on stage 4 and a ring around it, one line of text. Then the login calendar opens with Day 7's S-rank ticket highlighted. Closing it ends the guide. | `tutorial_complete` |

## Design

1. **State machine in Core.** `Ranksurge.Core.Tutorial` holds the steps and every rule, with tests. The save stores `tutorialStep` (0 to 7) and `tutorialGranted`, a bitmask of rewards already given. A reward is given and its bit set in the same call, and the save is written before the next screen shows, so a kill at any point resumes on the same step without giving anything twice. A step only advances from the step it expects, so a resumed screen can't skip or repeat one. The free 10-pull's results are stored in the save (`tutorialPulls`), so a kill during the reveal shows the same cards again instead of rolling new ones.
2. **Old saves skip it.** `PlayerSave.Version` goes from 1 to 2. Migrating a version 1 save sets `tutorialStep` to Done, so existing players never see the guide. New saves start at 0.
3. **Routing.** On launch, `App` asks `TutorialFlow.Route` which screen the current step needs and opens it, instead of the title screen. While a step is guided, the Android back button does nothing on tutorial screens, Retreat is hidden in both tutorial fights, and the result panel after Stage 1 has one button ("Continue") that goes to the rank-up screen. The cutscene's back button still means Skip.
4. **Guided prompts.** One `TutorialPrompt` overlay: a dark scrim with one hole and gold ring around the target, and one line in the cutscene's subtitle box (same panel, font and gold name plate, with Kai as the speaker). Tap to dismiss, or tap the target where an action is needed. The existing coach cards and battle tips stay quiet while the guide runs, and the ones it covers are marked seen when it ends.
5. **Reward pacing in one ScriptableObject.** `Resources/TutorialPacing.asset` (class `TutorialPacingAsset`) holds a Core `TutorialPacing`: the summon flag and pull count, the guaranteed minimum rank, the prologue levels and the rank-up sigils and gold. If the asset is missing, the Core defaults apply. Changing a number needs no code change.
6. **Summon guarantee behind the flag.** `Recruit.Roll` takes an optional minimum rank for one batch. Only the tutorial passes it, and only when `tutorialSummonGuaranteed` is on. If no card in the batch reaches it, the last card is raised to that rank and drawn from that rank's pool, the same way the 50-pull guarantee works. Normal pulls never pass it, so their rates are unchanged. The free pull costs no crystals.
7. **Analytics.** `Analytics.Log(save, name)` records each of the nine events once, with seconds since install (`installedAt`, set on first boot), in the save and as a `[analytics]` log line. A test checks the nine names and their order.

## Minimal systems this needs (flagged in the PR)

- **Kai rank-up.** Kai only levels by fighting today, so there's no rank-up screen. This adds Surge Sigils (a new currency, only the tutorial gives them for now) and `Progression.KaiRankUp`, which spends sigils and gold to lift Kai to the next rank's first level (E→D is level 10) with the usual stat points. A small `RankUpScreen` shows it.
- **S-rank ticket.** The login calendar's Day 7 adds one S-rank ticket. A ticket recruits one random S-rank hunter from the summon pool, from a button on the summon screen.
- **Prologue battle.** `BattleScreen` gets a third mode, a fixed setup with a finish callback, and Core gets `UnitDef.startCharge` (ultimate charge at the start) and a battle option that keeps allies at 1 HP or more. Only the tutorial uses either.
- **Tutorial screens.** A `TeamUpScreen` for the one-tap team step. Map and calendar reuse their screens with the prompt on top.

## Tests

- Core tests: resume at every step (a save copied after each step, reloaded and run on) gives the same rewards with nothing twice; replaying any step's grant is a no-op; the summon guarantee holds across 20 fresh installs and has no effect when the flag is off or outside the tutorial; old saves migrate to Done; the nine events log once each, in order.
- A capture test plays the whole flow from a fresh save with the prompts answered automatically, records a video (`tutorial.mp4`) and writes the event log and the elapsed time (`tutorial-events.txt`) to the captures branch for the PR.

## Out of scope

No model or animation work, no balance changes beyond the safe prologue fight, no purchases or monetization, no summon rate changes beyond the tutorial flag.
