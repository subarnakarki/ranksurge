# Ranksurge: Ines Calder Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / ines (proposed) | Game id: `ines`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_ines_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the bun with pencil, round glasses, oversized cream sweater, long blue scarf and silver sigil staff. |
| 02_ines_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_ines_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Frost Sigil, Rime Ward, Glacier Bloom); used to pick the animation clips. |
| 04_ines_glacier_bloom_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Glacier Bloom. |
| 05_ines_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_ines.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Ines/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Ines is a guild archivist who catalogs breach sigils in the guild's records hall and joins mid-rank teams as their warder when a breach needs holding *(proposed)*.

## Identity & Physical Profile
- **Name:** Ines Calder
- **Hunter Classification:** Rank B Hunter (Rime Warden class specializing in support: team-wide shields, attack boosts and turn-meter control from the back line).
- **Age & Build:** About 27 years old *(proposed)*. 1.66 m, slender, with a writer's precise hands; she fights from the back line, her power in the drawn stroke.
- **Personality:** Calm and exact under pressure, murmuring sigils as she writes them; in downtime bookish and distracted, forever hunting for the pencil already in her bun *(proposed)*.
- **Facial Features & Hair:** Light skin, soft oval face, thoughtful expression, blue eyes behind round wire-rimmed glasses; when she channels Surge, her irises pale to frost blue and faint sigil lines reflect across the lenses. Light brown hair pinned up in a loose bun with a pencil through it, a few strands loose at the temples.
- **Costume & Attire:**
  - Cream cable-knit sweater, long and a little oversized, reaching mid-thigh, sleeves pushed to the wrist.
  - Long pale-blue wool scarf wrapped once around the neck, the long fringed ends hanging to the knee.
  - Grey pleated skirt to just above the knee over dark opaque tights, held by a narrow brown leather belt worn over the sweater.
  - Brown leather lace-up boots to mid-calf, low heel, toes scuffed.
  - Slim brown leather notebook on a steel belt chain at the left hip, the steel Kaelport guild tag hanging from the same chain; a quill tucked behind her right ear.
  - Official Kaelport Hunter License card held in a clear sleeve set into the notebook's front cover, with an active authorization barcode and holographic B-Rank emblem *(proposed placement)*.

## Armament & Combat System
- **Signature Weapon (Staff):** A slim silver staff reaching about her eye line (about 1.55 m) *(proposed dimensions)*, with a fluted shaft, a leather grip band at mid-height and a capped steel ferrule for planting. At the head, three short prongs end in small faceted anchor pins that hold a frost sigil ring (about 25 cm across) floating a finger's width above them; the ring is a flat brushed-silver band engraved with sigil glyphs that turns slowly. Pale blue sigils trace in the air behind it.
- **Energy Discipline (Frost Rime Sigil):** Ines's Surge has a Frost flavor. It lives in the engraved glyphs of the floating ring and in the sigils she writes in the air, rendering as faceted crystalline light, a fine crust of rime and a low cold mist that spills from the ring. Off the staff it touches two trims only: the notebook's clasp, engraved with a small sigil, and a frost fringe at the scarf ends *(proposed)*. Her sigils are geometric line glyphs, never solid ice blocks or snowflake clip-art.
- **Target Adversaries (Echoes):** Echoes move on a resonance pulse; Ines's counter-sigils rime over their joints and drag that pulse out of time, knocking back their turn meters.
- **Basic, Frost Sigil:** Ines traces a small sigil in the air with the staff head, then pushes it forward with her open left palm; it flies as a faceted disc of cold light and breaks into rime against one enemy.
- **Skill, Rime Ward:** Ines plants the ferrule and sweeps the staff head through a full circle around herself; the circle rises as a ring of faceted light that splits and settles over every ally as a thin shell of crystalline rime (shield value 0.14 in the game data), while a pale blue edge lights along each ally's weapon as their attack rises for 2 turns.
- **Ultimate Ability, Glacier Bloom:** Ines raises the staff overhead in both hands, scarf ends lifting in a cold draft. The ring spins up and throws off sigil after sigil in a widening spiral of crystalline light while cold mist pours over the field. Under every enemy a sigil opens on the ground like a flower bud, and from each one faceted petals of frost light bloom upward in a rush, rime racing over the Echoes' plating and locking their joints mid-step. Every enemy is struck as the petals close around it, and the rime holds them back, turn meters knocked back by 20%. Finishing beat: Ines lowers the staff, the petals shatter into glittering mist, and she pushes her glasses back up her nose.

