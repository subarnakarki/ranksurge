# Performance review: stutter, frame rate and memory

**Version 1.0** · history:

- 1.0 (2026-12-23): first version. A read-through of the code, shaders, import settings and model files. Nothing is built yet.

**Status:** review only, waiting on the owner's pick. This is the "performance" half of item 3 in the
[improvement plan](2026-12-12-improvement-plan.md), which is still marked not started there. App size is not covered here.

**Goal.** Get to a battle that holds 60 frames per second on a mid-range Android phone without visible hitches, still holds it
after 15 minutes of play, and to lists that open without a freeze. 60 FPS leaves 16.7 ms per frame. Aim for about 12 ms of
work, so the phone has room when it warms up.

**How to read this.** No profiler can run where this review was done, and nobody has measured the game on a phone yet.

- **Verified** means it can be read directly in the code or counted in the files.
- **Suspected** means the cost on a phone is reasoned, not measured. Every millisecond figure here is an estimate.

The ranking is by likely effect on the player. The baseline (step 1 below) can reorder it.

## Summary

| # | Finding | Where it is felt | Effort | Risk |
|---|---|---|---|---|
| 1 | Portraits and music are computed on the main thread the first time they are needed | Freeze opening Hunters; freeze entering the first battle | M | Low to medium |
| 2 | Heavy per-pixel work at full native resolution | Steady frame rate and heat in battle and on Home | M | Medium (look) |
| 3 | The whole interface is one canvas, and battle changes it every frame | Steady frame rate in battle | M | Low to medium |
| 4 | Up to about 520,000 triangles in a battle, with hand weapons as dense as bodies | Steady frame rate in battle | S to M | Medium (look) |
| 5 | Memory only grows during a session | Late stutter, the game closing in the background | M | Medium |
| 6 | First-use hitches from effects and shaders | First shield, first ultimate, first new effect | S to M | Low |
| 7 | Damage numbers, status chips, turn strip and flashes are built and destroyed each time | Small spikes on area hits | M | Low |
| 8 | Skirt and coat physics runs up to 3 times per frame at high speed | 2x and 3x battles with several cloth hunters | S to M | Medium (look) |
| 9 | Hunters and Gear rebuild everything on each tap | Lag on equip, filter, slot pick | M | Low |
| 10 | Home: full-screen lamp loops, and a first-open mesh build | Home frame rate and first open | M | Medium (look) |
| 11 | Small per-frame allocations and save work | Minor | S | Low |

## Current settings, and what is already good

Paths below are under `unity/Assets/Ranksurge/Scripts/` unless they start with another folder.

| Setting | Value | Evidence |
|---|---|---|
| Frame cap | 60, vSync off, never sleeps | `Game/App.cs:53-56` |
| Resolution | Native (`renderScale = 1`), no cap for 1440p phones | `Editor/ProjectSetup.cs:83` |
| HDR / MSAA | HDR on, MSAA off | `Editor/ProjectSetup.cs:81-82`, `Game/App.cs:103-104` |
| Post-processing | Bloom, vignette, tonemapping and colour, on every screen | `Game/PostFx.cs:38-54` |
| Skinning | 4 bones per vertex, on purpose | `Editor/ProjectSetup.cs:56`, `Game/App.cs:62` |
| Quality options | None in Settings | search of `Game/SettingsScreen.cs` |

Already good, all verified:

- Particles use one shared emitter per kind, capped at 1,500 (`Game/Fx.cs:34-42`), not one object per effect.
- No real-time Unity lights are created and shadow casting is off on models and arenas (`Game/Hunter3D.cs:105`,
  `Game/MonsterModel3D.cs:74`, `Game/Arena.cs:1342`), so there should be no shadow-map pass.
- Each model's material is freed with the model (`Game/Hunter3D.cs:100`, `Game/MonsterModel3D.cs:69`).
- Imported meshes are not kept readable, and paintings and Home atlases use ASTC 6x6 (`Editor/ProjectSetup.cs:252`, `:277`).
- Full-size portrait copies are freed straight after use (`Game/Art.cs:565-571`).
- `Ui.Image` and `Ui.Text` turn touch hits off by default, and there are no layout groups in `Game/`.
- The stash already shows 60 items at a time (`Game/GearUi.cs:218`), and Auto-equip was fixed in PR #70.
- `Camera.main` is not looked up per frame. A battle has at most 4 allies and 3 enemies (`Core/Battle.cs:25`).

