# Chapter 2 opening, draft 2: shots, prompts and checks

**Status (2026-12-30): script and draft approved by Subarna ("approved. this version is fine. we dont need hd but make the reccomended fixes"). No HD.** The slide is refilmed and one shot is colour-corrected. Live in the bucket as `open-harbor-7.v1.mp4`, release 3.
Plan: [draft 2 plan](../2026-12-29-chapter-2-opening-draft-2.md). Draft 1's clips and prompts: [chapter-2-cinematic-prompts.md](chapter-2-cinematic-prompts.md).

`ch2-opening-draft-2.mp4`: 43.4 s (the script says about 37 s), 480x848, 24 fps, -16.3 LUFS, peak -1.6 dBFS. Ends on the empty dock of `backdrop-harbor-7-1`.

## Edit

Built with `agent-tools/join_clips.py` from [chapter-2-opening-draft-2-pieces.json](chapter-2-opening-draft-2-pieces.json), then
`agent-tools/mix_story_audio.py` with [chapter-2-opening-draft-2-mix.json](chapter-2-opening-draft-2-mix.json).

| Starts | Shot | File: clip | Line |
|---|---|---|---|
| 0:00.0 | Narae checks the burn | `h1`: H1, new | Sera keeps asking how you did it. / So do I. |
| 0:06.8 | Kai turns the old link | `link`: H4, new | |
| 0:09.5 | Narae, then Kai | `h3`: H3, new | Where did you get that thing? / Off the street. The day the sky broke. |
| 0:15.5 | Over their shoulders to the dock | `n1-g`: N1, draft 1, colour-corrected | |
| 0:16.4 | The hound on a rope | `leash`: L1, new | |
| 0:18.4 | Narae sees it | `r4`: R4, draft 1 | They're keeping breach hounds on a leash. |
| 0:21.5 | Kai, then the crab | `o1`: O1, draft 1 | Who taught them that? |
| 0:25.5 | Howl, hounds drop, the serpent sinks | `o1`: O1, draft 1 | |
| 0:29.9 | The crescent on the crane | `o2`: O2, draft 1 | |
| 0:32.0 | Kai at the edge | `stay-g`: K1, new, colour-corrected | Stay up here. |
| 0:34.2 | Narae | `r2`: R2, draft 1 | I'm your medic. I go where the bleeding is. |
| 0:38.8 | The slide | `slide2-g`: S3, new, colour-corrected | |
| 0:41.3 | The empty dock, held | `o2`: O2, draft 1 | |

- `stay-g.mp4` is K1 after this ffmpeg filter, because the clip came out grey:
  `curves=all='0/0 0.25/0.13 0.5/0.45 0.75/0.8 1/1',colorbalance=rs=-.03:gs=-.03:bs=.1:rm=.03:gm=-.03:rh=.04:gh=-.02:bh=-.03,eq=saturation=1.15`
- `n1-g.mp4` is N1 with its warm lamp light cooled:
  `huesaturation=colors=r+y:saturation=-0.5:intensity=-0.15:strength=3,colorbalance=rh=-.15:bh=.18:rm=-.05:bm=.05`
- `slide2-g.mp4` is S3 with deeper blacks and a little more blue:
  `curves=all='0/0 0.12/0.085 0.3/0.28 0.6/0.62 1/1',colorbalance=rs=-.01:bs=.03:bm=.03`
- `rain.wav` is a loop cut from O2 (10.4 s to 12.45 s, last 0.5 s faded into the start), laid quietly under the whole scene so the rain does not jump at the cuts.

## Jobs and credits: 56 of the 60 allowed

| What | Job | Credits | Result |
|---|---|---|---|
| key-roof, first try | `be3396f8-cd95-4656-9577-b383e7be7901` | 2 | rejected: burn and chain on the wrong arm |
| key-roof | `1ead5f78-b4b7-4281-94eb-bb909fb03c86` | 2 | [picture](cutscene-refs/cinematic/key-roof.jpg) |
| S2, slide, 5 s | `55049889-be28-48e5-9cb7-5c9048fccd06` | 5 | replaced: water and containers on the wrong sides |
| H1, burn, 9 s | `7a246379-5198-435a-bc50-3e679c7c17ae` | 9 | used |
| H2, chain, 9 s | `796be600-c609-48a4-b305-deb4885ee543` | 9 | replaced: distorted hand, tiny heads behind it |
| L1, leash, 5 s | `7643b50b-2d4d-4746-b5c6-0419545357af` | 5 | used |
| key-chain | `5a77275f-b732-4634-ac78-b003a57b65c5` | 2 | [picture](cutscene-refs/cinematic/key-chain.jpg) |
| H3, chain again, 9 s | `f97e04a1-d006-48af-9955-0fa0977146fc` | 9 | faces and lines used; first shot had a third hand |
| K1, "Stay up here.", 4 s | `76736b33-4f46-4f04-9760-1e111ac435b9` | 4 | used: draft 1's Kai was too dark here |
| H4, the link alone, 4 s | `3ff0d755-04d0-45b5-8b5d-35410834c5a4` | 4 | used |
| S3, slide again, 5 s | `31d74fbe-fce1-4c81-bbbf-5e493e6d50ab` | 5 | used, up to the splash: after it they bounce back up |

