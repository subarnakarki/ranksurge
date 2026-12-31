# Chapter 2 ending, draft 2: shots, prompts and checks

**Status (2026-12-30): script and draft approved by Subarna ("its good"), in this resolution. The five lines are in the game. The video is live in the bucket (release 4).**
Plan: [draft 2 plan](../2026-12-30-chapter-2-ending-draft-2.md). Draft 1's clips and prompts: [chapter-2-cinematic-prompts.md](chapter-2-cinematic-prompts.md).

`ch2-ending-draft-2.mp4`: 61.3 s (the script says about 46 s), 480x848, 24 fps, -17.2 LUFS, peak -0.9 dBFS.

## Edit

Built with `agent-tools/join_clips.py` from [chapter-2-ending-draft-2-pieces.json](chapter-2-ending-draft-2-pieces.json), then
`agent-tools/mix_story_audio.py` with [chapter-2-ending-draft-2-mix.json](chapter-2-ending-draft-2-mix.json). `rain.wav` is the loop from the opening.

| Starts | Shot | Clip | Line |
|---|---|---|---|
| 0:00.0 | The Alpha on guard, the howl | E1, draft 1 | |
| 0:05.0 | Kai understands | K1, new | You're not hunting. You're guarding. |
| 0:09.5 | The leap, embers, the ember wolf | E1, draft 1 | |
| 0:11.8 | The pelt, C rank under the moon | E1c, draft 1 | |
| 0:21.2 | Hands wipe the cores | N3, draft 1 | |
| 0:25.0 | Narae | R3, draft 1 | Every one. The same black sun. |
| 0:29.5 | The chain pulls by itself, Kai pulls back | P1, new | |
| 0:34.9 | His fist closes, the core goes dark | E3, draft 1 | |
| 0:36.0 | Kai decides | K2, new | Then we don't chase smugglers anymore. We chase that. |
| 0:41.7 | Sera relights the old lantern | L1b, new | |
| 0:45.4 | At the lantern | L2b, new | Does it ever go out? / Not while I'm here. |
| 0:52.8 | They go in, the door closes, the empty street | L3, new | |

## Checks

- All five lines are heard, in order. `check_video_lines.py` marks Narae's as missed (67%) because the recognizer writes "Every one" as "Everyone"; two models hear the whole line.
- Every join was looked at frame by frame. No black frames.
- Skin, lit tone: Kai (222, 162, 124), (226, 172, 137), (222, 172, 137) and (216, 155, 120) against (239, 173, 126) on the sheet; Narae (229, 175, 152) against (228, 166, 138).
  Sera (228, 183, 162) at the lantern, compared with the sheet by eye only.
- The last picture has the same buildings and nearly the same framing as `lantern-street.jpg`.

## Known flaws

- It runs about 15 s longer than the script says. The longest pieces are the rank-up (9.4 s) and the end (8.5 s).
- At the lantern, Kai and Sera look at each other from the side, so neither face is fully three-quarter, and Sera's armor plate is hidden behind Sera.
- In the relighting close-up the lantern is rounder than in the shots after it.
- After this chapter the home screen shows the Harbor 7 dock, not the Lantern House street. Open question for Subarna.

## Jobs and credits: 59 of the 60 allowed

| What | Job | Credits | Result |
|---|---|---|---|
| lantern-door | `4bb4b5bb-940d-48e3-a7f0-b50a5b348823` | 2 | used: new place picture |
| P1 | `c95685d3-592c-4605-b32a-00860f70b28e` | 8 | used: the chain pulls |
| key-lantern, first try | `b2cae7fb-a2ec-4329-8f61-5f51293c8cfa` | 2 | replaced: Sera's armor on the wrong shoulder, Kai in profile |
| key-lantern | `dda45234-4c06-4463-830b-c419db5c4c72` | 2 | used as reference: both corrected |
| L1 | `1d4d0aed-16d1-456d-b77f-d631457a02b4` | 6 | not used: grey, soft, another lantern |
| L2 | `20c87e8d-c796-442a-8db1-8cfb801a28e0` | 8 | not used: faces cut off by the frame, Kai's orange streak gone |
| L3 | `007e78e7-e2c0-4d3a-9edb-14bff4443221` | 8 | used: door closes, empty street |
| K1 | `052cbe72-0865-4b93-92ca-7eadf1028142` | 5 | used: hunting / guarding, whole face |
| K2 | `673e15fc-49c9-4cab-9a35-55f1a79ff979` | 6 | used: "Then we don't chase smugglers", whole face |
| L2b | `65205462-6221-482e-8d7e-a39c1f704f31` | 8 | used: the two lines at the lantern |
| L1b | `af06982d-97b8-42d7-a93f-bcd71cb7a540` | 4 | used: Sera relights the lantern |

