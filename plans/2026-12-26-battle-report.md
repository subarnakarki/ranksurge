# Battle report: what everyone did in a fight

**Version 1.3** · history:

- 1.3 (2026-12-26): built, after Subarna's "looks good, start implementation". See [what was built](#what-was-built).
- 1.2 (2026-12-26): twenty fixes from an independent review. Turns of falls and Poison were wrong on some screens, turn-bar changes, cleanses
  and reflected damage are counted, numbers past a million are drawn, and the build section names two places the game counts differently today.
- 1.1 (2026-12-26): Subarna's answers: a button opens the report, and every battle type gets it, "even ones for the areas and features
  not built yet". Adds the arena, repeat runs and a fight-by-fight picker, and the rules a new battle mode follows.
- 1.0 (2026-12-26): first version. Subarna asked for mocks of a new screen at the end of a battle with the stats of the team
  and the enemy: attack damage, healing, shields and any statuses or effects.

**Status:** built, waiting for Subarna's check on a phone. [Pictures of the built screens](art/battle-report/5-built.jpg), drawn from the game's
own code by `agent-tools/ui-preview`, not in-engine screenshots.

**Mocks:** [tappable canvas](https://claude.ai/artifact/Dccj1NAthh21xhu2mYNsYL) (private to Subarna until shared) and pictures:
[after a win](art/battle-report/1-after-a-win.jpg), [one fighter](art/battle-report/2-one-fighter.jpg),
[a loss and the busiest fight](art/battle-report/3-loss-and-busiest.jpg),
[the arena, repeat runs and a tower climb](art/battle-report/4-every-battle-type.jpg). They are mocks, not in-engine screenshots.

**The numbers are real.** The fights were played on the game's own rules by `agent-tools/battle-report` (no gear but Kai's starter blade, level 1 skills, Auto):
a win and a loss against the Hive Knight, a win against the Iron Colossus with a team that uses six kinds of status effect, an arena win
against the easy rival, five repeats of the Hive Knight and twenty with stronger hunters, and three breaches in a row standing in for three tower floors. The rewards are the game's own too.
The two suggestions on the loss page are examples.

## The screens

1. **A Report button on the result pages,** between the two grey buttons there now. The orange button stays the only main one.
   On the loss page "Change the team" becomes "Change team" to make room.
2. **All:** seven fighters on one screen on a tall phone; a short one (16:9) scrolls. Dealt, taken, healed and shield for each, with the totals of each side,
   who fell and when, and which status effects they used. The best on each side is coloured in every column.
3. **Damage, Healing, Shields, Effects:** one subject at a time. Bars share one scale across both sides, so your team and the enemies compare.
   Damage over time is its own colour in the bar. Effects say what they led to: damage done, turns lost or gained, hits that missed, bad effects cleansed.
4. **One fighter:** tap anyone, enemies too. Damage by move, who hurt them, healing, shields and every effect used and got. Previous and
   Next walk through all seven.

It uses the current dark look, portraits, monster art and icons. A new hunter or monster needs nothing extra.

## Every battle type

The report is made from the events every battle already gives, not from the page it opens on. So each mode uses the same page:

| Battle | What changes |
|---|---|
| Breaches, bosses, all difficulties | Nothing |
| Arena | The other side is called Rivals and shows hunters. Report joins Home. The two buttons that share one row today become two grey ones with the orange Next rival below |
| Repeat runs, up to 20 | Opens on all runs together: "Fell twice" in place of a turn. Arrows step through each run. Stopped by a loss, the line reads "Won 3, then lost", as the result page does. Report joins "5 more", with Done below in a row of its own, as in the arena |
| Gate Tower (not built) | The same picker, with floors in place of fights |
| Weekly boss (not built) | One enemy. The line under the title says the damage tier reached, not won or lost |
| Real-player arena (not built) | The same as the arena |

Rules for any new mode, so none is left out:

1. A mode gives the report four things: the place, the result line, what the other side is called, and its list of fights. Nothing else is per mode.
2. Any number of fighters works: the list scrolls. Numbers of a million and over are shortened in the All tab ("1.28M") and written out on the
   fighter's page. Twenty repeats already get there, and so do the biggest Hard breaches.
