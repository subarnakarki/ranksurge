# Item details after battle

Version 1.1 · 2026-12-15

History
- 1.1 (2026-12-15): Shipped in PR #107 on Subarna's go ("merge if theres no blocking findings"). Review follow-ups: the phone's Back key closes the item screens first, and relic effects show their scaled percentage.
- 1.0 (2026-12-15): Subarna asked "Add a feature so that i can tap to see items in the end battle
  or auto battle" and "I want to see detailed item stats in a new screen and a back button to see
  other items if they exists". One PR, merged only on his go.

## What the player gets

- **Tap any dropped item** on the victory panel (`ResultPanel`) or the auto-battle result
  (`RepeatResult`) to open a full-screen item details screen.
- **"+N more" is tappable** too: it opens a list of every item from that battle or run, as a grid
  of tiles (best rarity first). Tapping a tile opens its details.
- **The details screen** shows the tile large, the name in its rarity colour, rarity, slot, item
  level and enhance level, then sections:
  - Main stats, one line each (HP, ATK, DEF, SPD, CRIT) from `Gear.ItemStats`
  - Substats
  - Set: its name, the 2-piece bonus and the 4-piece effect
  - Special: relic skill, duo half and partner, type infusion, echo-forged perk, weapon growth
  - Upgrade: enhance level out of 10 and the next enhance cost, and the salvage value
  - Where it is: in your stash, or worn by a hunter
- **Back** returns to the list it came from (or the result panel). **Previous / Next** step
  through the other items from the same battle, with "2 of 7".
- A new custom `line-item-details` icon marks the screen's title, and a small magnifier hint sits
  on tappable tiles.

## How it is built

- `Core/ItemSheet.cs` turns an item into titled sections of plain lines, so the content is tested
  with dotnet (`ItemSheetTests`).
- `Game/ItemDetail.cs` draws the overlay on `App.I.UiRoot` in the Moonlit Glass style
  (`StatSheet`'s pattern), with `ItemDetail.Open(items, index, back)` and `ItemList.Open(items, title)`.
- `ItemTile.Tappable(tile, items, index)` wires a tile; the two result screens call it.