## Findings

### 1. Portraits and music are computed on the main thread at first use

**Verified.**

- **Round portraits.** Each hunter's round is cut from the full portrait in C#: a full-size copy read back from the GPU,
  then a loop over 512 x 512 = 262,144 pixels (`Game/Art.cs:544-559`, `:588-613`). It runs once per hunter per app run.
- **Hunters list.** Every owned hunter's card is built at once and each asks for its round (`Game/RosterScreen.cs:165-169`,
  `:194`). There are 50 hunters in `Core/GameData.cs`, so a full collection is about 13 million pixels in one frame.
  Each round then stays in memory uncompressed at 1 MB.
- **Battle music.** The battle track is synthesised the first time a battle opens, inside `Music.Update`
  (`Game/Music.cs:40-44`, `:129`). That is about 2.0 million note samples and 10 million sine or exponential calls. The
  city track, made at first launch of each run, is about 3.4 million samples and 13 million calls. All sound effects are
  also synthesised in `App.Awake` (`Game/App.cs:70`).
- **Awakened hunters.** The gold portrait is a loop over about 685,000 pixels with several maths calls each
  (`Game/Art.cs:646-683`). It is made when the unit is built (`Game/UnitView.cs:159`), even though a hunter with a 3D model hides that flat
  picture (`_body.enabled = false`, `Game/UnitView.cs:201-224`). Its other use is the ultimate cut-in.

**Suspected.** Tens of milliseconds per portrait, so a full Hunters list could freeze for one to several seconds. The
music likely costs a few tenths of a second at the start of the first battle, on top of loading the models.

**Frequency.** Once per item per app run. This is a freeze, not a frame rate problem.

**Proposed change.**

1. Synthesise music on a background thread and only create the clip on the main thread. The note maths touches no Unity
   objects. Start the battle track while the title or Home is showing.
2. Generate the rounds at build time from the one source portrait, using the same crop code, as compressed 256 px
   textures. They stay generated and out of the repo, so the one-image rule in
   [one-image portraits](2026-12-18-fullbody-portraits-one-image.md) still holds. The capture setup must generate them too
   (AGENTS.md model rule 12). Until then, a cheaper stopgap is to build one or two per frame with a placeholder.
3. Make the awakened portrait only when a cut-in needs it, prepared during the battle's opening.

**Effort** M (music alone is S). **Risk** low for music. Low to medium for rounds: `PortraitRoundTests` covers the crop, and the
smaller size needs in-engine captures.
**Confirm with** a CPU timeline of first open: `Music.Update`, `Texture2D.ReadPixels`, `Texture2D.Apply`, and total
frame time when Hunters opens with a full collection.

### 2. Heavy per-pixel work at full native resolution

**Verified.**

- The 3D view renders at native resolution with HDR and four post effects on every screen (table above). A 1440 x 3200
  phone draws 1.8 times the pixels of a 1080 x 2400 one.
- The hunter shader runs an 8-lamp loop per pixel with full-precision maths and samples up to 4 textures, including the
  face texture for models that have none (`unity/Assets/Resources/Shaders/Hunter.shader:113-152`). Painted battles set only
  3 lamps (`Game/Arena.cs:328-330`); the rest are skipped inside the loop.
- Painted battles add a 110 x 70 unit see-through floor whose shader loops over 8 shadow slots per pixel
  (`Game/Arena.cs:315-324`, `ArenaShadow.shader:48`), on top of the painting.
- Flashes and beams ignore depth and stack up (`Additive.shader:13-16`). The smoke and sprite shader takes 5 samples for
  the outline (`SpriteFx.shader:52-56`).
- The hunter and arena shaders can discard pixels for the dissolve (`Hunter.shader:109`, `Arena.shader:114`).

**Suspected.** The graphics chip, not the processor, is the limit in battle on mid-range phones, and it is the main
source of heat. The discard may also stop the chip skipping hidden pixels, even when no one is dissolving.

