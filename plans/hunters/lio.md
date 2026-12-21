# Ranksurge: Lio Hart Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / lio (proposed) | Game id: `lio`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_lio_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the hooded green ranger coat with shoulder cape, pushed-up goggles, back quiver and tall longbow. |
| 02_lio_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_lio_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Arrow, Volt Arrow, Thunder Rain); used to pick the animation clips. |
| 04_lio_thunder_rain_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Thunder Rain. |
| 05_lio_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_lio.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Lio/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Lio is the guild's rooftop lookout, posted on water towers and antenna masts above the old residential ward, watching the skyline for breach flashes and always first to fire.

## Identity & Physical Profile
- **Name:** Lio Hart
- **Hunter Classification:** Rank C Hunter (Rooftop Sentinel class specializing in long-range lightning archery that delays enemy turns and rains damage on the whole enemy line).
- **Age & Build:** About 19 years old *(proposed)*. 1.78 m, lean and wiry, with long arms and a strong back for a heavy draw, built for climbing, balancing on ledges and holding a steady aim.
- **Personality:** Focused and quick-calling under Breach pressure, counting distances out loud and never wasting a shot; cheerful and restless in downtime, always climbing something taller for a better view.
- **Facial Features & Hair:** Light skin, an open youthful face with a cheerful, focused look. Bright green eyes that throw small yellow static flickers at the pupils when he charges a shot. Messy blond hair, longer on top, held back by brass-rimmed goggles pushed up on the forehead.
- **Costume & Attire:**
  - Hooded forest-green ranger coat to mid-thigh in faded waxed cotton, hood down, with a short shoulder cape over the upper back and a split back hem for climbing.
  - Fitted black long-sleeved base layer with a high neck.
  - Tan climbing trousers with gusseted knees wrapped in worn grey tape.
  - Light grippy trail boots with lugged soles and a worn toe bumper.
  - Hard leather back quiver on one strap, arrows with yellow fletching; dark leather archer's arm guard laced on the left forearm and a finger tab on the right hand; small steel Kaelport guild tag clipped to the coat collar.
  - Official Kaelport Hunter License card slotted into a clear window on the outer face of the left-forearm arm guard, with an active authorization barcode and holographic C-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Bow):** A tall recurve longbow of dark laminated wood, about shoulder height braced. Brass tips cap both limbs and hold the string nocks; the riser has a wrapped leather grip, a brass arrow shelf and a bolted sight pin. The braided dark string has brass serving at the nocking point. Arrows have dark shafts, plain steel heads and yellow fletching.
- **Energy Discipline (Storm Surge):** Lio's Surge renders as branching yellow arcs and static crackle that gather along the bowstring as he draws, jump from the brass limb tips and wrap the arrow shaft in forking threads on release. Off the bow, only the edge of the license window and the brass rims of his goggles spark faintly. An arrow in flight carries a forking lightning trail, never a solid laser bar or beam.
- **Target Adversaries (Echoes):** An Echo's crystalline lattice conducts charge; Lio's arcs scramble its internal resonance and throw off its timing, and his height lets him pick exposed cores as Echoes climb out of a Breach.
- **Basic, Arrow:** Lio nocks, draws smoothly to his jaw with the bow arm locked, holds a heartbeat and releases, the bow arm following through. One precise shot on a single enemy.
- **Skill, Volt Arrow:** A longer charged draw: he sinks lower and pulls past his ear while arcs gather on the string and the limb tips spark, then looses a lightning-wrapped arrow that hits one enemy (1.8x) and knocks back its turn meter by 20% (3-turn cooldown).
- **Ultimate Ability, Thunder Rain:** Lio skids to a stop on a rooftop ledge, drops to one knee and tips the longbow nearly vertical, fanning three arrows on the string. He draws to full and holds as static climbs the string in branching yellow threads, the brass tips throwing sparks and his goggles crackling, until the whole bow hums. He looses straight up into the clouds. For one beat nothing happens; then the cloud cover above the enemy line flickers from inside and a downpour of lightning-wrapped arrows falls across the entire battlefield, each trailing forking arcs, striking every Echo as static jumps between the impact points and crackles over their crystal shells. The finishing beat: Lio stands, lowers the bow and flicks his goggles down against the afterglow. Hits every enemy, damage multiplier 1.3.

