# Chapter 2 opening, draft 2: the burned hand and the chain

**Version 1.3** (2026-12-30): live as release 3 of the bucket ("looks good. upload to unity").
**Version 1.2** (2026-12-30): script and draft approved by Subarna ("approved. this version is fine. we dont need hd but make the reccomended fixes"). The slide and the warm shot are fixed, 56 of 60 credits, and the eight lines are in the game.
**Version 1.1** (2026-12-30): draft made, 43.4 s, 51 of 60 credits. Shots, prompts, checks and known flaws: [the record](art/chapter-2-opening-draft-2.md). Subarna: "continue building the next cutscene based on the new story draft that was just merged".
The script is the Chapter 2 opening in [scripts v7](2026-12-29-cutscene-scripts-v7-draft.md), word for word. Only this scene of that
file is approved; the rest is still a draft.

## What is filmed

| Part of the script | Source |
|---|---|
| Narae checks the burn; "Sera keeps asking how you did it." "So do I." | **New** |
| The old link; "Where did you get that thing?" "Off the street. The day the sky broke." | **New** |
| The dock, "on a leash", "Who taught them that?", the crab | Draft 1 |
| The hound on a rope | **New**: in draft 1 the rope could not be seen |
| Howl, hounds drop, smugglers run, the serpent sinks | Draft 1 |
| The crescent, the medic line | Draft 1 |
| "Stay up here." | **New**: in draft 1 Kai's skin was too dark here |
| The slide | **New**: in draft 1 it looked like skating |
| The empty dock | Draft 1 |

Cut: "Those cores hum like a heartbeat. I don't like it.", as in v7.

## Limits

- Kling 4.5, director mode (precision mode for the shot of the link), 480p drafts. **At most 60 credits**, reference pictures included.
- Every clip gets the sheets of everyone in it, at the right rank, plus the place.
- No HD, per Subarna.

## In the game

- `Story.cs` writes the opening out line by line, as Chapter 1's scenes are, and `StoryTests` holds the approved words. This is the illustrated
  version, played until the video is on the phone. It has eight new voice clips.
- `make_voices.py` skips a district whose opening is written out, and `scene-shot.js` can draw this scene.
- **In the bucket:** `open-harbor-7.v1.mp4` (17.9 MB, SHA-256 starts with `809951c1`) and the new `videos.txt`, release 3, badge `latest`. All three
  videos downloaded through the game's address match the list. Builds without the new lines play the video too.
- **Only a phone can show** the download, the playback and the fade into the first fight.

## Checks

Every line heard with a speech recognizer, skin compared with the sheets, every cut looked at frame by frame, and the last picture compared
with `backdrop-harbor-7-1`.
