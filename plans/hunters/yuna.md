# Ranksurge: Yuna Mori Creation Record

Version 1.0 (approved by Subarna), 2026-12-12. History: 1.0 approved by Subarna along with all 16 hunter specs, after a uniqueness pass (no two hunters share a palette color, license card placement or key art setting); 0.1 first full spec, written to match the Kai Creation Record ([kai.md](kai.md)) before any image or model is generated.

Date: December 12, 2026 | Creator: Subarna Karki (spec drafted by Claude) | Folder: My Drive / ranksurge / yuna (proposed) | Game id: `yuna`

Status: **Approved spec.** Images and the 3D model are generated from this record. Details marked *(proposed)* were invented for this spec and approved with it.

# 1. Asset Inventory (planned)

| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_yuna_character_sheet_v1.jpg | Step 1 | Planned | 3-view concept sheet (front, 3/4, back) establishing the black high ponytail with its long red ribbon, the red-lined charcoal coat over wide trousers, and the sheathed katana on the left hip. |
| 02_yuna_character_sheet_approved.jpg | Step 1 | Planned | Canonical model sheet after refinement; the input for the 3D model. |
| 03_yuna_pose_exploration.jpg | Step 2 | Planned | 9:16 sheet of 3 postures, one per skill (Draw Cut, Crimson Arc, Thousand Petals); used to pick the animation clips. |
| 04_yuna_thousand_petals_key_art.jpg | Step 3 | Planned (later) | 9:16 splash of the Ultimate, Thousand Petals. |
| 05_yuna_icon.jpg | Step 4 | Planned (later) | Square 1:1 icon master. |
| 06_yuna.fbx (+ base, normal, metallic-smoothness textures) | Step 5 | Planned | Meshy rigged 3D model with skill-matched clips, for unity/Assets/Resources/Models/Yuna/. |

# 2. Character Brief & Technical Specifications

## Game Context & Worldbuilding
Same as Kai: *Ranksurge*, a free-to-play anime action hunter RPG set in Kaelport, a coastal industrial megacity plagued by Breaches that spawn crystalline Echoes. Hunters hold municipal guild licenses graded E-Rank to S-Rank. Yuna is a night-shift duelist in Kaelport's lantern-lit market wards, sent wherever one dangerous Echo must fall before it reaches a crowd.

## Identity & Physical Profile
- **Name:** Yuna Mori
- **Hunter Classification:** Rank A Hunter (Crimson Edge class specializing in single-target burst damage and precise critical strikes).
- **Age & Build:** 21 years old *(proposed)*. 1.65 m, slim and quick, built for draw-and-cut speed rather than raw strength.
- **Personality:** Cool and economical in a Breach, she measures distance and cuts once; off duty dry, a little aloof and quietly competitive.
- **Facial Features & Hair:** Light skin, a narrow face, straight brows. Sharp crimson eyes that flare to molten rose with a faint heat shimmer when she channels. Black high ponytail tied with a long red ribbon, tails past the shoulder blades; side-swept fringe.
- **Costume & Attire:**
  - Dark charcoal fitted twill coat to the knee, lined in red, high standing collar, narrow sleeves so nothing catches on the draw, back split for movement.
  - Fitted black high-neck top as the base layer.
  - Black hakama-style wide pleated trousers that hide the footwork.
  - Black tabi-style split-toe ankle boots with soft soles.
  - Red sash belt wrapped twice, knotted at the right hip, holding the scabbard on the left.
  - Official Kaelport Hunter License card in a small black lacquered holder hanging on a red cord from the front of the sash, with an active authorization barcode and holographic A-Rank emblem.

