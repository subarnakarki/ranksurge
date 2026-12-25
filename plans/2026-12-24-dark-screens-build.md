# The dark look: building the rest of the screens

**Version 1.3** · 2026-12-24

- 1.3: Subarna: "go straight on to Night Post and the hunter pages". Step 4 is built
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
| 4 | Night Post, the hunter page and list | built |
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

## Step 4

- **Hunter list:** sorted for the next fight, with who is good against it and who is weak to it. Also by level, and everyone not met yet. The count says how many of all hunters you have met. Tapping one not met shows their painting and story, and the way to Recruit.
- **Hunter page:** the live model fills the page. Below it: the five stats, the level, four doors (Skills, Gear, Stars, Story) and one orange button. No glow under the feet, though the mock had one.
- **Train several levels at once:** pick the level first and see its cost and what each stat gains, then pay once. It costs exactly what the same levels cost one at a time (`Core/Training.cs`).
- Nothing the old page did is dropped: stat points, stars, sigils, Echo rank, looks, skill books, inherited skills and where each stat comes from.
- **Kaelport Night Post:** a front page on Home after four hours or more away. The headline is a boss you beat for the first time since the last page, with who struck the last blow; if none, what still holds the next district. Two short stories: trips that are back, energy, a gift, a new breach. One button collects everything ready, the same way as Today. It can be closed without collecting.
- It is written only from the player's own save (`Core/NightPost.cs`). The boss picture is the painting the game already has, turned to grey newsprint dots in code.
- **Share this page** sends a picture of the page through Android's own share menu. Only on Android 10 and later, where saving a picture needs no extra permission; the button is hidden elsewhere. Nothing is sent unless the player picks where.
- When the player was last here, and the last boss news, are kept on the phone (`PlayerPrefs`), not in the save, so the save format does not change.

## Rules kept

No win rates on any screen. No new pictures for a new hunter. Shapes are drawn in code. Text at least 34 px of 1080, buttons at least 100 px.
Pictures in this plan are previews drawn without Unity, not in-engine screenshots. Subarna's phone is the final check.

## Checks, 2026-12-24

- [Preview of the eight pages](art/rift-ui/14-dark-build.jpg), made with `agent-tools/ui-preview` from the game's own screen code. Checked at 1080x2340 and 1080x1920.
- `advice-check` with 150 teams a level: teams that followed a suggestion won more of the same fights (shield 29 to 50 of 100, healer 32 to 52, type 32 to 47). A suggestion made things clearly worse in 8 to 14 of 100 cases, so it stays a suggestion that can be undone.
- Step 3: [preview of the map, Today and Goals](art/rift-ui/15-dark-map-today.jpg), from `agent-tools/ui-preview` with `steps-map.txt`, at 1080x2340 and 1080x1920.
- Step 3: 299 rule tests pass and the game code builds with 0 errors. The two map placement tests were also run outside Unity on five screen shapes: every pin clears the buttons, and no name covers another pin or name. (Names could touch on the city map on a 3:4 tablet at this step. Fixed in [launch polish](2026-12-24-launch-polish.md).). The rest of the Unity tests run in CI.
- Step 4: [preview of the hunter list, hunter page and Night Post](art/rift-ui/16-dark-hunters-night-post.jpg), from `agent-tools/ui-preview` with `steps-hunters.txt`, at 1080x2340 and 1080x1920.
- Step 4: 307 rule tests pass and the game code builds with 0 errors. The Unity tests have not been run on this step yet; they run in CI.
- Step 4, only a phone can show: sharing the page (Android's share menu), how long the newsprint picture takes to make, turning and zooming, and dragging the level bar.
- Not checked here: movement (the lanterns lighting up included), the camera's step close, dragging and pinching, and speed on a phone.
