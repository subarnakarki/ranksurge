# Team and gear review, and a critique of the Rift mocks

Version 1.1, 2026-12-24. Asked for by Subarna: "how teams are added and weapons are equipped. Right now it's very confusing to
equip, unequip, see what's locked, what's unlocked". Being built: [the build plan](2026-12-24-team-and-gear-build.md).

1.1: Subarna said yes to drawing the screens with the nine fixes, and asked for a way to sell gear by its stats once everything is
Legendary, maybe with item ranks. Both are drawn: [team](art/rift-ui/8-team.jpg), [gear](art/rift-ui/9-gear.jpg),
[stash and selling](art/rift-ui/10-stash-and-sell.jpg). They are mocks, not in-engine screenshots.

Goes with [the Rift redesign](2026-12-24-rift-ui-redesign.md).

An independent reviewer used the design critique, accessibility, game UI, UI polish, UX copy and UI/UX skills. A second trace of
the code was done separately. **[Code]** means read in code, **[Seen]** seen in a mock, **[Judgement]** an opinion. The game was
not run, so badge overlaps and tap counts come from code, not a phone. File paths are under `unity/Assets/Ranksurge/Scripts`.

## What is confusing today, worst first

### Team
1. **Edit team loses the fight [Code].** It opens Hunters (`Game/MapScreen.cs:374`), whose Back goes Home. Chosen oaths live only
   in the fight sheet (`MapScreen.cs:295`), so they are lost.
2. **Taking someone out is hidden [Code].** Tap Swap, and only then the button becomes Remove (`Game/RosterScreen.cs:116-126`).
3. **Adding can dead-end [Code].** "Team is full. Remove someone first." No swap is offered (`RosterScreen.cs:449`).
4. **Away hunters look free [Code].** The expedition refusal comes only after the tap (`Core/Save.cs:571`).
5. **The hunter page opens on the last tab used for anyone [Code]** (`RosterScreen.cs:323`). On Gear, Add and Remove are missing.

### Gear
6. **"Locked" means "can't be salvaged" [Code].** The button shows the state and tapping it unlocks (`Game/GearUi.cs:448`). The map
   uses the same word for "not opened yet". No gear slot is ever locked, and no level, rank or class limit on wearing was found.
7. **Nothing says which piece is better [Code].** The stash sorts by rarity (`GearUi.cs:41`). "vs worn" shows only on the picked
   piece, covers main stats only, and ignores extra stats and sets (`:45-57`).
8. **A new weapon does not change the 3D weapon [Code].** Gear adds stats. Kai's blade follows rank (`Game/HunterModels.cs:176`).
   Nothing on the page explains this.
9. **One page does everything [Code].** Seven slots, up to seven actions, eight filters and the stash with everyone's worn gear
   mixed in. Enhance spends gold without asking and sits beside Equip.
10. **Tile badges collide [Code].** ON covers rarity, the wearer covers the set, the padlock covers the enhance number.
11. **Text is tiny [Code].** Slot labels are 20 units, shrinking to 14, on a 1080 canvas: about 7 and 5 px on a 390 px phone.
12. **Moving a piece does not say the other hunter's slot will be empty**, and there is no undo **[Code]** (`GearUi.cs:626`).
13. **Loot cannot be put on from the results [Code]** (`Game/ItemDetail.cs`).

## Proposed team screen

One screen for the fight and for Hunters. Back returns to where it was opened, with oaths kept.

- Four slots with name, level and type. Tap one: "Changing Bram", with **Take out** and **Gear** in thumb reach.
- Tap a hunter and they go in at once: "Gunho is in for Bram. Undo".
- Nothing picked: a tap fills an empty slot. Team full: "Who should Gunho replace?" and the four slots light up.

| State | Shown as |
|---|---|
| Empty slot | dashed, "Add a hunter" |
| In team | tick, "In team" |
| Away | dimmed, "On an expedition" |
| Not met | own section, dimmed, "Find in Recruit" |
| Last one left | Take out off, "Keep at least one hunter" |

## Proposed gear screens