## Armament & Combat System
- **Signature Weapon (Katana):** Single-edged curved blade about 70 cm, dark steel with a pale wavy temper line. Plain oval iron guard; grip in red cord over black, fixed by two visible retaining pins; steel pommel cap. The black lacquered scabbard has a red cord wrap, a steel throat fitting with a thumb notch, and a cord loop tying it to the sash.
- **Energy Discipline (Ember Crimson Edge Rose):** Yuna's Surge carries Ember: a molten-heat seam along the edge like fresh forge steel, hairline glowing cracks down the temper line on big moves, and a thin rose trail after each cut that sheds drifting embers. Trim details: the scabbard throat fitting, glowing faintly as the blade leaves it, and a faint ember edge on the ribbon tips.
- **Target Adversaries (Echoes):** Her heat-seam edge follows the fracture lines in Echo plating, so one precise cut reaches the core, and the seams she leaves weaken a group's plating.
- **Basic, Draw Cut:** Her thumb pops the blade free, she steps in low and draws and cuts in one rising diagonal stroke, then sheathes; impact at the end of the draw stroke.
- **Skill, Crimson Arc:** She plants wide and turns her hips through a horizontal sweep at waist height, carving a flat arc of molten rose light across every enemy and leaving heat seams that lower their defense for 1 turn (3-turn cooldown).
- **Ultimate Ability, Thousand Petals:** Yuna sheathes, settles her right hand on the grip and goes completely still; embers begin to lift off the scabbard throat and the ribbon tails rise in the heat. Then she is gone, blurring through step-ins all around one Echo, drawing and cutting from every angle until dozens of afterimage strokes cross in a sphere of thin rose seams around the target, each cut shedding curled embers that drift down like falling petals. The flurry closes, she reappears behind the target with her back to it, and slides the blade home. At the click of the guard against the throat every seam on the Echo ignites at once, and it breaks apart along them in a slow fall of ember petals (a storm of crimson cuts on one enemy, 4x damage).

## Official Production Palette
- **Crimson Edge Rose (Primary Glow):** #F43F5E
- **Molten Seam Core (Peak Highlight):** #FFE1D6
- **Ember Garnet (Aura Shadow):** #B3203F
- **Lacquer Black (Inner Layer):** #141214
- **Hakama Ink Black (Trousers/Straps or lower body):** #1D1B1F
- **Night Ward Charcoal (Main garment shell):** #34343A
- **Tarnished Guard Iron (Hardware Accent):** #6E6A66
- **Sash Crimson (Warning/Stitch Detail):** #9E1B2F

## Core Originality & Anti-Infringement Guidelines
- Maintain the distinct Ranksurge anime/manhwa cel-shaded style; avoid silhouettes reminiscent of existing katana swordswoman or quick-draw duelist characters in other franchises. No school uniform or oversized blade.
- The sword must read as a working weapon: grip pins, cord wrap, iron guard, scabbard throat with thumb notch, cord loop to the sash.
- Her Surge carries Ember, so it renders as molten-heat seams, glowing cracks and drifting embers; never cartoon flame sheets, a burning blade, or solid laser trails. The petals of her Ultimate are curled ember flakes, not literal flowers.

# 3. Step-by-Step Creation Plan & Exact Generation Prompts

## Step 1: Character Design Sheet
The sheet must lock the ponytail and ribbon silhouette, the coat and trouser outline, and the sheathed sword on the left hip.

- **Initial Concept Prompt:**

*"Full-body character design sheet, 3-point turnaround, front view, 3/4 view, back view, anime action RPG style, female hunter named Yuna Mori, 21 years old, 1.65 m, slim quick build, light skin, sharp crimson eyes, cool expression, black hair in a high ponytail tied with a long red ribbon. Wearing a dark charcoal fitted coat to the knee lined in red with a high collar, black hakama-style wide trousers, black tabi-style split-toe boots, red sash belt. Katana sheathed in a black lacquered scabbard with red cord wrap, worn through the sash on the left hip. Relaxed A-pose, arms slightly away from the body, feet shoulder-width. Flat clean neutral background, model sheet turnaround, cell shaded, high detail linework, production reference concept art."*

- **Refinement Prompt:**

*"Character model sheet turnaround refinement, front, three-quarter, and back views. Set the coat to night charcoal twill (#34343A) with a crimson lining and the wide trousers to ink black (#1D1B1F); sash, ribbon and cord wrap in deep crimson (#9E1B2F). The scabbard must show a steel throat fitting with a thumb notch and a tied cord loop binding it to the sash, and the grip must show two visible retaining pins. Add subtle rose Ember Surge glow (#F43F5E) only as a faint molten seam at the scabbard throat and a faint ember edge on the frayed ribbon tips. Show the Kaelport Hunter License card in a small black lacquered holder hanging on a red cord from the front of the sash. Keep the ribbon tails clear of the scabbard in the back view. High-resolution production anime concept art, clean neutral studio background."*