## Prompts

Video: Kling 4.5 preview, 9:16, 480p draft. Pictures: GPT Image 2.6, 9:16, 2k, high. `<<<image_1>>>` is the first picture in the list.

### lantern-door
Job `4bb4b5bb-940d-48e3-a7f0-b50a5b348823`. Pictures: 1 lantern-street.

```text
A place picture for a dark cinematic anime film, vertical 9:16. Go close to the big lantern house in the middle of <<<image_1>>>: its FRONT DOOR at night in the rain, seen from the wet street, slightly from the left, at eye height. Same building as <<<image_1>>>: dark timber frame, curved dark blue tiled roof edge above, small-paned warm amber windows on both sides, three or four worn wooden steps with a plain wooden handrail leading up to a small covered porch. One solid old double-plank wooden door with iron hinges, closed, in the middle right of the picture. Beside the door, on its LEFT, at the height of a person's face, one OLD LANTERN hangs from a curled black iron hook on the door post: much older than the string lanterns, dented dark iron, a round ring handle, cloudy glass with one repaired crack, a little glass door on the front. It is NOT LIT: dark and cold, a thin line of smoke rising from the wick. The string lanterns along the roof edge are lit and warm, small and further back. Wet cobblestones in front reflect amber and blue. Fine rain. Completely empty: no people, no animals. The step in front of the door is wide enough for two people to stand on.

LOOK. Exactly the rendering of <<<image_1>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, hard-edged deep cel shadows, crushed blacks, thin rim light, light that blooms, mist, mirror-wet ground, high contrast, cold blue night against warm amber. No brushstrokes, no paint texture, no 3D look, no thick outlines. No text, no lettering, no signs with writing, no logos.
```

### P1
Job `c95685d3-592c-4605-b32a-00860f70b28e`. 8 s, director. Pictures: 1 hand over the crate (E3 at 7.05 s), 2 kai-c-turnaround, 3 Kai C face (E3b at 5.2 s), 4 kai-faces, 5 cores-black-sun, 6 backdrop-harbor-7-4.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: soft rain, waves on rock, the low heartbeat hum of the violet cores, iron chain links ticking, then rattling, then one hard snap as the chain goes tight; a short sharp breath through the nose; leather creaking.

8-second dark cinematic anime scene on the wet sea platform of <<<image_6>>>: the chain on KAI's arm pulls toward a violet core BY ITSELF, and he pulls back.

CHARACTERS. The sheets never appear on screen. There is only ONE Kai: exactly <<<image_2>>>: black jacket, heavy black wolf pelt with ember cracks over both shoulders, the ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, iron chain wound round his LEFT forearm, black fingerless gloves; face exactly <<<image_3>>> and <<<image_4>>>, clean skin, black hair with one orange streak. Exactly two arms and two hands. CORES: violet crystal orbs in straw in an open plain wooden crate, exactly <<<image_1>>> and <<<image_5>>>, each marked with a plain solid black disc with one thin pale gold ring, no rays. Nobody else. No blood.
SKIN: Kai light and warm exactly as <<<image_2>>>, face, ears, neck, hands, first frame to last. Never darker, never recoloured by violet light.

PLACES, the same in every shot. The crate is RIGHT. Kai crouches LEFT of it. His chained left arm always reaches from the LEFT toward the RIGHT.

EDITING. 3 shots, straight cuts on movement. No fades, black frames, jump cuts or repeats.

LOOK. Big-budget modern dark-fantasy action anime, exactly the rendering of <<<image_1>>> and <<<image_3>>>: very thin sharp linework, hard-edged deep cel shadows, crushed blacks, thin rim light, light that blooms, fine rain, mirror-wet ground. High contrast. No cartoon colors, no thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

