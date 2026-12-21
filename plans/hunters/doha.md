# Ranksurge: Gunho Pyo Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / doha (proposed) | Game id: `doha`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

**Design sync 2026-12-16 (owner decision):** the shipped shield is the rounded **dome shield** on his model, not the flat full-height tower shield this record originally specced — the tower shield existed only in text and never on the model. Subarna decided to keep the dome; the weapon descriptions and prompts below were updated the same day to describe the shield he actually carries, and the tower shield is retired as text-only history. The ability fiction is unchanged: the shield still projects the honeycomb gold-light wall, and Titan Wall's projected dome now reads as the shield's own shape extended.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_doha_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the square armored bulk, the slate plate and bronze shoulder/knee split, and the rounded dome shield. |
| 02_doha_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_doha_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Shield Bash, Bulwark, Titan Wall); used to pick the animation clips. |
| 04_doha_titan_wall_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Titan Wall. |
| 05_doha_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_doha.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Gunho/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Gunho, a former riot officer, anchors breach-response squads in the old civic district: first through a Breach, last out.

## Identity & Physical Profile
- **Name:** Gunho Pyo
- **Hunter Classification:** Rank B Hunter (Hexwall Guardian class specializing in frontline damage soaking and team-wide shielding).
- **Age & Build:** 34 years old. 1.88 m, heavy and square, built to take an Echo charge head-on.
- **Personality:** Under pressure he goes quiet and immovable, calling short orders over the shield rim; in downtime he is gruff, protective and dryly fatherly toward younger hunters.
- **Facial Features & Hair:** Light-tan skin, a broad square face, set jaw and heavy brows. Dark, steady eyes that catch a cold gold glint when he pours Surge into the shield. Short black hair, close at the sides and a little spiky on top. Gritted-teeth determination, as in his painted portrait.
- **Costume & Attire:**
  - Ex-riot chest and back plates in matte dark slate blue-grey enamel, chipped at the edges, strapped with black webbing and steel cam buckles.
  - Black padded suit underneath, quilted ballistic fabric fitted close so the plates sit flush.
  - Bronze-orange shoulder plates (two lames each) and knee plates, scuffed to bare metal on raised edges.
  - Segmented slate forearm guards, the left one thicker where the shield straps bear down.
  - Heavy black boots with steel shin facings; utility belt with four squared pouches.
  - Official Kaelport Hunter License card behind a scratched clear cover in a riveted steel frame on the left side of the chest plate, with an active authorization barcode and holographic B-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Dome Shield):** A rounded steel dome shield — a deep convex dome carried on his left forearm, its curved face scratched and dented from taking charges head-on. The curve is the whole design: a charge glances off the dome instead of meeting a flat wall. Inside: two forearm straps with cam buckles hold it fast against the thicker left forearm guard. There is no flat plate, central rib, corner caps or foot spike — those belonged to the retired tower-shield spec (see the design-sync note at the top).
- **Energy Discipline (Frost Hexwall Gold):** Gunho's Surge carries Frost, but his light runs warm gold. Raised, the shield projects a lattice of interlocking hexagons, each a facet of crystalline gold light with sharp refracting edges, rime feathering at the seams and cold mist rolling off the lower rim. The glow stays on the shield (honeycomb field across the dome) plus two trim details: a seam along the left forearm guard and the edge of the license frame.
- **Target Adversaries (Echoes):** Gunho breaks Echo momentum: they charge in straight lines and fracture against a braced surface, and his cold makes their crystal joints brittle.
- **Basic, Shield Bash:** He drops his left shoulder behind the shield and drives forward two short steps into one enemy; impact at full extension, gold facets and rime flaking off the rim, then back half a step into guard.
- **Skill, Bulwark:** He sets the dome's rim to the ground and braces his shoulder behind it; the honeycomb lattice spreads sideways and peels off as faceted gold shells over every ally (shields every ally, game value 0.18, 4-turn cooldown).
- **Ultimate Ability, Titan Wall:** Gunho hauls the dome shield overhead and holds it for one breath while gold hexes kindle across its curved face and cold mist pours off the rim. He brings the full weight of the shield and his body down rim-first into the ground. On contact a dome of hexagonal facets unfolds from the shield — its own shape, extended — and wraps every ally in a crystalline gold shell (a huge team shield, game value 0.3). A heartbeat later the impact ring breaks outward as a ground-hugging shockwave of frost-rimed gold light, cracking the floor in a hex pattern and shattering against every enemy at once (0.8x hit on every enemy). Finishing beat: the facets lock, mist rolls off the rim, and Gunho rises behind the shield.