**Frequency.** Every frame.

**Proposed change, one at a time, measured between each.**

1. Cap the 3D view at 1080 pixels wide on sharper phones. The overlay interface keeps native sharpness.
2. Pass the real lamp and shadow counts to the shaders, sample the face texture only when there is one, and use half
   precision for colour.
3. Move the dissolve into a separate shader variant used only while a unit appears or dies.
4. If still over budget, add a Graphics setting (High, Balanced) that lowers render scale and bloom size.

**Effort** M. **Risk** medium: it can change the look, so each step needs before and after in-engine captures, and the
owner's phone is the final check.
**Confirm with** GPU frame time in a fixed battle at scale 1.0 and 0.75. If GPU time drops with scale, this is the limit.

### 3. The whole interface is one canvas, and battle changes it every frame

**Verified.**

- The game makes one canvas for everything (`Game/App.cs:160`). Only the recruit overlay, hunter peek and tutorial add their own.
- While the game waits for a move, the active unit's name and every targetable enemy's name pulse (`Game/UnitView.cs:616-622`).
  Each new colour regenerates that text, with its shadow copy, so the canvas changes every frame.
- During actions, damage numbers, bars and plates move or resize on the same canvas.
- Plate position, scale and tap area are also written every frame (`Game/UnitView.cs:415`, `:424`, `:489`). With the camera held still,
  most of those writes repeat the same value and should be cheap.
- Damage numbers carry an outline and a shadow (`Game/BattleScreen.cs:1200`), which makes about 10 times the
  letter geometry of plain text.
- `App.WorldToRect` searches for the parent canvas on every call (`Game/App.cs:269`): 3 calls per unit per frame, about 21 in a full battle.

**Suspected.** Any change makes Unity re-batch that canvas, so the skill panel, turn strip and top bar are paid for again
when only a name or a damage number changes.

**Frequency.** Every frame of every battle. Pulsing dots do the same on Home and Hunters (`Game/MapScreen.cs:276-285`).

**Proposed change.** Give moving parts (plates, pop-ups, cut-in) their own nested canvases, apart from the skill panel and
header. Write positions, scale and colour only when they change. Remember the canvas instead of searching. Use one outline, or
the outline without the extra shadow, for damage numbers.

**Effort** M. **Risk** low to medium: draw order and touch need checking, because nested canvases need their own raycaster.
**Confirm with** `Canvas.SendWillRenderCanvases` and `Canvas.BuildBatch` time per frame while waiting for input, before and after.

### 4. Triangles: hand weapons as dense as bodies

**Verified** by counting the FBX files.

| Set | Files | Median | Highest |
|---|---|---|---|
| Hunters | 55 | 30,004 | 67,225 (wren) |
| Monsters | 28 | 32,131 | 40,000 (boss-drake, boss-ant) |
| Weapons | 51 | 6,000 | 31,524 (coralie-harp) |

- Eight hunters are at 55,000 to 67,000: wren, juno, calla, mags, coralie, eira, amara and mirelle.
- 18 weapon props are over 10,000 while most of the others are 6,000. Kai's six blades are 21,900 to 26,100 each.
- Kai at S rank: 34,940 body + 25,988 blade + 14 chain links x 1,134 = **about 76,800**, plus 14 separate chain objects
  (`Game/Hunter3D.cs:272-278`).
- Some dense weapons are drawn twice. Wren holds two 26,946-triangle picks, for a total of **about 121,000**. The picks alone
  outweigh most whole hunters (`Game/Hunter3D.Weapons.cs:521-523`). Juno, with two 30,480-triangle drones, comes to about the same (`:355-362`).
- A typical battle of 4 median hunters with 6,000-triangle weapons and 3 median monsters is about 240,000. A heavy team (Kai, wren, juno,
  calla) against three of the densest enemies is about 520,000.
- There are no lower-detail versions of any model.

The performance skill's rule of thumb is 5,000 to 20,000 per mobile character.

**Suspected.** Cost scales with this on older phones, mostly in the vertex and skinning stage. Tiny triangles also make
finding 2 worse, since a hand weapon covers few pixels.