## Checks

- **Lines:** 8 of 8 heard in order by `check_video_lines.py`. "Sera" was written "Sarah" by the recognizer.
- **Skin, lit tone (red, green, blue).** Kai's sheet 245 182 136; H1 215 166 137, H3 221 171 132, H4 228 169 132, O1 216 164 132, K1 corrected 219 172 143. Draft 1's "Stay up here." was 187 145 127.
  Narae's sheet 227 169 140; H1 223 176 150, H3 231 187 152, R4 217 167 141, R2 218 159 136.
- **Last picture:** same view as `backdrop-harbor-7-1`, a little further back.

## Seen in review

- It is about 6 s longer than the script says.
- **Fixed:** in the slide the water was on the right and the containers on the left, the other way round from the rest of the scene.
- Narae ends "Where did you get that thing?" with a small smile, and her face is rounder in the new close-ups than in draft 1's.
- **Fixed:** the shot over their shoulders (0:15.5) had warm lamp light; the shots around it are cold.
- Kai's pauldron has more spikes in H4 than on his sheet.
- H1, H2 and H3 left (say "nah-RAY") out of Narae's voice description. Her name is not spoken in any of the eight lines, so nothing is heard wrong, but any retake must use the full wording from the voice table in [scripts v6](../2026-12-24-cutscene-scripts-v6.md).

## What worked

- "Precision" mode with one simple action kept the picture's pose. "Director" mode added a third hand twice.
- To swap the sides of a place without swapping the people: mirror only the background of a good frame and pass it in as the opening picture ([key-slide](cutscene-refs/cinematic/key-slide.jpg)).
- Good frames of an accepted clip, passed back in as pictures, kept faces and skin the same in the next clip.

## Prompts, exactly as sent


### H1, the burn
Job `7a246379-5198-435a-bc50-3e679c7c17ae`, 9 s. Pictures: 1 key-roof, 2 kai-d-turnaround, 3 kai-faces, 4 narae-turnaround-2 (media), 5 key-narae-3, 6 dock-above.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only two voices, breathing and sound effects: rain drumming on steel, waves on a quay, far crane motors, crates thudding far below, a chain clinking softly.

9-second dark cinematic anime scene, night, rain: hidden on a container roof above a harbor, NARAE checks the healing burn on KAI's hand while he watches the dock.

PICTURES
<<<image_1>>> is the exact place, framing, light, faces, hands, skin and drawing of this scene: shot 1 looks like this picture.
<<<image_2>>> is KAI, young adult man: black jacket, brown straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the far LEFT of the picture), old dark chain wound round his LEFT forearm (nearest to Narae). No scarf. Low, dry young voice.
<<<image_3>>> is only KAI's face and hair (ignore the red scarf and jacket there).
<<<image_4>>> is NARAE, adult woman: chestnut braid, cream tunic, hood down, green armband. Warm, quick, kind woman's voice.
<<<image_5>>> is only NARAE's face (ignore the place, the staff and the glowing hand there).
<<<image_6>>> is the harbor.
The sheets never appear on screen. Exactly two people, exactly four hands, every hand joined to its own arm. No staff, no weapon, no blood, no glow on the hand.

PLACES, the same in every shot. Both lie on their stomachs, propped on their elbows, and never get up. Kai is LEFT, Narae RIGHT. His burned left hand lies palm up in her two hands between them.

SKIN, first frame to last: Kai light and warm, Narae light sun-kissed peach, exactly as in <<<image_1>>>; both faces clearly lit from the front by a pale soft light; never brown, never tan, never recoloured by lamps or violet light.

EDITING. 3 shots, straight cuts. No fades, black frames, jump cuts or repeats. Whoever speaks has their whole face in frame. One steady expression per line.

