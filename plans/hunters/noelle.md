# Ranksurge: Noelle Creation Record

Version 1.4 (draft), 2026-12-20. History: 1.4 her images live in Subarna's Google Drive at `ranksurge/hunters/noelle/` as `noelle-portrait.jpg`, `noelle-apose.jpg` and `noelle-weapon.jpg`, all three there on 2026-12-20 (Subarna: "Each new hunter has a subfolder"); 1.3 the A-pose sheet asks for a true 90-degree side profile instead of three-quarter, for Meshy's multi-image upload (Subarna: "I'll do 1"); 1.2 the A-pose sheet leaves the sickles off (no weapon anywhere on the body, so Meshy can't fuse them into her), and the sickles get their own weapon prop prompt and full-length portrait prompt in [radiant-umbral-hunters.md](radiant-umbral-hunters.md), per Subarna ("Update prompts to say that. Have a prompt for weapon also"); 1.1 model sheet prompt made darker and more painterly, on a dark gradient backdrop with rim light, per Subarna's dark painterly rule; 1.0 written 2026-12-17 from Subarna's pick of a Christmas-themed Krampus hunter ("Make her deadly but festive while also having bust and a sexy look"). First hunter made for the Tripo vs Meshy model test.

Date: December 17, 2026 | Game id: `noelle` | Follows the format of [kai.md](kai.md)

## 1. Asset Inventory Summary
| Filename | Step | Status | Brief Description |
|---|---|---|---|
| 01_noelle_character_sheet_v1.png | Step 1 | Planned | A-pose 3-view turnaround (front, 90-degree side, back) on a dark gradient backdrop with rim light, hands clear of the body and no weapon on her. The input for the 3D model (Tripo test, then Meshy for comparison). |
| 02_noelle_character_sheet_approved.png | Step 1 | Planned | Canonical model sheet after refinement. |
| hunter-noelle.png | Step 3 | Planned | Round card portrait / splash, card framing rule. |
| noelle-weapon.png | Step 1 | Planned | The Birchbane Sickles alone, front and side views on the dark backdrop, the input for the weapon prop. Prompt in [radiant-umbral-hunters.md](radiant-umbral-hunters.md#noelles-full-length-portrait). |
| noelle-cutin.png | Step 3 | Planned | Full-length portrait, the one image the game ships (one-image rule). Prompt in [radiant-umbral-hunters.md](radiant-umbral-hunters.md#noelles-full-length-portrait). |

## 2. Character Brief & Technical Specifications

### Game Context
- Title: Ranksurge. Setting: Kaelport, a coastal megacity where Breaches spawn crystalline Echoes. Hunters are licensed E to S.
- Noelle hunts one kind of Echo: the horned, chain-dragging winter Echoes that crawl out of Breaches on the longest nights, which Kaelport's old quarter calls Krampus. Krampus here is a folklore name for an Echo type, not a copy of any existing character.

### Identity & Physical Profile
- **Name:** Noelle Vintermark
- **Id, title:** `noelle`, the Krampus Hunter
- **Age, gender:** 25, adult woman
- **Rank:** A
- **Role:** DPS
- **Affinity:** Frost, glow `#9AD8F5`
- **District:** Old Market
- **Stats:** speed 114, crit 0.22
- **Build:** 1.70 m, curvy hourglass figure with a full bust, toned athletic legs from rooftop chases.
- **Face and hair:** Fair skin with a cold flush on the cheeks, ice-blue eyes with a sly, dangerous half smile, long voluminous platinum-white waves to mid-back with crimson-dyed tips, a small sprig of holly with red berries pinned behind the left ear.
- **Personality:** Playful and teasing on the street, merciless in a Breach. She keeps a naughty list of Echoes, and she always finishes it.
- **Lore:** Raised over her family's Old Market toy shop, she watched a winter Breach take the block one December night. She came back with her grandfather's sleigh bells and a pair of sickles, and the Krampus Echoes learned to fear the sound of bells.
- **Backstory hook:** Every year on the longest night the Krampus Echoes come back, and every year she is waiting on the toy shop roof.

### Costume & Attire (fully clothed, glamour, Play-safe)
- Fitted crimson velvet coat-dress to mid-thigh with snow-white faux-fur trim at the hood, cuffs and hem, hood down.
- Black lace-up corset bodice under the open coat, sweetheart neckline showing tasteful cleavage, black lace detailing.
- Wide black leather belt with a brass buckle shaped like a sleigh bell, a curved black Echo horn trophy hanging from it on a short chain.
- Sheer black lace-patterned stockings and black thigh-high heeled boots with white fur cuffs.
- Black fingerless gloves with red stitching. Kaelport Hunter License card in a brass holder on the belt.

### Armament & Combat System
- **Weapon, the Birchbane Sickles:** a pair of hooked frost-iron sickles with hafts wrapped in pale birch bark and red ribbon, a cluster of three brass sleigh bells on each pommel. The blades are rimed with frost along the inner edge. The bells chime just before she strikes.
- **Basic, Bellchime Cut:** One enemy, ×1.1 ATK, 25% chance of Stun for 1 turn.
- **Skill, Naughty List (cooldown 3):** Every enemy, ×0.9 ATK, DefDown for 2 turns. Icon: a curled parchment list with three names slashed through in ice-blue light, two crossed sickles behind it, on a crimson circle.
- **Ultimate, Silent Night (charge 100):** Every enemy, ×2.8 ATK, 50% chance of Stun for 1 turn. She vanishes in a gust of snow, every bell in the field rings at once, and she reappears behind the enemy line as frost cuts open across them. Icon: a ring of brass bells around a snowflake split by a sickle arc.

### 3D model and animation spec
- Model sheet in an **A-pose, hands clear of the body** (per the [rigging quality plan](../2026-12-17-rigging-quality.md)), so the auto-rig cannot tie hands to thighs or the coat hem.
- Coat-dress hem and fur trim must read as one closed mass, not separate flaps, so hem weights can follow hips and thighs.
- Sickles are props held in the hands, not part of the body mesh.
- Animations: Basic = a quick cross slash; Skill = a spinning double cut; Ultimate = vanish, reappear, and an X-shaped finishing cut.
- Must pass the stretch gate (`tools/models/stretch_check.py`) before merge.

### Official Production Palette
- Ice Glow (Primary Glow): #9AD8F5
- Ice Core (Peak Highlight): #E6F7FF
- Krampus Crimson (Coat): #B3122E
- Snow Fur (Trim): #F4F1EC
- Night Lace (Corset, stockings, boots): #1B1420
- Bell Brass (Bells, buckle, hardware): #C9A44C
- Holly Green (Holly sprig, ribbon accent): #2F6B3A
- Birch Pale (Sickle hafts): #E4DCCB

### Core Originality Guidelines
- No Santa suit, no hat with a pompom, no reindeer: the festive read comes from crimson velvet, white fur, holly and bells.
- Sickles stay distinct from Silas's scythe and Diego's hook swords: short, one per hand, birch hafts, bells on the pommels.
- Frost glow only on the sickle edges and a faint breath of snow around her, not on the coat.
- Adult, glamorous and confident; fully clothed, no nudity, suitable for a Google Play rating.

## 3. Generation Prompts
Every prompt is the subject, then the RANK SURGE ART STYLE block from [../art/style.md](../art/style.md) word for word. For the model sheet the subject's full-body turnaround lines win over the block's 3:4 knees-up framing, the same way the backdrop lines do.

### Step 1: A-pose character sheet (input for Tripo and Meshy)

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and coat, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong cold blue-white rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture on velvet, fur, lace and leather, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Noelle, a 25-year-old adult woman, 1.70 m tall, curvy hourglass figure with a full bust, toned legs, fair skin with a cold flush on the cheeks, ice-blue eyes, sly dangerous half smile, long voluminous platinum-white wavy hair to mid-back with crimson-dyed tips, a small holly sprig with red berries behind the left ear. Wearing a fitted deep crimson velvet coat-dress to mid-thigh with snow-white faux-fur trim at the hood, cuffs and hem, hood down, worn open over a black lace-up corset bodice with a sweetheart neckline showing tasteful cleavage and black lace detailing, a wide black leather belt with a brass sleigh-bell buckle and a small curved black horn trophy on a short chain, sheer black lace-patterned stockings, black thigh-high heeled boots with white fur cuffs, black fingerless gloves with red stitching, a Kaelport hunter license card in a brass holder on the belt. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

### Step 3: Card portrait / splash (hunter-noelle.png)

```text
The hunter facing the viewer in a low, deadly ready stance with a hooked sickle in each hand, blades crossed in front of her hips, female hunter named Noelle, a 25-year-old adult woman, 1.70 m tall, curvy hourglass figure with a full bust, fair skin with a cold flush on the cheeks, ice-blue eyes, sly dangerous half smile, long voluminous platinum-white wavy hair with crimson-dyed tips blowing in the snow, a holly sprig with red berries behind the left ear. Wearing a fitted crimson velvet coat-dress to mid-thigh with snow-white faux-fur trim, worn open over a black lace-up corset bodice with a sweetheart neckline showing tasteful cleavage, wide black belt with a brass sleigh-bell buckle and a small black horn trophy, sheer black lace-patterned stockings, black thigh-high heeled boots with white fur cuffs, black fingerless gloves, a Kaelport hunter license card on the belt. Holding a pair of short hooked frost-iron sickles with birch-bark hafts and brass sleigh bells on the pommels, ice-blue frost glowing along the blade edges, the only weapons in the picture. Glamorous, fully clothed, no nudity. Background: a snowy Old Market rooftop in Kaelport on the longest night, string lights and a toy shop sign below, a Breach torn open in the sky with horned shadow silhouettes in the snow. Framed for a circular portrait crop: face in the upper center with the eyes about 35% from the top of the image, head fully in frame, shoulders and upper chest clearly visible below the face, nothing covering the face or chest, and the same head size and zoom as every other hunter card. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 4. IP & Ownership Record Note
Concepts, prompts and outputs in this record are proprietary to Ranksurge. Krampus is a public-domain folk figure; Noelle, the Krampus Echoes and the Birchbane Sickles are original to Ranksurge. Only assets marked Approved go into engine builds.

## 5. 3D model record
- Planned: Tripo image-to-3D plus auto-rig from the approved A-pose sheet, compared side by side with a Meshy model from the same sheet; the better one ships. No credits are spent without Subarna's yes.