**Frequency.** Every frame.

**Proposed change.** First, reduce the 18 dense weapons to about 6,000, like the others. Second, bring the eight dense hunters to about
30,000. Third, draw Kai's chain as one skinned mesh or with instancing, if the count of draws matters in the baseline.

**Effort** S for weapons, M for bodies. **Risk** medium: needs in-engine captures of every changed model, prop scale checks (rules 6, 7 and
12), and hunter bodies must keep their weights. Do not touch bodies until the baseline says triangles matter.
**Confirm with** GPU time with the heavy team against a light team at the same resolution, and `Triangles Count`.

### 5. Memory only grows during a session

**Verified.**

- The scene never changes, and nothing in `Game/` calls `Resources.UnloadUnusedAssets` or listens for Android's low-memory warning.
- Loaded art, sprites and generated rounds stay in static lists for the whole run (`Game/Art.cs:16-17`).
- Materials are made and never freed at `Game/Arena.cs:362`, `:897`, `:911`, `:1236` and `:1373` (towers, houses, awnings and every glow in
  a 3D arena) and `Game/Hunter3D.cs:258` (one per Kai built). Destroying the object does not free them.
- Each model brings a 2048 colour map and two 1024 maps, with mipmaps (`Editor/HunterModelSetup.cs`, `RigModel` textures).

**Suspected.** Roughly 8 MB of textures per model. The shipped APK uses ETC2 for these maps ([build size review](2026-12-23-build-size-review.md)), so this is still an estimate. A battle would then hold about 60 MB of
body textures, and each new hunter or monster seen adds to it. Leaked materials are small; the textures are the larger part.

**Frequency.** Grows per new model, portrait and backdrop seen; materials grow per 3D arena opened.

**Proposed change.** Free the listed materials with their objects, using the existing `OwnedMaterial`. After leaving a battle, during the
screen change, drop portraits and backdrops that are not in use and call `UnloadUnusedAssets`. Do the same on a low-memory warning. Consider
1024 colour maps for ordinary monsters after a visual check.

**Effort** M. **Risk** medium: the unload is itself a hitch, so it must sit behind a transition, and cached sprites must be dropped before
their textures.
**Confirm with** total memory, texture memory and material count at Home at the start, and after 10 battles in different districts.

### 6. First-use hitches from effects and shaders

**Verified.**

- Effect textures are drawn pixel by pixel in C# when first needed (`Game/Art.cs:179-240`). The largest are the shield hexagon (65,536 pixels
  with a 25-step loop each, `:201`) and the cut-in speed lines (131,072 pixels, `:311`).
- Emitters and their materials are also built on first use (`Game/Fx.cs:34`, `:85`).
- Boss cut-in art loads on the main thread as the cut-in starts (`Game/BattleScreen.cs:600`, `:699-703`). Ally cut-in art is already loaded when the
  unit is built.
- No shader or pipeline warm-up exists.

**Suspected.** A visible stop at the first shield, the first ultimate and the first use of each effect, mostly from pipeline creation.

**Frequency.** Once per effect per app run, but always at the most dramatic moment.

**Proposed change.** During the battle's opening, prepare the effect textures, emitters and cut-in art the two teams can use, spread over
several frames. Then trace a set of pipeline states on a phone and warm them up at boot, if the baseline shows
pipeline creation. That Unity feature is still marked experimental, so it goes last.

**Effort** S for textures and art, M for pipelines. **Risk** low.
**Confirm with** `Shader.CreateGPUProgram`, `CreateGraphicsPipelineImpl` and `Loading.ReadObject` in the frame of the first shield and ultimate.

### 7. Built and destroyed each time instead of reused

**Verified.**

- Every damage number is a new object tree, a coroutine and a destroy (`Game/BattleScreen.cs:1195-1212`). Status pop-ups are the same (`:1216`).
- `RefreshUnits` clears and rebuilds every living unit's status chips, even when nothing changed (`Game/BattleScreen.cs:864-873`, `Game/UnitView.cs:536-560`).
- The turn strip destroys and rebuilds up to 8 portraits, each with a 5-image type badge (`Game/BattleScreen.cs:1153-1184`).
- Flashes, lines, bolts and projectiles are new objects (`Game/Fx.cs:148-219`), and most skill effects use several.