## Step 2: Action Pose Exploration
- **Pose Exploration Prompt (9:16):**

*"Action pose exploration sheet, vertical 9:16 ratio, showcasing three dynamic combat poses of Yuna Mori from Ranksurge across a single composition: 1. Draw Cut, low forward step at the end of a rising diagonal draw, blade just clear of the scabbard, a thin rose trail hanging along the cut; 2. Crimson Arc, wide planted stance at the end of a full horizontal sweep, hips turned through, a long flat arc of molten rose light trailing behind the blade; 3. Thousand Petals, standing behind her target with her back to it, sliding the blade home into the scabbard, afterimage cuts and curled ember petals falling around her. Ponytail and ribbon whipping with the motion, detailed anatomical weight, clear silhouette readability, anime key frame illustration, crisp outlines, concept presentation."*

## Step 3: Final Key Art, Thousand Petals
- **Splash Illustration Prompt (9:16):**

*"Full vertical 9:16 splash illustration, dynamic anime action key art. Yuna Mori executing her ultimate ability "Thousand Petals" in a rain-slick night market street in Kaelport, paper lanterns swinging, a Breach split open above the stalls. Camera low and close, Yuna in the foreground with her back to a towering crystalline Echo, sliding her katana home into its black scabbard, while dozens of thin molten rose cut lines (#F43F5E, #FFE1D6) cross the Echo behind her and its crystal plating breaks apart along glowing seams. Curled ember flakes drifting down like petals, wet pavement reflecting rose light. Cinematic lighting, dramatic camera tilt, the stillness right after impossible speed, high fidelity anime feature film visual quality."*

## Step 4: Square App / UI Icon
- **Icon Prompt (1:1):**

*"Square 1:1 mobile app icon, dramatic anime close-up portrait of Yuna Mori from Ranksurge. Centered composition, face angled three-quarters, sharp crimson eyes with a molten rose flare, cool expression, black hair and the knot of the long red ribbon catching rose rim lighting, high collar of the charcoal coat with its red lining visible. A single thin rose cut line crossing the deep charcoal background behind her, a few ember flakes drifting, clean high-contrast edges, striking focal read at small scale, master app icon asset."*

# 4. 3D Model & Animation Spec
- **Route:** Meshy multi-image to 3D from the approved sheet's front, 3/4 and back views (2K PBR), remesh to about 30K triangles, Mixamo-compatible auto-rig, then library clips. See the [hunter 3D models plan](../2026-12-11-hunter-3d-models.md).
- **Separate parts:** the katana as its own mesh on weaponR and the scabbard as its own mesh on hipL; in Idle the blade is parented into the scabbard and moves to weaponR for attacks. Ponytail and ribbon stay in the body mesh; secondary motion later.
- **Clips:** Idle (draw-ready stance, left hand on the scabbard, right hand near the grip), Hit Reaction, Dead, and one clip per skill: Basic = quick draw slash and sheathe, Skill = wide horizontal sword sweep, Ultimate = multi-slash flurry combo ending in a sheathe. Effects fire on the clip's impact frame: Draw Cut damage at the end of the draw stroke; Crimson Arc damage and the defense-down status on every enemy at the middle of the sweep; Thousand Petals runs the cut VFX through the flurry and lands its single 4x hit on the final sheathe frame.
- **In game:** unity/Assets/Resources/Models/Yuna/yuna.fbx with yuna-base.jpg (2K), yuna-normal.png (1K), yuna-metallic-smoothness.png (1K); under about 10 MB.

# 5. IP & Ownership Record Note
All concepts, text prompts, image outputs, and asset files in this record are proprietary intellectual property developed for the prototype and playtest phases of *Ranksurge*. Prompts, revision notes and outputs are dated in this file's version history and the repository's commit history as a chain of custody. Assets labeled Draft or Planned are for internal pipeline reference only; only assets marked Approved go into engine builds, playtests or marketing.

## Design sync addendum (2026-12-19, PR #174) — full-length portrait

The shipped full-length portrait (`yuna-cutin.png`, PR #174) differs from this
record: black leather armour and corset with a red sash and red skirt panels instead of the knee-length coat. GameData's `look` line now describes the portrait. The record
above is kept as written; this addendum supersedes it for the shipped art.
