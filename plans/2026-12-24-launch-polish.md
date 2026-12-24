# Launch polish: both reviews of the dark look, fixed

Version 1.0, 2026-12-24. Status: being built, in the same pull request as [the dark look](2026-12-24-dark-screens-build.md) (#218).

Subarna asked for a code review and a separate review of the design, the player experience and the look, with **every finding fixed before the merge**, because launch is close. Both were done on 894615e by agents that did not write the code.

## Code review: 0 blockers, 11 findings

| # | Finding | Fix |
|---|---|---|
| 1 | "Do this to new drops too" sold gear the sheet promised to keep | Drops now follow the same promise as a sale: the best upgrade for any hunter on the roster stays. Legendaries need a yes of their own. A rule keeps its own kinds of gear, and those can now be picked on the sheet. Relics always stay, and say so. |
| 2 | A pause before a fight and on the gear page | The suggestion is worked out only when the team or gear changes, and the stash is searched only when no swap was found. The search no longer makes garbage for every combination. |
| 3 | Selling from Settings and "Stash nearly full" had no undo | The sheet itself offers it. Enhanced gear is left out unless the player says so. |
| 4 | Undo on the page before a fight could leave a slot empty | Undo goes away once a repeat run starts, and is refused when a piece is gone. |
| 5 | A second "Wear" after a win could put on the weaker piece | The rows are worked out again after each Wear. |
| 6 | After midnight a new gift looked collected | Yesterday's lanterns are cleared when the day changes. |
| 7, 8 | The Night Post could show an old gap, or be skipped after a save was replaced | Both cleared. |
| 9 | Trips collected from the Night Post had no "Send out again" | Both places collect through the same code. |
| 10 | The gear page named only one set | Every set with a bonus on is listed. |
| 11 | Map name tests allowed 60 px of overlap | The names now know where the bars are, and the tests are strict again, on the tablet shape too. |

## Design review

**Must fix:** M1 the old look on the first screens, the main tabs, battle and the pop-ups. M2 tips that name buttons that do not exist. M3 orange buttons that do nothing. M4 one place with several names. M5 a flat victory page.
**Should fix:** S1 to S17. **Polish:** P1 to P10.

What each one became is listed at the end of this plan.

## How the old screens change

1. **Shared parts first:** colours, fonts, buttons, panels, dialogs, coach cards, the tutorial line, toasts and the top bar. That changes every old screen at once.
2. **Then each screen by hand:** one orange button, text at least 34, buttons at least 100, painted money icons instead of symbols, and a way on from every dead end.

## Rules kept

Nothing about rewards, odds, prices or fights changes. No win rates. No new art. Marcellus is only for the Night Post.
