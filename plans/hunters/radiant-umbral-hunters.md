# Ranksurge: 12 new Radiant, Umbral and Storm hunters

**Version 1.3** · history:

- 1.3 (2026-12-20): the A-pose sheets ask for a true 90-degree side profile instead of a three-quarter view, so front, side and back can go into Meshy's multi-image upload, per Subarna's pick of that upload ("I'll do 1").
- 1.2 (2026-12-20): Subarna tried Liv's A-pose sheet and the candelabra staff on her back ran past her hand and down beside her legs, which Meshy could fuse into her arm or skirt. Per Subarna ("Update prompts to say that. Have a prompt for weapon also"): every A-pose sheet now has the hunter carry no weapon at all, not even a strap for one, and every hunter, Noelle included, gets a weapon prop prompt of its own.
- 1.1 (2026-12-20): Kiri's Ultimate renamed from Eye of the Storm to Kite Cyclone, since Suki's Skill already has that name and abilities share icons by name.
- 1.0 (2026-12-20): written after Subarna picked the Radiant and Umbral pair ("Radiant and Umbral") and asked that "new hunter types have a prompt to generate full length portraits in a frame so that we can render the best model possible" and to "create more Christmas themed hunters". Twelve hunters that, with Noelle, take the roster from 37 to 50. Specs for Subarna's review; nothing is in the game yet.

See the [new types plan](../2026-12-20-new-hunter-types.md) for how the types work. Every prompt here is the subject, then the Rank Surge art style block word for word, with nothing after it ([art/style.md](../art/style.md)), dark painterly in the subject too.

## The roster at a glance

Seven of the twelve are Christmas themed (marked 🎄 here only), so with Noelle 8 of the 13 new hunters are winter-holiday hunters for a December launch. All are adults.

| Id | Name | Type | Rank | Role | Christmas |
|---|---|---|---|---|---|
| `liv` | Liv Sandell, Lucia Lightbearer | Radiant | S | Healer, cleanses | 🎄 yes |
| `estelle` | Estelle Marchetti, Treetop Star | Radiant | A | DPS, blinds | 🎄 yes |
| `nikolai` | Nikolai Volkov, Midnight Gift-Runner | Radiant | B | Support, attack up | 🎄 yes |
| `oren` | Oren Adeyemi, Lighthouse Keeper | Radiant | C | Tank, blinds | no |
| `tamsin` | Tamsin Reyes, Flashbulb | Radiant | D | DPS, blinds | no |
| `isolde` | Isolde Perchtwald, Yule Witch | Umbral | S | Debuffer, marks | 🎄 yes |
| `anton` | Anton Belzer, Belsnickel | Umbral | A | Bruiser, marks | 🎄 yes |
| `jola` | Jola Kettering, Yule Cat | Umbral | B | Assassin, marks | 🎄 yes |
| `malik` | Malik Osei, Shadow Collector | Umbral | C | DPS, marks | no |
| `rowan` | Rowan Ashdown, Night Shift | Umbral | D | Debuffer, marks | no |
| `brix` | Brix Halvorsen, Blitzen Courier | Storm | A | DPS, chains | 🎄 yes |
| `kiri` | Kiri Tanaka-Wells, Stormkite | Storm | B | Crowd control, stuns | no |
| `noelle` | Noelle Vintermark, Krampus Hunter | Frost | A | DPS | 🎄 yes (own spec: [noelle.md](noelle.md)) |

