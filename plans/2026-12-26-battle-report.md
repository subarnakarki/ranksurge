# Battle report: what everyone did in a fight

**Version 1.0** · history:

- 1.0 (2026-12-26): first version. Subarna asked for mocks of a new screen at the end of a battle with the stats of the team
  and the enemy: attack damage, healing, shields and any statuses or effects.

**Status:** mocks only. No game code changes until Subarna picks.

**Mocks:** [tappable canvas](https://claude.ai/artifact/Dccj1NAthh21xhu2mYNsYL) (private to Subarna until shared) and pictures:
[after a win](art/battle-report/1-after-a-win.jpg), [one fighter](art/battle-report/2-one-fighter.jpg),
[a loss and the busiest fight](art/battle-report/3-loss-and-busiest.jpg). They are mocks, not in-engine screenshots.

**The numbers are real.** Three fights were played on the game's own rules by `agent-tools/battle-report` (no gear, level 1 skills, Auto):
a win and a loss against the Hive Knight, and a win against the Iron Colossus with a team that uses five kinds of status effect.
What was paid on the win page and the two suggestions on the loss page are examples.

## The screens

1. **A Report button on the result pages,** between the two grey buttons there now. The orange button stays the only main one.
   On the loss page "Change the team" becomes "Change team" to make room.
2. **All:** seven fighters on one phone screen, no scrolling. Dealt, taken, healed and shield for each, with the totals of each side,
   who fell and when, and which status effects they used. The best on each side is coloured.
3. **Damage, Healing, Shields, Effects:** one subject at a time. Bars share one scale across both sides, so your team and the enemies compare.
   Damage over time is its own colour in the bar. Effects say what they led to: damage done, turns lost, hits that missed.
4. **One fighter:** tap anyone, enemies too. Damage by move, who hurt them, healing, shields and every effect used and got. Previous and
   Next walk through all seven.

It uses the current dark look, portraits, monster art and icons. A new hunter or monster needs nothing extra.

## How things are counted

| Number | Rule |
|---|---|
| Dealt, taken | What left a health bar or a shield. The part of a last hit beyond the health left is not counted, so one side's dealt always equals the other's taken |
| Burn, Poison | Credited to whoever put it on last. The game does not record whose tick it was |
| Healed | Health that came back. Healing past full health is shown apart |
| Shield | Shield that was added, up to the cap. Blocked is what a fighter's own shield soaked up |
| Turns lost, misses | Credited to whoever put on the Stun, Charm or Blind last |

Extra damage from Mark, Defense down and Attack up is not shown: the battle events do not say how much of a hit came from them.

## Building it, if approved

- `FightReview` (`Core/TeamAdvice.cs`) already receives every battle event, skipped fights included (`BattleScreen`, four calls to
  `_review.Note`). The totals go in a new class beside it, with these rules and tests that both sides add up.
- A new page opens over `ResultPanel` and Back returns to it. The tutorial's guided first fight keeps its single button.
- Saves do not change: the report is about the fight just played.

## Open questions for Subarna

1. Is a button enough, or should the report open by itself after every fight? Recommended: the button, so repeat fights stay quick.
2. Should the Arena and repeat runs get it too? Not drawn yet.

## Seen on the way

In the Iron Colossus fight, Calla's Poison did 108,212 of the team's 167,928 damage, 90,298 of it to the boss. Poison takes a share of max health
and bosses do not resist it. It is one fight, not a balance test, but this screen will make it visible to players.
