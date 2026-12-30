# Story videos in the game

**Version 1.7** (2026-12-30): all fourteen downloaded scenes replaced by the story v8 videos (Release 5, 534 MB together), new prologue in the app.
**Version 1.6** (2026-12-26): the bucket exists and downloads are on, with both Chapter 1 videos ([plan](2026-12-26-chapter-1-video-downloads.md)).
**Version 1.5** (2026-12-25): the prologue is now draft 13, with narration and music ([plan](2026-12-25-prologue-narration-and-music.md)).
**Version 1.4** (2026-12-25): the old list of videos is set aside until the new one is in place, so a failed or interrupted save never costs
the player a video that worked.
**Version 1.3** (2026-12-25): after a second review: a video counts as ready only once the list is saved, a file that can't be
created counts as a failed try, a deleted video never plays, and what to do about a video that has to be taken back.
**Version 1.2** (2026-12-25): after review: a video that keeps failing is given up instead of downloaded for ever, Download in Settings
starts at once, and the sound comes back after a call.
**Version 1.1** (2026-12-25): built. Not yet tried in Unity or on a phone.
**Version 1.0** (2026-12-25): design. Builds "Playing the videos" from [making the cutscenes](2026-12-24-cutscene-production.md).

Subarna, 2026-12-25:

- On prologue draft 10: "Actually we don't need HD. This looks good for now. Give it to subagent 2 to put in the game"
- On the finished Chapter 1 opening: "Yes, add the Chapter 1 opening too"
- "Don't compress to much and also remember, were putting prolouge into the game, but other scenes will be downloaded as a
  patch once game is installed"
- On hosting: "Yes, use Unity's Cloud Content Delivery"

## What a player gets

| Scene | Where the video is | What plays today |
|---|---|---|
| Prologue | Inside the app, 39.8 MB, 480x848 | The video |
| Chapter 1 opening | Downloaded after install, 35.1 MB, 1080x1920 | The video, once it is downloaded |
| Chapter 1 ending | Downloaded after install, 28.5 MB, 480x848 | The video, once it is downloaded |
| All other scenes | No finished video yet | The illustrated scene |

A player never waits: with no video, or one still downloading or broken, the illustrated scene plays.

## Playing a video

- Same screen as today (`CutsceneScreen`), so every route plays it: first launch, the tutorial's "Start fight", map, Square,
  result page and Story replay. Skip and the end both lead to the same next step as before, once.
- **Picture.** It always fills the height. Tall phones lose a strip at each side (10% at 9:20, never more than 12.5%); Kai,
  Sera and the goblins' faces stay in view. Tablets show the whole picture with black at the sides.
- **Sound.** It follows the Voices setting, as the spoken lines do now, and goes through the game's limiter. Voices and
  effects are one track, so they can't be turned down separately. The game's music stops, then the next screen's starts.
- **Into the game.** The last picture is held, then fades into the next screen in half a second, sound included.
- **Never stuck.** No picture after 6 seconds, an error, or 4 seconds without movement: the illustrated scene starts
  instead (in the last second and a half it counts as finished). Time spent in another app doesn't count. A scene is only
  marked as seen when it ends or is skipped, so closing the game halfway plays it again.
- The automatic tutorial run (`TutorialFlow.AutoPlay`) keeps using the illustrated scenes.
- The game has no setting for subtitles, so the videos have none yet. The approved lines stay in `Story.cs`.

## Downloading

- **The list** is a small text file in the bucket, `videos.txt`: scene, version, size and SHA-256, one line per video. We use
  our own list because Unity's covers one file per request and only has MD5.
  The game reads it once per start, on mobile data too: it is under 2 KB, and the question below needs the size.
- **When.** In the background on Wi-Fi: the next unseen scene first, then the ones already seen. On mobile data the game asks once,
  on Home, after the tutorial and the welcome. "Wait for Wi-Fi" is remembered; the Download button in Settings also allows mobile data.
- **Safe files.** A download goes to a `.part` file. Size and SHA-256 must match before it gets its real name, and are
  checked again at every start. A stopped download starts over; a damaged file is thrown away.
