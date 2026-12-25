# Rift UI: a new look, new flows and what would bring players back

**Version 1.5** · history:

- 1.5 (2026-12-24): Subarna picked this dark look. The screens are built in [the dark screens](2026-12-24-dark-screens-build.md).
- 1.4 (2026-12-24): oaths show pictures of what you give up instead of stitches, per Subarna, and the fixes from the
  [last review](2026-12-24-ui-themes.md), which also draws three other looks. Pictures 1 to 7 are redrawn; picture 8 shows 1.3.
- 1.3 (2026-12-24): twenty-five screens. New team, gear, stash and selling screens, and the nine fixes from the
  [team and gear review](2026-12-24-team-and-gear-review.md).
- 1.2 (2026-12-24): Subarna asked for the battle mock to be redrawn to look like a real battle, and for the map screen. Battle is now
  seven moments with a panel no taller than today's. The map is drawn. No battle background or map needs new art.
- 1.1 (2026-12-24): four changes from Subarna. No win rates are shown to players. Home shows the real team as 3D models and
  changes with a swap. The city is redesigned. A hunter can be turned and zoomed from Home and on their own page. New
  hunters must not need extra art for any of this. All hunters in the mocks were redrawn from main at `ae614ab`.
- 1.0 (2026-12-24): first version. Subarna asked for a review of the UI and design, better layouts and flows, and
  quality-of-life ideas; then for mocks before any code, with the 17 December mocks removed and a fresh start; then for a
  modern UI that fits this game and does things other games do not.

**Status:** look picked, being built. Only the team, gear, stash and selling screens and the oath pictures are built.

