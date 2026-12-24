# The dark look: building the rest of the screens

**Version 1.2** · 2026-12-24

- 1.2: Step 3 is built
- 1.1: Subarna: "go straight on to the map and Today screens". Step 3 is split: the map and Today now, the rest after

- Asked for by Subarna, 2026-12-24: "I like the current dark theme the most. Let's do that". The look is settled: the current dark "Rift" look, not Line, Market or Page
- Look and flows: [Rift UI redesign](2026-12-24-rift-ui-redesign.md) and its [canvas](https://claude.ai/artifact/ANGugEmfhbCcLGfgsuvaX7). Team, gear, stash and selling are [already built](2026-12-24-team-and-gear-build.md)

## Order

| Step | Screens | State |
|---|---|---|
| 1 | Home, the bottom bar, and turning a hunter on their own page | built |
| 2 | The screen before a fight, defeat and victory | built |
| 3 | Map and Today | built |
| 4 | Night Post, the hunter page and list | next |
| 5 | Battle: panel, turn chain, team health at the top left, pointer | last, because it touches the most code |

## Step 1

- **Home** stands the real team, as live 3D models, in front of a painting of a district you have freed. Old Market is there from the start; each freed district adds a place. No glowing rings on the floor.
- **The tear** in the sky shows the next fight. It and "Next fight" open the screen before the fight, never the fight itself.
- **Tap a hunter** to step close: drag to turn, pinch or + to zoom, tap a face to swap them, or go to their page or gear. Echoes without a model stand as their painting.
- **Fewer doors.** The place, rewards waiting, Arena and More. More holds Shop, Trips, Daily rewards, Handbook and Settings. The bottom bar says City, Hunters, Map, Recruit, Today.
- The old 3D square stays in the project as `SquareScreen`, opened by nothing in the game, until Subarna has seen the new Home on a phone.
- **Hunter page:** the flat picture becomes the live model, turned and zoomed the same way.

## Step 2

- **Before a fight:** enemies with their type, three oath cards with the pictures, your four, one suggestion that can be undone, and Start fight. Changing the team comes back here with the oaths kept.
- **Defeat** names the turn the first hunter fell, who fell when, and up to three things to change. The main button does the picked one and retries.
- **Victory** shows the same rewards as today in the dark look.
- **Suggestions are facts, never odds** (`Core/TeamAdvice.cs`): they read types, skills and Power, so a new hunter needs no extra data. `agent-tools/advice-check` plays fights to see that following them helps. Its numbers are for us, never for players.

## Step 3

- **Kaelport map:** the same painting and pins. What you have not reached lies in the dark, and the light climbs as you win. Names sit beside the pins. Difficulty is one button at the top right. "Next fight" sits at the bottom, as on Home.
- **District map:** the four breaches with their names. Tap a sealed one to fight again. A freed district has "Make this home", which moves the team on Home there.
- **The strip on the old map** (daily quest, team power, arena, login, settings) goes. Those are on Today and City.
- **Today:** the login gift, trips, daily missions, the chest, arena tickets and goals hang on one string of lanterns. One tap collects everything ready, the lanterns light up, and the same trips can be sent out again with one more. Tapping a chore that is not done goes to where it is done.
- **Goals** (the one-time achievements) keep their own list, opened from Today.
- **The login window no longer opens by itself** on Home and the map: the gift hangs on Today, and Home says how many rewards are ready. The guided start still shows the calendar.
- Rewards, odds and rules do not change. What is ready is worked out in `Core/Today.cs`, so every count in the game is the same number.

## Rules kept

No win rates on any screen. No new pictures for a new hunter. Shapes are drawn in code. Text at least 34 px of 1080, buttons at least 100 px.
Pictures in this plan are previews drawn without Unity, not in-engine screenshots. Subarna's phone is the final check.

## Checks, 2026-12-24

- [Preview of the eight pages](art/rift-ui/14-dark-build.jpg), made with `agent-tools/ui-preview` from the game's own screen code. Checked at 1080x2340 and 1080x1920.
- `advice-check` with 150 teams a level: teams that followed a suggestion won more of the same fights (shield 29 to 50 of 100, healer 32 to 52, type 32 to 47). A suggestion made things clearly worse in 8 to 14 of 100 cases, so it stays a suggestion that can be undone.
- Step 3: [preview of the map, Today and Goals](art/rift-ui/15-dark-map-today.jpg), from `agent-tools/ui-preview` with `steps-map.txt`, at 1080x2340 and 1080x1920.
- Step 3: 299 rule tests pass and the game code builds with 0 errors. The two map placement tests were also run outside Unity on five screen shapes: every pin clears the buttons, and no name covers another pin or name, except that names may touch on the city map on a 3:4 tablet. The rest of the Unity tests run in CI.
- Not checked here: movement (the lanterns lighting up included), the camera's step close, dragging and pinching, and speed on a phone.