## Official Production Palette
- **Hexwall Gold (Primary Glow):** #FBBF24
- **Hexwall Core (Peak Highlight):** #FFF3C4
- **Rime Amber (Aura Shadow):** #C98A14
- **Padded Riot Black (Inner Layer):** #1C1D21
- **Boot Leather Black (Trousers/Straps or lower body):** #2A2B30
- **Riot Plate Slate (Main garment shell):** #4A5868
- **Weathered Bronze (Hardware Accent):** #B5672A
- **Steel Scratch Silver (Warning/Stitch Detail):** #A7AFB8

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing shield-knight or riot-guard characters in other franchises. No crests, capes or heraldry.
- The shield must read as built: forearm straps and cam buckles on its inner face, dents and scratches across the dome. The honeycomb wall is projected light, never a second physical shield.
- Frost Surge renders as faceted crystalline light, rime and cold mist, tinted his game gold; never solid ice blocks, snowflake clip-art or a glossy bubble.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock the square armored silhouette, the slate and bronze armor split, and the shield's scale and strap side, held at his left so it never covers the body.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, male hunter named Gunho Pyo, 34 years old, 1.88 m, heavy square build, light-tan skin, short black hair spiky on top, dark steady eyes, gritted-teeth determination. Wearing ex-riot armor: dark slate blue-grey chest plate and back plate over a black padded suit, bronze-orange shoulder plates and knee plates, segmented armored forearm guards, heavy black boots, utility belt with square pouches. Rounded steel dome shield, a deep convex dome scratched and dented, strapped to his left forearm. Relaxed A-pose, arms slightly away from the body, feet shoulder-width. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set chest and back plates to matte dark slate blue-grey (#4A5868) with chipped enamel edges and the padded suit to padded black (#1C1D21); shoulder and knee plates weathered bronze (#B5672A). The inside of the dome shield must show two forearm straps with steel cam buckles holding the dome fast to the left forearm. Add subtle gold Surge glow (#FBBF24) only as a faint faceted honeycomb pattern across the dome's curved face, a thin seam along the left forearm guard, and the edge of the riveted steel frame holding the Kaelport Hunter License card on the left side of his chest plate. Reduce the utility belt to four squared pouches. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Gunho Pyo from Ranksurge across a single composition: 1. Shield Bash, mid-charge with the left shoulder dropped behind the dome shield, driving off the back foot as the shield slams outward in a burst of gold facets; 2. Bulwark, the dome's rim set to cracked concrete, shoulder braced behind it, a honeycomb lattice of faceted gold light spreading sideways; 3. Titan Wall, the dome shield hauled overhead at the top of the swing, back foot planted, cold mist curling off the dome's rim just before the slam. Detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Titan Wall
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Gunho Pyo executing his ultimate ability "Titan Wall" inside a flooded concrete underpass beneath an elevated tram line in Kaelport's old civic district, a Breach tearing open the far wall. Low camera looking up, Gunho driving the dome shield rim-first into the wet ground, a dome of interlocking hexagonal gold light (#FBBF24, #FFF3C4) unfolding from the shield's curved face over silhouetted allies behind him, a ground-hugging shockwave ring of frost-rimed gold light racing outward across the water and cracking the crystalline Echo monsters in its path. Faceted light shards, rolling cold mist. Cinematic lighting, dramatic camera tilt, heavy impact weight, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Gunho Pyo from Ranksurge. Centered composition, face angled three-quarters above the curved rim of his dome shield, dark eyes with a cold gold glint, teeth gritted, short black hair catching gold rim lighting, bronze shoulder plate framing the lower edge. A few faceted gold honeycomb hexes drifting in the deep slate background, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** none for the shield — as generated, the dome shield is part of the model mesh itself, riding on the left forearm (registered in ModeledWeapons in game code; no separate prop equips over it). The right hand stays empty except in the Ultimate clip. The honeycomb wall, ally shells and shockwave are runtime VFX.
- **Clips:** Idle (low guard, shield forward on the left), Hit Reaction, Dead (drops to one knee, shield tipping forward), and one clip per skill: Basic = shield bash / shoulder-charge shove, Skill = brace block stance (dome rim set down, shoulder in), Ultimate = two-handed overhead ground slam. Effects fire on the clip's impact frame: Shield Bash damage at full extension; Bulwark shields when the shield lands planted; Titan Wall team shield on ground contact, enemy damage as the shockwave reaches the enemy line a few frames later.
- **In game:** unity/Assets/Resources/Models/Gunho/doha.fbx with doha-base.jpg (2K), doha-normal.png (1K), doha-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

**Design sync 2026-12-21 (A-pose remake, plans/2026-12-21-apose-model-remakes.md):** the model was regenerated from an A-pose sheet (same design) and re-imported; the weapon delivery recorded in the remake plan applies. No design change.