SHOTS
1 (0-2.6s) TWO-SHOT exactly as <<<image_1>>>, slow push-in. Rain bounces off the steel. Her thumb moves carefully along the thin pink chain-shaped burn lines in his palm; his fingers twitch once. His eyes stay on the dock, down past the camera. Nobody speaks.
2 (2.6-5.8s) CLOSE on Narae, head and shoulders, three-quarter front, whole face in frame. For half a second she looks down at the hand, then she lifts her eyes to the LEFT, to Kai. One expression: curious and gentle, brows a little raised, not angry, not smiling. NARAE: "Sera keeps asking how you did it." Her mouth closes.
3 (5.8-9s) CLOSE on Kai, head and shoulders, three-quarter front, whole face in frame, the iron pauldron at the left edge. For one second he says nothing, eyes still on the dock below. One expression: serious, calm, honest, a little puzzled by himself; the corners of his mouth stay level, he never smiles or smirks, no teeth. KAI, dry and quiet, the weight on the word I: "So do I." His mouth closes and he looks down at his own hand. Hold.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>>: very thin razor-sharp tapered ink lines, sharp angular adult faces, fine separate pointed hair strands, crisp layered irises, flat hard-edged near-black cel shadows, crushed blacks, thin cold rim light, fine rain, mirror-wet steel. No soft gradients, no airbrush, no thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

TALK. Only the written lines, in English, in order, each by its named speaker, mouth moving, every word clear, natural conversational pace, no drawn-out words. No subtitles.
```

### H2, the chain
Job `796be600-c609-48a4-b305-deb4885ee543`, 9 s. Pictures: 1 key-roof, 2 kai-d-turnaround, 3 kai-faces, 4 narae-turnaround-2 (media), 5 key-narae-3, 6 dock-above.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only two voices, breathing and sound effects: rain drumming on steel, waves on a quay, far crane motors, old iron links clinking and turning, one tiny clear metal ring as a link catches the light.

9-second dark cinematic anime scene, night, rain: hidden on a container roof above a harbor, KAI turns over the old chain on his arm and NARAE asks him where it came from.

PICTURES
<<<image_1>>> is the exact place, light, faces, skin, chain and drawing of this scene.
<<<image_2>>> is KAI, young adult man: black jacket, brown straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the far LEFT of the picture), old dark chain wound round his LEFT forearm (nearest to Narae), black fingerless gloves. No scarf. Low, dry young voice.
<<<image_3>>> is only KAI's face and hair (ignore the red scarf and jacket there).
<<<image_4>>> is NARAE, adult woman: chestnut braid, cream tunic, hood down, green armband. Warm, quick, kind woman's voice.
<<<image_5>>> is only NARAE's face (ignore the place, the staff and the glowing hand there).
<<<image_6>>> is the harbor.
The sheets never appear on screen. Exactly two people. Every hand is joined to its own visible arm, five fingers each. No staff, no weapon, no blood, no gold glow on the chain.

PLACES, the same in every shot. Both lie on their stomachs, propped on their elbows, and never get up. Kai is LEFT, Narae RIGHT.

SKIN, first frame to last: Kai light and warm, Narae light sun-kissed peach, exactly as in <<<image_1>>>; both faces clearly lit from the front by a pale soft light; never brown, never tan, never recoloured by lamps or violet light.

EDITING. 3 shots, straight cuts. No fades, black frames, jump cuts or repeats. Whoever speaks has their whole face in frame. One steady expression per line.

SHOTS
1 (0-2.6s) CLOSE from above on Kai's left forearm resting on the wet steel, sleeve and elbow visible, wound with the old dark chain. His other hand, coming in from the left with its black sleeve visible, turns the chain over with two fingers. Among the dark, spiky iron links one link is different: older, plain, smooth, round and worn bright like an old ring. It turns toward us and catches the lamp light in one small clean glint. Rain runs off it.
2 (2.6-5.4s) CLOSE on Narae, head and shoulders, three-quarter front, whole face in frame, eyes down on the chain at the LEFT, then up at him. For half a second she is silent. One expression: honest curiosity, brows a little raised, not angry, not smiling. NARAE: "Where did you get that thing?" Her mouth closes.
3 (5.4-9s) CLOSE on Kai, head and shoulders, three-quarter front, whole face in frame, the iron pauldron at the left edge, very slow push-in. He looks down at the chain, his eyes far away in an old memory. One expression: serious, quiet, thoughtful; the corners of his mouth stay level, he never smiles or smirks, no teeth. KAI, plain and quiet: "Off the street." A short beat. "The day the sky broke." His mouth closes; he lifts his eyes back to the dock, down past the camera. Hold.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>>: very thin razor-sharp tapered ink lines, sharp angular adult faces, fine separate pointed hair strands, crisp layered irises, flat hard-edged near-black cel shadows, crushed blacks, thin cold rim light, fine rain, mirror-wet steel. No soft gradients, no airbrush, no thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

TALK. Only the written lines, in English, in order, each by its named speaker, mouth moving, every word clear, natural conversational pace, no drawn-out words. No subtitles.
```