SHOTS.
1 (0-3.2s) CLOSE, the camera angle of <<<image_1>>>: his gloved left hand rests still, open, in the air a hand's width to the left of the nearest core, not touching it. The loose end of the chain hanging from his wrist stirs. Link by link it lifts and floats up, points straight at the core like iron to a magnet, and violet light runs along the links. The chain snaps tight and DRAGS his whole forearm to the right, fingers forced open, toward the core.
2 (3.2-5.6s) CLOSE-UP on Kai's whole face, three-quarter front, facing right, rain on his skin, violet light flickering low at the edge only. He did not do that. One expression: startled, then holding on hard, brows down, jaw set, lips closed. His shoulders brace backwards to the left.
3 (5.6-8s) CLOSE again, the camera angle of <<<image_1>>>: his arm pulls back to the left against the tight glowing chain, tendons standing out, trembling; for a heartbeat neither wins. The floating chain end strains at the core. His fingers slowly spread above the core, ready to grab it. Hold.

TALK. Nobody speaks. No subtitles.
```

### key-lantern, first try
Job `b2cae7fb-a2ec-4329-8f61-5f51293c8cfa`. Pictures: 1 lantern-door, 2 sera-turnaround, 3 sera-faces, 4 kai-c-turnaround, 5 Kai C face (E3b at 5.2 s), 6 kai-faces.

```text
One film frame, vertical 9:16: a quiet moment at night in the rain on the porch of <<<image_1>>>, in front of the closed wooden door. MEDIUM TWO-SHOT from the waist up, eye height, both faces whole and clearly visible.

The OLD LANTERN of <<<image_1>>> (dented dark iron, cloudy glass with a repaired crack, curled black iron hook) hangs in the upper middle of the picture, between them, at the height of their faces. It has just been lit: a small steady warm gold flame.

RIGHT: SERA, an adult woman, exactly <<<image_2>>> and <<<image_3>>>: short silver hair, teal eyes, pale white high-collared coat with dark blue lining and vest, dark layered pauldron on HER RIGHT shoulder only, long black gloves. She stands on the porch in front of the door, body turned toward the lantern on the left, face three-quarter front. Her right hand is just closing the lantern's little glass door, a burnt-down match in the fingers of her left hand. No sword in her hands. Calm, tired, warm.

LEFT: KAI, a young adult man, exactly <<<image_4>>>, face exactly <<<image_5>>> and <<<image_6>>>: black hair with one orange streak, amber eyes, clean skin, black jacket, crossed straps, heavy black wolf pelt with faint ember cracks over both shoulders, the ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, chain wound round his left forearm. He has just stopped beside her, one step lower, turned to the right, face three-quarter front, looking at the flame. No weapon in his hands. Quiet, thoughtful.

Each person has exactly two arms and two hands. Nobody else.
SKIN: Kai light and warm exactly as <<<image_4>>>. Sera fair and light exactly as <<<image_2>>>. Lantern light only as a thin warm rim; never orange, never darker.

LOOK. Exactly the rendering of <<<image_5>>> and <<<image_3>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, sharp angular faces, fine hair strands, layered irises, hard-edged deep cel shadows, crushed blacks, thin rim light, light that blooms, fine rain. High contrast, cold blue night against one warm flame. No soft airbrushed skin, no brushstrokes, no 3D look, no thick outlines. No text, no lettering, no logos.
```

### key-lantern
Job `dda45234-4c06-4463-830b-c419db5c4c72`. Pictures: 1 key-lantern, first try, 2 sera-turnaround, 3 Kai C face (E3b at 5.2 s), 4 kai-faces.

```text
Edit <<<image_1>>>. Keep the whole picture exactly as it is: same framing, same lantern, same door, same rain, same light, same poses, same two people, same faces, same crisp ink-line anime rendering. Change ONLY these two things.

