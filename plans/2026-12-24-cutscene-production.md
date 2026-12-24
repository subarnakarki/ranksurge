# Making the cutscenes: art, format, playback

**Version 1.0** (2026-12-24): first version. Subarna agreed all six picks below ("That looks good").
Scripts: [cutscene scripts v6](2026-12-24-cutscene-scripts-v6.md). Nothing is generated until Subarna says so.

| # | Pick | Status |
|---|---|---|
| 1 | Veyra's coat goes mostly black with violet edges, so she can't be mistaken for Sera | Prompt below, needs painting |
| 2 | Kai's E portrait gets a steady look with a hint of a smile; nothing else changes | Prompt below, needs painting |
| 3 | Video references of Kai lose the stone dungeon; the cards in the game stay as they are | Done: `plans/art/cutscene-refs/` |
| 4 | 9:16 portrait, no text in the picture | In the script rules |
| 5 | The cutscene screen plays a scene's video if it has one, and today's scene if not | Planned below |
| 6 | Videos download after install | Planned below |

## Prompts

Both are edits: attach the named picture and paste the prompt.

**Veyra.** Attach `unity/Assets/Resources/Art/veyra-cutin.png`, save as `portrait-veyra.png`.

```text
Edit this painting and keep the same woman, face, long silver-white hair, violet eyes, soft almost kind smile, pose, raised hand with the small black sun, eclipse and violet background. Change only her clothes: her long tattered hunter's coat is now deep matte black, with thin glowing violet light along the edges, the collar and the torn hem, and the hem dissolving into black motes. No white or pale fabric anywhere. The black sun sigil still glows violet at her chest. Keep the same dark rich painterly anime style, the same framing and the whole figure in view. No text, no logo, no border, no watermark.
```

**Kai, E rank.** Attach `unity/Assets/Resources/Art/kai-cutin.png`, save as `hunter-kai.png`.

```text
Edit this painting and change only the young man's facial expression. He is calm and sure of himself: level brows, steady amber eyes looking straight at the viewer, relaxed forehead, mouth closed with a small half smile at one corner. No worry, fear or sadness. Keep everything else exactly the same: the same face, age, black hair with the copper streak, olive jacket, rust-red scarf, pose, short broad dagger, chain, street, breach, lighting, painterly anime style and framing. No text, no logo, no border, no watermark.
```

After painting: check each against the old picture, import with `tools/art/import_art.py`, and re-cut the reference.

## References

`agent-tools/cut_character_refs.py` cut Kai D to S, Sera, Narae and Gunho onto plain grey. Kai E and Veyra wait for their
repaints. Kai's A reference is the late look (sash and violet light), so it is only right from the chapter 6 ending on.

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