### S2, the slide, first take (replaced)
Job `55049889-be28-48e5-9cb7-5c9048fccd06`, 5 s. Pictures: 1 kai-d-turnaround, 2 kai-faces, 3 narae-turnaround-2 (media), 4 dock-above, 5 game backdrop harbor-7-1 (media `1a40ed6a-5d8b-4011-ad85-b1a1539e8414`).

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: rain, leather and boot heels grinding down wet steel, cloth snapping, a rush of air, lamps creaking past.

5-second dark cinematic anime action shot, night, rain, one continuous take, no cuts, no fades: two hunters slide down the tall steel side of a container stack toward the dock of <<<image_5>>>, and the camera falls after them.

PICTURES
<<<image_1>>> is KAI, young adult man: black jacket, brown leather straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, dark chain round his left forearm, short jagged dagger sheathed at his belt. No scarf.
<<<image_2>>> is only KAI's face and hair (ignore the red scarf and jacket there).
<<<image_3>>> is NARAE, adult woman: chestnut braid, cream tunic, hood down on her back, olive skirt, dark leggings, brown boots, satchel. Her wooden staff is strapped flat across her back and stays there; no green glow.
<<<image_4>>> is the container roof and dock at night, <<<image_5>>> the dock below.
The sheets never appear on screen. Exactly two people. Each has two arms and two legs.

SKIN, first frame to last: Kai light and warm as <<<image_1>>>, Narae light sun-kissed peach as <<<image_3>>>. Never brown.

HOW THEY SLIDE, the most important thing: SITTING, like on a very steep playground slide. Their backs and hips lie against the steel wall, knees bent up, both boot heels pressed on the steel in front of them, one hand flat on the wall beside them as a brake. They have weight: the steel shudders, water sprays up from heels and hands in two trails. They never stand, never surf, never skate, never fly.

SHOT (0-5 s). HIGH ANGLE from the roof edge, looking steeply down the dark ribbed corrugated steel wall to the wet dock far below. 0-0.4s: Kai at the LEFT and Narae at the RIGHT, an arm's length apart, have just dropped over the edge, close to us, backs to the wall, feet pointing down and away from us. 0.4-2.6s: they rush down away from us, faster and faster, his jacket and her braid streaming up toward the lens; the camera tips over the edge and plunges after them. 2.6-3.6s: both reach the bottom, spring off the wall and run out of the picture at the lower edge; the wall is empty. 3.6-5s: the camera keeps falling alone, two amber harbor lamps swing past close to the lens, and streaks of rain and white spray fill the whole frame on the last frames.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>> and <<<image_4>>>: very thin razor-sharp tapered ink lines, flat hard-edged near-black cel shadows, crushed blacks, cold blue night against hot amber lamps, fine rain, mirror-wet steel. No thick outlines, no brushstrokes, no soft airbrush, no 3D look. No text, no lettering, no logos.

TALK. Nobody speaks. No subtitles.
```

### S3, the slide, second take (used)
Job `31d74fbe-fce1-4c81-bbbf-5e493e6d50ab`, 5 s, director mode. Pictures: 1 kai-d-turnaround, 2 kai-faces, 3 narae-turnaround-2 (media), 4 dock-above, 5 game backdrop harbor-7-1, 6 key-slide (media `a5589aea-bbc0-426a-96f1-99d4795d0b52`).

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: rain, leather and boot heels grinding down wet steel, cloth snapping, a rush of air, lamps creaking past.

5-second dark cinematic anime action shot, night, rain, one continuous take, no cuts, no fades: two hunters slide down the tall steel side of a container stack toward the dock of <<<image_5>>>, and the camera falls after them.

PICTURES
<<<image_6>>> is the exact opening picture of this shot: the two people, their places, the camera angle, the steel wall, the light, and the SIDES of the harbor. Match it.
<<<image_1>>> is KAI, young adult man: black jacket, brown leather straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, dark chain round his left forearm, short jagged dagger sheathed at his belt. No scarf.
<<<image_2>>> is only KAI's face and hair (ignore the red scarf and jacket there).
<<<image_3>>> is NARAE, adult woman: chestnut braid, cream tunic, hood down on her back, olive skirt, dark leggings, brown boots, satchel. Her wooden staff is strapped flat across her back and stays there; no green glow.
<<<image_4>>> is the container roof and dock at night, <<<image_5>>> the dock below.
The sheets never appear on screen. Exactly two people. Each has two arms and two legs.

SIDES OF THE HARBOR, very important, first frame to last, exactly as <<<image_6>>>: the black open WATER is on the LEFT side of the picture, the wet dock runs up the middle, the stacked CONTAINERS are on the RIGHT side of the picture. Never water on the right. Never containers on the left.

SKIN, first frame to last: Kai light and warm as <<<image_1>>>, Narae light sun-kissed peach as <<<image_3>>>. Never brown.

HOW THEY SLIDE, the most important thing: SITTING, like on a very steep playground slide. Their backs and hips lie against the steel wall, knees bent up, both boot heels pressed on the steel in front of them, one hand flat on the wall beside them as a brake. They have weight: the steel shudders, water sprays up from heels and hands in two trails. They never stand, never surf, never skate, never fly.

SHOT (0-5 s). HIGH ANGLE from the roof edge, looking steeply down the dark ribbed corrugated steel wall to the wet dock far below. 0-0.4s: Kai at the LEFT and Narae at the RIGHT, an arm's length apart, have just dropped over the edge, close to us, backs to the wall, feet pointing down and away from us. 0.4-2.6s: they rush down away from us, faster and faster, his jacket and her braid streaming up toward the lens; the camera tips over the edge and plunges after them. 2.6-3.6s: both reach the bottom, spring off the wall and run out of the picture at the lower edge; the wall is empty. 3.6-5s: the camera keeps falling alone, two amber harbor lamps swing past close to the lens, and streaks of rain and white spray fill the whole frame on the last frames.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>> and <<<image_4>>>: very thin razor-sharp tapered ink lines, flat hard-edged near-black cel shadows, crushed blacks, cold blue night against hot amber lamps, fine rain, mirror-wet steel. No thick outlines, no brushstrokes, no soft airbrush, no 3D look. No text, no lettering, no logos.

TALK. Nobody speaks. No subtitles.
```