**Suspected.** A few milliseconds of spike when an area skill hits everyone, plus steady garbage that brings collection forward.

**Frequency.** Per hit, per action and per turn. Not per frame.

**Proposed change.** Skip chips that have not changed. Reuse 8 fixed turn-strip slots. Then pool damage numbers and flashes, if the baseline shows
spikes on area hits. Pooled objects must be reset fully, including on `Fx.ClearAll`.

**Effort** S for chips and strip, M for pools. **Risk** low.
**Confirm with** `GC.Alloc`, `Instantiate` and `GC.Collect` on the frame of an area skill at 3x speed.

### 8. Skirt and coat physics

**Verified.**

- 26 of the 55 hunter files have cloth bones (more than the plain 24 to 28).
- Each runs its cloth on the main thread in 1/60 s steps, up to 3 per frame, with 5 passes per step
  (`Game/HunterCloth.cs:17-18`, `:197-200`, `:226`).
- Steps follow game time, so 2x speed means about 2 steps per frame at 60 FPS and 3x means 3. A slow frame also asks for more steps. The limit of 3 stops it running away.

**Suspected.** A noticeable slice of processor time only with three or four cloth hunters at 2x or 3x.

**Frequency.** Every frame per cloth hunter.

**Proposed change.** Only if measured: at 2x and above, use fewer passes, or move the solver to Burst jobs. The same solver is mirrored in
`tools/models/cloth_sim.py`, so both must change together.

**Effort** S for fewer passes, M for jobs. **Risk** medium: cloth clipping was fixed with care, so captures are needed.
**Confirm with** `HunterCloth.LateUpdate` time with four cloth hunters at 1x and 3x.

### 9. Hunters and Gear rebuild everything on each tap

**Verified.**

- Hunters builds every card at once, about 15 images and texts each, so roughly 750 for 50 hunters
  (`Game/RosterScreen.cs:165-231`). Picking a slot, cancelling or swapping rebuilds the whole screen.
- Gear calls `App.Show` on every equip, filter and "Show more" (`Game/GearUi.cs:230`, `:559-570`). That destroys and
  rebuilds the page with at least one page of up to 60 tiles.

**Suspected.** A short hitch per tap, and heavier scrolling because the cards share the one canvas in finding 3.

**Frequency.** Per tap, and per frame while scrolling.

**Proposed change.** On equip, update only the worn row, the detail and the changed tiles. In Hunters, reuse only the rows on
screen and give the list its own canvas.

**Effort** M. **Risk** low, with checks for scroll position, NEW tags and red dots.
**Confirm with** frame time on the equip tap and while scrolling a full Hunters list.

### 10. Home

**Verified.**

- The square is about 170,000 triangles in nine draws, above its own 120,000 budget, as the
  [Lantern Plaza plan](2026-12-17-lantern-plaza-3d.md) already records. Four team models are added.
- Its shader runs one 8-lamp loop for glow and another for wet highlights with a power function each
  (`PlazaBaked.shader:73`, `:90`). Eight lamps are active on Home.
- The mesh is read and built on the main thread the first time Home opens (`Game/ArenaPlaza.cs:28-75`), then kept.
- The camera sways when idle, so all pins move and the canvas re-batches even when nobody is touching (`Game/HomeScreen.cs`, `Tick` and `PlaceSpots`).

**Suspected.** Limited by the graphics chip, like battle. Home is also where players leave the phone sitting, so heat matters.

**Proposed change.** Take the resolution cap from finding 2 first. Then skip lamps that cannot reach a mesh part, and drop
Home to 30 FPS after about 20 seconds without a touch. Read the mesh file on a background thread.

**Effort** M. **Risk** medium: captures needed for shader changes.
**Confirm with** GPU time on Home at the wide shot, and the length of the first Home open.

### 11. Small things worth tidying in passing

All **verified**, all expected to be minor:

- Battle allocates a little each frame: the plate layout array (`Core/ScreenLayout.cs:88`), a skill lookup while waiting for
  input (`Game/BattleScreen.cs:1003`), and unit views passed as an interface (`:1018`). Home does the same for pins (`Core/ScreenLayout.cs:35`).