1. SERA (the woman on the right): the dark layered armor plate on her shoulder is on the wrong side. REMOVE it completely from the shoulder nearest to us, at the right edge of the picture: that shoulder and upper arm show only the plain pale white coat sleeve with its brown leather strap. PUT the dark layered armor plate on her OTHER shoulder, her right one, the far shoulder of the arm she is raising to the lantern, as on <<<image_2>>>. Only one armor plate.

2. KAI (the man on the left): turn his head a quarter toward us, so his face is in THREE-QUARTER FRONT view with both amber eyes, the whole nose and the whole mouth clearly visible, still looking up to the right at the flame. Face exactly <<<image_3>>> and <<<image_4>>>, clean light warm skin, lips closed, quiet.

No text, no logos.
```

### L1
Job `1d4d0aed-16d1-456d-b77f-d631457a02b4`. 6 s, director. Pictures: 1 key-lantern, 2 lantern-door, 3 sera-turnaround, 4 sera-faces, 5 kai-c-turnaround, 6 kai-faces.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: soft steady rain on roof tiles and wet stone, water dripping, a small iron hinge creaking, one match striking and flaring, a wick catching with a soft breath of flame, then slow footsteps on wet wood that stop.

6-second quiet dark cinematic anime scene at night in the rain on the porch of <<<image_2>>>: SERA relights the old lantern by hand, and KAI stops beside her.

CHARACTERS. The sheets never appear on screen. SERA, adult woman: exactly <<<image_3>>>, face exactly <<<image_4>>>: short silver hair, teal eyes, pale white high-collared coat, dark blue vest, one dark layered armor plate on HER RIGHT shoulder only, long black gloves, no sword in her hands. KAI: exactly <<<image_5>>>, face exactly <<<image_6>>>: black hair with one orange streak, black jacket, heavy black wolf pelt over both shoulders, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, chain round his left forearm, no weapon in his hands. Each has exactly two arms and two hands. Nobody else.
SKIN, first frame to last: Sera fair and light as <<<image_3>>>. Kai light and warm as <<<image_5>>>. Lantern light only as a thin rim, never orange, never darker.

PLACES, the same in every shot, exactly as <<<image_1>>>: the old lantern hangs in the middle on its curled iron hook. Sera is RIGHT of it facing left. Kai comes from the LEFT and stops at the left, facing right. The wooden door is behind them and stays closed.

EDITING. 2 shots, one straight cut. No fades, black frames, jump cuts or repeats.

LOOK. Exactly the rendering of <<<image_1>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, hard-edged deep cel shadows, crushed blacks, thin rim light, light that blooms, fine rain. High contrast, cold blue night against one warm flame. No thick outlines, no brushstrokes, no soft airbrushed skin, no 3D look. No text, no lettering, no logos.

SHOTS.
1 (0-3s) CLOSE on the old lantern, dark and cold, its little glass door open. Sera's two black-gloved hands come in from the right, one cupped against the rain, the other holding a burning match to the wick. The wick catches: a small gold flame grows and steadies behind the cloudy glass with its repaired crack.
2 (3-6s) MEDIUM TWO-SHOT, exactly the framing of <<<image_1>>>, slow push-in: the lantern is lit. At first only Sera is there at the right, gently closing the lantern's glass door. Kai walks in from the left, comes to a stop beside the lantern and lifts his eyes to the flame, face three-quarter front. Neither smiles. Both mouths closed. Hold.

TALK. Nobody speaks. No subtitles.
```

### L2
Job `20c87e8d-c796-442a-8db1-8cfb801a28e0`. 8 s, director. Pictures: 1 key-lantern, 2 kai-c-turnaround, 3 Kai C face (E3b at 5.2 s), 4 kai-faces, 5 sera-turnaround, 6 sera-faces, 7 lantern-door.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only two voices, breathing and sound effects: soft steady rain on roof tiles, water dripping, the small flame ticking behind glass.

8-second quiet dark cinematic anime scene at night in the rain on the porch of <<<image_7>>>, beside the old lit lantern: KAI asks one question, SERA answers it.