### H3, the chain, second take (faces and lines used)
Job `f97e04a1-d006-48af-9955-0fa0977146fc`, 9 s. Pictures: 1 key-chain, 2 Narae's face from H1 (frame 122, media `f66b30c4-4706-406f-98ea-78f954c1ffb6`), 3 Kai's face from H1 (frame 140, media `7a5064dd-954c-4045-beb5-99a8529f9537`), 4 kai-d-turnaround, 5 kai-faces, 6 narae-turnaround-2 (media), 7 dock-above.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only two voices, breathing and sound effects: rain drumming on steel, waves on a quay, far crane motors, old iron links clinking and turning.

9-second dark cinematic anime scene, night, rain: hidden on a container roof above a harbor, KAI turns over the old chain on his arm and NARAE, lying beside him, asks where it came from.

PICTURES
<<<image_1>>> is the exact picture of shot 1: KAI, his two arms, the chain, the light, the drawing.
<<<image_2>>> is the exact picture of shot 2: NARAE's face, angle, framing, light, skin and drawing.
<<<image_3>>> is the exact picture of shot 3: KAI's face, angle, framing, light, skin and drawing.
<<<image_4>>> is KAI, young adult man: black jacket, brown straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the LEFT of the picture), chain on his LEFT forearm. No scarf. Low, dry young voice.
<<<image_5>>> is only KAI's face and hair (ignore the red scarf and jacket there).
<<<image_6>>> is NARAE, adult woman: chestnut braid, cream tunic, hood down, green armband. Warm, quick, kind woman's voice.
<<<image_7>>> is the harbor.
The sheets never appear on screen. No staff, no weapon, no blood, no gold glow on the chain. Nobody else.

HANDS, very important: in shot 1 there are only Kai's own two hands, both arms visible from the elbow on the steel to the fingertips the whole time. No other hand ever comes into the picture. In shots 2 and 3 no hands at all.

SKIN, first frame to last: LIGHT, exactly as in <<<image_2>>> and <<<image_3>>>: Kai light and warm, Narae light sun-kissed peach; both faces evenly lit from the front by a pale soft light; never brown, never tan, never dark.

EDITING. 3 shots, straight cuts. No fades, black frames, jump cuts or repeats. Whoever speaks has their whole face in frame. One steady expression per line.

SHOTS
1 (0-3s) Starts exactly as <<<image_1>>>. He slowly turns the one old, smooth, plain silver-grey ring link between thumb and finger. The camera pushes in from his face down to his hands and the link; it catches the lamp light in one small clean white glint. Rain drips off it. Nobody speaks.
2 (3-5.6s) CLOSE on Narae exactly like <<<image_2>>>: three-quarter front, head and shoulders, sharp adult face, eyes looking to the LEFT at him. For half a second she is silent. One expression: honest curiosity, brows a little raised, not smiling. NARAE: "Where did you get that thing?" Her mouth closes.
3 (5.6-9s) CLOSE on Kai exactly like <<<image_3>>>: three-quarter front, whole head in frame with space above it, iron pauldron at the left edge, camera almost still. He looks down, his eyes far away in an old memory. One expression: serious, quiet, thoughtful; the corners of his mouth stay level, never a smile, no teeth. KAI, plain and quiet: "Off the street." A short beat. "The day the sky broke." His mouth closes; he lifts his eyes to the dock, down past the camera. Hold.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>>: very thin razor-sharp tapered ink lines, sharp angular adult faces, fine separate pointed hair strands, crisp layered irises, flat hard-edged near-black cel shadows, crushed blacks, thin cold rim light, fine rain, mirror-wet steel. No soft gradients, no airbrush, no cute round faces, no thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

