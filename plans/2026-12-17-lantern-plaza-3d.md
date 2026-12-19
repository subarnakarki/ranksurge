# Lantern Plaza in 3D (the home screen's open world)

**Version 1.4** · history:

- 1.4 (2026-12-19): Subarna chose to skip Meshy ("Skip Meshy"), so no credits are spent and the square goes into the game as built in Blender. The Unity build bakes the Blender lighting instead of rebuilding it: the lantern light, glow and painterly grade are baked into three atlases (the cobbles round the team, the rest of the square, the outer town), the geometry ships as one small binary mesh file read at runtime (no FBX importer, so no unit or axis surprises), and a painted sky ring from reference 1's skyline replaces the skyline cards. The game adds the sea, eight lamps for the hunters and the wet cobbles, the building pins and a pennant per district cleared. Details in Build steps, step 4.
- 1.3 (2026-12-19): all five views rendered again with Kai's fixed model from main (PR 170). His left thigh no longer stretches. The fix left holes along his jacket hem, at both hips, visible even in his rest pose and not in the model before the fix; pictures in `plans/art/lantern-plaza/blockout-v3/`. That repair belongs with the hunter model fixes, and the eye-level view gets rendered again once it lands.
- 1.2 (2026-12-17): lighting and painterly pass after Subarna's notes ("needs better lighting and more of the dark painterly theme", and the sky landmarks should look like the actual visuals). Warmer window and lantern light with glowing paper lanterns, wetter cobbles, moon backlight and a stronger key on the team, blue depth mist, bloom, Kuwahara brush strokes, teal shadows and warm highlights, a vignette. The eye-level sky is now a card cut from his own reference 1 (cranes, towers, rift, eclipse, observatory, Red Spire), the way the Unity skyline cards will work; the Red Spire was moved and raised so it shows over the roofs in the right view, with searchlight beams there and over the harbor and sea. Renders in `plans/art/lantern-plaza/blockout-v2/`. Kai still uses the current model; his fix is in its own task.
- 1.1 (2026-12-17): blockout built in Blender (procedural houses, props, lantern strings and skyline, the four starter hunter models in their idle pose) and rendered from all five reference angles. Renders in `plans/art/lantern-plaza/blockout/`. Asked Subarna for the Meshy credit cap.
- 1.0 (2026-12-17): first version. Subarna sent five final Gemini views of the Lantern House plaza in Old Market, Kaelport (eye-level face-on with the team, right view, top-down aerial, left view, back view down to the sea) and asked to build the plan, create the 3D view, and show a rendered version once done. Nothing in the game changes until the render is approved.

**Status:** lighting pass rendered with Kai's fixed model (five views in `plans/art/lantern-plaza/blockout-v3/`). No Meshy: Subarna chose to build with the modular buildings (2026-12-19). The Blender build scripts live in the project files under `ranksurge-plaza/scripts/` and move into the repo with the Unity PR.

## What we are building

A small, ground-level 3D square inside Kaelport, replacing the box-and-ball Hero Square set built by `Arena.Hometown` and `Arena.HometownDetail`. The team of four stands in the middle of a rain-wet cobbled square, the Lantern House rises behind them, and every building around the square opens a system, as today. The five images are references, not one model: the aerial view sets the layout, the four street views set heights, materials and the skyline.

Reference images (Subarna, 2026-12-17), stored in `plans/art/lantern-plaza/`:

| # | View | Sets |
|---|---|---|
| 1 | Eye level, face on, team in front | Lantern House look (two storeys, black pagoda roof, lantern rows, guild banners, wooden stairs), the Gatehouse portal at the left, notice board and weapon rack at the right, the far skyline |
| 2 | Right side | Barracks (half-timbered, dark slate roof, weapon rack, door), notice board with a small tiled roof, arena tower, Red Spire on its hill |
| 3 | Top down | The layout below |
| 4 | Left side | Striped-awning stall house, the Gatehouse wall and its golden portal, harbor wall with the Harbor 7 cranes beyond |
| 5 | Back (looking south) | The market street running downhill between stall houses to the sea |