3. Every page that ends a battle shows the Report button through one shared piece of code. A test lists those pages and fails when one has no report.

**The one exception to confirm:** the guided first fights of the tutorial have a single way on by design, so they get no button.

## How things are counted

| Number | Rule |
|---|---|
| Dealt, taken | What left a health bar or a shield. The part of a last hit beyond the health left is not counted, so one side's dealt always equals the other's taken |
| Burn, Poison | Credited to whoever put it on last. The game does not record whose tick it was |
| Healed | Health that came back. Healing past full health is shown apart |
| Shield | Shield that was added, up to the cap. Blocked is what a fighter's own shield soaked up |
| Reflected | Damage a Reflect shield sends back counts as dealt, and as a knockout if it fells someone, in a row of its own. No fight here wears that gear, so it is not drawn |
| Turn a fighter fell | The turn they fell on, also when Burn or Poison did it |
| Turns taken and gained | Turn-bar pushes and boosts, added up: 1 is one whole turn. A boost past a full bar is not a gain |
| Cleansed | Bad effects a healer took off |
| Turns lost, misses | Credited to whoever put on the Stun, Charm or Blind last |

Extra damage from Mark, Defense down and Attack up is not shown: the battle events do not say how much of a hit came from them.

## What was built

- `FightTotals` (`Core/BattleReport.cs`) adds up a fight from its events. The report, the loss page, repeat runs and `agent-tools/battle-report`
  all use it, so there is one set of counting rules. It gave the same numbers as the separate counter behind the mocks, fight for fight.
- `BattleReportPage` draws everything and knows no battle modes. A page that ends a battle adds `BattleReportPage.Button` with a `BattleReport`:
  the place, the result line, the other side's name and the fights. It is on the breach win and loss pages, the arena and repeat runs.
- `EveryBattleEndsWithAReport` writes down every place where a fight can start or end today and checks that each last page has the button. A new
  mode changes one of those places, so it fails until its page is added with a Report button.
- Identical enemies are numbered ("Wraith 1", "Wraith 2"), because 16 of the 28 Normal breaches have two or more of a kind.
- Battle events now carry the turn of a fall, how much of a turn-bar boost really filled the bar, and who cleansed an effect. The rules of a
  fight do not change.
- Different from the mocks: the portrait on a fighter's page is a card at the top right, not a painting that fades into the page.

## Building it: what the plan said

- `FightReview` (`Core/TeamAdvice.cs`) already receives every battle event, skipped fights included (`BattleScreen`, five calls to
  `_review.Note`). The totals go in a new class beside it, with these rules and tests that both sides add up.
- `Battle.Run` already returns the events of a repeat run, but `Progression.RepeatBreach` drops them. It keeps the totals of each run instead.
- **Two numbers must move to the new totals, or the pages contradict each other.** "Took the most damage" on the loss page adds up whole hits,
  overkill included, and leaves out Burn and Poison: in the drawn loss it would say 10,729 for Haru where the report says 7,721. And "The line
  broke at turn N" can name a later turn when Burn or Poison did it, because `NextActor` may pass several turns in one call. The death event should
  carry its turn. Both get a test.
- A fight that runs out of its 500 turns counts as a loss. The report says "Out of time after 500 turns".
- One new page opens over whichever page ended the fight, and Back returns to it: `ResultPanel`, `ArenaResult`, `RepeatResult`, and later ones.
- Saves do not change: the report is about the fight just played.

## Seen on the way

A team shield can make someone's shield smaller. `ShieldAll` in `Core/Battle.cs` caps the result at 40% of health (60% for healers), so a shield
skill on someone who already has more, from a healer or a duo, cuts them down to 40%. Not changed here: it is a rule of the fight.

In the Iron Colossus fight, Calla's Poison did 108,212 of the team's 167,928 damage, 90,298 of it to the boss. Poison takes a share of max health
and bosses do not resist it. It is one fight, not a balance test, but this screen will make it visible to players.

At the test levels, a team with nothing but Kai's starter blade lost all 5,000 arena fights against the even rival and all 5,000 against the hard one. Most of the even
losses, 3,988, were the 500-turn limit and not a beaten team; none of the hard ones were. Each was one fixed set of three hunters, so this is a
lead for a balance check, not a result.
