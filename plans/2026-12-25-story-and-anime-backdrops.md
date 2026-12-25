# Chapter 1 story in the game, Kai's new portrait and anime backdrops

**Version 1.1** (2026-12-25): built; the replaced lines got new clips instead of silence. The videos moved to [their own plan](2026-12-25-story-videos.md).
**Version 1.0** (2026-12-25): plan, before any change.

Subarna, 2026-12-25: "Let's go ahead And update the game based on the findings so far. Have a subagent [create] a pr [for] any bug
fixes and character updates as needed. Also if we need to update the backdrops for any stage to be for anime like similar
to the videos we should update that as well. If that's the case, have the subagent update every map backdrop for the game
using new higgsfield generations."

## What changes

1. **A new player sees the Chapter 1 opening.** The tutorial's "Start fight" button went straight into breach 1-1. It now
   plays the opening once first, as the map, Home and the result page do. All four use one rule, so no new button can miss it.
2. **Story text.** The prologue, the Chapter 1 opening and the Chapter 1 ending in `Story.cs` get the
   [approved lines](2026-12-24-cutscene-scripts-v6.md). Chapters 2 to 7 stay as they are: they are not approved yet.
   A voice clip never plays over a line it doesn't say, so all replaced lines are spoken again with the repo's free voice
   tool (`tools/voices`). These are stand-ins like the ones before, not the voices picked for the videos. No line is silent.
3. **Kai's E-rank picture.** Version 1, picked by Subarna, replaces `kai-cutin.png`. His D to S pictures and his models stay.
4. **All 28 battle backdrops** are redrawn in the dark cinematic anime look of the videos. Camera, ground line, landmarks,
   size and file names stay, so the battle layout and the measured floor lines still fit. Old Market 1 is the raided market
   the Chapter 1 opening ends on. This replaces the painterly house style **for backdrops only**, on the owner's word.

## How the backdrops are made

Higgsfield `gpt_image_2_6`, 9:16, 2k, high quality. Picture 1 is today's backdrop (layout), picture 2 is one approved video
picture (rendering only). Each is checked at full size against the original: ground line, landmarks, empty floor, no people,
writing or brand marks, and brightness behind the fighters. Prompts are in
[the backdrop prompts](art/anime-backdrops/prompts.md).

## Checks

- `unity/ci/CoreTests`, `GameCheck` and `UgsCheck` build with 0 errors; tests for the opening rule and the story lines.
- Before and after sheets for all 28 backdrops and Kai, and fights drawn over the new backdrops with the game's models.
  These are previews, not in-engine screenshots. Subarna's phone check is the final gate.

## What came out

- 32 pictures, 64 credits: 27 backdrops and five made again (unwanted rain, a lost ember sky). Old Market 1 was already painted.
- Old Market 1's floor was brightened so dark fighters stand out. Floors of the pale stages (Hollow Sun, Old Market 3) are darker
  than before; Red Spire's are lighter.
- Before and after: [Old Market](art/anime-backdrops/old-market.jpg), [Harbor 7](art/anime-backdrops/harbor-7.jpg),
  [Subway 9](art/anime-backdrops/subway-9.jpg), [Skyline](art/anime-backdrops/skyline.jpg), [Red Spire](art/anime-backdrops/red-spire.jpg),
  [Rift Core](art/anime-backdrops/rift-core.jpg), [Hollow Sun](art/anime-backdrops/hollow-sun.jpg), [Kai](art/anime-backdrops/kai-e.jpg);
  [fights over eight of them](art/anime-backdrops/battles.jpg).
- Still painterly: the painted route maps (`Art/Maps`) and the loading banner. They are not battle backdrops.

## Not in this change

Units already standing in the prologue
fight, the voices of the videos for the illustrated scenes, Veyra's and Kai's other repaints, chapters 2 to 7, balance.
