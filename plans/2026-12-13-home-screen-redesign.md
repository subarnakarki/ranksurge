# Home screen redesign (Lantern House)

**Version 1.12** · history:

- 1.12 (2026-12-13): all five builds are merged with the current assets: build 1 UI kit and app icon (PR #80), build 3 Map, Battle and sheets (#81), build 4 menu screens (#82), build 2 Hero Square home (#83) and build 5 home detail (#84). Team arc and camera numbers live in `HometownLayout`; hometown textures are set by part name in `Arena.HomeSurface` and the extra props in `Arena.HometownDetail`, which is where the new map and character art goes in.
- 1.11 (2026-12-13): Subarna said "Start it with current assets". The hold on builds 2 (Hero Square home) and 5 (home detail and polish) is lifted: they are built now with the current town and hunter assets, after builds 3 and 4. Both keep the art behind swappable references (team models come from `Hunter3D` by hunter key, town spots and props are placed from one layout table, materials come from one material set), so the new map and character assets drop in later without redoing the work.
- 1.10 (2026-12-13): Subarna asked for a new app icon as part of the redesign, Kai at S rank. It is built from the S-rank Kai painting in a navy and gold Moonlit medallion with an S badge, as Android adaptive (background and foreground layers), round and legacy icons, in build 1.
- 1.9 (2026-12-13): Subarna has new map assets and character assets in the making and asked to do only the work they won't change. Builds 2 (Hero Square home) and 5 (home detail and polish) are on hold until those assets arrive. Build 1 (UI kit) is under way, then builds 3 and 4, which only reskin UI on top of the scenes.
- 1.8 (2026-12-13): Subarna picked Moonlit Glass for every screen. The build plan below lays the Moonlit Glass reskin and the Hero Square home onto the current UI and 3D scenes in five builds. Nothing is built yet; game code waits on Subarna's go.
- 1.7 (2026-12-13): Subarna asked to see the Moonlit Glass style on every screen instead of the Tactical HUD, to compare. All 24 screens are also built in Moonlit Glass, with its own 66-icon line set, beside the Tactical set. Both wait on Subarna's pick.
- 1.6 (2026-12-13): Subarna said the redesign must be based on the current UI, for example the maps stay 3D. All screens are redone as a reskin: each keeps its current layout, elements and 3D view, with the Tactical HUD style and icons on top. Two real screens were added (Skin preview, Breach sheet), making 24. They wait on Subarna's review.
- 1.5 (2026-12-13): Subarna approved the icon set and asked for every screen mocked in the Tactical HUD with the icons. All 22 screens and sheets besides Home are mocked; 43 more icons were drawn for them (66 in all). Each screen waits on Subarna's review.
- 1.4 (2026-12-13): Subarna picked Design 2, Tactical HUD, and asked for better icons. A custom tactical icon set (23 icons) is drawn and applied to the Tactical HUD mockup; it waits on Subarna's look.
- 1.3 (2026-12-13): Subarna said "theme" meant different designs, not colour shades. Four distinct Hunter System designs are below and wait on a pick. The five colour themes stay as palette options.
- 1.2 (2026-12-13): Subarna picked UI style 2, Hunter System, and asked for more theme ideas built from it. Five colour themes are below and wait on a pick.
- 1.1 (2026-12-13): Subarna picked Concept A, Hero Square. Before building, they asked for three UI redesigns built on A that look like a modern game; those are below and wait on a pick.
- 1.0 (2026-12-13): first version. Subarna sent a screenshot of the home screen and asked to see the team better, let the player move the camera, add much more detail, textures and objects to the home areas, and redo the buttons and UI. This plan holds a full review of the current screen and three concepts to pick from. Nothing is built yet.

Mockups (phone sized, the three concepts can be dragged and tapped): https://claude.ai/artifact/HHzz2CNF7Co3nsEbuw5C5D

**Status:** Concept A, Hero Square, picked (2026-12-13). Moonlit Glass picked for every screen (2026-12-13), with its 66-icon line set; the Tactical HUD set stays on the canvas for reference only. Build plan written (1.8). Build 1 under way; builds 3 and 4 follow; All five builds merged (1.12) with the current assets, ready for the new map and character art to drop in.

## Review of the current screen

Code: `unity/Assets/Ranksurge/Scripts/Game/HomeScreen.cs`, scene built by `Arena.Hometown`.

What works:

- The idea is right: a guild street where each building opens a system (Gatehouse, Summoning Gate, Lantern House, Barracks, Notice board, Arena hall), and the town grows as districts are cleared.
- The night palette, lamps and rift glow already match the Rank Surge art style.
- The "What next" pill and the badges on spots point the player at the next useful thing.

Problems:

1. **The team is hard to see.** The team is drawn as flat 2D card sprites (`Chrome.KeyBody` on a `SpriteRenderer`), tinted 35% toward their type colour, small and far back at z 6.6 to 7.8. The rigged 3D models with idle clips already exist (`Hunter3D`, `Resources/Models/<Name>`) and are only used in battle.
2. **The camera is fixed.** It sits at (0, 5.2, -10.5) looking at (0, 3.4, 12) with a slow auto drift. The player cannot look around, and the top fifth of the screen is empty black sky.
3. **Labels crowd the scene.** The 300×104 spot panels overlap each other and cover the buildings they name. The Notice board label is cut off at the edge and the Barracks sit off screen.
4. **No texture or props.** Buildings are plain boxes and balls with the flat Arena shader. The lower 40% of the screen is bare ground with no cobbles, stalls, banners or clutter.
5. **Side buttons are hard to read.** Daily, Settings, Shard Shop and Handbook are tan blocks with low contrast text, and they compete with the scene.
6. **The top bar wraps and has no identity.** Currencies wrap on narrow phones and there is no player name, rank or guild crest.
7. **The big button goes generic.** Once the story stages are cleared it only says "Breach map" instead of naming the next fight.

## Shared by all three concepts

- **3D team on home:** the four team hunters as their `Hunter3D` models with idle animations, tap one for a short card (level, rank, type, power) with a Gear button.
- **Player camera:** drag to move, pinch to zoom, limits so the town never leaves the screen, a glide back to the team when let go or on a button, and a tap versus drag threshold so dragging never opens a building by mistake.
- **Detail pass:** textured materials (stone, wood, cloth, lacquer) on the hometown buildings, plus props: lantern strings, stalls, crates, banners, puddles with reflections, cobbles, a cat. Keep it to a draw call budget that holds 60 fps on a mid phone.
- **New UI kit:** one set of panels, buttons and badges in code, every button with a custom icon (standing rule from the custom icons plan), a top bar that never wraps (player name, rank, three currencies), and a next breach button that always names the next fight.
- Any new painted art follows the Rank Surge art style block in `plans/art/style.md`.

## Concept A: Hero Square (recommended)

Street level, team up front.

- **Camera:** orbit drag about 40° to each side around the team, pinch zoom between a close team shot and a wide street shot, glides back to centre.
- **Team:** four hunters stand in an arc at the front of the square, large on screen, on soft glow rings. Tap shows the info card.
- **Area detail:** the street behind them gets the detail pass close to the camera. Buildings are reached by small diamond pins with a name and badge, not big panels.
- **UI style:** gold and dark lacquer, a slim rail of round icon buttons on the right (Daily, Shop, Handbook, Settings), a gold notched next breach button showing the stage and energy cost, a lacquer bottom bar. Cinzel for titles, Inter for text.
- **Effort:** about 3 builds (3D team and camera; pins and UI kit; detail pass). Smallest change, reuses the existing street scene and battle models.
- **Watch out for:** buildings sit farther back, so the pins have to carry them.

## Concept B: Kaelport Promenade

A side-scrolling town street.

- **Camera:** swipe left and right along the street, snapping to each building, with foreground, street and sky layers moving at different speeds.
- **Team:** stands on the Lantern House steps in the scene, plus a squad strip above the breach button with portraits, power and an Edit button.
- **Area detail:** each building gets its own facade, hanging wooden signboard and props as it scrolls into view.
- **UI style:** wood and parchment, area chip with previous and next names and dots, red lacquer breach button. Marcellus for titles.
- **Effort:** about 5 builds. Biggest rework, the scene layout is rebuilt as a strip.
- **Watch out for:** only one or two buildings are on screen at a time.

## Concept C: Lantern Plaza diorama

A bird's-eye view of the whole town.

- **Camera:** free pan with drag, pinch or +/- buttons to zoom, a button to jump back to the team.
- **Team:** gathered around the plaza fire in the middle, on small pedestals, always in the scene.
- **Area detail:** the whole town at once: canal, stalls, trees, carts, rooftops.
- **UI style:** dark glass panels with a cyan glow, round badges with counts, a cyan next breach button. Rajdhani for titles.
- **Effort:** about 4 to 5 builds. New scene layout and a new camera rig.
- **Watch out for:** hunters read small until zoomed in.

## Recommendation

Concept A. It is the biggest step toward seeing the team, it reuses the street scene and the 3D models already in battle, and it is the least rebuild. B and C can borrow its UI kit later if a second hub view is ever wanted.

## UI styles for Hero Square (1.1)

All three keep the Hero Square scene, drag camera and 3D team. They change the top bar, buttons, building pins, hunter labels, next breach button and bottom bar. Mockups are on the same canvas, under "Three UI styles for Hero Square".

1. **Moonlit Glass:** frosted glass panels with thin white edges and a soft gold accent. Player portrait with a level ring top left, currency pills with + buttons top right, a row of round glass shortcuts, a quest card bottom left and a large rounded gold breach button bottom right, floating pill bottom bar. Fonts: Marcellus and Nunito Sans. Calm and premium.
2. **Hunter System:** sharp, angled HUD in black, electric cyan and violet. Hexagon rank badge with an XP bar, slanted currency chips, angled tab buttons on the right edge, a "[ HUNTER INFO ]" window when a hunter is tapped, a long slanted cyan to violet breach button with chevrons, angled bottom tabs and faint scan lines. Font: Chakra Petch. Fits the hunter and rank theme most closely.
3. **Bold Arcade:** chunky, bright buttons with thick dark outlines, bevels and drop shadows, outlined text, green + buttons on currencies, purple shortcut tiles, a big yellow "BREACH!" button and bottom tiles where the open tab pops up. Fonts: Lilita One and Baloo 2. Playful and loud.

Every style still follows the custom icon rule.

## Hunter System colour themes (1.2)

Same angled HUD layout as UI style 2 (hexagon rank badge, slanted chips, edge tabs, hunter info window, long slanted breach button, angled bottom tabs, scan lines). Each theme changes the main colour, the second colour used in gradients, the alert colour, the font, and a light colour wash over the street scene. Mockups are on the same canvas, under "Hunter System: five colour themes". The original cyan and violet version is UI style 2 above.

1. **Void Violet:** violet with a magenta gradient on near black. Dark and royal. Chakra Petch.
2. **Red Gate:** alarm red with an orange gradient and yellow alerts. Danger and urgency. Chakra Petch.
3. **S-Rank Gold:** gold with an amber gradient on black. Prestige, like a top rank reward screen. Rajdhani.
4. **Frost Protocol:** ice white with a pale blue gradient. Cold, clean and the easiest to read. Exo 2.
5. **Toxic Rift:** acid green with a teal gradient and pink alerts. Eerie. Chakra Petch.

A theme could also change by district later (for example Red Gate inside a breach), but one theme is picked first.

## Four Hunter System designs (1.3)

Each design changes the layout, the panel and button shapes, the HUD and how the team is shown, not only the colours. All keep the Hero Square scene and drag camera. Mockups are on the same canvas, under "Hunter System: four different designs". Any of the colour themes above can be applied to the chosen design.

1. **System Windows:** the interface is a set of floating system windows with title bars (Status, Inventory, Daily quest, Hunter status). The team stands in the scene with small "[Lv 28] Kai" tags, and tapping one opens a Hunter status window with Gear and Skills. The breach is a red "A gate has opened" alert window with an Enter button. Text menu along the bottom. Fonts: Saira and Share Tech Mono.
2. **Tactical HUD:** a shooter style HUD in amber on black. Corner brackets frame the scene, a compass strip at the top slides as you turn the camera and names the buildings ahead, and a radar in the corner shows building blips. The team gets a squad bar of four cards with health bars, and a target bracket locks on the tapped hunter. The breach is a chevron "Deploy squad" button with hazard stripes. Fonts: Teko and Share Tech Mono.
3. **Hunter License:** an association office look in off white, black and red. The header is the Kaelport Hunter Association, Lantern House branch. The team is shown as four hunter license cards with photo, rank stamp, level, power and a barcode, and the tapped card lifts. Buildings are pinned paper tags, shortcuts are paper tabs on the edge, and the breach is a gate permit ticket with a tear-off stub. Fonts: Oswald and Inter.
4. **Gate Core:** a round, holographic layout in cyan and magenta. The breach is a large glowing gate core with spinning rings at the bottom centre, and Hunters, Recruit, Gear and Missions sit around it as hexagon buttons instead of a bottom bar. Each hunter stands on a glowing hexagon floor tile with a hexagon rank badge above their head. Fonts: Orbitron and Exo 2.

## Tactical HUD with custom icons (1.4)

Subarna picked Design 2, Tactical HUD, and said it needs better icons. The old mockup used thin one-line outline icons that looked generic and got lost on the dark scene. Following the custom icons plan, every element now has its own icon.

Mockups: the "Tactical HUD with custom icons" row on the canvas has the updated home screen (drag and tap work as before) and an icon sheet showing each icon large, at button size and greyed out.

Icon style:

- Drawn on a 24 by 24 grid with square corners and bold, solid shapes so they read at 16 to 24 px.
- Two tones in one colour: the main shape at full strength and a 35% fill behind it. This lets one icon take any HUD colour (amber when active, grey when not, yellow for energy, ice blue for crystals) with no second asset.
- In the mockup each icon is a CSS mask that takes the text colour. In Unity the same shapes become single-colour sprites tinted by the Image colour, with the 35% tone baked in as alpha.

The set (23):

- Bottom bar: Home (HQ with a flag), Hunters (squad of three), Recruit (rune portal with a star), Gear (sword over a shield), Missions (clipboard with a target).
- Side buttons: Daily (calendar with a check), Shop (supply crate), Events (medal on a ribbon), Mail (envelope with signal waves).
- Currencies: Energy (power cell with a bolt), Gold (coin stack), Crystals (cut gem). These replace the NRG, GLD and CRY text labels.
- Map pins: Gatehouse (wall with a portcullis), Arena hall (crossed swords), Lantern House (lantern), Summoning Gate (stone arch with a star), Notice board (board with notes). Pins are now an amber icon box with a pointer and a label, with the alert count on the box.
- Actions: Deploy (crosshair, on the Deploy button), Inspect (magnifier, on the target panel).
- Hunter roles: Striker (storm cloud with a bolt), Blade (sword with a slash), Healer (cross on a hexagon), Guard (shield with a flame). They show on each squad card and on the target panel.

Next once Subarna is happy with the icons: export the 23 icons as sprites, add them to the UI kit, and build the Hero Square home screen with the Tactical HUD.

## Every screen in the Tactical HUD (1.5)

Subarna approved the icons and asked to see every screen and page in this design. The canvas section "Tactical HUD: every screen" holds 22 phone mockups (390×844), numbered so feedback can name them:

| # | Screen | Code today |
|---|---|---|
| 01 | Title | TitleScreen |
| 02 | District map (7 districts, Old Market to Hollow Sun) | MapScreen |
| 03 | Battle (team, enemy, skills, auto and speed) | BattleScreen |
| 04 | Victory | ResultPanel |
| 05 | Defeat | ResultPanel |
| 06 | Story | StoryScreen |
| 07 | Cutscene | CutsceneScreen |
| 08 | Hunters roster | RosterScreen / HunterScreen |
| 09 | Hunter detail | HunterScreen |
| 10 | Hunter peek | HunterPeek |
| 11 | Gear | GearPanel |
| 12 | Wardrobe | Wardrobe / SkinPreview |
| 13 | Recruit | RecruitScreen |
| 14 | Summon results | RecruitScreen |
| 15 | Shard Shop | ShardShop |
| 16 | Missions | MissionsScreen |
| 17 | Expeditions | ExpeditionsScreen |
| 18 | Arena | ArenaScreen |
| 19 | Settings | SettingsScreen |
| 20 | Handbook | HandbookScreen |
| 21 | Energy refill sheet | EnergySheet |
| 22 | Bulk salvage sheet | StashSheets |

Shared kit used on every screen: top bar with back chevron and screen code, amber chevron primary button with icon and cost, outline secondary button, corner-bracket panels, hazard stripes for warnings, rank badges (S to D colours), star rows, HP and progress bars, and the bottom nav from Home.

43 new icons, same two-tone single-colour style as the first 23: back, close, settings, lock, star, star off, shard, ticket, book, auto, speed, skip, chest, timer, trophy, salvage, play, sound, music, cloud, info, filter, plus, check, retreat, attack, defence, HP, speed stat, crit, swap, wardrobe, story, expedition, map, skull, breach, level up, copy, trash, awaken, pass, rift.

The mocks use the portraits in the repo today; the new painted art from the Drive "ranksurge" folder is being swapped in by the Unity build work, and the screens take it with no layout change.

Generators: `tools/icons.py`, `tools/icons2.py`, `tools/screens_base.py`, `tools/screens1.py` to `screens3.py` (kept with the plan copies in project files).

## Reskin of the current screens (1.6)

Subarna's direction (2026-12-13): "For the redesign everything needs to be based on the current UI. for example maps are 3d". So the Tactical HUD is a skin, not a new layout. Every screen keeps the positions, elements and 3D views in the code today (`unity/Assets/Ranksurge/Scripts/Game/*.cs`, reference canvas 1080 wide, mocks at 0.361 scale), and only the look changes: corner-bracket panels, amber chevron buttons, mono labels, rank diamonds and the icon set.

The 1.5 mocks invented layouts and are replaced on the same canvas boards (the old ones stay in the canvas history). Section title: "Tactical HUD on the current screens".

| # | Screen | Code today | What the reskin changes |
|---|---|---|---|
| 01 | Title | TitleScreen | Logo, tap prompt and Settings button restyled |
| 02 | Map (3D) | MapScreen + Arena(map) | District tabs as blades with rank badges, breach markers as diamonds with a halo on the next one, info panel and right-side buttons framed |
| 03 | Battle (3D) | BattleScreen | Turn strip, stage label and SKIP/AUTO/1x/II restyled; unit labels become framed plates with HP bars; skill circles become diamond buttons; skill text in a panel |
| 04 | Victory | ResultPanel | Panel rows, loot tiles and echo offer framed |
| 05 | Defeat | ResultPanel | Same panel, red |
| 06 | Story | StoryScreen | Rows and Watch buttons restyled |
| 07 | Cutscene (3D set) | CutsceneScreen | Letterbox, gold name plate and dialogue box restyled |
| 08 | Hunters | RosterScreen | Team cards and grid cards framed, rank badges |
| 09 | Hunter detail · Stats | HunterScreen | Header, tabs, stat rows and boxes restyled |
| 10 | Hunter detail · Skills | HunterScreen | Skill rows restyled |
| 11 | Gear | HunterScreen gear tab | Worn row, detail panel and stash restyled; the item buttons sit in a 3×2 grid |
| 12 | Wardrobe | WardrobeScreen | Rows restyled |
| 13 | Recruit | RecruitScreen | Rift ring, shards panel and Call buttons restyled |
| 14 | Summon ×10 | RecruitScreen results | Cards and buttons restyled |
| 15 | Shard Shop | ShardShop | Offer rows restyled |
| 16 | Missions | MissionsScreen | Tabs, rows and daily chest restyled |
| 17 | Expeditions | ExpeditionsScreen | Trip and bench rows restyled |
| 18 | Arena | ArenaScreen | Rank panel and rival cards restyled |
| 19 | Settings | SettingsScreen | Section rules and row buttons restyled |
| 20 | Handbook | HandbookScreen | Tip rows framed |
| 21 | Energy sheet | EnergySheet | Panel restyled, over the 3D map |
| 22 | Bulk salvage | BulkSalvageSheet | Sheet restyled, over the Gear tab |
| 23 | Skin preview (3D) | SkinPreview | Bottom panel restyled around the turning model |
| 24 | Breach sheet | BreachSheet | Sheet restyled, over the 3D map |

Changed most: Battle, Map, Gear and Hunter detail, because they carry the most controls. The list screens (Story, Handbook, Missions, Settings, Shard Shop, Wardrobe, Expeditions) change least. The top bar (back, title, gold and crystal, energy on Map) and the bottom nav (Home, Map, Hunters, Recruit, Missions) match the game.

The 3D scenes use a real battle screenshot from Subarna (battle, results, cutscene set, map skyline, skin model). The map's ground is drawn to match it, so it is close to the game but not exact. Names and numbers on the mocks are examples.

Generators: `tools/reskin_base.py`, `tools/reskin1.py` to `reskin3.py` (with the plan copies in project files).

## Moonlit Glass on the current screens (1.7)

Subarna (2026-12-13): "Can we try using the moonlit theme for all pages? I wanna see how that looks instead of tactical". The same 24 screens are built a second time in Moonlit Glass (UI style 1 from 1.1), with the same layouts, buttons and 3D views. The Tactical HUD set stays as it is, so the two can be compared side by side on the canvas (section "Moonlit Glass on the current screens", boards MG01 to MG24, with the same numbers as TS01 to TS24).

The look: deep navy, frosted glass panels with soft rounded corners, gold gradient buttons, Marcellus for titles and Nunito Sans for text, round portraits and medallions in place of diamonds, a glass bottom bar with a gold pill on the active tab.

Icons: a new 66-icon line set with the same names as the Tactical set (thin strokes, round ends, one soft filled accent, small sparkles on a few), shown on the board "Moonlit Glass icon set". Either set can drop into the game, because the names match.

Generator: `tools/moon_icons.py` and `tools/moon_theme.py`, run the reskin generator with `THEME=moon`.

## Build plan: Moonlit Glass and Hero Square (1.8)

Subarna (2026-12-13), asked which style every screen should use: "Moonlit Glass". Every screen keeps its current layout, elements and 3D view, with the Moonlit Glass look and line icons on top (boards MG01 to MG24 and the icon board on the canvas). Home becomes Concept A, Hero Square, in the same style.

What the game has today: every screen is built in code with uGUI through `Ui`, `Palette`, `Chrome` (top bar, bottom nav, toast, dialog), `Art` (procedural 9-sliced sprites such as `Art.Rounded`) and `Icons` (painted sprites under `Resources/.../Icons`, 249 of them). Text uses the built-in `LegacyRuntime.ttf`. The project is on URP. So most of the look changes in a few shared files, and each screen then needs a pass for its own panels.

### Five builds

Each build is its own PR with an APK link and a test checklist, merged as checks pass.

1. **Moonlit UI kit.** Every screen changes frame at once.
   - `Palette`: navy (#0d0f1c), glass, gold (#f2c86b) and the Moonlit status and rank colours.
   - Fonts: Marcellus for titles and Nunito Sans for text (both SIL Open Font License, files and licence added under Resources/Fonts); `Ui.Font` plus a title font, no more forced capitals.
   - `Art`: glass panel (translucent navy, soft light border, top highlight, 9-sliced), pill, circle medallion, gold gradient button, round portrait mask.
   - `Ui.Button` styles (Primary gold pill, Secondary glass pill, Ghost, Danger), `Ui.Panel`, `Ui.Bar`.
   - `Chrome.TopBar` (round glass back button, Marcellus title, currency pills) and `Chrome.BottomNav` (glass bar, gold pill on the active tab), `Toast`, `Dialog`.
   - Line icons: the 66 Moonlit icons drawn to PNG by a small Python script (PIL, already on the build machine) and dropped in under the same keys for nav, currencies, systems and buttons. Painted skill, gear, status and hunter art stays as it is.
2. **Hero Square home** (`HomeScreen`, `Arena.Hometown`).
   - The four team hunters as `Hunter3D` models with idle clips, in an arc at the front of the square on soft glow rings; tap one for a glass card (level, rank, type, power, Gear button).
   - Player camera: orbit drag about 40 degrees each way, pinch zoom from a close team shot to a wide street shot, limits, glide back to the team, and a tap versus drag threshold so a drag never opens a building.
   - Round glass pins with name and badge replace the big spot panels; a right rail of round buttons (Daily, Shop, Handbook, Settings); a gold next breach button that names the next fight and its energy cost.
3. **3D screens.** Map (district tabs, node markers, info panel, side buttons), Battle HUD (unit plates, skill buttons as round medallions, turn order), Victory and Defeat, Story, Cutscene, Energy sheet and Breach sheet. The 3D scenes stay as they are; only the UI on top changes.
4. **Menu screens.** Hunters, Hunter detail (Stats and Skills), Gear and Bulk salvage, Wardrobe and Skin preview, Recruit and Summon results, Shard Shop, Missions, Expeditions, Arena, Settings, Handbook, Title.
5. **Home detail and polish.** Textured stone, wood, cloth and lacquer on the hometown buildings, props (lantern strings, stalls, crates, banners, puddles, cobbles, a cat), a check that home holds 60 fps on a mid phone, and a sweep for text that wraps or clips with the new fonts.

**App icon (1.10).** Subarna (2026-12-13): "As part of the redesign can we have a new icon for the app? Maybe kai as a S rank?" The icon is Kai's face from `kai-s-cutin.png` in a round medallion: navy night with a soft moon glow and gold rays behind, a gold ring, and a navy badge with a Marcellus gold "S" at the bottom. `tools/icons/make_app_icon.py` builds all four files in `Assets/Ranksurge/Icon` (square, round, adaptive background, adaptive foreground kept inside the 66% safe zone), and `ProjectSetup` sets the adaptive, round and legacy Android icons. Kai's face was checked at 48 to 192 px in circle, squircle and rounded masks. When the new character art arrives, one command with `--art` (and the eye and chin points) remakes it. Ships in build 1.

**Hold lifted (1.11).** Subarna (2026-12-13): "Start it with current assets". Builds 2 and 5 go ahead with today's town and hunter assets. To keep the later swap cheap: the team arc places whatever `Hunter3D` builds for each team key, with spacing taken from each model's bounds instead of fixed offsets; building pins, props and camera limits read from one hometown layout table; textures come from one hometown material set. Replacing the art means changing those references, not the screen code.

**Was on hold (1.9).** Subarna (2026-12-13): "Ok only do work that will not get impacted by the new map assets and character assets". Builds 2 and 5 touch the hometown scene, hunter models and their placement, so they wait until the new assets arrive. Builds 1, 3 and 4 only change UI overlays (panels, buttons, bars, fonts, icons, HUD) and go ahead.

Builds 1 and 2 can be looked at on their own. After build 1 every screen already has the Moonlit frame, buttons and icons, but their inner panels keep the old look until builds 3 and 4.

### Watch out for

- **Frosted glass.** uGUI has no blur. Builds 1 to 4 fake the frost with a translucent navy panel, a soft border and a top highlight, which costs nothing. A real blur (a URP renderer feature feeding a UI material) can follow in build 5 if the fake reads flat on a phone, but it costs frame time, so it is tested before it ships.
- **Wider fonts.** Marcellus runs wider than the current font, so long names and buttons may wrap; build 5 sweeps for that, and each build's checklist names the screens to look at.
- **Round portraits.** Diamonds and squares become circles; the round cards (`Chrome.KeyRound`) already exist and get the gold ring.
- **Mock versus game.** Names and numbers on the mocks are examples, and the map ground on the mocks is drawn, not taken from the game.
