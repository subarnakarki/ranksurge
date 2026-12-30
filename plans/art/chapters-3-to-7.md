# Chapters 3 to 7: shots, prompts, method and checks

**Status (2026-12-30): live in the video bucket (release 4), waits for Subarna's check on a phone.** Plan: [chapters 3 to 7](../2026-12-30-chapters-3-to-7.md).

| Scene | Id | Length | Sound | Size |
|---|---|---|---|---|
| Chapter 3 opening | `open-subway-9` | 32.3 s | -17.1 LUFS, peak -1.2 dB | 12.2 MB |
| Chapter 3 ending | `end-subway-9` | 44.0 s | -17.2 LUFS, peak -1.4 dB | 14.7 MB |
| Chapter 4 opening | `open-skyline` | 32.3 s | -17.0 LUFS, peak -0.9 dB | 13.6 MB |
| Chapter 4 ending | `end-skyline` | 51.4 s | -17.0 LUFS, peak -0.9 dB | 22.4 MB |
| Chapter 5 opening | `open-red-spire` | 40.4 s | -16.7 LUFS, peak -1.4 dB | 16.8 MB |
| Chapter 5 ending | `end-red-spire` | 60.4 s | -16.6 LUFS, peak -1.3 dB | 25.1 MB |
| Chapter 6 opening | `open-rift-core` | 31.3 s | -16.6 LUFS, peak -0.9 dB | 13.7 MB |
| Chapter 6 ending | `end-rift-core` | 71.4 s | -16.8 LUFS, peak -1.2 dB | 27.7 MB |
| Chapter 7 opening | `open-hollow-sun` | 54.5 s | -16.8 LUFS, peak -1.4 dB | 23.6 MB |
| Chapter 7 ending | `end-hollow-sun` | 72.9 s | -16.7 LUFS, peak -1.2 dB | 32.6 MB |

Together 8 min 11 s.

## Where everything is

- [story-ch3-7/clips.txt](story-ch3-7/clips.txt): the note for every clip. [text.json](story-ch3-7/text.json) holds the shared pieces: voices, clothes, look, skin.
- `story-ch3-7/pictures-*.txt`: the notes for the reference pictures and key frames.
- `story-ch3-7/req-*.json`: the exact requests as sent. `req-v*` are the videos.
- [story-ch3-7/jobs.json](story-ch3-7/jobs.json): every take and its result. `refs.json`: which picture is which.
- `story-ch3-7/scenes.json`, `words.json`, `cuts.json`: what `build_story_scenes.py` needs. It writes the `-pieces.json` and `-mix.json` of each scene.
- The reference pictures are in [cutscene-refs/cinematic](cutscene-refs/cinematic/), made smaller.

## How it was filmed

1. A sheet for each new person, rank and monster, and a picture of each place, all from the game's own art.
2. A key frame for every talking shot, made from those sheets.
3. The clip **starts on that key frame** (`from` in `film_batch.py`). The first round only named the key frame as a reference, and
   faces, skin and armor drifted: pale skin, a plate on the wrong shoulder, a different Colossus. All of those shots were filmed again.
4. Shots without speech that show several things in a row are directed clips with the sheets as references.
5. Shots that land on the game screen run between two fixed pictures, so the last picture is the game's own backdrop.
6. `build_story_scenes.py` trims each take round its words, joins, mixes in rain, wind or the hum, and sets the level.

Kling 4.5, 480p drafts, 1 credit a second: 122 takes, 962 seconds.

## Edit

### Chapter 3 opening: `open-subway-9`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | o3a, take 2 | Gunho's shield lights the dead platform | I took this train to work. |
| 0:05.8 | o3b, take 1 | Broodlings on the ceiling open their eyes |  |
| 0:11.0 | o3c, take 3 | Both look up | Do they always stare? / They are not looking at us. |
| 0:16.8 | o3d, take 2 | The hive column marches past behind them | They're all walking to the city center. |
| 0:21.0 | o3e, take 2 | Gunho steps in front, Kai beside him | Behind me. / Beside you. |
| 0:27.4 | o3f, take 1 | They charge out; the empty platform |  |