- **New version.** The old one plays until the new one is checked, then it is deleted.
- **Lost connection on mobile data.** Three tries per start, because every try starts over and costs the player data.
- **Full phone or bad connection.** It tries again later, with longer and longer waits, up to half an hour. A full phone, a file
  missing from the bucket or one that doesn't match the list is tried three times, then left until the next start, a corrected
  list or the Download button; the videos after it go on. Download in Settings starts at once.
- **Where.** In a folder the phone leaves out of its backups, so the videos can't push the player's save out of them.
- **Settings** shows the size and can delete the videos or download them again. After Delete nothing downloaded plays, even if a
  file couldn't be removed; the next start removes it.
- **Taking a video back.** Removing it from the bucket stops new downloads only: phones that have it keep playing it. Publish a
  corrected video with a higher version instead; it replaces the old one on every phone that downloads it.
- Plain HTTPS requests; no new package except Unity's own built-in video module. `VideoHost.cs` holds the four addresses.
  With an empty project or bucket ID everything above is off: no requests, no question, no Settings row.

## To do in the Unity dashboard

Done by Subarna on 2026-12-26 for the two Chapter 1 videos. For a new or changed video only steps 4 and 5 are needed.

1. Go to <https://cloud.unity.com> and open the Ranksurge project, or create it.
2. Open **Products**, then **Cloud Content Delivery**, then **Buckets**. Keep the environment on **production**.
3. **Create Bucket**: name it `story-videos`. Leave **Enable Bucket Privacy off**. It can't be changed later, and a private
   bucket would need a password inside the app. Anyone with the address can then watch the videos.
4. In the bucket, choose **Upload** and add `videos.txt` and every video it lists.
5. Choose **Create Release** and submit. Unity puts the badge `latest` on it by itself.
6. Send back two values: the **Project ID** (on the project's settings page) and the **Bucket ID** (in the bucket list).
   Neither is a secret. Never send or commit a service account key.
7. Check the price of storage and downloads in the dashboard first: every new player downloads 64 MB now, and about 200 MB if all
   fourteen scenes come out like this one.

Later scenes: `python agent-tools/video_list.py <folder>` rewrites `videos.txt`, then steps 4 and 5 again.
A changed video gets a new number in its name (`open-old-market.v2.mp4`).

Sources, read 2026-12-25: [client API](https://docs.unity.com/en-us/oas-content-delivery-client/1.0.0) ("For buckets configured
as public, everything in the Client API requires NO AUTHENTICATION"), [dashboard](https://docs.unity.com/en-us/ccd/dashboard),
[command line](https://docs.unity.com/en-us/ccd/cli-walkthrough).

## Encoding

H.264 with the source's size and frame rate; the sound is copied untouched. Compared with the sources frame by frame, and by eye in
the dark rain, fire and fast shots with the shadows brightened: no visible difference.

| Video | Source | Shipped | Likeness (SSIM), average and worst frame |
|---|---|---|---|
| Prologue, draft 13 | 28.4 MB | 21.8 MB (crf 19) | 0.992, 0.982 |
| Chapter 1 opening, no flying pot | 38.1 MB | 35.1 MB (crf 19) | 0.997 outside the repaired shot |
| Chapter 1 ending, draft 3 | 40.4 MB | 28.5 MB (crf 19) | 0.992 |

`ffmpeg -i in.mp4 -c:v libx264 -preset slower -profile:v high -pix_fmt yuv420p -crf 19 -aq-mode 3 -g 48 -c:a copy -movflags +faststart out.mp4`

## Known limits

- The Chapter 1 opening ends on the Old Market 1 street, but not on the exact backdrop: the buildings are about 6% bigger
  and the kerb sits about a tenth of the screen lower. No single zoom lines both up, so the half-second fade covers it.
- Follow-up, not built: withdrawing a video without a replacement, so that phones that have it go back to the illustrated scene.
- `VideoPlayer` can't be tried in the edit-mode tests. Playback, the fade and downloads need a phone.