## Layout (from the aerial view)

Units are metres, x east, z north, origin at the middle of the team. A hunter is about 1.8 m tall.

| Piece | Centre (x, z) | Size | Home spot |
|---|---|---|---|
| Team of four | (0, 0) | arc 6 m wide | tap a hunter for the info card |
| Lantern House (guild hall) | (0, 15) | 12 × 9 m, ridge 13 m, stairs out to z 9.5 | `house` → Expeditions |
| Gatehouse wall and portal | portal at (−10, 16.5), wall from (−22, 12) to the hall's west side and on north | wall 6 m, towers 8.5 m | `gate` → Breach map |
| Standing stones (Summoning Gate) | (−12, 9) | ring of 8 stones, radius 3 m, glowing crystal | `summon` → Recruit |
| Barracks | (8.5, 10), turned 30° to face the square | 7 × 9 m, two storeys | `barracks` → Hunters |
| Notice board | (6.5, 3) | 2.6 m wide, small tiled roof | `board` → Missions |
| Arena tower | (13, 23) | round, radius 6 m, 10 m tall, terraced seats inside | `arena` → Arena tickets |
| West stall houses | (−12.5, −1) | two houses, striped awnings facing the square | props |
| East long house | (11.5, 0) | 7 × 11 m | props |
| South houses and market street | street x −2.5 to 2.5, from z −9 down to the quay at z −27 | stall houses on both sides | props, camera looks down it |
| Quay and sea | z < −27 | stone quay, dark water | backdrop |
| Lantern strings | across the square and the street | about 60 paper lanterns | lighting |

The ring of houses closes the square on every side, so the 360° orbit from the [home 360 camera plan](2026-12-15-home-360-camera.md) never looks into empty space. The south street is the one long view, and it ends at the sea.

## Far skyline (backdrop, not walkable)

Painted or low-poly silhouettes placed 120 to 400 m out, so they read from every orbit angle:

- North west: Harbor 7 cranes and the docks over the water, Skyline Towers (the twisted glass tower and the helipad tower).
- North: the floating purple rift rock above the city.
- North east: the snowy mountain with the observatory, the eclipse sun with lightning, and the Red Spire castle on its hill with two searchlights.
- South: the sea and far hills with a few town lights.
- A dark storm-cloud sky dome, painted to match the reference clouds.

In Unity the skyline is a ring of camera-facing painted cards plus a sky dome, so it costs a handful of draw calls. The cards are cut from the references and `map-kaelport.jpg`, painted over where needed.

## Where each piece comes from

| Piece | Source | Why |
|---|---|---|
| Lantern House, Barracks, Gatehouse portal arch, arena tower, one half-timbered house type, one stall | Meshy image-to-3D (static, no rig) from single-building crops of the references, cleaned up to a clean front view first | They carry the look and are seen up close |
| Other houses | Modular kit built in Blender: plaster walls, timber beams, tile roofs, chimneys, windows, awnings, in 3 to 4 variants by scale and colour | Many copies, cheap, consistent |
| Walls, towers, stones, cobbles, quay, stairs | Modular geometry and tiling textures | Simple shapes |
| Props: crates, barrels, sacks, fruit stalls, weapon rack, notice board, lamp posts, lanterns and strings | Modular geometry | Many small pieces, batched |
| Team | The existing rigged hunters (`Hunter3D`, `Models/Hunters/<id>`), idle clip | Already in the game |
| Far skyline | Painted cards and a sky dome | Never seen up close |

Meshy work follows the usual pipeline (API pool, image-to-3D, remesh to a phone budget, 2K base and 1K normal textures). It is optional: the preview render is built entirely from modular geometry first, so Subarna can judge whether the hero buildings need Meshy at all.

**Credit estimate (API pool):** 6 hero pieces × (about 9 for a clean single-view image + 30 for image-to-3D + 5 for remesh) ≈ 265, plus one retry each for two pieces ≈ 80, so a cap of 350. No credits are spent before Subarna sets a cap.

## Look and lighting

