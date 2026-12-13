# Rank Surge art style

**Version 1.0** · history:

- 1.0 (2026-12-13): Subarna made this the standing style for all Rank Surge art and every new hunter spec, so every image looks consistent. Subarna plans to remake some of the current paintings in this style.

This is art style only, not character description. Every image prompt uses it word for word.

## The style block

```text
Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## Never use

flat cel shading, soft cel shading, desaturated colors, muted palette, simple line art, cartoon style.

## Where it applies

All Rank Surge art: hunters, monsters, bosses, boss cut-ins, portraits and backdrops.

- **Monsters and bosses** keep a plain light-gray background (so `tools/art/import_art.py` can cut them out), with the same painterly rendering, glossy highlights and dramatic lighting. Their subject ends with: *Full body, whole creature in frame with space around it, standing three-quarter view facing left, on a plain flat solid light-gray background with no shadow, no floor and no scenery, with the same painterly rendering, glossy highlights and dramatic lighting.*
- **Backdrops** keep vertical 9:16, no characters, the lower third darker, in the same dark saturated painterly style. Their subject starts with: *Vertical 9:16 mobile game background painting, no characters, no creatures, the lower third darker and quieter for menus, in the same dark saturated painterly style.* These lines in the subject win over the block's 3:4 and knees-up framing.

## The prompt formula

Every Gemini image prompt =

1. the character or subject description,
2. the style block above, word for word,
3. "Then save the finished image to my Google Drive, in the folder named ranksurge, as [filename]."

File names: `hunter-<id>.png`, `monster-<id>.png`, `boss-<id>.png`, `bosscutin-<id>.png`, `portrait-veyra.png`, `backdrop-<district id>.png`.

## Where it lives

- `tools/art/style.py` holds the block, the never-use list and the two variant lines; `tools/art/prompts.py` builds every prompt from it and refuses any prompt that contains a never-use phrase.
- [gemini-prompts.md](gemini-prompts.md): all 38 current prompts, copy-ready, also in the Claude Doc "Ranksurge art: Gemini prompts".
- [hunter-prompts.md](hunter-prompts.md): the 13 hunter prompts. A new hunter spec in `plans/hunters/` gets its card prompt the same way: its description, the block, the save line.
