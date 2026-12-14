# New maps and battle backdrops

Version 1.4 (2026-12-14)

History:
- 1.4 (2026-12-14): Subarna said yes, and PR #87 was merged (merge e98d293) with all checks green, including the floor fix.
- 1.3 (2026-12-14): Subarna asked for every fighter to stand level on the painted floor in battle. Each backdrop now has a measured floor line (54% to 74% down the painting). On painted stages the camera aims a little higher and holds still (no drift, lean or intro sweep; hit shake stays), and the painting is raised up to 15% of the screen (a mirrored copy fills the strip behind the skill bar) and zoomed only as needed, up to 1.5x, so its floor sits just above the farthest enemy's feet. Hollow Sun stage 2 is zoomed most (about 1.46x). Pushed to PR #87, which stays unmerged until Subarna's go.
- 1.2 (2026-12-14): Subarna called off the merge ("Dont merge 87 actually"). PR #87 stays open and unmerged. Review fixes pushed before that: the painting shrinks to fit when a tall route meets big safe-area insets (sides cropped as before, spots and labels kept inside the screen), and Home's breach map buttons open the world map. Waiting on Subarna for what comes next.
- 1.1 (2026-12-14): PR #87 open. Settled in the build: the painting slides up or down so the nodes clear the bars, with a dimmed copy under any uncovered edge; nodes are 130 (boss 170) to match the painted rings; the Map tab also leads from a route map back to the world map; three lamps in the district's colours light the hunters on painted stages; the menu backdrops are no longer tinted. Repo +16.5 MB net; about 38 MB of ASTC texture data in the APK. Waiting on Subarna's go to merge.
- 1.0 (2026-12-14): Subarna's brief: wire the 8 new painted maps and 28 stage backdrops from Drive (ranksurge, maps/ and root) into the district select, the district route screens and battles. Plan first, then one PR with screenshots, merged only on Subarna's go.

## The art

All 36 files from Drive are 1530 x 2720 portrait paintings (9:16). Every one is a JPEG inside a .png name, so they go into the repo as .jpg.

- maps/: map-kaelport (world map) and one route map per district: old-market, harbor-7, subway-9, skyline, red-spire, rift-core, hollow-sun.
- Root: backdrop-<district>-<stage>.png, stages 1 to 4 for each of the 7 districts. Stage 4 is the boss stage.

## Import

- New folders Assets/Resources/Art/Maps/ and Assets/Resources/Art/Backdrops/, files named as on Drive with .jpg.
- Each file is resized to 1152 x 2048 before it goes in. The import cap is 2048, so Unity would throw the extra pixels away anyway, and the repo stays smaller.
- Import settings for both folders: Sprite, no mipmaps, clamp, max size 2048, compressed, Android override ASTC 6x6.
- The PR reports the added repo size and the size in the APK.

## District select: the Kaelport world map

A new world map screen opens from the Map tab and from Home's breach map button. Kaelport fills the screen and each district has a pin where it sits on the painting (old-market at the bottom right up to hollow-sun at the top). A pin shows the district icon, its name and rank. Locked districts are greyed and tap to the same "clear the district before" message as today; the unlock rule doesn't change (a district opens when every breach before it is cleared). The next district to play pulses. Tapping an open pin opens that district's route map.

The district strip at the top of today's map screen goes away, since the world map replaces it.

## District map: the painted route

The district's route map replaces today's 3D district view. The 4 breach nodes sit on the 4 rings painted along each route, using the same node art, order, numbers, cleared ticks and breach sheet as today. Node positions are stored as fractions of the image, measured from each painting.

- Most routes climb from the bottom of the painting to the boss at the top.
- Subway-9's route runs down from the station at the top to the cavern mouth at the bottom, so its boss node is at the bottom.
- Rift-core's painting has a fifth ring at the very bottom; it is left as the entry point and the four breaches use the four rings above it, with the boss on the throne.

The back arrow returns to the world map. The bottom district panel becomes a small card on the left (rank, daily quest, team power) so it doesn't cover the route. Daily, Settings and Arena stay where they are. The image is placed so all four nodes stay between the top bar and the bottom nav on any phone shape.

## Battles: one backdrop per stage

Breach N of district D shows backdrop-D-N behind the 3D arena, full-bleed and cropped to fill the screen without stretching. The 3D sky, buildings and stage props are not drawn in these battles. The hunters and enemies still stand on an invisible floor that keeps their shadows and the battle ring, so they sit in the painted scene. The HUD's existing dark band keeps the lower third readable.

Arena (PvP) battles, cutscenes and the wardrobe keep the 3D arena as they are.

## Removed and replaced

- old-market-map.jpg (unused).
- The seven <district>-bg.jpg menu backdrops. Menus that used them (arena, handbook, missions, recruit, settings, wardrobe, roster) now use the district's stage 1 backdrop.
- tools/art/import_art.py is updated for the new names.

## Check

The capture workflow takes screenshots with the UI on: the world map, two district maps (old-market and subway-9), and a battle in every district at stage 1 and stage 4 (14 shots). They go in the PR with a table of every stage and its backdrop.