- Night, wet stone, warm lantern light against a cold blue sky, matching the references and the Rank Surge art style in [art/style.md](art/style.md).
- Light: a weak cold moonlight from the north west, warm point lights at the Lantern House, the lamp posts and the lantern strings, a golden glow at the Gatehouse portal, a green-white glow at the summoning crystal, red at the Red Spire.
- Wet cobbles: a puddle mask on the ground material, with reflections from a reflection probe over the square (no realtime planar reflections, for phones).
- Ink feel: a thin dark outline on buildings (an inverted-hull outline on the hero pieces only) and flat-ish shading with a painted texture on walls and roofs.
- Light fog toward the street end and the skyline, so the far pieces sit back.

## Camera and taps

- Keeps the Hero Square camera: orbit around the team, pinch zoom from the team close-up to the wide square, glide back to the team. The numbers in `HometownLayout` (pivot, reach box, distances) are refitted to the new square in the Unity build.
- Opening shot matches reference 1: eye level, about 9 m south of the team, looking north at the Lantern House.
- Each building keeps a named spot for its pin (`house`, `gate`, `summon`, `barracks`, `board`, `arena`), and each hero building gets a collider so a tap on the building itself opens it, with the same tap-versus-drag threshold as now.
- District banners on the Lantern House and stalls that reopen per district cleared carry over from the current set.

## Budget (mid-range Android phone, 60 fps)

- Square and street: under 120k triangles, 6 to 8 materials after atlasing, static batching as today.
- Hero pieces: up to 15k triangles each after remesh, 1K textures (2K for the Lantern House).
- Lights: one directional plus baked or vertex-lit lantern glow; at most 4 realtime point lights near the team.
- Skyline: under 20 draw calls.

## Build steps

1. **Plan and references** (this doc, the five references in `plans/art/lantern-plaza/`).
2. **Blockout and preview render** (Blender, outside the game): the full layout from modular geometry, the four starter hunters in the middle, lights and skyline. Renders from the eye-level and top-down angles of references 1 and 3, plus the right, left and back views. Shown to Subarna before anything goes into the game.
3. **Hero pieces** (after the cap): Meshy image-to-3D for the pieces Subarna wants upgraded, swapped into the blockout and rendered again.
4. **Unity build (PR):** `tools/plaza/export_unity.py` bakes the square from `plaza.blend` into `Resources/Models/Hometown/`:
   - `plaza.bytes`: the square's triangles (about 170k) in game space, team centre at (0, 0, 7.2), split into parts of under 65,000 corners with 16-bit indices; read by `Core/PlazaMesh.cs`, which the plain dotnet tests check.
   - `plaza-ground.png`, `plaza-core.png`, `plaza-ring.png`: 2048 px atlases with the Cycles light and colour, tone mapped, brushed (Kuwahara) and graded like the preview renders. The cobbles round the team get their own atlas so they stay sharp at the close-up.
   - `plaza-sky.png`: the sky ring, made by `make_sky.py`: storm clouds, reference 1's skyline in the north, far hills over the sea in the south.
   - In the game, `Arena.BuildPlaza` (`ArenaPlaza.cs`) puts the meshes in with the `Ranksurge/PlazaBaked` shader (baked colour, distance mist, wet highlights from the lamps on the cobbles), the sea, the sky ring that follows the camera, eight lamps for the hunters, the building pins and the district pennants. Without the assets the old street is built, as before.
   - `HometownLayout` is refitted: the opening shot sits at the mouth of the market street, 9 m south of the team (distance 11.5), the free box has its own east and west room, and the camera may back down the street while it stays in it.
   - In-engine screenshots come from a new `HomePlaza` capture (front, wide down the street, east, back, west, top), as the repo's screenshot rule asks. Merged as checks pass, with a test checklist, and an APK link after the main build.
   - The phone budget above said 120k triangles for the square; the baked square is about 170k, all unlit, in nine draw calls. Building colliders for tap-a-building are left for later; the pins work as today.

## Open questions

- None open. (Meshy: skipped, 2026-12-19.)