- **Types:** Radiant 5, Umbral 5, Storm 2, Frost 1 (Noelle). Final roster: Ember 9, Frost 10, Storm 9, Radiant 5, Umbral 5, Charm 5, Venom 4, Surge 3 = 50.
- **Ranks (with Noelle):** 2 S, 4 A, 3 B, 2 C, 2 D. Each new type has one hunter at every rank, so a Radiant and an Umbral hunter can come from the first pulls.
- **Gender:** 7 women, 6 men (with Noelle).
- **Statuses:** Blind (the target's hits have a 50% chance to miss) and Mark (the target takes 25% more damage), built with the types. Radiant heals also remove one bad status. Every other status is one the game already has.

## Three images per hunter

1. **Full-length portrait** (`<id>-cutin.png`): the one image the game ships per hunter. The whole body, head to toe, sits inside the frame with space around it, so the game can cut the round card from it and Meshy gets a clean full-body reference. Hands and feet are fully drawn and apart from the body.
2. **A-pose model sheet** (`<id>-sheet.png`): front, side (90-degree profile) and back views in an A-pose, ready to upload to Meshy as three separate images, with hands clear of the body, on the dark gradient backdrop, per the [rigging quality plan](../2026-12-17-rigging-quality.md). This is the input for the 3D model. The hunter carries no weapon in it, not even on the back or the belt, so Meshy can't fuse a weapon into an arm, a leg or the clothes.
3. **Weapon prop sheet** (`<id>-weapon.png`): the weapon alone, front and side views, whole and upright on the same dark backdrop. This is the input for the weapon's own 3D prop, which the game puts in the hunter's hand.

## 1. Liv Sandell 🎄

- **Id, title:** `liv`, Lucia Lightbearer
- **Age, gender:** 26, female
- **Type, rank, role:** Radiant, S, Healer, cleanses
- **Glow:** `#FEF3C7` · **District:** Old Market
- **Stats:** speed 108, crit 0.12, HP x1.1
- **Weapon:** A tall silver candelabra staff topped with a ring of seven white candles that burn with gold light and never melt.
- **Appearance:** 1.72 m, tall and graceful with a full figure. Fair Nordic skin, soft grey-blue eyes, serene confident smile, long straight white-blonde hair in a loose crown braid, a living crown of evergreen lingonberry leaves and four small gold-flame candles on her head. A fitted white silk gown with a deep sweetheart neckline, a wide crimson sash tied at the waist, sheer white lace sleeves, a short white fur capelet, white heeled boots, and a Kaelport hunter license card pinned to the sash.
- **Personality:** Calm in any crisis. She sings the old Lucia hymn under her breath when a fight turns bad.
- **Lore:** Old Market's choir leader. On the longest night a Breach tried to swallow the Lucia procession, and her candles kept burning in the dark.
- **Basic, Candle Hymn:** One enemy, x1.0 ATK, 30% chance of Blind for 1 turn.
- **Skill, Saint's Procession (cooldown 4):** Heals every ally for 22% of max HP and removes one bad status from each (Radiant heals always cleanse).
- **Ultimate, Longest Night's Dawn:** Heals every ally for 30% of max HP, shields them for 15%, and Blinds every enemy for 2 turns.

**Full-length portrait prompt** (save as `liv-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing tall, the candelabra staff planted beside her and her free hand raised in a blessing. Female hunter named Liv, a 26-year-old adult woman. 1.72 m, tall and graceful with a full figure. Fair Nordic skin, soft grey-blue eyes, serene confident smile, long straight white-blonde hair in a loose crown braid, a living crown of evergreen lingonberry leaves and four small gold-flame candles on her head. A fitted white silk gown with a deep sweetheart neckline, a wide crimson sash tied at the waist, sheer white lace sleeves, a short white fur capelet, white heeled boots, and a Kaelport hunter license card pinned to the sash. Glamorous, fully clothed, no nudity. Holding a tall silver candelabra staff topped with a ring of seven white candles that burn with gold light and never melt, the only weapon in the picture, with a warm gold-white radiant glow only on the weapon and one or two trim details. Background: a snowy Old Market square at midnight, a procession of candlelit figures behind her and a Breach in the sky held back by the candlelight, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `liv-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Liv, a 26-year-old adult woman. 1.72 m, tall and graceful with a full figure. Fair Nordic skin, soft grey-blue eyes, serene confident smile, long straight white-blonde hair in a loose crown braid, a living crown of evergreen lingonberry leaves and four small gold-flame candles on her head. A fitted white silk gown with a deep sweetheart neckline, a wide crimson sash tied at the waist, sheer white lace sleeves, a short white fur capelet, white heeled boots, and a Kaelport hunter license card pinned to the sash. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `liv-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A tall silver candelabra staff topped with a ring of seven white candles that burn with gold light and never melt. It is Liv's weapon, with a warm gold-white radiant glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 2. Estelle Marchetti 🎄

- **Id, title:** `estelle`, Treetop Star
- **Age, gender:** 24, female
- **Type, rank, role:** Radiant, A, DPS, blinds
- **Glow:** `#FDE68A` · **District:** Skyline Towers
- **Stats:** speed 118, crit 0.24
- **Weapon:** A gold star-tipped spear: the head is a five-point crystal star, like the top of a Christmas tree, that flares white when it strikes.
- **Appearance:** 1.68 m, athletic and curvy. Warm olive skin, bright amber eyes, playful daring grin, glossy dark brown hair in a high ponytail tied with gold tinsel ribbon. A fitted emerald-green velvet bodysuit with gold filigree trim and a sweetheart neckline, a short flared gold-and-green skirt layer, sheer black tights, gold-buckled knee boots, long gold opera gloves, and a Kaelport hunter license card on a gold chain at her hip.
- **Personality:** A rooftop free-runner who loves an audience. Bright, cheeky and fearless.
- **Lore:** She ran rooftop holiday light shows above Skyline Towers until a Breach dimmed the whole skyline; her star spear lit it back up.
- **Basic, Star Thrust:** One enemy, x1.1 ATK.
- **Skill, Tinsel Flash (cooldown 3):** Every enemy, x0.9 ATK, Blind for 2 turns.
- **Ultimate, Topper Nova:** One enemy, x3.8 ATK, Blind for 2 turns.

**Full-length portrait prompt** (save as `estelle-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing tall with her weight on one hip, the star spear held upright at her side and her free hand on her hip. Female hunter named Estelle, a 24-year-old adult woman. 1.68 m, athletic and curvy. Warm olive skin, bright amber eyes, playful daring grin, glossy dark brown hair in a high ponytail tied with gold tinsel ribbon. A fitted emerald-green velvet bodysuit with gold filigree trim and a sweetheart neckline, a short flared gold-and-green skirt layer, sheer black tights, gold-buckled knee boots, long gold opera gloves, and a Kaelport hunter license card on a gold chain at her hip. Glamorous, fully clothed, no nudity. Holding a gold star-tipped spear, the only weapon in the picture, with a warm gold-white radiant glow only on the weapon and one or two trim details. Background: a Skyline Towers rooftop at night strung with Christmas lights, a giant lit tree in the plaza far below, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `estelle-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Estelle, a 24-year-old adult woman. 1.68 m, athletic and curvy. Warm olive skin, bright amber eyes, playful daring grin, glossy dark brown hair in a high ponytail tied with gold tinsel ribbon. A fitted emerald-green velvet bodysuit with gold filigree trim and a sweetheart neckline, a short flared gold-and-green skirt layer, sheer black tights, gold-buckled knee boots, long gold opera gloves, and a Kaelport hunter license card on a gold chain at her hip. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `estelle-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A gold star-tipped spear: the head is a five-point crystal star, like the top of a Christmas tree, that flares white when it strikes. It is Estelle's weapon, with a warm gold-white radiant glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 3. Nikolai Volkov 🎄

- **Id, title:** `nikolai`, Midnight Gift-Runner
- **Age, gender:** 34, male
- **Type, rank, role:** Radiant, B, Support, attack up
- **Glow:** `#FCD34D` · **District:** Harbor 7
- **Stats:** speed 106, crit 0.10, HP x1.15
- **Weapon:** A gilded hooked staff shaped like a shepherd's crook, with a small brass bell and a red ribbon at the hook.
- **Appearance:** 1.88 m, broad-shouldered and fit. Fair skin with ruddy cheeks, warm hazel eyes, kind lopsided smile, short auburn hair and a short trimmed auburn beard. A long deep-crimson wool greatcoat with white fur collar and cuffs and gold toggle buttons, a dark green knit sweater, brown leather gloves, black trousers, snow boots, a heavy canvas gift sack slung across his back, and a Kaelport hunter license card clipped to the coat.
- **Personality:** Warm and dependable. He remembers every child's name in the harbor district.
- **Lore:** A Harbor 7 dock courier who delivers presents to families the Breaches left homeless. Every winter, the presents always arrive.
- **Basic, Crook Swing:** One enemy, x1.0 ATK.
- **Skill, Open the Sack (cooldown 4):** Gives every ally Attack up for 2 turns and fills 15% of their turn meter.
- **Ultimate, Every Door, One Night:** Heals every ally for 18% of max HP, removes one bad status from each, and gives Attack up for 2 turns.

**Full-length portrait prompt** (save as `nikolai-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, striding forward with the crook in one hand and the gift sack over his shoulder. Male hunter named Nikolai, a 34-year-old adult man. 1.88 m, broad-shouldered and fit. Fair skin with ruddy cheeks, warm hazel eyes, kind lopsided smile, short auburn hair and a short trimmed auburn beard. A long deep-crimson wool greatcoat with white fur collar and cuffs and gold toggle buttons, a dark green knit sweater, brown leather gloves, black trousers, snow boots, a heavy canvas gift sack slung across his back, and a Kaelport hunter license card clipped to the coat. Holding a gilded hooked staff shaped like a shepherd's crook, with a small brass bell and a red ribbon at the hook, the only weapon in the picture, with a warm gold-white radiant glow only on the weapon and one or two trim details. Background: the snowy Harbor 7 docks at night, cargo cranes hung with lights and a cracked Breach over the water, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `nikolai-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Nikolai, a 34-year-old adult man. 1.88 m, broad-shouldered and fit. Fair skin with ruddy cheeks, warm hazel eyes, kind lopsided smile, short auburn hair and a short trimmed auburn beard. A long deep-crimson wool greatcoat with white fur collar and cuffs and gold toggle buttons, a dark green knit sweater, brown leather gloves, black trousers, snow boots, a heavy canvas gift sack slung across his back, and a Kaelport hunter license card clipped to the coat. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `nikolai-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A gilded hooked staff shaped like a shepherd's crook, with a small brass bell and a red ribbon at the hook. It is Nikolai's weapon, with a warm gold-white radiant glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 4. Oren Adeyemi

- **Id, title:** `oren`, Lighthouse Keeper
- **Age, gender:** 38, male
- **Type, rank, role:** Radiant, C, Tank, blinds
- **Glow:** `#FEF9C3` · **District:** Harbor 7
- **Stats:** speed 92, crit 0.08, HP x1.4, DEF x1.35
- **Weapon:** A round brass lighthouse-lens shield with a glass Fresnel lens at its center that throws a blinding beam.
- **Appearance:** 1.93 m, huge and barrel-chested. Deep brown skin, steady dark eyes, calm serious face, close-cropped grey-flecked hair and a full grey-flecked beard. A heavy navy oilskin coat over a cable-knit cream sweater, brass-buttoned waistcoat, thick canvas trousers, salt-stained work boots, and a Kaelport hunter license card on a lanyard.
- **Personality:** Few words, endless patience. He has never once let the light go out.
- **Lore:** He kept Kaelport's last lighthouse burning through the night of the first Breaches and guided forty boats home.
- **Basic, Lens Bash:** One enemy, x0.9 ATK. Enemies aim at him more often (front-liner).
- **Skill, Harbor Beacon (cooldown 4):** Shields every ally for 15% of max HP and Blinds one enemy for 2 turns.
- **Ultimate, Full Beam:** Shields every ally for 20% of max HP, then hits every enemy for x1.2 ATK with a 50% chance of Blind for 2 turns.

**Full-length portrait prompt** (save as `oren-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, planted in a wide guard stance, the lens shield raised in front of his chest. Male hunter named Oren, a 38-year-old adult man. 1.93 m, huge and barrel-chested. Deep brown skin, steady dark eyes, calm serious face, close-cropped grey-flecked hair and a full grey-flecked beard. A heavy navy oilskin coat over a cable-knit cream sweater, brass-buttoned waistcoat, thick canvas trousers, salt-stained work boots, and a Kaelport hunter license card on a lanyard. Holding a round brass lighthouse-lens shield with a glass Fresnel lens at its center that throws a blinding beam, the only weapon in the picture, with a warm gold-white radiant glow only on the weapon and one or two trim details. Background: a storm-lashed lighthouse gallery over the black sea at night, its beam cutting through rain, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `oren-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Oren, a 38-year-old adult man. 1.93 m, huge and barrel-chested. Deep brown skin, steady dark eyes, calm serious face, close-cropped grey-flecked hair and a full grey-flecked beard. A heavy navy oilskin coat over a cable-knit cream sweater, brass-buttoned waistcoat, thick canvas trousers, salt-stained work boots, and a Kaelport hunter license card on a lanyard. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `oren-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A round brass lighthouse-lens shield with a glass Fresnel lens at its center that throws a blinding beam. It is Oren's weapon, with a warm gold-white radiant glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 5. Tamsin Reyes

- **Id, title:** `tamsin`, Flashbulb
- **Age, gender:** 21, female
- **Type, rank, role:** Radiant, D, DPS, blinds
- **Glow:** `#FFFBEB` · **District:** Subway Line 9
- **Stats:** speed 120, crit 0.20
- **Weapon:** A vintage press camera with a huge chrome flash reflector rigged to fire blinding bursts of light.
- **Appearance:** 1.62 m, slim and quick. Light brown skin, big dark eyes, eager grin, a messy chin-length black bob with a gold clip. An oversized cropped denim jacket covered in enamel pins over a white crop top, high-waisted black cargo shorts, black fishnet tights, chunky white sneakers, a camera strap across her chest, and a Kaelport hunter license card in a clear phone case.
- **Personality:** A nosy street photographer who never stops shooting, even mid-fight.
- **Lore:** She snuck into Subway Line 9 to photograph a Breach and found out her flash made the Echoes flinch.
- **Basic, Snapshot:** One enemy, x1.1 ATK, 25% chance of Blind for 1 turn.
- **Skill, Burst Mode (cooldown 3):** One enemy, three hits of x0.6 ATK, Blind for 2 turns.
- **Ultimate, Front Page:** Every enemy, x2.2 ATK, 60% chance of Blind for 2 turns.

**Full-length portrait prompt** (save as `tamsin-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright with the camera raised to her eye in both hands and the flash going off. Female hunter named Tamsin, a 21-year-old adult woman. 1.62 m, slim and quick. Light brown skin, big dark eyes, eager grin, a messy chin-length black bob with a gold clip. An oversized cropped denim jacket covered in enamel pins over a white crop top, high-waisted black cargo shorts, black fishnet tights, chunky white sneakers, a camera strap across her chest, and a Kaelport hunter license card in a clear phone case. Glamorous, fully clothed, no nudity. Holding a vintage press camera with a huge chrome flash reflector rigged to fire blinding bursts of light, the only weapon in the picture, with a warm gold-white radiant glow only on the weapon and one or two trim details. Background: a graffiti-covered Subway Line 9 platform with flickering lights and glowing crystal Echo shards on the tracks, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `tamsin-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Tamsin, a 21-year-old adult woman. 1.62 m, slim and quick. Light brown skin, big dark eyes, eager grin, a messy chin-length black bob with a gold clip. An oversized cropped denim jacket covered in enamel pins over a white crop top, high-waisted black cargo shorts, black fishnet tights, chunky white sneakers, a camera strap across her chest, and a Kaelport hunter license card in a clear phone case. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `tamsin-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A vintage press camera with a huge chrome flash reflector rigged to fire blinding bursts of light. It is Tamsin's weapon, with a warm gold-white radiant glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 6. Isolde Perchtwald 🎄

- **Id, title:** `isolde`, Yule Witch
- **Age, gender:** 29, female
- **Type, rank, role:** Umbral, S, Debuffer, marks
- **Glow:** `#6366F1` · **District:** Hollow Sun
- **Stats:** speed 114, crit 0.20
- **Weapon:** A black iron spindle staff wound with glowing indigo thread, a small carved wooden mask of an old crone hanging from its top.
- **Appearance:** 1.75 m, tall with a full hourglass figure. Pale skin, sharp violet eyes, cool knowing smile, very long straight raven-black hair with a single silver streak, a crown of dried winter berries and twigs. A fitted deep-indigo velvet gown with a plunging lace neckline and black fur trim, a long hooded black cloak lined in midnight blue, a silver-chain girdle hung with keys and small iron bells, black lace gloves, heeled black boots, and a Kaelport hunter license card on the girdle.
- **Personality:** Strict but fair, the old-world spirit who checks whether the house was kept well before the new year.
- **Lore:** In old Kaelport tales, Frau Perchta visits in the twelve nights after Christmas. Isolde took the name when she started hunting the Echoes that walk those nights.
- **Basic, Spindle Prick:** One enemy, x1.1 ATK, 30% chance of Mark for 2 turns.
- **Skill, Twelve Nights' Ledger (cooldown 3):** Every enemy, x0.9 ATK, Mark for 2 turns.
- **Ultimate, Spinning the Year Shut:** Every enemy, x2.6 ATK, Mark and Defense down for 2 turns.

**Full-length portrait prompt** (save as `isolde-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing in a sweep of her cloak, the spindle staff held out to one side with indigo thread unspooling into the air. Female hunter named Isolde, a 29-year-old adult woman. 1.75 m, tall with a full hourglass figure. Pale skin, sharp violet eyes, cool knowing smile, very long straight raven-black hair with a single silver streak, a crown of dried winter berries and twigs. A fitted deep-indigo velvet gown with a plunging lace neckline and black fur trim, a long hooded black cloak lined in midnight blue, a silver-chain girdle hung with keys and small iron bells, black lace gloves, heeled black boots, and a Kaelport hunter license card on the girdle. Glamorous, fully clothed, no nudity. Holding a black iron spindle staff wound with glowing indigo thread, a small carved wooden mask of an old crone hanging from its top, the only weapon in the picture, with a deep indigo shadow glow with violet edges only on the weapon and one or two trim details. Background: a snow-buried old observatory under the Hollow Sun's black eclipse, twelve lanterns burning violet in the snow, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `isolde-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Isolde, a 29-year-old adult woman. 1.75 m, tall with a full hourglass figure. Pale skin, sharp violet eyes, cool knowing smile, very long straight raven-black hair with a single silver streak, a crown of dried winter berries and twigs. A fitted deep-indigo velvet gown with a plunging lace neckline and black fur trim, a long hooded black cloak lined in midnight blue, a silver-chain girdle hung with keys and small iron bells, black lace gloves, heeled black boots, and a Kaelport hunter license card on the girdle. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `isolde-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A black iron spindle staff wound with glowing indigo thread, a small carved wooden mask of an old crone hanging from its top. It is Isolde's weapon, with a deep indigo shadow glow with violet edges only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 7. Anton Belzer 🎄

- **Id, title:** `anton`, Belsnickel
- **Age, gender:** 41, male
- **Type, rank, role:** Umbral, A, Bruiser, marks
- **Glow:** `#818CF8` · **District:** Red Spire
- **Stats:** speed 100, crit 0.15, HP x1.25, DEF x1.15
- **Weapon:** A heavy flail made of iron birch-switch chains bound to a black wooden handle, tipped with small iron bells.
- **Appearance:** 1.95 m, towering and burly. Weathered pale skin, deep-set grey eyes, gruff scowl, wild dark-brown hair and a long braided beard with small bells tied in it. A ragged hooded coat of dark brown fur and patched leather over a black wool tunic, a wide leather belt hung with small wrapped presents and a bundle of switches, heavy fur-wrapped boots, and a Kaelport hunter license card nailed to the belt.
- **Personality:** Gruff, honest and unexpectedly gentle with children. Bullies get the switch.
- **Lore:** He plays the Belsnickel at Red Spire's winter fair, the furred visitor who asks if you've been good. When Echoes crashed the fair, the switches turned out to be real iron.
- **Basic, Switch Lash:** One enemy, x1.1 ATK. Enemies aim at him more often (front-liner).
- **Skill, Naughty List (cooldown 3):** One enemy, x1.6 ATK, Mark for 2 turns.
- **Ultimate, Coal and Iron:** One enemy, x3.4 ATK. If the target is Marked, also stuns it for 1 turn.

**Full-length portrait prompt** (save as `anton-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, looming in a heavy stance, the chain flail hanging from one fist and his other hand held out palm-up as if asking a question. Male hunter named Anton, a 41-year-old adult man. 1.95 m, towering and burly. Weathered pale skin, deep-set grey eyes, gruff scowl, wild dark-brown hair and a long braided beard with small bells tied in it. A ragged hooded coat of dark brown fur and patched leather over a black wool tunic, a wide leather belt hung with small wrapped presents and a bundle of switches, heavy fur-wrapped boots, and a Kaelport hunter license card nailed to the belt. Holding a heavy flail made of iron birch-switch chains bound to a black wooden handle, tipped with small iron bells, the only weapon in the picture, with a deep indigo shadow glow with violet edges only on the weapon and one or two trim details. Background: Red Spire's ruined winter fair at night, broken carousel lights and snow falling through a red Breach glow, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `anton-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Anton, a 41-year-old adult man. 1.95 m, towering and burly. Weathered pale skin, deep-set grey eyes, gruff scowl, wild dark-brown hair and a long braided beard with small bells tied in it. A ragged hooded coat of dark brown fur and patched leather over a black wool tunic, a wide leather belt hung with small wrapped presents and a bundle of switches, heavy fur-wrapped boots, and a Kaelport hunter license card nailed to the belt. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `anton-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A heavy flail made of iron birch-switch chains bound to a black wooden handle, tipped with small iron bells. It is Anton's weapon, with a deep indigo shadow glow with violet edges only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 8. Jola Kettering 🎄

- **Id, title:** `jola`, Yule Cat
- **Age, gender:** 23, female
- **Type, rank, role:** Umbral, B, Assassin, marks
- **Glow:** `#A5B4FC` · **District:** Rift Core
- **Stats:** speed 124, crit 0.28
- **Weapon:** Clawed black steel gauntlets with curved claw blades, a tiny silver bell on each wrist.
- **Appearance:** 1.65 m, lithe and curvy. Light skin dusted with freckles, glowing gold cat-like eyes, sly toothy grin, a black pixie cut with two soft black cat-ear tufts of hair. A fitted black knit turtleneck crop sweater with a cutout neckline, a short black faux-fur cropped jacket, black leather shorts over sheer black tights, thigh-high black boots, a long black faux-fur tail on her belt, a red ribbon collar with a silver bell, and a Kaelport hunter license card tucked in the collar ribbon.
- **Personality:** Playful and cruel to anyone who leaves others out in the cold.
- **Lore:** Named for the Icelandic Yule Cat that hunts anyone without new clothes at Christmas. Jola knits scarves for the homeless of Kaelport, and stalks whatever preys on them.
- **Basic, Pounce:** One enemy, x1.2 ATK.
- **Skill, Stalk the Cold (cooldown 3):** One enemy, x1.5 ATK, Mark for 2 turns.
- **Ultimate, Nine Lives Rend:** One enemy, x4.0 ATK. Deals 50% more if the target is Marked.

**Full-length portrait prompt** (save as `jola-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright in a light prowling stance, one clawed hand raised beside her face and the other at her side, tail curled behind her. Female hunter named Jola, a 23-year-old adult woman. 1.65 m, lithe and curvy. Light skin dusted with freckles, glowing gold cat-like eyes, sly toothy grin, a black pixie cut with two soft black cat-ear tufts of hair. A fitted black knit turtleneck crop sweater with a cutout neckline, a short black faux-fur cropped jacket, black leather shorts over sheer black tights, thigh-high black boots, a long black faux-fur tail on her belt, a red ribbon collar with a silver bell, and a Kaelport hunter license card tucked in the collar ribbon. Glamorous, fully clothed, no nudity. Wearing clawed black steel gauntlets with the curved claw blades out, the only weapons in the picture, with a deep indigo shadow glow with violet edges only on the weapon and one or two trim details. Background: a snowy rooftop above the Rift Core at night, warm lit windows below and a violet Breach overhead, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `jola-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Jola, a 23-year-old adult woman. 1.65 m, lithe and curvy. Light skin dusted with freckles, glowing gold cat-like eyes, sly toothy grin, a black pixie cut with two soft black cat-ear tufts of hair. A fitted black knit turtleneck crop sweater with a cutout neckline, a short black faux-fur cropped jacket, black leather shorts over sheer black tights, thigh-high black boots, a long black faux-fur tail on her belt, a red ribbon collar with a silver bell, and a Kaelport hunter license card tucked in the collar ribbon. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `jola-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: Clawed black steel gauntlets with curved claw blades, a tiny silver bell on each wrist. It is Jola's weapon, with a deep indigo shadow glow with violet edges only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 9. Malik Osei

- **Id, title:** `malik`, Shadow Collector
- **Age, gender:** 31, male
- **Type, rank, role:** Umbral, C, DPS, marks
- **Glow:** `#7C83F7` · **District:** Subway Line 9
- **Stats:** speed 112, crit 0.20
- **Weapon:** A black kusarigama: a short sickle on a long chain that trails shadow when it swings.
- **Appearance:** 1.84 m, lean and sharp. Dark brown skin, cool dark eyes, faint smirk, high-top fade with sharp lines and a thin gold earring. A long black tailored trench coat over a charcoal turtleneck, slim black trousers, polished black boots, black leather gloves, a small black ledger book on a chain at his hip, and a Kaelport hunter license card in the ledger.
- **Personality:** Polite, precise and always collects what he is owed.
- **Lore:** A Subway Line 9 debt collector who signed a contract with a shadow Echo and now hunts the others to pay it off.
- **Basic, Chain Hook:** One enemy, x1.1 ATK, 25% chance of Mark for 2 turns.
- **Skill, Overdue (cooldown 3):** Every enemy, x0.8 ATK, Mark for 1 turn.
- **Ultimate, Final Notice:** One enemy, x3.6 ATK, Mark for 2 turns.

**Full-length portrait prompt** (save as `malik-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright facing forward, the sickle in one hand and the chain swinging in a dark arc from the other. Male hunter named Malik, a 31-year-old adult man. 1.84 m, lean and sharp. Dark brown skin, cool dark eyes, faint smirk, high-top fade with sharp lines and a thin gold earring. A long black tailored trench coat over a charcoal turtleneck, slim black trousers, polished black boots, black leather gloves, a small black ledger book on a chain at his hip, and a Kaelport hunter license card in the ledger. Holding a black kusarigama, the only weapon in the picture, with a deep indigo shadow glow with violet edges only on the weapon and one or two trim details. Background: a dim Subway Line 9 tunnel with flickering signal lights and shadows crawling along the tiles, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `malik-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Malik, a 31-year-old adult man. 1.84 m, lean and sharp. Dark brown skin, cool dark eyes, faint smirk, high-top fade with sharp lines and a thin gold earring. A long black tailored trench coat over a charcoal turtleneck, slim black trousers, polished black boots, black leather gloves, a small black ledger book on a chain at his hip, and a Kaelport hunter license card in the ledger. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `malik-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A black kusarigama: a short sickle on a long chain that trails shadow when it swings. It is Malik's weapon, with a deep indigo shadow glow with violet edges only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 10. Rowan Ashdown

- **Id, title:** `rowan`, Night Shift
- **Age, gender:** 22, male
- **Type, rank, role:** Umbral, D, Debuffer, marks
- **Glow:** `#94A3F8` · **District:** Old Market
- **Stats:** speed 104, crit 0.12
- **Weapon:** A battered steel grave-digger's spade with indigo runes scratched into the blade.
- **Appearance:** 1.79 m, wiry. Pale skin, tired dark-green eyes, shy half smile, messy black hair falling over one eye. A dark grey hooded work jacket with reflective stripes over a black hoodie, worn work trousers, muddy steel-toe boots, fingerless gloves, a small cracked pocket watch on a chain, and a Kaelport hunter license card on a lanyard.
- **Personality:** Quiet and spooked easily, but he never runs when someone needs him.
- **Lore:** The night groundskeeper of Old Market's cemetery. When the dead started walking out of a Breach, he dug them back in.
- **Basic, Spade Swing:** One enemy, x1.0 ATK.
- **Skill, Grave Mark (cooldown 3):** One enemy, x1.2 ATK, Mark and Defense down for 2 turns.
- **Ultimate, Six Feet Under:** Every enemy, x2.0 ATK, Mark for 2 turns.

**Full-length portrait prompt** (save as `rowan-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright with the spade planted beside him, one hand on its handle, looking out warily. Male hunter named Rowan, a 22-year-old adult man. 1.79 m, wiry. Pale skin, tired dark-green eyes, shy half smile, messy black hair falling over one eye. A dark grey hooded work jacket with reflective stripes over a black hoodie, worn work trousers, muddy steel-toe boots, fingerless gloves, a small cracked pocket watch on a chain, and a Kaelport hunter license card on a lanyard. Holding a battered steel grave-digger's spade with indigo runes scratched into the blade, the only weapon in the picture, with a deep indigo shadow glow with violet edges only on the weapon and one or two trim details. Background: a foggy Old Market cemetery at night with crooked headstones and a faint violet Breach glow in the mist, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `rowan-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Rowan, a 22-year-old adult man. 1.79 m, wiry. Pale skin, tired dark-green eyes, shy half smile, messy black hair falling over one eye. A dark grey hooded work jacket with reflective stripes over a black hoodie, worn work trousers, muddy steel-toe boots, fingerless gloves, a small cracked pocket watch on a chain, and a Kaelport hunter license card on a lanyard. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `rowan-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A battered steel grave-digger's spade with indigo runes scratched into the blade. It is Rowan's weapon, with a deep indigo shadow glow with violet edges only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 11. Brix Halvorsen 🎄

- **Id, title:** `brix`, Blitzen Courier
- **Age, gender:** 27, male
- **Type, rank, role:** Storm, A, DPS, chains
- **Glow:** `#A78BFA` · **District:** Skyline Towers
- **Stats:** speed 122, crit 0.22
- **Weapon:** Twin lightning-charged sleigh-runner blades: long curved steel blades shaped like sled runners, crackling with violet lightning.
- **Appearance:** 1.83 m, athletic racer build. Fair skin with windburned cheeks, electric blue eyes, cocky grin, spiky silver-blond hair, a sleek dark helmet with small brass reindeer antlers pushed up on his head. A fitted crimson-and-black racing jacket with white fur collar and lightning-bolt piping, black armored racing trousers, red racing boots, brass goggles around his neck, harness bells on his belt, and a Kaelport hunter license card clipped to the jacket.
- **Personality:** Fast, loud and always on time. He thinks every fight is a race.
- **Lore:** Kaelport's fastest storm-sled courier. He rode a lightning sleigh straight through a Breach on Christmas Eve to deliver medicine across the city.
- **Basic, Runner Slash:** One enemy, x1.1 ATK, 25% chance to chain 40% of the hit to a second enemy.
- **Skill, Sleigh Drift (cooldown 3):** Every enemy, x1.0 ATK, 30% chance of Stun for 1 turn.
- **Ultimate, Christmas Eve Express:** Every enemy, x2.4 ATK, and fills 30% of his own turn meter.

**Full-length portrait prompt** (save as `brix-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright with knees slightly bent, a runner blade in each hand held out to the sides and trailing violet lightning sparks. Male hunter named Brix, a 27-year-old adult man. 1.83 m, athletic racer build. Fair skin with windburned cheeks, electric blue eyes, cocky grin, spiky silver-blond hair, a sleek dark helmet with small brass reindeer antlers pushed up on his head. A fitted crimson-and-black racing jacket with white fur collar and lightning-bolt piping, black armored racing trousers, red racing boots, brass goggles around his neck, harness bells on his belt, and a Kaelport hunter license card clipped to the jacket. Holding twin lightning-charged sleigh-runner blades, the only weapons in the picture, with a crackling violet lightning glow only on the weapon and one or two trim details. Background: a snowy Skyline Towers highway at night, a lightning sleigh trail burning through the clouds overhead, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `brix-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing his whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Male hunter named Brix, a 27-year-old adult man. 1.83 m, athletic racer build. Fair skin with windburned cheeks, electric blue eyes, cocky grin, spiky silver-blond hair, a sleek dark helmet with small brass reindeer antlers pushed up on his head. A fitted crimson-and-black racing jacket with white fur collar and lightning-bolt piping, black armored racing trousers, red racing boots, brass goggles around his neck, harness bells on his belt, and a Kaelport hunter license card clipped to the jacket. He carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `brix-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: Twin lightning-charged sleigh-runner blades: long curved steel blades shaped like sled runners, crackling with violet lightning. It is Brix's weapon, with a crackling violet lightning glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## 12. Kiri Tanaka-Wells

- **Id, title:** `kiri`, Stormkite
- **Age, gender:** 25, female
- **Type, rank, role:** Storm, B, Crowd control, stuns
- **Glow:** `#C4B5FD` · **District:** Harbor 7
- **Stats:** speed 116, crit 0.15
- **Weapon:** A large fighting kite with a carbon frame and a razor line that conducts lightning.
- **Appearance:** 1.66 m, toned surfer build. Tan skin, bright grey eyes, wide confident smile, long wavy sun-streaked brown hair in a loose side braid. A fitted violet-and-black wetsuit-style bodysuit with a low zip neckline and white piping, a cropped windbreaker tied at the waist, black fingerless gloves, wave-patterned knee boots, and a Kaelport hunter license card in a waterproof pouch on her arm.
- **Personality:** Laid-back until the wind picks up, then she is all focus.
- **Lore:** A Harbor 7 kite-surf champion whose kite caught a lightning bolt during a Breach storm and kept it.
- **Basic, Line Cut:** One enemy, x1.0 ATK.
- **Skill, Downdraft (cooldown 3):** Every enemy, x0.8 ATK, 40% chance of Stun for 1 turn.
- **Ultimate, Kite Cyclone:** Every enemy, x2.0 ATK, Stun for 1 turn (bosses: 50% chance).

**Full-length portrait prompt** (save as `kiri-cutin.png`):

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, standing upright against the wind, holding the kite line taut in one hand above her head with the kite crackling overhead. Female hunter named Kiri, a 25-year-old adult woman. 1.66 m, toned surfer build. Tan skin, bright grey eyes, wide confident smile, long wavy sun-streaked brown hair in a loose side braid. A fitted violet-and-black wetsuit-style bodysuit with a low zip neckline and white piping, a cropped windbreaker tied at the waist, black fingerless gloves, wave-patterned knee boots, and a Kaelport hunter license card in a waterproof pouch on her arm. Glamorous, fully clothed, no nudity. Holding a large fighting kite with a carbon frame and a razor line that conducts lightning, the only weapon in the picture, with a crackling violet lightning glow only on the weapon and one or two trim details. Background: the Harbor 7 seawall at night in a lightning storm, waves crashing and a Breach spinning in the clouds, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**A-pose model sheet prompt** (save as `kiri-sheet.png`):

```text
Dark moody painterly character model sheet for a 3D model, three views side by side on one image: a straight front view, a true side view in exact 90-degree profile facing right (not a three-quarter view), and a straight back view, all three at the same height and scale, head to toe with the feet fully visible and space around each figure, all three standing in a relaxed A-pose with arms straight and angled about 30 degrees away from the body, hands open and clearly apart from the hips, thighs and clothing, legs slightly apart. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor and no props, a strong rim light tracing her whole outline so the silhouette separates cleanly from the dark, low-key moody lighting with deep shadows and rich painted texture, the same lighting on all three views. These full-body turnaround lines win over the 3:4 knees-up framing below. Female hunter named Kiri, a 25-year-old adult woman. 1.66 m, toned surfer build. Tan skin, bright grey eyes, wide confident smile, long wavy sun-streaked brown hair in a loose side braid. A fitted violet-and-black wetsuit-style bodysuit with a low zip neckline and white piping, a cropped windbreaker tied at the waist, black fingerless gloves, wave-patterned knee boots, and a Kaelport hunter license card in a waterproof pouch on her arm. Glamorous, fully clothed, no nudity. She carries no weapon at all: nothing in the hands, nothing on the back, nothing at the hips or the belt, no weapon strap, sling, holster or sheath across the body, and both hands empty and open. The weapon is made separately as its own prop. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

**Weapon prop prompt** (save as `kiri-weapon.png`):

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A large fighting kite with a carbon frame and a razor line that conducts lightning. It is Kiri's weapon, with a crackling violet lightning glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## Noelle's full-length portrait

Noelle's spec ([noelle.md](noelle.md)) has a card prompt and an A-pose sheet. Under the one-image rule her shipped image is a full-length portrait, so this is the prompt for `noelle-cutin.png`:

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. The hunter faces the viewer, in a low, deadly ready stance with a hooked sickle in each hand, blades crossed in front of her hips. Female hunter named Noelle, a 25-year-old adult woman. 1.70 m tall, curvy hourglass figure with a full bust, toned legs, fair skin with a cold flush on the cheeks, ice-blue eyes, sly dangerous half smile, long voluminous platinum-white wavy hair with crimson-dyed tips blowing in the snow, a holly sprig with red berries behind the left ear. Wearing a fitted crimson velvet coat-dress to mid-thigh with snow-white faux-fur trim, worn open over a black lace-up corset bodice with a sweetheart neckline showing tasteful cleavage, a wide black belt with a brass sleigh-bell buckle and a small black horn trophy, sheer black lace-patterned stockings, black thigh-high heeled boots with white fur cuffs, black fingerless gloves, a Kaelport hunter license card on the belt. Glamorous, fully clothed, no nudity. Holding a pair of short hooked frost-iron sickles with birch-bark hafts and brass sleigh bells on the pommels, the only weapons in the picture, with an ice-blue frost glow only on the weapon and one or two trim details. Background: a snowy Old Market rooftop in Kaelport on the longest night, string lights and a toy shop sign below, a Breach torn open in the sky with horned shadow silhouettes in the snow, kept dark and soft so the figure stands out with a strong rim light around the whole body. Face clearly visible in the upper part of the image, hands and feet fully drawn and clearly separate from the body, nothing covering the face or chest, so the painting can be built into a 3D model. These full-length lines win over the 3:4 knees-up framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

Her weapon prop prompt (save as `noelle-weapon.png`); her A-pose sheet in [noelle.md](noelle.md) now leaves the sickles off too:

```text
Dark moody painterly 3D model reference sheet of a single weapon prop for a game, with no character, no hands and no body parts: A matched pair of short hooked frost-iron sickles, shown side by side, with birch-bark hafts wrapped in red ribbon and three small brass sleigh bells on each pommel. It is Noelle's weapon, with an ice-blue frost glow only along its edges and one or two details. Two views side by side on one image, a front view and a side view, each showing the whole weapon from end to end, standing upright, centred, with space all around it and nothing cut off. Plain dark charcoal-to-deep-indigo gradient studio backdrop with no scenery, no floor, no stand and no other props, a strong rim light tracing the weapon's outline so its silhouette separates cleanly from the dark, rich painted texture on metal, wood, leather and cloth, the same lighting on both views. These weapon sheet lines win over the 3:4 knees-up character framing below. Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## Next steps

1. Subarna reviews these twelve (names, looks, kits, how many are Christmas themed).
2. Subarna makes the full-length portraits and model sheets in Gemini.
3. Models from the sheets (Meshy or the Tripo test), then each hunter joins the game with its kit, framing row and icons.
