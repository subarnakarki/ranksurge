# Ranksurge: painted icons for abilities, statuses and types

**Version 1.0** · history:

- 1.0 (2026-12-20): Subarna: "We need better icons for abilities, status, and types. They're all cheap looking. Can we revamp all of the icons as part of this PR?" and "I want the same dark painterly style with more details as hunters". Folded into PR #178 (Radiant and Umbral), which waits for the icons before it merges.

## What changes

Today every ability, status and type icon is drawn by code (`tools/icons/make_icons.py`): a coloured disc with a simple glyph, and many abilities share the same star or shape. They are replaced by painted icons in the hunters' dark painterly style, one distinct picture per ability.

- **Scope:** 160 icons. The 8 type icons, the 8 status icons, all 129 ability icons in the game (hunters, monsters, relics), and the first 15 abilities of the new Radiant hunters (Liv, Estelle, Nikolai, Oren, Tamsin), ready for when they join. The other 21 new abilities get a sheet with their hunters.
- **Not in scope:** the Moonlit Glass line icons (navigation and buttons), currencies, systems, districts, ranks and set icons. They keep their current look.
- **How they're made:** Subarna paints them in Gemini as 10 square sheets of 16 icons (4 by 4 grid, black gutters), from the prompts in [art/icon-sheets.md](art/icon-sheets.md). Each prompt is the tile list, then the Rank Surge style block word for word, with a line that the square grid wins over the block's 3:4 framing. Dark painterly on every tile.
- **Cutting:** `tools/icons/painted_icons.py slice icons-sheet-NN.png` finds the gutters, cuts the 16 tiles, crops each to a circle (the game shows icons in round buttons and badges), adds one shared rim (dark gold ring with a thin ring in the type's colour) and writes 256 px PNGs over the old files. Names and keys stay the same, so no game code changes.
- **Checks:** a preview sheet of every cut sheet goes on the PR. A sheet whose tiles come out in the wrong order or with text on them is made again from the same prompt.
- `make_icons.py` keeps drawing the icons it still owns and must not overwrite the painted ones; it gets a skip list for every key in `painted_icons.py`.

## Standing rule

The custom icons rule still holds: anything new that shows in UI ships with its own icon in the same PR. From now on a new ability, status or type gets a painted icon from a Gemini sheet, not a code-drawn one.