CHARACTERS. The sheets never appear on screen. KAI, young adult man: exactly <<<image_2>>>, face exactly <<<image_3>>> and <<<image_4>>>: black hair with one orange streak, amber eyes, clean skin, black jacket, heavy black wolf pelt with ember cracks over both shoulders, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only; low, dry young voice. SERA, adult woman: exactly <<<image_5>>>, face exactly <<<image_6>>>: short silver hair, teal eyes, pale white high-collared coat, dark blue vest, one dark layered armor plate on HER RIGHT shoulder only, long black gloves; calm, clear, confident woman's voice. Nobody else.
SKIN, first frame to last, face, ears, neck: Kai light and warm as <<<image_2>>>. Sera fair and light as <<<image_5>>>. The shadowed side is still clearly the same skin. Lantern light only as a thin rim, never orange, never darker.

PLACES, the same in every shot, exactly as <<<image_1>>>: the lit old lantern hangs between them. Kai is LEFT of it facing right. Sera is RIGHT of it facing left, the closed wooden door behind her.

EDITING. 2 shots, one straight cut. No fades, black frames, jump cuts or repeats. Whoever speaks has their whole face in frame, close.

LOOK. Exactly the rendering of <<<image_1>>> and <<<image_3>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, sharp angular faces, fine hair strands, layered irises, hard-edged deep cel shadows, crushed blacks, thin rim light, light that blooms, fine rain. High contrast. No thick outlines, no brushstrokes, no soft airbrushed skin, no 3D look. No text, no lettering, no logos.

SHOTS.
1 (0-3.8s) CLOSE-UP on Kai's whole face, three-quarter front, never in profile, the edge of the lantern glowing at the right of the frame, slow push-in. For the first second he only looks at the flame, lips closed. One steady expression: quiet, tired, really wanting to know. KAI: "Does it ever go out?" His mouth closes.
2 (3.8-8s) CLOSE-UP on Sera's whole face, three-quarter front, never in profile, the edge of the lantern glowing at the left of the frame, slow push-in. For a full second she watches the flame, lips closed; then, eyes still on it, she answers. One steady expression: calm, soft, certain, something old and sad far behind it. SERA: "Not while I'm here." Her mouth closes. She holds, the flame small in her eyes.

TALK. Only the written lines, in English, in order, each by its named speaker, mouth moving, natural pace, no drawn-out words. No subtitles.
```

### L3
Job `007e78e7-e2c0-4d3a-9edb-14bff4443221`. 8 s, director. Pictures: 1 lantern-door, 2 lantern-street, 3 key-lantern, 4 kai-c-turnaround, 5 sera-turnaround.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices, no words. Only sound effects: soft steady rain, footsteps on wet wood, a heavy old wooden door creaking open, closing with one deep soft thud and a latch; then only rain, dripping water and lanterns creaking on their string.

8-second quiet dark cinematic anime scene, night, rain: SERA and KAI go into the lantern house, the door closes, and the camera drifts back until the whole empty street of <<<image_2>>> lies there, the old lantern burning.

CHARACTERS, seen from behind, only in the first three seconds. The sheets never appear on screen. SERA, adult woman: exactly the back view of <<<image_5>>>: short silver hair, long pale white coat, one dark armor plate on HER RIGHT shoulder only, no sword. KAI: exactly the back view of <<<image_4>>>: black hair, long heavy black wolf pelt with ember cracks down to his calves, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only. Nobody else, no animals.

PLACES. The porch, steps, wooden double door and the old lantern on its curled iron hook to the LEFT of the door are exactly <<<image_1>>>, but the old lantern is now LIT with a small steady gold flame, as in <<<image_3>>>.

EDITING. One single unbroken camera move, no cuts. No fades, black frames or repeats.

LOOK. Exactly the rendering of <<<image_1>>> and <<<image_2>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, hard-edged deep cel shadows, crushed blacks, light that blooms, fine rain, mirror-wet cobblestones. High contrast, cold blue night against warm amber. No thick outlines, no brushstrokes, no 3D look. No text, no lettering, no logos.

SHOT.
(0-3s) The framing of <<<image_1>>>. The right half of the door stands open inward, warm light spilling out. Sera walks in first, Kai right behind her, backs to us. They are inside; the door swings shut and the light on the wet steps narrows to nothing. The old lantern beside the door keeps burning.
(3-6.5s) TO THE GAME. The camera drifts straight back and up, smooth and slow, away from the closed door, over the wet empty street; the whole house, the string lanterns, the market stall at the left, the notice board at the right, the skyline and the eclipse come into view, until the picture is EXACTLY <<<image_2>>>: same camera, same distance, same framing, same buildings.
(6.5-8s) The camera stops dead still and holds perfectly still to the last frame. Completely empty: no people, no animals. Only rain, ripples and lantern light move.

TALK. Nobody speaks. No subtitles.
```

