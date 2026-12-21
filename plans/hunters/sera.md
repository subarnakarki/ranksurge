# Ranksurge: Sera Vance Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / sera (proposed) | Game id: `sera`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_sera_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the short swept silver hair, the open white guild coat with navy cuffs and lapels, and the silver longsword. |
| 02_sera_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_sera_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Flash, Arc Storm, Heaven's Verdict); used to pick the animation clips. |
| 04_sera_heavens_verdict_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Heaven's Verdict. |
| 05_sera_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_sera.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Sera/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Sera is an S-Rank prodigy who leads the Lantern House, Kaelport's guild hall, called out when a catastrophe-tier Breach opens over the city center.

## Identity & Physical Profile
- **Name:** Sera Vance
- **Hunter Classification:** Rank S Hunter (Stormcrown Duelist class specializing in lightning damage that chains across every enemy, with a chance to stun).
- **Age & Build:** 23 years old. 1.72 m, fit, with a fencer's balance, built for blink-fast footwork and one- or two-handed sword work.
- **Personality:** Fierce and decisive in a Breach, she calls the fight and steps in first; in downtime blunt, restless and impatient with ceremony.
- **Facial Features & Hair:** Pale skin, a fine angular face. Fierce pale blue eyes; when she channels, thin branching cyan filaments flicker through the irises. Short chin-length silver hair swept to one side, lifting with static when she charges, as in her painted portrait.
- **Costume & Attire:**
  - White guild coat worn open, tailored through the shoulders, falling to mid-thigh with a back vent *(proposed length)*, with navy cuffs, navy lapels and a high collar edged in cyan trim.
  - White high-neck fitted top underneath.
  - Navy fitted trousers with a navy belt.
  - White knee boots with two buckled navy straps each.
  - Black fingerless gloves; a silver guild emblem brooch pinned at the collar.
  - Official Kaelport Hunter License card in a slim silver-framed holder clipped to the front left of her navy belt beside the buckle, with an active authorization barcode and holographic S-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Sword):** Silver longsword about 1.1 m overall: straight double-edged 85 cm blade with a shallow fuller, straight cross guard with squared ends, leather grip long enough for two hands and bound with silver wire, and a round pommel holding a pale gem in a four-claw setting. Fine nicks and a working polish, not a mirror shine.
- **Energy Discipline (Storm Stormcrown Cyan):** Sera's Surge carries Storm: branching arcs crawling up the fuller, static crackle and forked sparks off the edges. Trim details: arcs flickering in the pommel gem and a faint static flicker on the collar trim. Coat, hair and body never glow.
- **Target Adversaries (Echoes):** Echo crystal conducts, so her lightning jumps from one Echo to the next, and a full charge can overload them into a stun.
- **Basic, Flash:** She vanishes in a cyan afterimage and reappears past one enemy at the end of a single horizontal slash, crackling arcs along her path; impact at the end of the slash.
- **Skill, Arc Storm:** She spins a full turn with the sword extended, the blade throwing branching arcs off its tip; the lightning leaps to the nearest Echo and from it to every other enemy in a jagged chain (chain lightning hits every enemy, 3-turn cooldown).
- **Ultimate Ability, Heaven's Verdict:** Sera raises the sword straight overhead in both hands, point to the sky. Static lifts her silver hair and the hem of the white coat, arcs climb the blade from guard to tip in a widening crown, and the sky above the Breach answers: a web of branching lightning gathers and thickens over the whole battlefield, crackling louder with every heartbeat. She drives the sword down to point at the ground in front of her, and a pillar of lightning slams down onto every enemy at once, each pillar a dense braided bundle of forking arcs rather than a solid beam. The ground under each Echo scorches in branching fern patterns, and every Echo staggers in a shroud of crackling static (2.4x damage to every enemy, each with a 25% chance to be stunned for 1 turn). The finishing beat: the arcs drain back up into the sky, and Sera stands with the blade lowered while static ticks off her coat hem.