## Official Production Palette
- **Rime Sigil Blue (Primary Glow):** #93C5FD
- **Hoarfrost White (Peak Highlight):** #EEF6FF
- **Glacier Shade Blue (Aura Shadow):** #5A8CCF
- **Inkwell Charcoal (Inner Layer, tights):** #2F323A
- **Slate Pleat Grey (Skirt/Straps):** #8C9099
- **Archive Cream (Sweater Shell):** #EEE4CF
- **Sigil Silver (Hardware Accent):** #C8CED7
- **Scarf Ice Blue (Warning/Stitch Detail):** #A9C6E0

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing scholar-mage or robed-caster characters in other franchises. She wears everyday knitwear, not robes.
- The staff must stay engineered: fluted shaft, grip band, capped ferrule, and three visible anchor pins that explain the floating ring. The ring is a flat engraved band, not a glowing halo or orb.
- Frost Surge renders as faceted crystalline light, rime and cold mist on the staff head, the written sigils and the two trims; never solid ice blocks, ice armor or snowflake clip-art.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock down the bun, glasses and scarf read, the sweater length and the staff's floating ring.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, female hunter named Ines, about 27 years old, 1.66 m, slender build, light brown hair pinned up in a loose bun with a pencil through it, blue eyes behind round wire-rimmed glasses, thoughtful look, quill behind one ear. Wearing a long oversized cream cable-knit sweater, a long pale-blue scarf wrapped once with long ends, grey pleated skirt over dark tights, brown lace-up boots, a slim leather notebook on a belt chain with a small steel guild tag. Holding a slim silver staff topped with a floating frost sigil ring, held upright in her right hand. Relaxed A-pose, arms slightly away from the body. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the sweater to archive cream (#EEE4CF), the skirt to slate pleat grey (#8C9099) and the scarf to ice blue (#A9C6E0). The staff head must show three short prongs with faceted anchor pins holding a flat engraved silver sigil ring floating just above them. Add Frost Surge glow (#93C5FD) only in the ring's engraved glyphs, as faceted light with a thin rime crust, plus a faint glow at the notebook clasp; no glow elsewhere. Place the Kaelport Hunter License card in a clear sleeve on the notebook's front cover, barcode and holographic B-Rank emblem visible. Trim loose hair strands so the bun reads cleanly. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Ines from Ranksurge across a single composition: 1. Frost Sigil, staff held out in the right hand after tracing a sigil, left palm pushing forward as a faceted disc of cold light flies away; 2. Rime Ward, staff ferrule planted, staff head sweeping a full circle around her, a ring of crystalline light rising from the ground; 3. Glacier Bloom, staff raised overhead in both hands, sigils spiraling outward from the floating ring, cold mist pouring down. Scarf ends lifting with motion, detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Glacier Bloom
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Ines executing her ultimate ability 'Glacier Bloom' inside a Breach opened through a flooded Kaelport records hall, toppled shelving behind her. Low camera looking up as she raises the silver staff overhead, the floating sigil ring blazing, a spiral of geometric sigils (#93C5FD, #EEF6FF) writing across the air, and under each crystalline Echo monster a ground sigil blooming into faceted petals of frost light, rime racing over their plating. Cold mist, blue scarf lifting. Cinematic lighting, dramatic camera tilt, high octane kinetic action, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Ines from Ranksurge. Centered composition, face angled three-quarters, blue eyes paling to frost behind round wire-rimmed glasses with a faint sigil reflected on one lens, loose bun with a pencil through it catching cool rim light. Cream knit collar and pale-blue scarf visible, the floating sigil ring glowing at the edge of frame. Rime motes in a deep charcoal background, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** Staff as its own mesh on weaponR, with the sigil ring as a separate child mesh that spins slowly in script; air sigils are particles. The scarf ends may need a couple of cloth bones.
- **Clips:** Idle (staff upright in the right hand, left hand resting on the notebook), Hit Reaction, Dead, and one clip per skill: Basic = one-hand forward spell cast with a palm push, Skill = circular area or buff cast around the body, Ultimate = two-hand staff-raise area spell. Effects fire on the clip's impact frame: Frost Sigil on the palm-push frame (projectile to one enemy); Rime Ward when the circle closes (shields and attack up on every ally); Glacier Bloom at the peak of the raise (blooms, damage and the 20% turn-meter knockback on every enemy).
- **In game:** unity/Assets/Resources/Models/Ines/ines.fbx with ines-base.jpg (2K), ines-normal.png (1K), ines-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

## Design sync addendum (2026-12-19, PR #174) — full-length portrait

The shipped full-length portrait (`ines-cutin.png`, PR #174) differs from this
record: the long scarf is cream, not blue. GameData's `look` line now describes the portrait. The record
above is kept as written; this addendum supersedes it for the shipped art.
