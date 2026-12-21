# Ranksurge: Aya Fuyuno Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / aya (proposed) | Game id: `aya`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_aya_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the waist-length silver-blue hair, white fur collar on the long navy coat, and the very long lance. |
| 02_aya_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_aya_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Frost Thrust, Glacial Lance, Absolute Zero); used to pick the animation clips. |
| 04_aya_absolute_zero_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Absolute Zero. |
| 05_aya_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_aya.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Aya/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Aya runs point on Kaelport's northern breakwater and cold-storage docks, where Breaches open over water and reach matters most.

## Identity & Physical Profile
- **Name:** Aya Fuyuno
- **Hunter Classification:** Rank A Hunter (Frostline Lancer class specializing in long-reach piercing strikes that chill Echoes and push back their turns).
- **Age & Build:** 24 years old *(proposed)*. 1.70 m, athletic, with long legs and a strong core for deep lunges and two-handed lance control.
- **Personality:** Composed and serious under pressure, answering Echo movement with exact spacing; in downtime reserved, precise and polite to a fault.
- **Facial Features & Hair:** Pale skin, an oval face with fine features. Ice-blue eyes that brighten to a faceted pale-cyan shine, rime on the lashes, when she channels. Long straight silver-blue hair to the waist, blunt bangs cut straight across, the left side tucked behind the ear.
- **Costume & Attire:**
  - Navy wool long coat to mid-calf, deep side vents for lunging, thick white fur collar framing the jaw.
  - Wide navy leather belt with a pale-steel buckle cinching the waist.
  - Fitted navy twill trousers tucked into tall white boots with low block heels, toes scuffed grey.
  - White leather gloves with reinforced palms; a small frost-crystal earring on the left ear.
  - Official Kaelport Hunter License card in a slim white leather sleeve hung on a short steel chain from the right side of her belt, with an active authorization barcode and holographic A-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Lance):** About 2.4 m overall, roughly 1.4 times her height. Matte white composite shaft, lightly scuffed, with leather grip wraps at the balance point and the rear third. Pale steel leaf head, about 35 cm, with a central ridge, seated in a socket collar pinned by two visible cross pins above a small stop-ring. A weighted steel butt cap ends in a short ground spike.
- **Energy Discipline (Frost Frostline Cyan):** Aya's Surge carries Frost: faceted crystalline light along the leaf head's edges and ridge, and a thin trail of cold mist and rime motes that hangs in the air long after each thrust. Trim details: the frost-crystal earring and a fine line at the glove cuffs. Coat, hair and body never glow.
- **Target Adversaries (Echoes):** Her cold stiffens crystalline joints, so heavy hits push Echoes back in the turn order; she pins the fastest before they reach the line.
- **Basic, Frost Thrust:** From a side-on stance she slides forward and drives the lance straight out at chest height with both hands; impact at full extension, rime blooming at the point, then back to guard.
- **Skill, Glacial Lance:** She spins once, coat flaring, loads the lance under her arm, charges three strides and thrusts through one enemy; a corkscrew of faceted cyan light punches out the far side, pinning it in rime (pierces one enemy, turn meter back 30%, 3-turn cooldown).
- **Ultimate Ability, Absolute Zero:** Aya steps back, reverses her grip and raises the lance high overhead, point down, as the air around her goes still and her breath fogs. Cold mist pours off the leaf head and pools around her boots, and faceted light gathers along the blade until it shines like cut crystal. She drives the lance into the ground with both hands. On contact a ring of crystalline light races outward along the floor in branching rime lines, reaches every enemy at once and climbs their bodies, sheathing joints and plates in frost crystal that locks them mid-motion (1.5x damage to every enemy, each turn meter knocked back 25%). For one held beat the whole battlefield is silent and glittering; then Aya pulls the lance free, and the rime on every Echo fractures at once in a shower of glittering shards and drifting mist.