### Chapter 3 ending: `end-subway-9`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | e3a, take 2 | The Hive Knight blocks the tunnel | The path... belongs... to her. |
| 0:05.7 | e3b, take 1 | The rank-up: chitin over the left arm |  |
| 0:14.2 | e3c, take 2 | Kai turns the new arm | To who? |
| 0:17.2 | e3d, take 2 | Gunho lights the carved map | The market. The harbor. Here. |
| 0:24.4 | e3e, take 2 | Sera's hand stops on the carved lantern | I know this hand. / Whose? / Someone who's dead. |
| 0:33.4 | e3f, take 2 | Kai holds the arm down | Then let's get ahead of the pen. |
| 0:37.2 | e3g, take 1 | The green line becomes the lanterns of the street |  |

### Chapter 4 opening: `open-skyline`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | o4a, take 2 | The officer stops them under the bent tower | Riftwarden Bureau. This street is closed. |
| 0:06.8 | o4b, take 2 | The scanner breaks | You're registered as an E-rank. / Your paperwork's slow. |
| 0:14.6 | o4c, take 2 | A golem gets up behind Sera | Arrest him later. |
| 0:18.2 | o4d, take 1 | Two towers lean together, Kai goes up | The city was building something. And it wasn't for us. (thought) |
| 0:26.4 | o4e, take 1 | Round the tower to the empty rooftop |  |

### Chapter 4 ending: `end-skyline`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | e4a, take 2 | The Colossus opens its chest |  |
| 0:05.9 | e4b, take 2 | Kai sees the black sun | There you are again. |
| 0:09.0 | e4c, take 1 | The rank-up: core in the chest, steel right hand |  |
| 0:19.2 | e4d, take 2 | Sera's hand on the core | Is that yours? / Not all of it. |
| 0:24.9 | e4e, take 2 | The officer on the roof | No hunter climbs four ranks. What are you? |
| 0:32.8 | e4f, take 2 | Kai holds out the broken core | Ask who put that there. |
| 0:36.8 | e4h, take 2 | The officer covers the badge |  |
| 0:40.7 | e4i, take 2 | Sera has seen it | They already know. |
| 0:44.5 | e4g, take 1 | Down through the rain to the street |  |

### Chapter 5 opening: `open-red-spire`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | o5a, take 2 | The guilds brawl in the plaza | Six guilds. One tower. Not one of them is looking up. |
| 0:08.2 | o5b, take 1 | Emberwings leave the crystal |  |
| 0:14.7 | o5c, take 3 | Shadows of wings over Kai | They're not fighting over the Spire. They're the bait. |
| 0:22.2 | o5d, take 1 | War drums, banners catch fire |  |
| 0:27.0 | o5e, take 3 | Sera stares at the top | Sera? / Nothing. I thought I knew that light. |
| 0:35.5 | o5f, take 2 | They stride out; the empty road |  |

### Chapter 5 ending: `end-red-spire`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | e5a, take 2 | The bound Warlord laughs | Guilds. Bureau. Hunters. You all bleed the same color. |
| 0:09.9 | e5b, take 1 | The banner knots itself at Kai's waist |  |
| 0:18.4 | e5c, take 2 | Kai with the sash | So stop spilling it. |
| 0:22.2 | e5d, take 2 | Veyra on the steps, two slow claps | Sera. You kept my lantern lit. |
| 0:26.6 | e5e, take 2 | Sera's sword shakes | I was thirteen. I looked for you for a year. |
| 0:34.8 | e5f, take 2 | Veyra looks at the chain | I found something better. / Bring me my chain, little hunter. The Rift Core. |
| 0:43.6 | e5h, take 2 | The chain drags Kai a step, the heel digs in | I'm not bringing you anything. I'm coming anyway. |
| 0:53.5 | e5i, take 1 | Veyra folds into light; the lantern street |  |

### Chapter 6 opening: `open-rift-core`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | o6a, take 2 | Floating streets rise and sink | It's breathing. / It's sleeping. Don't wake it. |
| 0:06.4 | o6b, take 1 | Imps on upside-down lamp posts | Why aren't they attacking? (off screen) |
| 0:13.6 | o6c, take 2 | The monsters kneel as Kai passes | Because they think I'm supposed to be here. |
| 0:17.9 | o6d, take 2 | The Breach Maw opens behind them | We can still turn around. / If I turn around, it's still here. |
| 0:25.4 | o6e, take 1 | Into the Maw; the empty floor |  |