### K1
Job `052cbe72-0865-4b93-92ca-7eadf1028142`. 5 s, precision. Pictures: 1 kai-d-turnaround, 2 Kai D face, 3 kai-faces, 4 backdrop-harbor-7-4.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only one voice and sound effects: wind off the sea, fine rain, waves on rock.

5-second dark cinematic anime shot at night on the wet sea platform of <<<image_4>>>. One single shot, no cuts.

KAI, young adult man, exactly <<<image_1>>>: black jacket, crossed straps, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, no cloak, no fur; face exactly <<<image_2>>> and <<<image_3>>>: black hair with one orange streak, amber eyes, clean skin; low, dry young voice. Nobody else.
SKIN light and warm exactly as <<<image_1>>>, face, ears, neck, first frame to last; the shadowed side is still clearly light skin.

SHOT. CLOSE-UP on his whole face, THREE-QUARTER FRONT the whole time, both eyes always visible, never in profile, looking off to the right past the camera at something big. Cold blue light from the left, thin red sky light from the right. Very slow push-in; his head stays still. One steady expression: quiet understanding, almost respect. First second: lips closed, rain running down, his eyes narrow a little. Then KAI: "You're not hunting." A short beat, lips closed. "You're guarding." His mouth closes and he holds.

LOOK. Exactly the rendering of <<<image_2>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, sharp angular face, fine hair strands, layered irises, hard-edged deep cel shadows, crushed blacks, thin rim light, fine rain. High contrast. No thick outlines, no brushstrokes, no airbrushed skin, no 3D look. No text, no logos.

TALK. Only the written words, in English, mouth moving, natural pace, no drawn-out words. No subtitles.
```

### K2
Job `673e15fc-49c9-4cab-9a35-55f1a79ff979`. 6 s, precision. Pictures: 1 Kai C face (E3b at 5.2 s), 2 kai-c-turnaround, 3 kai-faces, 4 backdrop-harbor-7-4.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only one voice and sound effects: soft rain, waves on rock, heavy fur moving in the wind.

6-second dark cinematic anime shot at night on the wet sea platform of <<<image_4>>>. One single shot, no cuts.

KAI, young adult man, exactly <<<image_2>>>: black jacket, crossed straps, heavy black wolf pelt with ember cracks over both shoulders, ONE spiked dark green iron pauldron on HIS RIGHT shoulder only, iron chain wound round his LEFT forearm; face exactly <<<image_1>>> and <<<image_3>>>: black hair with one orange streak, amber eyes, clean skin; low, dry young voice. In his LEFT fist, low in the frame, one dead grey crystal, no light in it. Exactly two arms and two hands. Nobody else.
SKIN light and warm exactly as <<<image_2>>>, face, ears, neck, hands, first frame to last; the shadowed side is still clearly light skin.

SHOT. CLOSE-UP, chest-up, framing of <<<image_1>>>: his whole face THREE-QUARTER FRONT the whole time, both eyes always visible, never in profile. Very slow push-in; the pelt moves in the wind behind him. First second: lips closed, he looks down at the dead crystal. Then his eyes lift to the horizon, off to the right past the camera. One steady expression: cold, calm, decided; lips barely opening, teeth never showing. KAI: "Then we don't chase smugglers anymore." A short beat, lips closed. "We chase that." His mouth closes and he holds.

LOOK. Exactly the rendering of <<<image_1>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, sharp angular face, fine hair strands, layered irises, hard-edged deep cel shadows, crushed blacks, thin rim light, fine rain. High contrast. No thick outlines, no brushstrokes, no airbrushed skin, no 3D look. No text, no logos.

TALK. Only the written words, in English, mouth moving, natural pace, no drawn-out words. No subtitles.
```