**Mocks:** [tappable canvas](https://claude.ai/artifact/ANGugEmfhbCcLGfgsuvaX7) (private to Subarna until shared) and
pictures: [the fight](art/rift-ui/1-fight.jpg), [Home and hunters](art/rift-ui/2-hunters.jpg), [after the fight](art/rift-ui/3-after-the-fight.jpg),
[recruit and coming back](art/rift-ui/4-come-back.jpg), [a battle](art/rift-ui/5-battle.jpg),
[an ultimate and an early breach](art/rift-ui/6-battle-ultimate.jpg), [the map](art/rift-ui/7-map.jpg), [the team](art/rift-ui/8-team.jpg), [gear](art/rift-ui/9-gear.jpg), [stash and selling](art/rift-ui/10-stash-and-sell.jpg). They are mocks, not in-engine screenshots. A phone check of the
real build is still the final gate.

**How this was checked.** Every screen's code was read with the `game-ui-ux`, `game-feel` and `rpg` guides. The win numbers in
this plan are for us, never for players; they come from the real rules in `Core/Battle.cs`, played by `agent-tools/fight-odds`. Nothing was seen on a phone.
**[Code]** is read in the code, **[Measured]** is computed, **[Judgement]** is opinion. Paths are under
`unity/Assets/Ranksurge/Scripts/Game/`. Faults already in the [screens review](2026-12-23-ui-ux-review.md) are not repeated;
its fixes are agreed and come first.

## Main finding: who you bring matters most, and the game does not explain it

**[Measured on main at `ae614ab`, 1,000 fights each, no gear, level 1 skills, Auto]** Kai 38 with Haru, Noelle and Bram at level 34
beats the Hive Knight 1 time in 100. Swapping Bram for Gunho makes it 88, for Narae 49. Training all three hunters four levels
instead makes it 6. The defeat screen says "Train hunters, upgrade skills or equip better gear" **[Code]**, which is the weaker
answer here. Gear, which most players will wear, was not tested.

Players are told **facts, never odds**: types, roles, who fell and when, and what the team is missing.

## What gets in the way today

1. **Editing the team loses the fight.** "Edit team" on the breach sheet opens the roster, whose Back goes Home. The breach and
   the chosen oaths are gone (`MapScreen.BreachSheet`, `RosterScreen.Back`). **[Code]**
2. **New fights start blind.** Home's big button and the result screen's "Next breach" skip the sheet that shows enemies,
   types and team (`HomeScreen.NextBreach`, `ResultPanel`). **[Code]**
3. **Losing teaches nothing**, as above, and the only door leads away from the fight. **[Code]**
4. **One place, many names.** Recruit, Summoning Gate, Summoning Rift, Call and Summon are one screen; so are Hunters and
   Barracks, Missions and Notice board. Home has about 17 things to tap, many leading to the same place. **[Code]**
5. **Daily chores live in five places** (login window, missions, map strip, expeditions, arena), and each trip is sent one
   hunter at a time with a dialog. **[Code]**
6. **Hunters you do not own are invisible**, and there is no sort or filter for a roster of 50. **[Code]**
7. **Upgrades go one level per tap**, with no hint of how much is enough. **[Code]**
8. **Nothing greets a returning player.** No summary and no notifications. **[Code]**

## The new look: "Rift"

- **The tear is the interface.** Screens split along a torn, glowing edge: the world above, your choices on solid ink below,
  in thumb reach. No gold frames and no glass panels.
- **Three light colours, one meaning each.** Orange is the next step, one per screen. Lantern yellow is a reward. Cyan is a
  strength or a tip. Each also has words, so colour is never the only sign.
- **Type.** Big Shoulders (free, SIL Open Font License) for names and numbers, Nunito Sans for reading, Marcellus only for
  the Night Post.
- **Sizes.** Text is at least 13 px and buttons at least 44 px on a 390 px wide phone; the script checks both.

## The new city

**Home is a place you have freed.** Today Home is one timber-house square. In the new design the team stands on a rooftop over
Kaelport, with the next breach torn open in the sky. Each district you free becomes another place to stand. The three places
in the mock are paintings the game already has (`Backdrops/`), so no new art is needed to start.

- **The team is live.** Home already builds a 3D model for each hunter in the team (`HomeScreen.Team`) **[Code]**. That stays. A swap
  anywhere changes who stands there. Kai can be swapped out too, as today.
- **Tap a hunter to step in close.** Drag to turn, pinch or + to zoom, tap a face below to swap. Home already has a close-up and
  a camera that orbits **[Code]**; the hunter page has only a flat picture and gets the same view.
- **The trade:** the 360 degree walk round the square goes, because a painting has no back. You turn the hunters instead. The 3D
  square stays in the project until Subarna has seen the new Home on a phone.

## Battle

The controls change; the field does not. Slots, camera, models and all 28 paintings (`Backdrops/`) stay as they are.

- **Panel height.** The camera keeps feet above 21% of the screen (`BattleLayout.FeetMin`) **[Code]**, so the panel starts at 667 of 844.
  The first mock took a third of the screen and would have covered the front row.
- **What is in it.** The turn chain, then the skills. While a hit plays, one line says what happened instead of the skills.
- **Kai's extra buttons.** Kai can have up to four inherited skills and a Relic besides the usual three **[Code]**. On Kai's turn the chain shortens to
  make room. The mock shows two; five needs its own layout before building.
- **Team health moves to the top left**, with shield and ultimate charge. The two left slots overlap on screen, so bars over heads collide.
- **A pointer marks who is acting.** In this team Kai stands behind Gunho, and the ground ring alone cannot be seen there.
- **The ultimate** comes through a tear, with the portrait the game already has.

## Map

- **It uses the eight paintings the game has** (`Maps/`), with the same pins and rings as today.
- **Light spreads as you win.** Districts not freed are grey. A lock says which district opens it.
- **Tap a district** for its four breaches: fight a sealed one again, step into the next, or make a freed district your home.
- **Difficulty** is one button at the top right. The daily quest, arena and settings strip on today's map moves to Today and City.

## Rule: a new hunter needs no extra art

Everything here uses only what a hunter must already have to join the game: the model with its textures, the weapon and its grip,
the portrait, and the type and role in `GameData`. All 50 have a portrait and a model **[Code]**.

- Turning, lighting and the training light are done live by the game. The turn pictures in `ui-mocks` exist only for the mock.
- Spacing on Home comes from each model's own width, as today.
- "Strong", "Weak" and "Shields all" come from the type table and the skills, not from text written per hunter.
- A test must fail if any screen asks for a picture that a new hunter would not have.

## Ideas built from how this game works

"New" means: not found in one round of searching and not known to us in a hero collector. It is not proof that nobody has done it.

| Idea | How it works | Why it fits | New? |
|---|---|---|---|
| **The tear on Home** | The next boss is visible through a rip over the city, behind your own team | Breaches over Kaelport are the story | Yes, as far as we found |
| **Stand where you won** | Freed districts become your home view | Progress you can see | Changing home backgrounds is common; earning them by freeing the city is less so |
| **Oaths you can see** | Three switches, each with a picture of what you give up: healing, ultimates or half your health | Oaths exist but read as a settings list. Stitches were tried first and did not explain themselves | No |
| **The chain** | Turn order is a chain. Aim to see who falls and which turns break; tap a skill to cast | Kai's chain-dagger; turn order is already computed | Partly: [turn-order bars](https://www.icy-veins.com/honkai-star-rail/combat-basics) are common |
| **Where the line broke** | Defeat shows the same chain, the turn it snapped, and what the team was missing | Every fight records its events | Yes, as far as we found |
| **Light that climbs** | Pick levels and light fills the 3D hunter, with the cost and the gain shown first | Lanterns and rifts are this world's light | Yes, as far as we found |
| **Someone is coming** | The S guarantee is a figure walking toward you, with "within 37 recruits" beside it | Same odds, same prices, shown honestly | The counter is common, the walk is not |
| **The lantern string** | Dailies hang on one string, each lantern showing what it pays; one tap collects them | Kaelport's lanterns | No |
| **Kaelport Night Post** | A front page written from your own save when you come back; one tap to share | The city, bosses and trips supply the headlines | Newspapers exist in other genres |

## Quality of life, ranked by what should help most

Order is **[Judgement]**. Effort: S under a day, M a few days, L a week or more of agent and review time.

| # | Change | Fixes | Effort |
|---|---|---|---|
| 1 | Team change inside the fight sheet; Back always returns to the fight | 1 | S |
| 2 | The sheet appears before every new fight and boss; replays still start at once | 2 | S |
| 3 | Defeat screen: where it broke, what was missing, "swap and retry" | 3 | M |
| 4 | Turn and zoom a hunter, from Home and on their page | | M |
| 5 | Today: every chore on one screen, collect all, send the same trips again | 5 | M |
| 6 | Train to a level in one go, cost and gain shown first; the same for gear | 7 | M |
| 7 | Hunters sorted by type against this fight, plus the ones not met | 6 | M |
| 8 | See who falls first before you cast | | M |
| 9 | Night Post after some hours away, with a share button | 8 | M |
| 10 | One name per place: City, Hunters, Map, Recruit, Today | 4 | S |
| 11 | Opt-in notifications, only "hunters are back" and "energy is full" | 8 | M |
| 12 | Saved teams, for example story, boss and arena | | S |
| 13 | Swap the "Recruit a hunter" daily: it pays 50 crystals and costs 100 | | S |

Keep: login days that never reset when missed, free first clears, and multi-replay. They already respect players' time.

**What should attract new players:** the tear and the Night Post are the two things people could show a friend, so they belong
in store pictures too. Longest Night can use the same tear on Home. No figure is promised: nothing here has been tested on players.

**Balance note [Measured]:** a team without a healer loses nothing by taking the "no healing" oath and gains 15% attack. In the fight
above it goes from 1 to 2 wins in 100, so the effect is small there. Decide on purpose whether to keep that.

## What the mocks leave out

Arena, Shop, Expeditions, Gear, Skills, Story and Settings are not drawn; they would follow the same rules. Hunters are
previews of the shipped models with the game's light copied by hand, not in-engine screenshots. In the battle
mocks the slash, sparks and glow are stand-ins for the game's effects. Six of the seven moments are one fight played by the real rules (seed
1035, Kai 38, hunters at 34, no gear); the loss is seed 1007 with Bram for Gunho. Rewards are examples. The Wolf's small round icon uses the
Moonfang Alpha's picture. Each mock is separate, so a swap in one does not carry to the next.

