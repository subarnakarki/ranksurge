# Prologue: narration, music, and Sera beside Kai

**Version 1.0** (2026-12-25). Subarna tested build 574 and said:

- "the prologue is missing a lot of the narration from Kai ... I feel like there's a lot of silence and not a lot of talking"
- "do we need more sound effects in music? ... it was very quiet and I wasn't super immersed into the story"
- On Sera's "Most E-ranks run...": "it went from her next to Kai to walking away, which doesn't really make sense"
- On draft 13: "This version looks good create a pr for it."

## What was wrong

| Problem | Cause |
|---|---|
| Kai's first line can't be heard | It is in the script, but no speech can be found there in the video in the game. The earlier check missed it. |
| Long stretches with no talking | #220 replaced the longer old narration with the short approved lines |
| Too quiet | The video had no music, and the game stops its own while a video plays |
| Sera walks off | That shot was made without the last picture of the shot before it |

## What changes

1. **The video in the app** is draft 13: 67.29 s, 21.8 MB, 480x848. Kai's first line is back, four narration lines are new, music and
   effects are under it, and Sera's shot is new. All other shots keep the approved picture. Prompts, jobs and mix:
   [prologue prompts](art/prologue-cinematic-prompts.md), "Draft 13".
2. **The illustrated prologue**, which plays when the video can't, says the same 11 lines in the same order (`Story.cs`). Four
   new voice clips in the voice it already uses for Kai; the seven old clips are the same recordings with new numbers.
3. **Two tools:** `check_video_lines.py` fails when a scripted line can't be heard, and `mix_story_audio.py` makes the mix.

## Checks

- `check_video_lines.py` on the file in the app: 11 of 11 lines heard, in order. On the old file it misses Kai's first line.
- Picture against the approved draft 13: SSIM 0.992 on average, 0.982 at worst, the same as before.
- Local gate: CoreTests 350 of 350, GameCheck and UgsCheck 0 errors. Unity's edit-mode tests run in CI.
- Not checked: how it sounds on a phone.

## Not in this change

"After the video is done playing and the game starts, there's no in-game music." The game does start its music again after a
video, so the cause is something else and not known yet. The first suspect is the check for the player's own music
(`Music.PlayersOwn`), which may count the game's own sound. The line under Music in Settings tells: "Off while your own music
plays" means it is that.