### L2b
Job `65205462-6221-482e-8d7e-a39c1f704f31`. 8 s, precision. Pictures: 1 key-lantern, 2 kai-c-turnaround, 3 kai-faces, 4 sera-turnaround, 5 sera-faces, 6 lantern-door.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. Only two voices and sound effects: one last footstep on wet wood, soft steady rain on roof tiles, water dripping, a small flame ticking behind glass.

8-second quiet dark cinematic anime shot at night in the rain. The picture IS <<<image_1>>>: the same framing, the same two people in the same places and clothes, the same old lit lantern on its curled iron hook between them, the same wooden door, the same deep blue night and small warm flame, the same crisp ink lines and contrast. One single shot, no cuts, very slow push-in toward the lantern. Both faces stay whole and inside the frame the whole time.

LEFT, KAI: exactly as in <<<image_1>>>, sheet <<<image_2>>>, face <<<image_3>>>: black hair WITH the bright orange streak, amber eyes, black wolf pelt with ember cracks, ONE spiked dark green iron pauldron on HIS RIGHT shoulder; face three-quarter front, never in profile; low, dry young voice. RIGHT, SERA: exactly as in <<<image_1>>>, sheet <<<image_4>>>, face <<<image_5>>>: short silver hair, teal eyes, pale white coat, dark blue vest, long black gloves; face three-quarter front, never in profile; calm, clear, confident woman's voice. Place <<<image_6>>>. Nobody else. Each has exactly two arms and two hands.
SKIN, first frame to last: Kai light and warm as <<<image_2>>>, Sera fair and light as <<<image_4>>>; shadowed side still clearly the same skin, never orange, never darker.

ACTION, in order.
(0-1.5s) Kai takes one last step in from the left edge and stops beside the lantern, eyes on the flame. Sera gently closes the lantern's little glass door and lowers her hand. Lips closed.
(1.5-3.6s) Only Kai speaks, quiet, tired, really wanting to know. KAI: "Does it ever go out?" His mouth closes.
(3.6-4.6s) Silence. Sera watches the flame, lips closed.
(4.6-6.6s) Only Sera speaks, eyes on the flame, calm, soft, certain. SERA: "Not while I'm here." Her mouth closes.
(6.6-8s) Both stand still and look at the flame, lips closed.

TALK. Only the written lines, in English, each by its named speaker, only the speaker's mouth moving, natural pace, no drawn-out words. No subtitles. No text, no logos.
```

### L1b
Job `af06982d-97b8-42d7-a93f-bcd71cb7a540`. 4 s, precision. Pictures: 1 the dark lantern, cut out of lantern-door, 2 key-lantern, 3 sera-turnaround.

```text
SOUND. No music: no score, instruments, drums or singing, first frame to last. No voices. Only sound effects: soft steady rain on roof tiles, one match striking and flaring, a wick catching with a soft breath of flame.

4-second quiet dark cinematic anime close-up at night in the rain. One single shot, no cuts, camera almost still, very slow push-in.

The OLD LANTERN of <<<image_1>>>, the same lantern in the same place: round dented dark iron body, domed riveted cap with a ring of small holes, round cloudy glass with a repaired crack, hanging by its ring from the curled black iron hook on the wooden post, brown wooden door behind it. It fills the middle of the picture. It is dark and cold, its little glass door on the right standing open.

Two hands in long black leather gloves with pale white coat sleeves come in from the RIGHT, the hands of SERA, exactly as on <<<image_2>>> and <<<image_3>>>: one cups the rain away, the other holds one burning match to the wick. The wick catches. A small gold flame rises, shivers and steadies, and warm light spreads over the iron, the glass and the wet wood, until the lantern looks exactly as in <<<image_2>>>. The hand with the match draws back out to the right. Exactly two hands, five fingers each. Her face is not in the picture. Nobody else.

LOOK. Exactly the rendering of <<<image_1>>> and <<<image_2>>>: big-budget modern dark-fantasy action anime, very thin sharp ink lines, hard-edged deep cel shadows, crushed blacks, rich deep blue night and warm brown wood, light that blooms, fine rain. High contrast, never grey, never washed out. No brushstrokes, no 3D look. No text, no logos, no subtitles.
```