## Official Production Palette
- **Frostline Cyan (Primary Glow):** #67E8F9
- **Rime Core (Peak Highlight):** #E6FBFF
- **Glacier Teal (Aura Shadow):** #2BB3C8
- **Deep Harbor Navy (Inner Layer):** #141B2E
- **Fitted Navy Twill (Trousers/Straps or lower body):** #1F2A44
- **Lancer Navy Wool (Main garment shell):** #26355A
- **Lancehead Pale Steel (Hardware Accent):** #C7D0D9
- **Snowfur White (Warning/Stitch Detail):** #EEF1F2

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing ice-queen or lance-knight characters in other franchises. No tiara, gown or armored dress.
- The lance must read as engineered: cross pins through the socket collar, stop-ring, grip wraps, butt spike, scuffs on the shaft.
- Her Surge carries Frost, so it renders as faceted crystalline light, rime and cold mist; never solid ice blocks, giant icicles, frozen cubes around enemies or snowflake clip-art.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock the hair silhouette, fur collar, coat length and full lance length, held upright at her right side.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, female hunter named Aya Fuyuno, 24 years old, 1.70 m, athletic build, pale skin, ice-blue eyes, composed serious expression, long straight silver-blue hair to the waist with blunt bangs cut straight across. Wearing a navy long coat to mid-calf with a thick white fur collar, cinched at the waist with a belt, fitted navy trousers tucked into tall white boots, white gloves, small frost-crystal earring. Holding a very long lance upright at her right side, butt on the ground, white shaft and pale steel leaf-shaped head well above her head. Relaxed A-pose, arms slightly away from the body, feet shoulder-width. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the long coat to navy wool (#26355A) and trousers to fitted navy twill (#1F2A44); fur collar, gloves and boots snow white (#EEF1F2). The lance head must sit in a steel socket collar pinned through the shaft with two visible cross pins, with a small stop-ring below it and a weighted steel butt cap with a short spike. Add subtle cyan Frost Surge glow (#67E8F9) only as faceted light along the leaf head's edges, a faint shine in the frost-crystal earring and a fine line at the glove cuffs. Show the Kaelport Hunter License card in a slim white leather sleeve on a short chain at the right side of her belt. Simplify the fur collar into clean grouped tufts. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Aya Fuyuno from Ranksurge across a single composition: 1. Frost Thrust, deep side-on lunge with both hands driving the lance straight out at chest height, rime crystals blooming at the point and a thin mist trail hanging behind it; 2. Glacial Lance, coming out of a spin into a charging thrust, coat flaring wide, a corkscrew of faceted cyan light spiraling down the shaft; 3. Absolute Zero, lance raised high overhead in a reversed two-handed grip, point down, cold mist pooling around her white boots and long silver-blue hair lifting in the chill just before she drives it into the ground. Detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Absolute Zero
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Aya Fuyuno executing her ultimate ability "Absolute Zero" on Kaelport's northern breakwater at night, a Breach torn open over the black harbor water. Camera slightly above and behind her, Aya driving the long lance point-first into the wet concrete with both hands, a ring of faceted crystalline cyan light (#67E8F9, #E6FBFF) racing outward in branching rime lines across the pier and climbing the crystalline Echo monsters ahead of her, locking them in glittering frost. Cold mist rolling off the water, silver-blue hair and navy coat swept back. Cinematic lighting, dramatic camera tilt, crisp stillness at the moment of impact, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Aya Fuyuno from Ranksurge. Centered composition, face angled three-quarters, ice-blue eyes shining with faceted cyan light and fine rime on the lashes, blunt silver-blue bangs and long hair catching cold rim lighting, thick white fur collar of the navy coat framing the jaw, frost-crystal earring glinting. A thin mist trail from the lance tip crossing the background diagonally, rime motes drifting in deep navy, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** the lance as its own mesh on weaponR, pivoted at the balance-point grip; the left hand meets the rear wrap through the clip. Check the waist-length hair's weight painting so it does not stretch on the spin.
- **Clips:** Idle (side-on guard, lance angled forward and low in both hands), Hit Reaction, Dead, and one clip per skill: Basic = spear thrust / lunge stab, Skill = spinning charge into a thrust (closest library spin-and-stab), Ultimate = two-handed downward spear plunge into the ground. Effects fire on the clip's impact frame: Frost Thrust damage at full extension; Glacial Lance damage and the 30% turn-meter push as the point passes through the target; Absolute Zero damage and the 25% push on every enemy when the rime ring reaches them, a few frames after the lance strikes the ground.
- **In game:** unity/Assets/Resources/Models/Aya/aya.fbx with aya-base.jpg (2K), aya-normal.png (1K), aya-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

**Design sync 2026-12-21 (A-pose remake, plans/2026-12-21-apose-model-remakes.md):** model regenerated from the A-pose sheet, same design; aya-lance refitted in place at its registered tip/split (2.30, grip 0.270). Her rig slot drops Idle2 (ApiNoIdle2) because the new pack has no Idle2 take.
