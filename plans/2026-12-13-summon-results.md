# Summon results page

**Version 1.1** · history:

- 1.1 (2026-12-13): built and merged in PR #77, as described below.
- 1.0 (2026-12-13): first version. Subarna sent a screenshot of the summon results and asked for three things: tap a summoned hunter to see their stats, abilities, full picture and details; on a 10x summon, tap to show all 10 at once; and a better looking page overall.

## What was wrong

- Cards were small (two rows of five), with round crops of the portrait, so most of the art was hidden.
- Long names such as "Dex Nakamura" wrapped onto two lines and ran over the "+8 ◆" shard tag.
- A large empty area sat under the cards.
- Nothing on a card could be tapped, and a 10x reveal could not be skipped.

## What changes

1. **Bigger cards with the full portrait.** Each card shows the hunter's painted body art top-anchored in a tall frame (200 × 400 on a 10x, 1.8× that on a single), with a soft fade under it, the rank diamond, and a tag pill (NEW, +shards, stars or awakened) at the top right. Names fit on one line with best fit. A rank-coloured summary line ("B ×3 · C ×3 · D ×4") sits above the grid, and the grid is centred so the empty area is gone. A and S cards keep a pulsing glow.
2. **Tap to show all.** While the reveal plays, a hint reads "Tap to show all" (or "Tap to reveal" on a single). A tap anywhere skips the charge-up waits and the per-card animations, and all cards land at once.
3. **Tap a card for details.** After the reveal a hint reads "Tap a hunter to see their stats, abilities and story". Tapping a card opens a details sheet over the results:
   - the full portrait with a glow in the hunter's key colour;
   - rank, name, title, weapon, role, type, level, stars and power;
   - a STATS section with the five stats as the hunter has them now;
   - an ABILITIES section with each skill's icon, name, level, kind and description;
   - a STORY section with the hunter's lore;
   - Close (back to the results) and Hunter page (opens the full hunter screen).
4. **New icons** in the same change: hunter info (eye), reveal all (bolt) and abilities (star).

## Out of scope

- No change to summon rates, costs, pity or results.
- The Hunters list and hunter screen stay as they are; the sheet only links to them.
