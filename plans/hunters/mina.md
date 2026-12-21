# Ranksurge: Narae Seol Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / mina (proposed) | Game id: `mina`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_mina_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the long cream medic hoodie, side braid, cross-body satchel and crystal staff, following the painted portrait. |
| 02_mina_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_mina_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Spirit Bolt, Mend, Sanctuary); used to pick the animation clips. |
| 04_mina_sanctuary_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Sanctuary. |
| 05_mina_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_mina.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Narae/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Narae is a guild field medic who works the triage line just behind the fighting, and her jade staff hums when allies are hurt; on a team she is the healer who keeps everyone standing.

## Identity & Physical Profile
- **Name:** Narae Seol
- **Hunter Classification:** Rank B Hunter (Verdant Mender class specializing in team-wide healing, shields and attack support, with light ranged damage between heals).
- **Age & Build:** About 22 years old. 1.62 m, slight and light on her feet, built for moving quickly between wounded allies and holding a steady channel rather than taking hits.
- **Personality:** Calm and gentle under Breach pressure, speaking softly and keeping her hands steady; warm and quietly teasing in downtime, always checking bandages that do not need checking.
- **Facial Features & Hair:** Light skin, a soft oval face with a gentle smile. Warm brown eyes that gain a faint jade shimmer, like light through frosted glass, when she channels Surge. Long dark brown hair in a single side braid over the right shoulder, tied with a green band, with loose bangs.
- **Costume & Attire:**
  - Cream field-medic hoodie in soft heavy fleece, long and loose to mid-thigh, hood down, closed with wooden toggle buttons on cord loops; sleeves falling past her wrists.
  - Mint-green medic armband on the left upper arm with a simple white leaf symbol.
  - Olive cargo skirt to just above the knee, with flapped side pockets, over dark leggings.
  - Brown laced leather ankle boots with worn creases and low heels.
  - Brown leather satchel on a cross-body strap from right shoulder to left hip, bulging with bandage rolls; small steel Kaelport guild tag on a thin cord around the neck.
  - Official Kaelport Hunter License card in a clear window pocket stitched into the satchel's front flap, with an active authorization barcode and holographic B-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Staff):** A gnarled staff about her own height, one length of dark weathered root wood with natural twists and knots. The top splits into a three-pronged fork gripping a fist-sized pale green crystal, bound with waxed cord and a small brass clamp ring. Worn cloth wraps the grip, and a brass cap shields the base.
- **Energy Discipline (Frost Surge, Jade Rime):** Narae's Surge is cold and quiet: faceted crystalline light inside the green crystal, a fine jade rime creeping along the fork and a thin cold mist rolling off the staff head. The drifting leaves of her design are leaf-shaped facets of frosted jade light with rime-white edges that melt away as they fall. Off the staff, only the armband's leaf symbol and the green band of her braid hold a faint frosted shimmer. Never solid ice blocks or snowflake clip-art.
- **Target Adversaries (Echoes):** Echoes rattle armor and nerve with resonance pulses; Narae's cold light damps that resonance around her allies, and her Spirit Bolt targets the hum of an Echo's core from range.
- **Basic, Spirit Bolt:** She points the staff one-handed at a single enemy; a faceted shard of jade frost-light gathers in the fork and streaks out trailing cold mist. One bolt of jade spirit light on a single enemy (0.85x).
- **Skill, Mend:** Narae lifts the staff overhead and turns it in a slow circle, spinning a ring of faceted jade light out over the team that sheds frosted leaf facets onto every ally and heals them (heal value 0.12, 3-turn cooldown).
- **Ultimate Ability, Sanctuary:** Narae steps into the center of the line, grips the staff in both hands and drives its base into the ground. Cold cracks out from the brass cap in a wide circle under every ally, rime racing across the stone in fern-like patterns as the crystal brightens from pale green to brilliant jade. Cold mist rises at the circle's edge and faceted panels of jade light fold up out of the rime, locking into a translucent crystalline dome over the whole team while frosted leaf facets swirl inside. Every ally is healed as the light washes through them, wrapped in a thin faceted shield, and their weapons catch a jade gleam as their attack rises for 2 turns. The finishing beat: the dome settles into a faint shimmer around each ally, and Narae lets out a breath that fogs in the cold. Heals every ally (heal value 0.3) and shields every ally (shield value 0.12), with attack raised for 2 turns.