TALK. Only the written lines, in English, in order, each by its named speaker, mouth moving, every word clear, natural conversational pace, no drawn-out words. No subtitles.
```

### L1, the leash
Job `7643b50b-2d4d-4746-b5c6-0419545357af`, 5 s. Pictures: 1 dock-above, 2 dockfang-hound, 3 smugglers, 4 cores, corrected.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: rain, slow boots on wet concrete, claws ticking, a rope creaking tight, a low animal growl, a deep double heartbeat hum from the crystals.

5-second dark cinematic anime shot, night, rain, one continuous take, no cuts, no fades: on the dock of <<<image_1>>>, a smuggler walks a monster hound on a rope lead as if it were a pet.

PICTURES
<<<image_1>>> is the place: wet dock, black water at the LEFT, open container glowing violet at the RIGHT.
<<<image_2>>> is the DOCKFANG HOUND: one only, chest-high to a man, sleek black fur with thin orange cracks, burning orange eyes, old ship rope round its neck and chest. Exactly four separate legs, one head, one tail.
<<<image_3>>> are the SMUGGLERS. The broad older man with the grey beard and knitted cap leads the hound. The other two stand small in the background at the container.
<<<image_4>>>, bottom right, is the crate of sooty violet cores the two in the background are lifting. No mark visible on the cores.
The sheets never appear on screen. No other people, no other animals. No weapons, no blood.

THE ROPE, the most important thing: ONE thick rope runs from the man's gloved fist straight to the collar at the hound's neck, both ends always clearly attached and visible, pulled tight the whole time. No loose end, nothing on the ground.

SHOT (0-5 s). LOW ANGLE at the hound's shoulder height, camera gliding slowly backward in front of them. The man and the hound walk side by side slowly toward us along the wet dock, the hound at the LEFT of the picture, the man at the RIGHT, the tight rope between them in the middle. The hound walks calmly with an even four-legged walk, head low, eyes glowing, breath steaming. At 2.5s it pulls once toward us, showing its teeth for a moment; the man, bored, gives the rope one short tug without looking down, and it falls back into step beside him.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_2>>> and <<<image_3>>>: very thin razor-sharp tapered ink lines, realistic anatomy, flat hard-edged near-black cel shadows, crushed blacks, cold blue night, hot amber lamps, violet glow from the right, fine rain, mirror-wet ground. No thick outlines, no brushstrokes, no soft airbrush, no 3D look. No text, no lettering, no logos.

TALK. Nobody speaks. No subtitles.
```

### H4, the link alone (used)
Job `3ff0d755-04d0-45b5-8b5d-35410834c5a4`, 4 s, `prompt_mode: precision`. Pictures: 1 key-chain, 2 kai-d-turnaround, 3 dock-above.

```text
The video is <<<image_1>>> coming to life: the first frame is exactly <<<image_1>>>, same framing, same pose, same drawing, same light. One continuous 4-second take, no cuts, no fades.

KAI (<<<image_2>>>) is alone, leaning on both elbows on the wet container roof above the harbor of <<<image_3>>>. He faces us. His right hand, at the left of the picture, holds the plain silver-grey ring link at the end of his chain between thumb and forefinger, in front of his collarbones. His left hand, at the right of the picture, holds the dark chain that is wound round his left forearm. Both hands wear his black fingerless gloves and stay where they are in <<<image_1>>>, joined to his own arms, for the whole shot.

ACTION: with small finger movements he slowly turns the ring link once between thumb and forefinger. At 2 seconds it catches the lamp light in one small clean white glint. His eyes stay on the link. His face is serious, quiet and thoughtful, mouth closed. Rain runs down the chain and drips off it.

CAMERA: a slow, straight push-in toward the ring link, ending on a close view of his two hands and the link with his lowered face above them.

He is the only person in the picture. Skin light and warm exactly as in <<<image_1>>>. The chain does not glow.

LOOK: big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>>: very thin razor-sharp ink lines, flat hard-edged near-black cel shadows, crushed blacks, thin cold rim light, fine rain. No brushstrokes, no soft airbrush, no 3D look, no text, no logos.

SOUND: rain drumming on steel, waves on a quay, old iron links clinking softly. No music, no voices.
```