### Chapter 6 ending: `end-rift-core`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | e6a, take 2 | The Sovereign, bound | I remember the first door. I remember who opened it. |
| 0:10.9 | e6b, take 1 | Violet light runs into Kai's eyes |  |
| 0:16.2 | e6c, take 2 | Memory: young Veyra opens the first door, Sera at 13 runs |  |
| 0:25.0 | e6d, take 1 | Memory: the door bursts, Kai at nine picks up the chain |  |
| 0:35.6 | e6e, take 2 | Kai stares at the chain | Veyra made the first breach. And this was hers. |
| 0:43.3 | e6f, take 2 | Narae laughs with relief | It's closed. Kai, you closed it! |
| 0:48.8 | e6g, take 1 | The crack runs over the sky, the black sun |  |
| 0:55.1 | e6h, take 2 | Sera looks up | That wasn't a door closing. |
| 0:59.0 | e6i, take 2 | Six lights in the chain | It was a lock. And I just opened it. |
| 1:05.5 | e6j, take 1 | Up to the sun, down to the street |  |

### Chapter 7 opening: `open-hollow-sun`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | o7a, take 2 | Kai on the observatory steps | I spent all year trying to climb. I never asked what I was climbing toward. (thought) |
| 0:09.8 | o7b, take 2 | The chain pulls at the sky | It's getting stronger than me. If I stay here, she can't have it. |
| 0:19.6 | o7c, take 2 | Sera closes Kai's fist round it | She made a key. You were nine, and you picked it up. It's yours. |
| 0:29.3 | o7d, take 2 | Shield down, staff up | Beside you. / They hate the light. Good. |
| 0:37.2 | o7e, take 1 | The Sentinel turns, vast wings cover the sun |  |
| 0:44.8 | o7f, take 2 | The four walk past us |  |
| 0:49.7 | o7g, take 1 | The empty terrace |  |

### Chapter 7 ending: `end-hollow-sun`

| Starts | Take | Shot | Line |
|---|---|---|---|
| 0:00.0 | e7a, take 2 | The Wyrm falls, the chain goes in |  |
| 0:06.9 | e7b, take 1 | The rank-up: black-gold scale, the ring, gold links | Seven Echoes in one chain. Thank you, little hunter. (off screen) |
| 0:17.2 | e7c, take 2 | Veyra under the Hollow Sun | That is the key to the last door. |
| 0:23.5 | e7d, take 2 | Three hands hold the chain | A key turns both ways. |
| 0:34.3 | e7e, take 1 | Seven gold shapes pull the sun shut |  |
| 0:44.8 | e7f, take 1 | Veyra in the last crack | There are other cities, Sera. Other doors. |
| 0:54.0 | e7g, take 2 | The four sit in the snow | Rest tonight. / And tomorrow? / Tomorrow we find that crack. |
| 1:05.0 | e7h, take 1 | Quiet stars, the street in the snow |  |

## Checks

- Every line is heard, in order, by the speech recognizer. It reports three misses, all false: "Whose?" is
  written as "who's", "Sera?" as "Sarah?", and `*the sun goes dark*` is a stage direction nobody says.
- Every take was looked at in pictures half a second apart, and every cut three pictures before and after.
- The last picture of all ten scenes was compared with the game screen that follows it.
- No empty black frames. Two dark moments are meant: Veyra shrinks to one spark (Chapter 5 ending), and the night sky (Chapter 7 ending).
- Skin was compared with the character sheets by eye, not measured.
- Not checked: how it looks and sounds on a phone.

## Known flaws

- In the memory of Chapter 6 the picture is much brighter than everything around it. That is on purpose, but the cut is hard.
- Silent action shots drift a little from the sheets in small details, because they do not start on a key frame.
- Veyra stands almost the same way in three shots of the Chapter 5 ending.
- The free in-game voice for the officer says "Riftwarden" unclearly. The video says it clearly.