## Official Production Palette
- **Stormcrown Cyan (Primary Glow):** #22D3EE
- **Arc Core (Peak Highlight):** #E0FBFF
- **Static Teal (Aura Shadow):** #0E9AB5
- **High-Neck White (Inner Layer):** #E4E8EC
- **Duelist Navy (Trousers/Straps or lower body):** #1E2B4A
- **Guild Coat White (Main garment shell):** #F2F1EC
- **Blade Silver (Hardware Accent):** #BCC4CC
- **Collar Trim Teal (Warning/Stitch Detail):** #3A9DB0

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing lightning-sword knight or white-coated swordswoman characters in other franchises. No cape, crown or wings, whatever her title suggests.
- The sword must read as forged and maintained: wire-bound grip, claw-set pommel gem, fuller, plain cross guard, edge wear.
- Her Surge carries Storm, so it renders as branching electric arcs and static crackle; never solid laser bars or a smooth glowing blade, and the Ultimate's pillars must be braided forking arcs, not a single beam.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock the coat layout from her painted portrait, the swept silver hair, and the sword's length, lowered at her right side.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, female hunter named Sera Vance, 23 years old, 1.72 m, fit athletic build, pale skin, pale blue eyes, fierce determined expression, short chin-length silver hair swept to one side. Wearing an open white guild coat with navy cuffs, navy lapels and a high collar with cyan trim over a white high-neck top, navy fitted trousers, white knee boots with navy straps, black fingerless gloves, silver guild emblem brooch at the collar. Holding a silver longsword with a cross guard and a pale gem in the pommel, point lowered at her right side. Relaxed A-pose, arms slightly away from the body, feet shoulder-width. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the guild coat to warm white (#F2F1EC) with navy (#1E2B4A) cuffs and lapels, and the trousers and boot straps to the same navy. The longsword must show a shallow fuller, silver wire binding at both ends of the grip and a pale gem held in a four-claw setting on the pommel. Add subtle cyan Storm Surge glow (#22D3EE) only as thin branching arcs along the fuller, a flicker inside the pommel gem and a faint static line on the collar trim. Show the Kaelport Hunter License card in a slim silver-framed holder clipped to the front left of her navy belt beside the buckle. Keep the brooch small and flat. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Sera Vance from Ranksurge across a single composition: 1. Flash, low forward dash frozen at the end of a single horizontal slash, a fading cyan afterimage behind her and a line of crackling arcs along her path; 2. Arc Storm, mid-spin with the sword extended at arm's length, coat flaring in a circle, branching lightning leaping off the blade tip; 3. Heaven's Verdict, sword raised straight overhead in both hands, static lifting her silver hair and coat hem, arcs climbing the blade toward a storm sky just before she drives it down. Detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Heaven's Verdict
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Sera Vance executing her ultimate ability "Heaven's Verdict" under the shattered glass roof of Kaelport's central tram terminal, a Breach splitting the storm sky above. Camera low and slightly behind her, Sera driving her silver longsword down from overhead, while braided pillars of branching lightning (#22D3EE, #E0FBFF) slam down onto a row of crystalline Echo monsters across the concourse, each pillar a bundle of forking arcs, the floor scorched in branching fern patterns. Rain and glass shards hanging in the flash. Cinematic lighting, dramatic camera tilt, overwhelming S-Rank power, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Sera Vance from Ranksurge. Centered composition, face angled three-quarters, pale blue eyes with thin branching cyan filaments, fierce determined expression, short silver hair swept to one side and lifting with static, high white collar with cyan trim and the silver guild brooch visible. A single branching cyan arc crossing the deep navy background behind her, a few static sparks drifting, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** the longsword as its own mesh on weaponR; the left hand joins the grip in the Ultimate clip. Check the open coat panels' weight painting so they do not clip the legs on the spin.
- **Clips:** Idle (sword guard, blade angled low and forward in the right hand), Hit Reaction, Dead, and one clip per skill: Basic = forward dash slash, Skill = 360-degree spin slash, Ultimate = two-handed overhead raise then downward strike. Effects fire on the clip's impact frame: Flash damage at the end of the dash slash; Arc Storm chain lightning on every enemy as the spin passes front-center, jumping target to target a few frames apart; Heaven's Verdict pillars, damage and the 25% stun roll on every enemy on the frame the blade comes down.
- **In game:** unity/Assets/Resources/Models/Sera/sera.fbx with sera-base.jpg (2K), sera-normal.png (1K), sera-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.
