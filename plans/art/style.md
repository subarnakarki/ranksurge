# Rank Surge art style

**Version 1.4** · history:

- 1.4 (2026-12-17): Subarna: "Dark painterly style remember this for all prommpts". Every prompt leans into the dark painterly look in its subject too, not only through the block, including 3D model sheets (dark gradient backdrop with strong rim light instead of plain gray).
- 1.3 (2026-12-17): Subarna dropped the Google Drive save line from every image prompt for good. A prompt is now the subject, then the style block, nothing after it.
- 1.2 (2026-12-13): all 42 round cards (37 hunters and Kai's six rank cards) reframed to the card framing rule from the new paintings, with eye and chin points in tools/art/framing.json checked on a roster sheet.
- 1.1 (2026-12-13): Subarna added the card framing rule for every hunter's round card portrait (marked critical). All 17 round portraits reframed to it with tools/art/frame_rounds.py.
- 1.0 (2026-12-13): Subarna made this the standing style for all Rank Surge art and every new hunter spec, so every image looks consistent. Subarna plans to remake some of the current paintings in this style.

This is art style only, not character description. Every image prompt uses it word for word.

## The style block

```text
Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

## Dark painterly for every prompt (Subarna, 2026-12-17)

Every prompt, of any kind, carries the dark painterly look: the subject itself asks for dark moody lighting, deep shadows and painterly rendering, on top of the style block. 3D model sheets keep what the model build needs (A-pose, hands clear, full body, clean silhouette) but sit on a plain dark charcoal-to-indigo gradient backdrop with strong rim light outlining the figure, so it still separates cleanly from the background. Monsters and bosses that go through `tools/art/import_art.py` keep their light-gray cut-out background until that tool can cut out from a dark one.

## Never use

flat cel shading, soft cel shading, desaturated colors, muted palette, simple line art, cartoon style.

## Where it applies

All Rank Surge art: hunters, monsters, bosses, boss cut-ins, portraits and backdrops.

- **Monsters and bosses** keep a plain light-gray background (so `tools/art/import_art.py` can cut them out), with the same painterly rendering, glossy highlights and dramatic lighting. Their subject ends with: *Full body, whole creature in frame with space around it, standing three-quarter view facing left, on a plain flat solid light-gray background with no shadow, no floor and no scenery, with the same painterly rendering, glossy highlights and dramatic lighting.*
- **Backdrops** keep vertical 9:16, no characters, the lower third darker, in the same dark saturated painterly style. Their subject starts with: *Vertical 9:16 mobile game background painting, no characters, no creatures, the lower third darker and quieter for menus, in the same dark saturated painterly style.* These lines in the subject win over the block's 3:4 and knees-up framing.

## The prompt formula

Every Gemini image prompt =

1. the character or subject description,
2. the style block above, word for word.

Nothing comes after the style block (no save line). File names to use when saving the image: `hunter-<id>.png`, `monster-<id>.png`, `boss-<id>.png`, `bosscutin-<id>.png`, `portrait-veyra.png`, `backdrop-<district id>.png`.

## Card framing (critical)

Subarna's rule for every hunter portrait in the round card crop, in their words:

- Every hunter portrait must be centered for the circular card crop. Head and cleavage/upper chest are priority, same proportions for ALL hunters, male and female.
- Face in upper-center, eyes about 35% from the top, head fully inside the circle.
- Shoulders and upper chest visible below the face. For women, cleavage must show in the circle crop, not cut off below it.
- No head too low, no head too high or cropped, no tiny distant figure, no weapon covering the face or chest.
- Same head size and zoom for every hunter. Test each in the actual circular crop in-game, adjusting per-character focal point, scale and offset until all match, and check the roster grid.
- Kai's rank cards E to S: same framing, only gear, glow and presence change.

How the game does it (one-image convention, 2026-12-18 — plans/2026-12-18-fullbody-portraits-one-image.md): each hunter ships ONE source portrait, the full-length `<id>-cutin.png`, and the game derives the round at runtime in `Art.cs` (`MakePaintedRound`), cutting the circle so the eyes sit 35% from the top and the eye-to-chin distance is 18% of the circle's width; the awakened look is the same portrait with a code-drawn gold grade, ring and frame. The eye/chin table lives in `Art.cs` (`_framing`, ported from `tools/art/framing.json`, which stays the measurement record; `tools/art/frame_rounds.py --sheet out.png` still draws a roster-style check sheet from it). A new hunter gets one image plus a framing entry. Kai has one source portrait at every rank, so the rank cards match by design.

When a painting has too little image around the head to frame this way, the tool says so and the painting goes on the remake list.

## Where it lives

- `tools/art/style.py` holds the block, the never-use list and the two variant lines; `tools/art/prompts.py` builds every prompt from it and refuses any prompt that contains a never-use phrase.
- [gemini-prompts.md](gemini-prompts.md): all 38 current prompts, copy-ready, also in the Claude Doc "Ranksurge art: Gemini prompts".
- [hunter-prompts.md](hunter-prompts.md): the 13 hunter prompts. A new hunter spec in `plans/hunters/` gets its card prompt the same way: its description, the block, the save line.
- [minion-prompts.md](minion-prompts.md): the 21 district minions (2026-12-21), each district's own, in the creature format with a neutral standing pose for rigging.
