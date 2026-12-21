# Painted item icons — the 16 per-type gear icons PR #187 missed

Version 1.0 · 2026-12-21

## What the player gets

- The last 16 flat procedural item icons repainted in the game's dark painterly style:
  the per-type gear art for 8 weapons, 4 armours and 4 accessories.
  - Weapon: `dagger`, `longsword`, `katana`, `war-lance`, `rune-staff`, `gauntlets`,
    `storm-bow`, `chain-blade`
  - Armour: `hunter-coat`, `breach-plate`, `shade-cloak`, `raid-vest`
  - Accessory: `mana-ring`, `rift-amulet`, `echo-earring`, `guild-sigil`
- Icons keep their file names, size (256 px) and paths, so no code changes: the same
  `Art/Items/<key>.png` files are overwritten in place and pick up the shared round
  frame the #187 icons wear, so a gear tile looks the same whichever icon path it took.

## Why they were missed

- PR #187 repainted the 63 item-family icons in `Art/Icons/` (slots, sets, forged
  pieces, currencies, offers, perks, set effects, rarities).
- Gear tiles resolve their main icon in `ItemArt.Icon` (`GearUi.cs`): Echo-forged
  pieces use the painted `forged-*` icons and everything else falls back to the
  painted `slot-*` icons — except items whose name ends with a base gear type, which
  load a per-type file from `Resources/Art/Items/` instead. That folder was drawn by
  `tools/icons/icons.py` in PR #24 (2026-12-11) and #187 never touched it, so those
  16 icons stayed flat next to the painted ones (audit 2026-12-21: 59 item-displayable
  icons, 43 replaced, these 16 missed).

## How it is built

- One Gemini 4x4 sheet (`tools/icons/sheets/items-sheet-5.jpg`), generated through
  the Gemini API with one literal subject per tile and no text on any tile — the
  same prompt shape, style block and QA pass as the #187 sheets.
- `tools/icons/item_icons.py` gains the sheet as its sheet 5: same even-grid slice
  with the gutter-clearing inset and the shared round frame from `painted_icons.py`
  (imported, not copied), tinted per icon, but writing to `Art/Items/` instead of
  `Art/Icons/`. Slicing records the 16 keys in `tools/icons/painted.txt`, the
  registry `make_icons.py` honours, so the procedural pass never draws over them.
  (The old per-type generator `tools/icons/icons.py` takes an output directory by
  hand and does not read `painted.txt`; it is left in place as the historical
  generator, superseded for these keys by the painted sheet.)
- QA: the sheet is checked tile by tile against the 16 names before slicing — right
  object, legible at small size, no printed text, no scrambled or duplicated tiles.
  A failed tile means the sheet is re-rolled, as sheet 3 was in #187.

## Review

- Before/after contact sheets (`tools/icons/sheets/items-missed-contact-before.jpg`
  and `items-missed-contact-after.jpg`) are in the PR description. Owner's verdict
  is the gate, as with #187.