## Official Production Palette
- **Volt Yellow (Primary Glow):** #FACC15
- **Arc White (Peak Highlight):** #FFF8D6
- **Static Amber (Aura Shadow):** #D49A0B
- **Night Base Black (Inner Layer):** #1A1C1E
- **Ridgeline Tan (Trousers/Straps):** #B39A74
- **Canopy Forest Green (Coat Shell):** #3E5A3D
- **Weathered Brass (Hardware Accent):** #A8843F
- **Fletching Mustard (Warning/Stitch Detail):** #C9A43A

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing hooded archer or woodland ranger characters in other franchises. Lio reads as a city rooftop lookout in work gear, not a medieval outlaw.
- The bow must stay functional: brass nocks and limb tips, a wrapped grip, an arrow shelf, a sight pin and string serving; arm guard and finger tab sit where a real archer wears them.
- Storm Surge renders as branching electric arcs and static crackle, never solid laser bars, beams or a full-body aura.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock down the hood, cape and coat layering, the goggles, the bow's brass hardware, and the left-arm guard so the rig holds the bow in the left hand.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, male hunter named Lio, about 19 years old, 1.78 m tall, lean and wiry, light skin, bright green eyes, cheerful focused look, messy blond hair longer on top, brass-rimmed goggles pushed up on the forehead. Wearing a hooded forest-green ranger coat to mid-thigh with a short shoulder cape, hood down, over a fitted black base layer, tan climbing trousers with taped knees, and light trail boots. Back quiver with yellow-fletched arrows, arm guard on the left forearm, finger tab on the right hand, steel guild tag clipped to the collar. Holding a tall dark wood recurve longbow with brass tips in the left hand. Relaxed A-pose, arms slightly away from the body. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the ranger coat to faded forest green (#3E5A3D) and trousers to ridgeline tan (#B39A74) with grey tape on the knees. The longbow must show brass limb tips holding the string nocks, a wrapped leather grip, a brass arrow shelf and a sight pin. Add Storm Surge glow (#FACC15) only as a few thin branching arcs along the bowstring and a faint glowing edge on the Kaelport Hunter License card in a clear window on the left-forearm arm guard. Reduce the arrows in the quiver so the fletching reads as one clean yellow cluster. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Lio from Ranksurge across a single composition: 1. Basic (Arrow), upright at full draw to the jaw, bow arm locked, the string snapping forward on release; 2. Skill (Volt Arrow), lower, deeper charged draw past the ear, branching yellow arcs crackling along the string and sparking from the brass tips; 3. Ultimate (Thunder Rain), kneeling with the bow tipped vertical, three arrows loosed straight up trailing forking lightning. Forest-green coat and shoulder cape flaring dynamically with motion, detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Thunder Rain
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Lio executing his ultimate ability "Thunder Rain" on a rain-slick rooftop above Kaelport's old residential ward, water towers and antenna masts around him and a Breach glowing in the street below. Low camera looking up past his knee, Lio kneeling on the ledge with the longbow drawn vertical, string crackling with branching yellow arcs (#FACC15, #FFF8D6), goggles sparking. Above, storm clouds lit from within as lightning-wrapped arrows fall in forking streaks onto crystalline Echo monsters crowding the street. Cinematic lighting, dramatic camera tilt, high octane kinetic action, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Lio from Ranksurge. Centered composition, face angled three-quarters, bright green eyes with tiny yellow static flickers, messy blond hair under brass-rimmed goggles catching yellow rim lighting. Hood and collar of the forest-green coat visible with the guild tag clip, a drawn bowstring crossing the frame with one thin branching arc. Faint static sparks in a deep charcoal background, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** Longbow as its own mesh on the weaponL socket; quiver as its own mesh on the back socket; one arrow mesh spawned at weaponR per shot; goggles baked into the head.
- **Clips:** Idle (relaxed stance, bow lowered in the left hand), Hit Reaction, Dead, and one clip per skill: Basic = standing bow draw and release, Skill = longer charged draw and release, Ultimate = kneeling draw aimed straight up and release. Effects fire on the clip's impact frame: Arrow and Volt Arrow on the string release, the hit landing after a short flight; Thunder Rain on the upward release, with the rain landing on every enemy one beat later.
- **In game:** unity/Assets/Resources/Models/Lio/lio.fbx with lio-base.jpg (2K), lio-normal.png (1K), lio-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

**Design sync 2026-12-21 (A-pose remake, plans/2026-12-21-apose-model-remakes.md):** model regenerated from the A-pose sheet, same design; lio-bow refitted (quiver island dropped) at span 1.30 on the limb axis, thickness matching the registered value. His rig slot drops Idle2 (ApiNoIdle2) because the new pack has no Idle2 take.