### K1, "Stay up here."
Job `76736b33-4f46-4f04-9760-1e111ac435b9`, 4 s. Pictures: 1 Kai's face from H1 (media `7a5064dd-954c-4045-beb5-99a8529f9537`), 2 kai-d-turnaround, 3 kai-faces, 4 key-chain, 5 dock-above.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only one voice, breathing and sound effects: rain on steel, wind, gloves gripping wet metal, a lamp creaking far away.

4-second dark cinematic anime shot, night, rain, one continuous take, no cuts, no fades: KAI is already climbing down over the edge of a container roof and tells his partner to stay.

PICTURES
<<<image_1>>> is the exact face, skin, light and drawing of this shot.
<<<image_2>>> is KAI, young adult man: black jacket, brown straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the LEFT of the picture), dark chain wound round his LEFT forearm (at the RIGHT of the picture), black fingerless gloves. No scarf.
<<<image_3>>> is only KAI's face and hair (ignore the red scarf and jacket there). Low, dry young voice.
<<<image_4>>> is the same roof, rain and light, and how his arms and chain look.
<<<image_5>>> is the harbor, dark and far behind him.
The sheets never appear on screen. He is the only person. No weapon, no gold glow.

HOW HE HANGS THERE: his body is outside the roof, below the edge; only his head, shoulders and arms are above it. Both forearms lie folded over the wet steel rim in front of him, clearly joined to his shoulders, two hands, five fingers each, holding on.

EXPRESSION, one steady expression from the first frame to the last, also while he speaks: SERIOUS, CALM, CERTAIN. The corners of his mouth stay level, never a smile or smirk, no teeth, never angry.

SKIN, first frame to last: LIGHT and warm exactly as in <<<image_1>>>; his whole face evenly and clearly lit from the front by a pale soft light, the brightest thing in the picture; only small shadows under the hair and jaw. Never brown, never tan, never dark.

SHOT (0-4 s). MEDIUM CLOSE, three-quarter front, his whole head in frame with space above it, camera almost still with a very slow push-in. 0-0.8s: he shifts his grip on the rim, rain running down his hair. 0.8-1.2s: he lifts his eyes to the UPPER RIGHT, to someone kneeling there out of frame. 1.2-2.2s: quietly and plainly, an instruction. KAI: "Stay up here." 2.2-4s: his mouth closes, he holds the look one moment, then his shoulders start to sink below the edge.

LOOK. Big-budget modern dark-fantasy action anime, exactly the crisp drawing of <<<image_1>>>: very thin razor-sharp tapered ink lines, sharp angular adult face, fine separate pointed hair strands, crisp layered irises, flat hard-edged cel shadows, crushed blacks in the clothes, thin cold rim light, fine rain, mirror-wet steel. No soft gradients, no airbrush, no thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

TALK. Only the written line, in English, by Kai, mouth moving, every word clear, natural pace, no drawn-out words. No subtitles.
```

### Reference pictures (gpt_image_2_6, high, 2k, 9:16)

**key-roof** (job `1ead5f78-b4b7-4281-94eb-bb909fb03c86`): an edit of the first try, job `be3396f8-cd95-4656-9577-b383e7be7901`, where the burned hand and the chain were on Kai's right arm. First try's pictures: kai-d-turnaround, key-kai-offer, narae-turnaround-2 (media), key-narae-3, dock-above. Edit's pictures: the first try, kai-d-turnaround.

**key-chain** (job `5a77275f-b732-4634-ac78-b003a57b65c5`). Pictures: key-roof, kai-d-turnaround, key-kai-offer. It asked for both arms "completely visible from shoulder to fingertips", each on its own elbow, because the first take of the chain clip had a hand coming in from nowhere.

**key-roof, first try (rejected), as sent:**

```text
Key frame from a big-budget modern dark-fantasy action anime TV series, 2020s digital production. Night, rain. On the flat wet corrugated steel roof of a shipping container high above the harbor of picture 5, two hunters lie side by side on their stomachs at the roof edge, propped on their elbows, facing us, seen from the front at their eye level, close: heads, shoulders, forearms and hands fill the middle of the frame.

LEFT of the picture: KAI, young adult man, exactly the person of pictures 1 and 2: messy black hair with one orange streak, amber eyes, black jacket, brown leather straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the far left of the picture), no scarf. His LEFT arm lies stretched across the steel toward her, palm up, the forearm wound with an old dark iron chain, black fingerless glove; the arm clearly joins his shoulder. Across the open palm and fingers run thin healing pink burn lines in the shape of chain links; no glow, no blood. He is not looking at his hand: his eyes look down past the camera at the dock, calm and serious, mouth closed.

