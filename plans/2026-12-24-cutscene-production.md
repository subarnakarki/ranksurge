# Making the cutscenes: art, format, playback

**Version 1.2** (2026-12-24): all seven pictures painted in Higgsfield and saved in `art/cutscene-refs/`; video model settled: Kling 4.5 for every scene ([prompts](art/cutscene-video-prompts.md)).
**Version 1.1** (2026-12-24): prompts moved to their own file and grown to all seven pictures; Kai's E portrait changes his
posture and light as well as his face, because Subarna wants the sad, dull look gone.
**Version 1.0** (2026-12-24): first version. Subarna agreed all six picks below ("That looks good").
Scripts: [cutscene scripts v6](2026-12-24-cutscene-scripts-v6.md). 

| # | Pick | Status |
|---|---|---|
| 1 | Veyra's coat goes mostly black with violet edges, so she can't be mistaken for Sera | Painted, waits for Subarna's yes |
| 2 | Kai's E portrait turns confident, with a half smile; same face and clothes | Painted, picked by Subarna; not in the game yet |
| 3 | Video references of Kai lose the stone dungeon; the cards in the game stay as they are | Done: `plans/art/cutscene-refs/` |
| 4 | 9:16 portrait, no text in the picture | In the script rules |
| 5 | The cutscene screen plays a scene's video if it has one, and today's scene if not | Planned below |
| 6 | Videos download after install | Planned below |

## Prompts

All seven pictures are in [Gemini prompts for the cutscenes](art/cutscene-prompts.md).

After painting: check each against the old picture, import with `tools/art/import_art.py`, and re-cut the reference.

## References

`agent-tools/cut_character_refs.py` cut Kai D to S, Sera, Narae and Gunho onto plain grey. The seven new
paintings are the `.jpg` files beside them, with their backgrounds. Kai's A reference is the late look (sash and violet light), so it is only right from the chapter 6 ending on.

## Playing the videos (its own pull request)

- `CutsceneScreen` looks for `<scene id>.mp4`. Found: it plays full screen with the subtitle box, Skip button and sound
  settings as now. Missing, still downloading or failing to open: today's scene plays. A player never waits for a download.
- Subtitles need a start time for each line, so `StoryLine` gains one. The scripts' tables hold the times.
- **The prologue ships inside the app**, because it plays seconds after the first launch, before a download could finish.
- **The other 14 download in the background on Wi-Fi**, next chapter first, and are kept on the phone. On mobile data the
  game asks once. Settings shows their size and can delete them.
- Encode: H.264, 720×1280, about 2.5 Mbit/s. All 475 seconds come to about 150 MB, the prologue to about 14 MB.
- Tests: a scene with no video, a half-finished download, a broken file, Skip, and sound off.
- **Open:** where the 14 files are hosted. Decide once there are files to host.

## Why download at all

The newest main build is 333 MB (2026-12-24), under Google Play's 500 MB limit; the 547.5 MB in the build size review was
before its fixes. The videos would take it to about 480 MB: legal, but close to the limit and far over the 200 MB at which
Play warns players on mobile data.
