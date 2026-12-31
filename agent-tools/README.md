# Agent tools

Scripts agents wrote while working on Rank Surge, kept so the next agent can reuse them. None of them needs Unity
or a Blender install. Blender pipeline scripts for importing and repairing models are in `tools/models/`.

Set up once: `npm install` here, and `pip install -r requirements.txt` for the Python tools (`bpy` needs the Python
version its release targets: the rigs here were built with Python 3.11 and bpy 4.2.0). The Node tools also need Playwright with Chromium.

| Tool | What it does |
|---|---|
| `fbx-to-glb.js <out-dir> <fbx>...` | Converts game FBX files to GLB and prints meshes, clips and bind size |
| `bone-axes.js <fbx> [bone] [clips]` | Measures the skin around a bone and which way the body faces in its axes, for placing props |
| `build-monster-viewer.js <out-dir> [key ...\|none]` | Builds the interactive 3D monster and boss viewer page: every clip, with effects. Add monsters and props in `monster-viewer/index.html`. Death cues and skill effect keys are read from the game's C# |
| `shoot-monsters.js <viewer-dir> <out-dir> <monsters> [clips]` | Screenshots poses from a built viewer |
| `viewer-strip.js <viewer-dir> <out-dir> <monsters> <Clip> <seconds>` | Film strips from a built viewer, effects included, at exact times |
| `rig_custom_monster.py` | Rigs and animates a monster Meshy's rigger refused, from its GLB: 15 takes, FBX and texture. Its rigs are in `custom_rigs.py`; usage at the top |
| `check_custom_monster.py <stills-dir> <fbx>...` | Checks a rigged monster (takes, joints, stretch, grounding, loops, `ModelQaTests` bands) and draws every take, front and side |
| `author_deaths.py [--stills dir] [--out dir] <fbx>...` | Writes a monster's own Dead take into its FBX and leaves every other take alone. The choreography is in `monster_deaths.py` |
| `hunter_stills.py <out.png> <hunter> <prop\|-> <Clip@seconds>...` | Draws a hunter's clips with the weapon in hand, beside the portrait: the previews a model PR needs |
| `check_android_build.py <apk\|aab> [--version-code N]` | Opens a finished build and fails on a wrong version, target, permission, library alignment, signing key or story video. CI runs it |
| `lighten_prop.py <out-dir> <max triangles> <prop.fbx>...` | Cuts a weapon's triangles without changing its size, grip or texture; prints how far the surface strayed |
| `prop_compare.py <out.jpg> <old-dir> [name ...]` | Draws weapon props before and after a change, side by side |
| `plant_attacks.py [--check] [--stills dir] <fbx>...` | Shifts a monster's attack takes so they start where its idle stands, and prints contact positions and reach |
| `model_view.py <Hunters\|Monsters>/<id> <out.png> <yaw>[,<yaw>...]` | Close-ups of a model from any side, with any texture; `pick` finds where a spot on the body sits in the texture |
| `touch_up_texture.py <in.jpg> <out.jpg> <change>...` | Paints out spots, stripes and brand-like marks in a texture |
| `patch_jacket_sides.py <bao\|toma> [out.jpg]` | Closes the torn sides of a jacket by position on the body (already applied, 2026-12-23) |
| `clear_card_grey.py` | Clears background left between the limbs of a monster card and turns painted ground into a soft shadow. Usage at the top |
| `cut_character_refs.py <out-dir> <image>...` | Cuts painted characters out of their scenes onto plain grey, as references for an image or video generator. Needs `rembg[cpu]`; run one at a time, the models are large |
| `table_read.py <scripts.md> <out-dir> <scene number>...` | Makes a rough audio read-through of cutscene scripts with the game's free voices: a narrator describes the shots, the cast speak. Usage at the top |
| `cut_card_art.py <out-dir> <name>=<preview>...` | Cuts `monster-<name>.png` card art out of a preview picture |
| `balance-sim/` | Plays whole accounts and test battles on the real rules: days to finish, win rates, hunter and upgrade value; `calibrate` prints the story strength table in `Core/Breach.cs`. Usage in `Program.cs` |
| `sound-check/` | Writes the made-in-code sounds and music as .wav files to listen to, and prints their loudness on headphones and on a phone speaker. Usage in `Program.cs` |
| `fight-odds/` `<team> <bench> <kai level> <hunter level> <district> <breach> [fights]` | How often a team wins one breach on Auto, and what each swap, oath or level would change. `WATCH=<seed>` prints one fight turn by turn. Example in `Program.cs` |
| `stash-sim/` `<hunters> <kai level> <hunter level> <district> <pieces> <seed> <out.json> [hunter:Slot]` | A full stash of Legendary gear made with the game's drop rules: how pieces rank by their extra stats, what selling each rank frees, and who needs what. Writes the data the gear mocks use. Example in `Program.cs` |
| `gear-check/` `[stashes per level] [fights per stash] [first seed]` | Checks that "better gear" is better: the old and new choices, from the same stash, fight each other at five levels. Run it after changing `GearWorth` |
| `battle-report/` `<team> <kai level> <hunter level> <district> <breach> <seed\|win\|loss> [out.json] [arena=easy] [repeat=5]` | Plays one fight and totals what every fighter did, with the game's own counting (`FightTotals`): damage by move, taken, healing, shields, status effects and what they caused. Fails when the two sides don't add up. Also plays arena rivals and repeat runs. Writes the data for the battle report mocks; `ui-mocks/pack_fights.py` packs it. Example in `Program.cs` |
| `ui-mocks/` | Phone screens drawn as web pages from the game's own art. `assets.py <out> [fronts] [backs] [turns] [battle shots]`, `build.py <assets> <out> [urls.json\|-] [only]`, `node shoot.js <build> <out>`; `node contrast.js <build>` finds words that are hard to read against the picture behind them; the screens are in `screens.py`, `gear_screens.py` and `theme_screens.py` (three other looks) (data in `gear.json`, from `stash-sim/`) and `report_screens.py` (the battle report, data in `fights.json`, from `battle-report/`). The model pictures come from `hunter-shots.js`; the fonts go in the asset folder first |
| `deploy_server.py [--pack-only]` | Builds the server module in `unity/server` and puts it on Unity Cloud Code, in `beta` only. Needs a Unity service account; usage at the top |
| `server-check/` `[trial \| call <function>]` | Talks to the real server in `beta` as a new guest and deletes it afterwards: an automatic player on two phones, the "Server test" of the game's Settings, or one call |
| `max-save/` `<out.txt> [level]` | Writes a backup code for a test account: every hunter and Echo maxed with S-rank gear, lots of gold and crystals, all modes open. For testing only |
| `advice-check/` `[teams per level] [fights each]` | Checks that the team advice shown before and after a fight helps: random teams follow each suggestion and play the same fights again. Run it after changing `TeamAdvice`. For us only; players never see odds |
| `ui-preview/` | The game's real menu screens without Unity: runs their code against a small stand-in for Unity's layout, taps through a list of steps, and draws each screen. Says which words don't fit and which buttons are small. `dotnet run -- <out> 1080x1920 steps.txt` (`steps-fight.txt` for Home and fights, `steps-map.txt` for the map and Today, `steps-hunters.txt` for the hunter pages and Night Post, `steps-one-page.txt` for the team strip and the one hunter page, tapped from Home, `steps-battle.txt` for a fight, `steps-repeat.txt` for repeat runs, `steps-report.txt` for the battle report, `steps-more.txt` for Recruit, Arena, Trips, Shop, Settings and the pop-ups, `steps-new.txt` for the tutorial and a brand-new save), then `node draw.js <out> [pictures from hunter-shots.js]`. Layout and words only: no movement, 3D or the engine's own drawing |
| `oath-icons.js <icons folder> <sheet.png>` | Draws the three oath pictures used by the game and the mocks |
| `lift_icons.py [--gamma 0.62] [--sheet out.png] [--save] <icons>` | Lightens the shadows of dark round item icons so they read at small size; the sheet shows before and after |
| `hunter-shots.js <out-dir> <hunter>[:<prop>]...` | Transparent pictures of hunters, weapon in hand, lit like the game's Hunter shader. `YAW`, `CLIP`, `RIM`; `TURN=24` makes a sheet of angles |
| `battle-shot.js <moments.json> <out-dir> [moment]...` | Pictures of a fight with the game's models, slots, camera fit and backdrop placement, plus where each head and foot lands on screen. Examples: `ui-mocks/battle.json`, `ui-mocks/backdrops.json` (one or two stages of each district). Shares `game-items.js` (finds the files) and `game-look.js` (shader, face, grips) with `hunter-shots.js` |
| `backdrops.py install\|sheet\|floor` | Puts new battle backdrops into the game at the right size, draws before and after sheets with the floor line, and compares how bright the floors are |
| `map-art.py install\|spots\|sheet` | Puts new route maps, the loading banner and the key art into the game, measures how far each painted ring is from its tap spot, and draws before and after sheets with the spots marked |
| `scene-shot.js <scene> <out.jpg>` | Every line of an illustrated story scene as `CutsceneScreen` stages it: backdrop, monster, portraits, subtitle box |
| `film_batch.py <folder> <notes.txt> [--only a,b] [--out x.json]` | Builds a Higgsfield batch file from short shot notes: names stand in for picture ids, shared text is written once, 12 jobs a file. `video 6 from <picture>` opens the clip on that exact picture, which keeps faces and ink lines far better than naming it as a reference. Example: `plans/art/story-ch3-7/` |
| `check_take_lines.py <takes> <words.json> <notes.txt ...> --only a,b` | Hears raw takes and lists only the script words that are missing or extra |
| `cut_voice_clips.py <lines.txt> <folder of takes> <words.json> <out folder>` | Cuts one voice clip per story line out of the raw video takes and hears each clip again as a check. `--fix` takes hand-set times |
| `story_scenes_cs.py <lines.txt> <Story.cs> <StoryTests.cs>` | Writes the illustrated scenes of a line sheet, and their word-for-word test, into the game code |
| `film_jobs.py <folder> <session.jsonl> <download folder>` | Finds the jobs a session started, downloads what is finished under its shot name, keeps older takes as `name~N` |
| `clip_strips.py <out.jpg> <clip.mp4>... [--words]` | Lays takes out as rows of small pictures and writes down every spoken word with its time, to review many takes at once |
| `build_story_scenes.py <folder> <takes> <out> [scene]...` | Turns takes into finished story videos: trims round the words, joins, mixes (room sound, narration, shared music themes), levels, and checks black frames, cuts and lines. Example: `plans/art/story-ch3-7/` |
| `join_story_videos.py <out.mp4> <video> [video]...` | Joins finished story videos into one review video, with a title card and a chapter mark before each |
| `join_clips.py <pieces.json> <out.mp4>` | Cuts pieces out of video clips by frame number and joins them into one story video. Example: `plans/art/chapter-1-ending-draft-3-pieces.json` |
| `swap_voice.py <picture clip> <voice clip> <config.json> <out.mp4>` | Puts the words of one take onto the picture of another, over its own rain. Example config: `plans/art/chapter-1-ending-draft-4-voice.json` |
| `mix_story_audio.py <video> <config.json> <out.mp4>` | Lays music, effects and narration under a story video without touching its picture; everything dips under the narration. Example config: `plans/art/prologue-draft-13-mix.json` |
| `check_video_lines.py <video> <scene>` | Fails when a scripted line can't be heard in a story video, and says when each line was heard. Run it on the final file. Needs `faster-whisper` |
| `video_list.py <folder>` | Writes `videos.txt`, the list the game reads before it downloads story videos, from the files that go into the bucket |
| `glb_views.py <in.glb> <out.jpg> [yaws]` | Pictures of a generated GLB from several sides, to check it before paying for a rig |
| `glb_textures.py <in.glb> <out folder>/<id> [shine]` | The game's three textures from a generated GLB; `shine` lifts a model that came out duller than the cast |
| `paint_hair_slivers.py <in.glb> <base.jpg> <out.jpg> <thickness> <mark\|paint>` | Paints skin-coloured hair tips dark; `mark` shows them first |
| `bake_folds.py <model> <out folder> <ao\|edge\|pos>` | Maps of fold shadows, worn edges and position, for repainting a texture |
| `paint_kai_e.py <base> <shine> <maps> <out folder> [strength]` | Paints folds, wear and per-material shine onto Kai E from those maps |
| `repaint_hunter.py <hunter> <textures> <maps> <out folder> [strength]` | Repaints a hunter closer to the portrait, with a shine for each material; add a recipe per hunter |
| `build_doha_shield.py <out folder>` | Builds Doha's shield prop and texture: steel behind a see-through dome of gold hexagons |
| `build_ines_staff.py <out folder>` | Builds Ines's staff prop and texture from her portrait |
| `../tools/models/rig_from_donor.py <reduced.glb> <donor pack> <joints.json> <out pack>` | Rigs a generated model in Blender with another hunter's skeleton and clips, for no Meshy credits; then run `merge_hunter.py` |
| `../tools/models/reduce_glb.py <in.glb> <out.glb> [triangles] [--hair-tips]` | Welds and reduces a generated GLB before Meshy rigs it |
| `../tools/models/smooth_armpits.py <in.fbx> <out.fbx> [passes] [radius]` | Spreads the skin weights where a sleeve meets a jacket, so a raised arm doesn't stretch it |
| `measure_models.py` | Measures hunters or monsters the way ModelQaTests does, without Unity: ground, soles, attack height and movement, and how far the idle leans. |
| `monster_sizes.py <sizes.txt>` | Lists every monster's size in battle from `fbx-to-glb.js` output, and flags minions as big as a boss |
| `battle-scale.js <out.png> <fbx>\|<texture>\|<height>\|<Clip@seconds>\|<label> ...` | Draws models side by side at their battle heights, posed from their clips |
| `astc_preview.py <out.png> <size> <block> <image>` | Shows a texture after Android's ASTC compression, with its size and error |
| `contact-sheet.py <out.png> <columns> <image>...` | Tiles images into one sheet |
| `repaint_rivetling.py <grey.jpg> <out.jpg>` | Repainted the Rivetling's grey texture to blue steel (already applied, 2026-12-22) |
| `make_strongbox_shield.py <out-dir>` | Generates the Strongbox Brute's shield prop and texture |
| `mock_target_marker.py <screenshot> <config.json> <out-dir>` | Paints target-marker mocks over a battle screenshot. Example config: `plans/art/target-marker/config.json` (this and the two below: the configs fit the owner's screenshot, which is not in the repo) |
| `mock_target_ideas.py <screenshot> <config.json> <out-dir>` | Animates target-marker ideas over a battle screenshot (GIFs and stills). Example config: `plans/art/target-marker/new-ideas/config.json` |
| `mock_falling_star.py <screenshot> <config.json> <out.mp4> [--stills <out.jpg>]` | Renders the falling-star target marker as a video over a battle screenshot. Example config: `plans/art/target-marker/falling-star/config.json` |

Libraries: `creature_rig.py` (skeleton, weights, clips, two-bone feet), `custom_rigs.py` (the eight hand rigs), `creature_stills.py`
(textured stills without Blender), `fbx_raw.py` (reads and writes binary FBX without loss), `fbx_actor.py` (poses an FBX and
rewrites one take in place), `monster_deaths.py` (all 28 deaths).

To change a death: edit its line in `monster_deaths.py`, run `author_deaths.py` on the FBX, then
`tools/models/stretch_check.py`. Its effects are one line in `SkillFx.Deaths.cs`, by the same frame numbers.

`lib.js` is the shared local server and headless three.js page. The viewer attaches props the way
`MonsterModel3D.AttachProps` does, but its lighting is not the game's: its pictures are previews, not the in-engine
screenshots a merge needs.