## Official Production Palette
- **Jade Rime (Primary Glow):** #34D399
- **Frostlight Mint (Peak Highlight):** #D6FBEA
- **Deep Jade (Aura Shadow):** #0F9F72
- **Leggings Ink (Inner Layer):** #2A2B2F
- **Field Olive (Skirt/Straps):** #6B6A45
- **Medic Cream (Hoodie Shell):** #EDE6D6
- **Satchel Leather Brown (Hardware Accent):** #7A5236
- **Armband Mint (Warning/Stitch Detail):** #9CD8BC

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing robed healer or nature-priestess characters in other franchises. Narae reads as a working field medic in a hoodie, not a temple cleric.
- The staff must stay a believable carved tool: one gnarled length of root wood, a three-pronged fork with cord wrap and brass clamp ring, a cloth grip and a brass base cap; no wings, halos or floating ornaments.
- Frost Surge renders as faceted crystalline light, rime and cold mist in jade green, with leaves only as frosted light facets, never solid ice blocks or snowflake clip-art; the hoodie and armband stay flat cloth.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet follows the painted portrait for her face and braid, and must lock down the long hoodie shape, the satchel strap and license window, and the staff's fork and crystal.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, female hunter named Narae, about 22 years old, 1.62 m tall, slight build, light skin, warm brown eyes, gentle smile, long dark brown hair in a single side braid over the right shoulder tied with a green band, loose bangs. Wearing a long loose cream field-medic hoodie with wooden toggle buttons, mint-green medic armband with a leaf symbol on the left arm, olive cargo skirt over dark leggings, and brown ankle boots. Brown leather cross-body satchel, steel guild tag on a neck cord. Holding a gnarled wooden staff with a pale green crystal held in its fork. Relaxed A-pose, arms slightly away from the body. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the hoodie to soft medic cream fleece (#EDE6D6) and the skirt to field olive (#6B6A45) over dark leggings (#2A2B2F). The staff head must show a three-pronged wooden fork gripping the crystal with a waxed cord wrap and a small brass clamp ring. Add Frost Surge glow (#34D399) only as faceted light inside the crystal and a thin jade rime along the fork, plus a faint shimmer on the armband leaf and a glowing edge on the Kaelport Hunter License card in a clear window on the satchel flap. Reduce the drifting leaves to three or four small frosted light facets. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Narae from Ranksurge across a single composition: 1. Basic (Spirit Bolt), staff held out one-handed pointing the crystal forward, a faceted shard of jade frost-light streaking away trailing cold mist; 2. Skill (Mend), staff raised overhead turning in a slow circle, a spinning ring of faceted jade light spreading outward; 3. Ultimate (Sanctuary), both hands driving the staff base into the ground, rime racing outward in a wide circle and crystalline jade light rising around her. Long cream hoodie and side braid swinging dynamically with motion, detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Sanctuary
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Narae executing her ultimate ability "Sanctuary" in a Breach-cracked public plaza in Kaelport at dusk, a toppled tram and a dry fountain behind her, wounded hunters gathered at her back. Slightly low camera, Narae driving her gnarled staff into the cracked paving with both hands, the crystal blazing jade (#34D399, #D6FBEA), fern-like rime spreading in a wide circle and faceted panels of jade light folding up into a translucent dome over the team, frosted leaf facets swirling inside, cold mist at the edges. Crystalline Echo monsters recoiling outside the dome. Cinematic lighting, dramatic camera tilt, high octane kinetic action, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Narae from Ranksurge. Centered composition, face angled three-quarters, gentle smile, warm brown eyes with a faint jade shimmer, side braid with its green band and loose bangs catching soft jade rim lighting. Toggle collar of the cream medic hoodie visible with the guild tag cord, the staff crystal glowing beside her cheek. A few frosted leaf facets drifting in a deep charcoal background, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** Staff as its own mesh on the weaponR socket, the crystal a child object for its emission and leaf-facet particles; braid weighted to head and upper chest so it swings clear of the satchel strap; satchel baked into the body.
- **Clips:** Idle (relaxed stance, staff upright in the right hand), Hit Reaction, Dead, and one clip per skill: Basic = one-handed staff point cast, Skill = staff raise and overhead circle (blessing cast), Ultimate = two-handed staff plant into the ground. Effects fire on the clip's impact frame: Spirit Bolt at full point extension; Mend at the top of the raise, heals landing on every ally; Sanctuary when the staff base strikes the ground, with heal, shield and attack up applied to every ally as the dome closes.
- **In game:** unity/Assets/Resources/Models/Narae/mina.fbx with mina-base.jpg (2K), mina-normal.png (1K), mina-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

**Design sync 2026-12-21 (A-pose remake, plans/2026-12-21-apose-model-remakes.md):** the model was regenerated from an A-pose sheet (same design) and re-imported; the weapon delivery recorded in the remake plan applies. No design change.