RIGHT of the picture: NARAE, adult woman, exactly the person of pictures 3 and 4: chestnut braid over her shoulder, loose flying strands, cream tunic with brown trim, hood down, green armband with white leaves, dog tag. She holds his burned hand with both of her hands and looks down at the palm, a medic at work: focused, kind, mouth closed. Her staff is not in the picture.

Exactly two people, exactly four hands, each hand with five fingers, each joined to its own arm.

SKIN exactly as in the pictures: Kai light and warm peach-gold, Narae light sun-kissed peach; both whole faces clearly lit from the front by a pale soft light, the brightest things in the picture; never brown, never tan. Behind them the black stormy sky, the orange-brown crane with amber lamps small and far away. Cold blue rim light from the left, faint violet glow rising from below the roof edge.

Leave empty sky in the top fifth and dark steel in the bottom fifth. Exactly the drawing of pictures 2 and 4: very thin razor-sharp tapered ink lines, sharp angular adult faces, fine separate pointed hair strands, crisp layered irises, flat hard-edged near-black cel shadows, crushed blacks, fine rain, mirror-wet steel. No brushstrokes, no watercolor, no paint texture, no soft airbrush, no thick outlines, no 3D look, no text, no lettering, no logos.
```

**key-roof, the edit, as sent:**

```text
Edit picture 1. Change only the young man's arms, keep everything else exactly as it is: both faces, hair, eyes, clothes, the woman and both her hands, the light, crane, sky, rain, steel roof and the drawing.

What is wrong: the bare arm with the chain and the burned palm belongs to the shoulder with the spiked iron pauldron. It must belong to his OTHER shoulder, his LEFT shoulder, the one WITHOUT armor, at the RIGHT side of his body in the picture, next to the woman.

Correct picture: from his unarmored left shoulder (the one with the plain brown strap, nearest to the woman) his upper arm in the black sleeve goes down to the elbow resting on the steel just in front of his chest, the sleeve rolled up below the elbow, and the bare forearm, wound with the same old dark iron chain, reaches a short way to the right into her hands, palm up, the same black fingerless glove and the same thin pink chain-shaped burn lines across the palm. The whole arm is visible and clearly joined: shoulder, sleeve, elbow, forearm, wrist, hand, thumb on the correct side for a left hand with the palm up.

His RIGHT arm, under the spiked pauldron at the far left of the picture, is folded in front of him on the steel: black sleeve, forearm lying flat, black fingerless glove, NO chain, NO burn.

Exactly two people, exactly four hands, five fingers each. No text, no logos.
```

**key-chain, as sent:**

```text
Key frame from a big-budget modern dark-fantasy action anime TV series, 2020s digital production. The next moment of the scene in picture 1, same roof, same rain, same light, same drawing, now only KAI, alone in the frame, exactly the young man of pictures 1, 2 and 3: messy black hair with one orange streak, amber eyes, black jacket with sleeves rolled to the elbow, brown leather straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only (at the LEFT of the picture), black fingerless gloves, no scarf.

He lies on his stomach at the roof edge, propped on both elbows, facing us, seen from the front, chest up. Both arms are completely visible from shoulder to fingertips. His LEFT forearm (at the RIGHT of the picture) stands upright from its elbow on the wet steel, the old dark iron chain wound round it. With thumb and forefinger of his RIGHT hand, whose arm comes up from its own elbow at the LEFT of the picture, he holds the loose end of that chain up between his two hands, in front of his collarbones, in the center of the picture. The chain hangs in one short curve. Its links are dark, rough iron; ONE link, the one he holds up, is different: older, plain, smooth, round, silver-grey and worn bright like an old ring, with one small clean glint of lamp light on it. His head is bent a little, his eyes look at that link: serious, quiet, thoughtful, mouth closed.

Exactly one person, exactly two hands, five fingers each. SKIN light and warm peach-gold exactly as the lit side of his face in picture 3; his whole face, both forearms and hands clearly lit from the front by a pale soft light; never brown, never tan. Black stormy sky, the crane with amber lamps small behind him, cold blue rim light from the left.

Empty sky in the top fifth, dark wet steel in the bottom fifth. Very thin razor-sharp tapered ink lines, sharp angular adult face, fine separate pointed hair strands, crisp layered irises, flat hard-edged near-black cel shadows, crushed blacks, fine rain. No gold glow on the chain. No brushstrokes, no paint texture, no soft airbrush, no thick outlines, no 3D look, no text, no lettering, no logos.
```
