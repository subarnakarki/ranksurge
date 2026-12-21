# Painted item icons (Gemini sheets)

Version 1.0 · 2026-12-20

## What the player gets

- All 63 item-family icons repainted in the game's dark painterly style, replacing the
  procedural icons: 7 gear slots, 14 sets, 7 Echo-forged boss pieces, 12 currencies,
  5 shop offers, 7 forged perks, 7 set effects and 4 rarities.
- Icons keep their file names, size (256 px) and round shared frame, so no code changes:
  the same `Art/Icons/<key>.png` paths are overwritten in place.

## How it is built

- Four Gemini 4x4 sheets (`tools/icons/sheets/items-sheet-1..4.jpg`), generated through
  the Gemini API with one literal subject per tile, no text on any tile.
- `tools/icons/item_icons.py` cuts each sheet on an even grid with a gutter-clearing
  inset and applies the same round frame as `painted_icons.py` (imported, not copied),
  tinted per icon. Sliced keys are recorded in `tools/icons/painted.txt` so
  `make_icons.py` never draws over them.
- QA: sheets checked tile by tile against their lists before slicing (sheet 3 took
  three generations to get the two ticket tiles free of printed lettering; sheet 4's
  cleanse/execute/ignite tiles were re-rolled once to separate them).

## Review

- Before/after contact sheets are in the PR description. Owner's verdict is the gate,
  as with the painted ability icons.
