# Skins off for the MVP (feature flag)

Version 1.1 · 2026-12-15

History
- 1.1 (2026-12-15): Shipped in PR #122. Review found no blockers. Known gap for later: once a hunter
  other than Kai has a skin, picking Awakened (or reaching 6 stars) while skins are off replaces a kept skin.
- 1.0 (2026-12-15): Subarna asked: "Remove skins for the mvp. Its causing some bugs. If theres a
  feature flag we can add for it so we can disable it, that would be nice". One PR, plan first,
  subagent review, merge if nothing blocks.

## What changes for the player

- **No skins anywhere in the MVP.** The Wardrobe button in the Shard Shop, the "Open the Wardrobe"
  button and the skin choices on a hunter's Looks panel are gone. The only skin in the game today is
  Kai's test skin, Lantern Festival.
- **Every hunter wears the base look** (or Awakened, at 6 stars) on Home, in battle, on cards and in
  the roster. Kai's rank art (E to S) is untouched.
- **The Awakened look stays.** It comes from ascension, not from the skin shop, so the Looks panel
  keeps Base and Awakened (it shows for recruited hunters, not Kai).
- **Nothing is lost.** A save that bought or wore a skin keeps it. While skins are off it simply
  isn't shown; turning the flag back on brings it back as it was.

## The flag

- `Features.Skins` in `Scripts/Core/Features.cs`, **off** by default. One line to flip it on.
- Rules (Core, `Skins.cs`) when the flag is off:
  - `Skins.For(hunter)` lists nothing, so no screen offers a skin.
  - `Skins.LookOf` reports the base look for a hunter wearing a skin, so Home, battle and card art
    never put one on (they all read the look through `Art.LookOf`, which uses `Skins.LookOf`).
  - `Skins.Buy` and wearing a skin are refused ("Skins aren't available yet").
  - `Skins.Migrate` keeps owned skins and a worn skin in the save, so nothing is dropped while off.
- Screens (Game) when the flag is off: no Wardrobe button in the Shard Shop (the offers list moves
  up into its space) and no "Open the Wardrobe" button on the Looks panel (the panel shrinks to fit).
  The Wardrobe and skin preview screens stay in the code but nothing opens them.

## Tests

- The existing skin tests run with the flag turned on, so skins keep working for later.
- New tests with the flag off: no skin offered, buying and wearing refused, a worn skin reads as the
  base look, and migrate keeps the owned and worn skin. Awakened still works with the flag off.
