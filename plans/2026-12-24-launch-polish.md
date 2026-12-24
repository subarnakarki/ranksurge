# Launch polish: both reviews of the dark look, fixed

Version 1.1, 2026-12-24. Status: built, waiting for the merge and the phone check, in the same pull request as [the dark look](2026-12-24-dark-screens-build.md) (#218).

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

## What each design finding became

| Finding | Now |
|---|---|
| M1 old look | Tutorial, Recruit, battle, Shop, Trips, Arena, Settings, Handbook, Wardrobe, story, title and every pop-up use the same parts as the new screens. |
| M2 wrong tips | Every tip names buttons that exist. |
| M3 dead orange buttons | Gear and Stash offer the next fight when there is nothing to wear or sell. A button that can't work is grey and says why. |
| M4 several names | Recruit, Trips, Shop, Daily rewards, Collect, turn bar, Defense, Armor and Rank Surge, everywhere. The first tab is Home. |
| M5 flat victory | The place across the top, the beaten boss behind the title, then the four who won, with who levelled up and who landed the last hit. |
| S1 one tap spends the gold | Training starts at one level. The player raises it. |
| S2 "better" looks worse | A line says why, worked out from the whole change: "Better for Kai: speed matters most". Opened rows say it for one piece, weaker ones too. |
| S3 money symbols | Painted icons everywhere. |
| S4 single screens | Fixed with each restyle. Trips, Arena and Recruit have a way on when they are empty, closed or too dear. |
| S5 rank colours | One table for hunters and gear. |
| S6 gear tiles | Level and enhancement on each, dark pictures lifted ([launch fixes](2026-12-24-launch-fixes.md)), and "Empty" on empty places. |
| S7 rows that open | An arrow, and "Tap a piece to try it on". |
| S8 weak text over paintings | A fade behind page titles, and white subtitles. |
| S9 small text | Shrinking stops at 34. Longer words wrap or were shortened. |
| S10 back button | A plate with a light edge. |
| S11 before a fight | Lined up, "Your team" always there with the tip beside it, oaths from the third sealed breach, more room above Start fight. |
| S12 wording | "Hits for about 778, then 871 at the next level", "Enhance, 608 gold", "Sell for 241 gold", plain words for echo ranks. |
| S13 orange | The sell bars are yellow. Team's "Done" is a plain button. |
| S14 team on a new save | "Your team", "Everyone is on the team", and a button to Recruit. |
| S15 tutorial | A tap on the ringed button works at once. Cards on Home sit above the team, and tips come at most once per win. |
| S16 Kai's bar | Thinner, with the XP to the next level and "Fights raise Kai's level". |
| S17 daily rewards | Says a recruit costs 100 and pays 50 back. The row in More is gone. Today opens the calendar. |
| P1 to P9 | Done as suggested. |
| P10 broken outlines | Those buttons are gone. |

The numbers behind stars, training costs, rewards and odds are unchanged. Checked with `agent-tools/ui-preview` at 1080x2340 and 1080x1920. Those are previews, not in-engine screenshots. Still only checkable on a phone: vibration, movement and 3D models behind pages.

## Previews

Before and after: [first set](art/rift-ui/17-launch-polish-before-after.jpg), [second set](art/rift-ui/18-launch-polish-before-after-2.jpg). [Battle now](art/rift-ui/19-launch-polish-battle.jpg). The tool can't draw the painting behind Recruit, so its top is black there.
