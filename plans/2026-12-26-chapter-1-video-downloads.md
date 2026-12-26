# Chapter 1 videos: downloads on

**Version 1.1** (2026-12-26): after an independent review, see "From the review".
**Version 1.0** (2026-12-26). Subarna approved the Chapter 1 ending ("okay its good now"), asked "how do we add these to the game now so
that it gets downloaded from cloud?", and made the Unity bucket and its release.

## What changes

1. **Downloads are on.** `VideoHost.cs` gets the project and bucket ID. The rest was built in [story videos](2026-12-25-story-videos.md):
   Wi-Fi in the background, a question before mobile data, a size and SHA-256 check, and the illustrated scene until a video is there.
2. **The illustrated Chapter 1 ending** gets the Warlord's new line, "Beaten... by an E-rank?", after "Find another one.", with a voice
   clip. The other clips are the same recordings with new numbers.
3. **The two story video scripts** get the four corrections the automatic reviewer asked for in #221.

| In the bucket | Size | SHA-256 starts with |
|---|---|---|
| `videos.txt` | 238 bytes | |
| `open-old-market.v1.mp4`, without the flying pot | 35.1 MB | `e291fa37` |
| `end-old-market.v1.mp4`, draft 3, 480x848 | 28.5 MB | `83e81567` |

## From the review

- **Mobile data is not wasted.** A stopped download starts over, so on mobile data a video is given up after three tries until the
  next start, also when the signal is lost altogether. These tries don't count once the phone is on Wi-Fi. There a lost connection is still tried again for ever.
- **Settings:** with one video on the phone and the rest stuck, the button is "Manage" and offers both "Download the rest" and
  "Delete all". Before, the rest could only be fetched by deleting the first one.
- **The question on mobile data** no longer says "next": the videos of scenes already seen are downloaded too, for the replay.
- The new voice clip has its `.meta` file and was made again to be easier to understand.

## Checks

- All three files downloaded through the addresses the game uses (release badge `latest`), without a password: byte for byte the originals.
- `check_video_lines.py` on the downloaded videos: 3 of 3 and 8 of 8 lines heard, in order.
- Local gate: CoreTests, GameCheck and UgsCheck. Unity's edit-mode tests run in CI.
- **Only a phone can show** the download itself, the playback and the fade into the game.

## Good to know

- Unity's first 50 GB of downloads a month are free: about 780 new players at 64 MB each. After that it costs $0.08 per GB.
- A phone that has already seen a scene can replay it as a video from Story.
- The ending is the 480p draft. An HD one goes into the bucket as `end-old-market.v2.mp4`; no new build is needed.
- The illustrated ending keeps its short staging: the fight and the burn are only in the video.
- Still open: no in-game music after a video, reported on build 574.
