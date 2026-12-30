# The Breach Wolf gets its own picture

**Version 1.0** (2026-12-29). **Status:** built, waiting for review and Subarna's check on a phone.

**Request:** Subarna, with a screenshot of the Canal Steps fight page: the ordinary Breach Wolf should look different from the boss.

**Cause.** There was no `monster-wolf.png`, so `Art.MonsterBody` fell back to `wolf-boss.png`, the Moonfang Alpha
([visuals review](2026-12-23-visuals-review.md), finding 6). In Harbor 7 the wolf is both a minion and the boss, so the two looked the same.

**Change.** One new card, `monster-wolf.png`: a lean charcoal and brown wolf with a pale muzzle, a torn ear, bared teeth and thin ember cracks.
No chain, no crescent mark, no scar. The game already prefers this file for a wolf that is not a boss, so the fight page, the turn badge and the
battle report all pick it up with no code change. Its face sits high and near the middle, because the badge and the report crop there.

**Preview** (not an in-engine screenshot): [before and after, page and badge](art/breach-wolf-card-2026-12-29.jpg).

**Not changed.** The 3D wolf in battle was modelled from the boss art, so it still wears the chain and the crescent mark, and is darker than the
new card. Matching it to the card is a separate job, for Subarna to decide.

## How it was painted

Higgsfield `seedream_5_5`, 3:4, 2k; two rounds of three pictures, 6 credits by the quote. The first round, made from `wolf-boss.png`, set the look but held its head
too low for the badge. The second used the first as its reference:

```
Paint the same wolf as in the attached picture, same ragged fur, torn ear, glowing amber eyes, snarl with bared teeth and thin ember-orange cracks along the ribs and legs, in a new pose for a tall portrait card. Its fur is darker: deep charcoal gray and smoky dark brown. The wolf faces the viewer, turned only slightly to the left, body foreshortened behind the head and shoulders, so the silhouette is taller than wide. Its head is raised high, the highest part of the body, and horizontally centered in the picture, in the top third. Hackles up behind the head, lean narrow chest, long thin front legs planted apart, hind legs visible behind them, thin tail visible at one side, all four legs separate with clear open background between them. A lean common pack wolf, not a boss: no chain, no collar, no armor, no crescent mark, no smoke, no breath. Dark rich painterly rendering with visible brushwork, glossy highlights, deep shadows, dramatic cool rim light. Full body, whole creature including ears, tail and all paws in frame with space around it, on a plain flat solid light-gray background with no shadow, no floor and no scenery. Highly detailed premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

Cut out with `tools/art/import_art.py monster wolf <picture> --holes 400 --tolerance 24` (its `-round` file is not used); the far back leg was
then darkened, as it was painted almost as pale as the background.