## Questions for Subarna

1. **Is this the look?** Recommended: yes.
2. **Replace the 3D square on Home with the freed places?** Recommended: yes, after a phone check. The cost is the 360 degree walk.
3. **Keep "Falls first" on the enemy you aim at?** It shows one skill's result, not a chance of winning, and must only appear when the kill is certain. Recommended: keep.
4. **What is built first?** Recommended: Home with the turn-around view, then the fight loop.

## Build order once picked

One PR each, each reviewed by a different agent:

1. Home: freed places, the tear, tap to turn, zoom and swap. The hunter page gets the same view. Time it on a slow phone.
2. The fight sheet, team picker and defeat screen, with a `Core` helper that names what a team is missing, and tests.
3. Navigation, the map, Today and the Night Post.
4. Battle panel, turn chain, team health and the pointer.
5. Hunters list, training and Recruit.

## Files

- `agent-tools/ui-mocks/`: the screens (`screens.py`), art cuts, builder and photographer.
- `agent-tools/hunter-shots.js`: cut-outs and turn sheets of any hunter with the weapon in hand and the game's light.
- `agent-tools/battle-shot.js`: draws a moment of a fight with the game's slots, camera and paintings; `ui-mocks/battle.json` holds the seven.
- `agent-tools/fight-odds/`: the win numbers, for balance work only; `WATCH=<seed>` prints one fight turn by turn.
- The four pictures of 17 December are deleted; their script, `tools/ui/mock_polish.py`, is still there.