- Material values are set by text name for every model renderer every frame (`Game/UnitView.cs:632-665`). Cache the IDs and skip units that have not changed.
- Each save turns the whole save into text, compares it, then writes to disk on the main thread (`Game/App.cs:296-345`). It runs after actions and battles, not
  per frame. Check its time with a large stash before changing anything.

**Effort** S. **Confirm with** `GC.Alloc` per frame while a battle waits for input. The goal is 0 bytes.

## What to leave alone

- **4-bone skinning.** Lower settings tore skirts and hips ([re-rig plan](2026-12-20-eira-odette-rerig.md)).
- **The particle system, model materials, stash paging and Auto-equip search.** Already done well.
- **One-time work at screen open** that is small, such as `Resources.Load` checks and finding bones when a unit is built.
- **Coroutines and tweens.** They allocate when they start, not per frame.
- **Tests and capture settings.** Measure the game's own pipeline, and never loosen a test to gain speed.
- **The look.** Nothing here should change the art direction. If a step shows in the captures, it goes back.

## Step by step: a baseline on your phone

**Now, with the installed game (about 20 minutes).** This finds the visible stops. It cannot say which part caused them.

1. Charge above 50%, unplug, close other apps, and turn off battery saver. Note the phone model.
2. If your phone has a game overlay with an FPS counter (Game Dashboard on Pixel, or the maker's own game tool), turn it on for Ranksurge.
3. Turn on Android's screen recorder, then force close the game and open it.
4. Wait on Home for 30 seconds. Open Hunters and scroll to the bottom. Open one hunter, then Gear, and equip an item.
5. Play one story battle at 1x, then the same battle at 3x on Auto. Use a shield and an ultimate if you can.
6. Keep playing battles for 15 minutes, then repeat the first battle.
7. Note any freeze you saw, and the lowest FPS in the first and last battle. Send the recording and notes.

**After PR 1, for real numbers.** PR 1 adds a hidden readout. Do steps 1 to 6 three times and send the summary screen. It
shows typical, slowest 5% and slowest 1% frame times, processor and graphics time, the longest freeze per screen, garbage collections and memory.

**Optional, with a computer.** Install the development build from PR 1, connect by USB, and an agent or developer can read the markers named above in Unity's Profiler.

## Suggested PR split

Each PR has its own dated plan, one reviewer who is not the author, and before and after numbers from the same battle.

| PR | Contents | Findings | Effort | Captures needed |
|---|---|---|---|---|
| 1 | Hidden performance readout, frame timing in builds, an optional development build in CI | Baseline | S to M | No |
| 2 | Music off the main thread, awakened portrait only when needed, effect textures prepared at battle start | 1, 6 | S to M | No model change |
| 3 | Round portraits generated at build time | 1 | M | Yes, UI |
| 4 | Battle interface: separate canvases, write only on change, chips and turn strip reused, small allocations | 3, 7, 11 | M | Yes, UI |
| 5 | Resolution cap, lamp and shadow counts, dissolve variant | 2, 10 | M | Yes, all arenas |
| 6 | Dense weapon props reduced to about 6,000 triangles | 4 | S | Yes, each weapon |
| 7 | Free leaked materials, unload between battles, low-memory handling | 5 | M | No |
| 8 | Hunters and Gear partial updates | 9 | M | Yes, UI |
| Later | Dense hunter bodies, cloth, pooling, pipeline warm-up, Home extras | 4, 6, 7, 8, 10 | S to M each | Depends |

**Recommendation:** approve PR 1 and PR 2 now. PR 2 fixes freezes that are certain from the code and does not change the look. Choose the order of
the rest from PR 1's numbers: PR 5 and 6 first if the graphics chip is the limit, PR 4 first if the processor is.

## Open questions for the owner

1. Which phone is the target? The numbers above assume a mid-range Android from about three years ago.
2. Is a softer 3D view on 1440p phones acceptable, if text and buttons stay sharp?
3. Is a 30 FPS mode for idle Home, or as a battery option, welcome?
