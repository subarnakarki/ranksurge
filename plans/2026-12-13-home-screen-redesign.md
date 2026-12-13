# Home screen redesign (Lantern House)

**Version 1.4** · history:

- 1.4 (2026-12-13): Subarna picked Design 2, Tactical HUD, and asked for better icons. A custom tactical icon set (23 icons) is drawn and applied to the Tactical HUD mockup; it waits on Subarna's look.
- 1.3 (2026-12-13): Subarna said "theme" meant different designs, not colour shades. Four distinct Hunter System designs are below and wait on a pick. The five colour themes stay as palette options.
- 1.2 (2026-12-13): Subarna picked UI style 2, Hunter System, and asked for more theme ideas built from it. Five colour themes are below and wait on a pick.
- 1.1 (2026-12-13): Subarna picked Concept A, Hero Square. Before building, they asked for three UI redesigns built on A that look like a modern game; those are below and wait on a pick.
- 1.0 (2026-12-13): first version. Subarna sent a screenshot of the home screen and asked to see the team better, let the player move the camera, add much more detail, textures and objects to the home areas, and redo the buttons and UI. This plan holds a full review of the current screen and three concepts to pick from. Nothing is built yet.

Mockups (phone sized, the three concepts can be dragged and tapped): https://claude.ai/artifact/HHzz2CNF7Co3nsEbuw5C5D

**Status:** Concept A, the Hunter System UI and Design 2, Tactical HUD, picked (2026-12-13). Waiting on Subarna's look at the new icon set before building.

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