**1. What they wear.** The 3D hunter in the middle, seven large labelled slots around them. Each slot is worn, empty ("Add
boots") or marked "Better" when the stash has an upgrade. Empty Relic slot: "Bosses drop these". Main button **Wear best gear**, "Won't take
gear from other hunters". Arrows move to the next teammate.

**2. Pick for one slot.** "Wearing now" with **Take off** on top. Below, a list for that slot only, best first, each with its stat
changes. "In your stash" first, "Worn by others" folded below. Tap a row to compare, then **Wear**.

| State | Shown as |
|---|---|
| Free | **Wear**, then "Haru is wearing Iron Mask. Undo" |
| Worn here | **Take off**, then "Back in your stash. Undo" |
| Worn by Noelle | Noelle's portrait, **Move to Haru**, "Noelle's helm slot will be empty" |
| Kept safe | shield icon, "Kept safe", can still be worn |
| None owned | "No helms yet. Clear breaches to find some." |

**3. Improve.** Enhance, Evolve, Infuse, Keep safe and Salvage move one step deeper. Bulk salvage goes to its own Stash screen.

**One padlock rule:** a padlock only ever means "not opened yet", and always says how to open it.

Taps from Home **[Judgement]**: equip 4-6 to 4, take off 4-5 to 3, swap before a fight and return about 6 to 3.

**Before building:** "Better" needs a rule. Power counts only health, attack and defence (`Core/StatDetail.cs:89`), and `ItemScore`
ignores a hunter's role, so neither is enough alone. Undo and swapping gear between two hunters in one step need new Core code and tests.
No new art is needed.

## Selling when everything is Legendary

**Why it is hard today [Code].** Bulk salvage offers only Common, Rare and below, or Epic and below (`Game/StashSheets.cs`), so it
never touches a Legendary. Auto-salvage takes every new Legendary or none. The stash stops at 600 pieces. Two Legendaries of the same slot and
level differ only in their three extra stats and their set, and nothing sums those up.

**Item ranks, S to D (proposal).** The rank is how high the extra stats landed between the worst and best they can roll, averaged: S from 85%,
A 68%, B 50%, C 32%, D below. It never changes, and enhancing does not affect it. It is shown as a cut-corner tile, unlike hunter
rank badges. Common pieces have no extra stats, so they have no rank. Rarity stays as the frame colour.

**[Measured, `agent-tools/stash-sim`]** 200,000 Legendary drops: S 3.9%, A 14.4%, B 32.7%, C 30.6%, D 18.5%. In a made-up stash of 560
Legendaries (ten hunters, seed 7):

| Sell | Pieces | Gold |
|---|---|---|
| D | 127 | 46,255 |
| C and below | 266 | 98,858 |
| B and below | 432 | 159,216 |

These keep the piece that is the biggest upgrade for each hunter's slot, even at a low rank. Only 17 pieces were that.
Another 154 beat something a hunter wears but are not the best one free, so "better than what someone wears" would keep far too many.

**Stash screen.** Sort by rank or by any one stat, filter by slot. A green arrow marks a best upgrade. Tap a piece to see who needs it.

**Sell screen.** Tap a rank: it and everything below goes, with the count and gold on the button. "Keep each hunter's best upgrade" is on.
"Keep the best rolls of" protects pieces where a chosen stat rolled as high as it can. The same rules can run on new drops. "See
what goes" lists it first, and Undo brings it back. Worn, kept safe, Relic, forged, duo, evolved and infused pieces are never taken.
"Sell" replaces the word "Salvage" in the mocks.

**To build it:** a rank function and the keep rule in Core with tests, a stored auto-sell rule, and Undo (hold the sold pieces until the
screen closes). A high rank does not mean right for every hunter, because `ItemScore` ignores role. That is why the stat sort is there.

## Fixes the Rift mocks need

All nine are now applied to the mocks.

1. **Gear has no screen**, and its button on Haru's page raises the training level by mistake **[Seen]**.
2. **Who goes in** has no way to take someone out, no empty slot, no levels, and teal means two things **[Seen]**.
3. **"Weak" on an S-rank hunter reads as a bad hunter.** Say "Weak to Storm" and "Good against Storm" **[Judgement]**.
4. **The centre tab is Step in on City and Map everywhere else.** Keep Map in the bar with Step in above it **[Seen]**.
5. **Step in means two things.** Use "See the fight", then "Start the fight" **[Seen]**.
6. **Defeat picks the weaker advice.** It says nobody could shield Haru but picks a healer. The plan's own test found Gunho helps far
   more. Pick Gunho, and show no odds **[Seen]**.
7. **Oaths do not look tappable**, and "Cut a stitch" and "No oath taken" name one thing **[Seen]**.
8. **Home's text links are hard to read over bright scenery**: as low as 2.8:1 in the brightest parts (sampled from JPEG).
9. **"Lanterns" hides that these are rewards.** Say "4 rewards ready" and "Collect all 4" **[Judgement]**.

## Questions for Subarna

1. Are the rank limits right? Suggested: keep them, so an S stays about 1 drop in 25.
2. Should a new weapon change what the hunter holds? Suggested: no. It would need weapon models for every hunter, so say plainly that
   weapons add stats.
3. The fight sheet shows "suggested power" (`MapScreen.cs:416-420`). It is not a win rate. Keep it? Suggested: yes.
