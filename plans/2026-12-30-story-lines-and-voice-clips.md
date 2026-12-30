# The story v8 lines and voices in the illustrated scenes

**Version 1.1** (2026-12-30): lines, 301 voice clips and tests are in; the local gate passes. Waits for review and a phone check.

The game plays an illustrated scene (portraits, subtitles, voice clips) when a story video is not on the phone yet.
Those scenes still had the old lines and computer voices. This change gives them the lines that the new videos say.

1. **Lines:** `Story.cs` gets the lines of all fifteen scenes from [scripts v8](2026-12-30-cutscene-scripts-v8-draft.md),
   as spoken in the finished videos. A long speech is split so that it fits the subtitle box.
2. **Voices:** each voice clip is cut from the take used in the video, before music. No new voices are generated and no credits
   are used. A speech recognizer finds each line, and then hears every finished clip again as a check.
3. **New speakers:** the noodle man (prologue) and young Sera (Chapter 6 ending). They have a nameplate and no portrait.
4. **Tests:** `StoryTests.cs` holds the new lines word for word. A new test keeps each line short enough for the box.

The line sheet is `plans/art/story-ch3-7/v8/lines.txt`. `agent-tools/cut_voice_clips.py` cuts the clips.
Not in this change: a portrait for the Bureau officer, and the short lines before the second and third fights.

## What the check found

- Four lines are spoken a little differently from the script. The game text and the script now follow the voices.
- **Chapter 2 ending:** in take `k2f`, Sera answered "Not while I'm here" before Kai asked his question. Take `k2fs` swaps the two shots
  (cuts at 4.875, 7.083 and 9.292 s) and their sound. Same length, no new filming. It is version 3 of `end-harbor-7`.
- The voice clips grew from 2.2 MB to 9.6 MB in the project, because there are 301 lines and not 95.
- Behind some lines you can hear a little of the scene (steps, rain, the chain), because the voices come from the takes.
