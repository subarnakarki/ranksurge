# Video prompt skills, and the Chapter 1 opening

**Version 1.0** (2026-12-25): skills installed, Chapter 1 opening prompts drafted. No video or picture has been made.

Subarna asked to "install these skills into the repo and use them for the video generation help", with a link to
[AKCodez/higgsfield-claude-skills](https://github.com/AKCodez/higgsfield-claude-skills).

## What was installed

All 19 skills, unchanged, from commit `f6698ab7a87223b67a76ce748ca1b936a8b5d399` (2026-04-13). The files are in `.agents/skills/`
with links in `.claude/skills/`, like the other skills, and are listed in `skills-lock.json`.
Our hashes there are SHA-256 over each file's path and contents; the older rows use a different, unknown recipe.

- They are text only: no scripts. Every file was scanned, and the ones used below were read in part; nothing found that asks an agent to
  do something odd.
- **The source has no licence file**, and this repository is public. Ask the author, or take the skills out of the
  public repository, if that matters.

| Skills | Use for this game |
|---|---|
| `01-cinematic`, `05-fight-scenes`, `08-anime-action` | Cutscenes. The ones used below |
| `02-3d-cgi`, `03-cartoon`, `04-comic-to-video`, `10-music-video` | Now and then |
| `06-motion-design-ad`, `11-social-hook` | A launch trailer or short adverts |
| `07`, `09`, `12` to `15` | Shops, food, fashion, property: not needed for the game |
| `seedance-auto-generate`, `higgsfield-image-auto`, `ugc-video-auto` | Click through the Higgsfield website in a browser. Use the Higgsfield connector instead |
| `ugc-hot-girl` | Advert presenters. Not needed for the game |

## How to use them for our cutscenes

The skills are written for Seedance 2.0; our cutscenes are made on Kling 4.5. Our own rules win wherever they differ.

**Taken from the skills**
- Name the exact move, never "they fight": who, which limb, which way, what it hits.
- Every hit shows on the world: water, dust, cloth, hair, splinters.
- Silence before the loud moment.
- Build, hit, short calm, build again.
- Frame a face or a reveal inside something: an arch, a cart, smoke.
- Solid blocks of shadow and one strong rim light.

**Left out, because our rules or drafts say otherwise**
- Text cards, sound words and music. The game adds subtitles, and music is added in the edit.
- Chibi faces, sweat drops, sakura, anger veins: wrong for this story.
- Lens numbers, colour temperatures and speeds in feet per second: they take up room, and our prompts work without them.
- Their file limits (9 pictures, 15 seconds). Kling takes 10 pictures and 3 to 45 seconds.

**Worth testing:** `05-fight-scenes` says many quick cuts work less well than longer moving shots. That is about Seedance.
Our fight clip has 5 shots in 9 seconds; if cuts look rough in a draft, try 3 longer shots.

## Next

1. The [Chapter 1 opening prompts](art/cutscene-video-prompts-chapter-1.md) are ready to read.
2. Price on 2026-12-25: 4 credits for the two monster sheets, 13 and 12 for the two 480p drafts, 29 in all.
3. Nothing is generated until Subarna says so.
