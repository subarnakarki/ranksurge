# The Breach Wolf gets its own picture

**Version 1.1** (2026-12-29). **Status:** built, waiting for review and Subarna's check on a phone.

**Request:** Subarna, with a screenshot of the Canal Steps fight page: the ordinary Breach Wolf should look different from the boss.
Version 1.0 was a new gray wolf without the chain or crescent, which did not match the wolf in battle. Subarna kept the 3D wolf as it is
and asked for the picture to follow it ("make the image like the 3d model").

**Cause.** There was no `monster-wolf.png`, so `Art.MonsterBody` fell back to `wolf-boss.png`, the Moonfang Alpha
([visuals review](2026-12-23-visuals-review.md), finding 6). In Harbor 7 the wolf is both a minion and the boss, so the two looked the same.

**Change.** One new card, `monster-wolf.png`, painted from a render of the game's own 3D wolf: brown-black fur, a tall hunched mane, a roaring
mouth, a glowing orange crescent, the loose chain and wide molten cracks. The boss is blue-black and calm, with a pale crescent and thin cracks.
The game already prefers this file for a wolf that is not a boss, so the fight page, the turn badge and the battle report pick it up with no code
change. The badge clips the tip of the nose. The 3D model is untouched.

**Preview** (not an in-engine screenshot): [before and after, page and badge, with the 3D model beside it](art/breach-wolf-card-2026-12-29.jpg).

## How it was painted

Reference: `agent-tools/model_view.py Monsters/wolf ref.png " -14" size=1400 span=2.4 cz=1.0`. Higgsfield `seedream_5_5`, 3:4, 2k, the first of
three. Nine pictures in all with version 1.0, 9 credits by the quote.

```
The attached picture is a render of a game's 3D wolf model. Repaint this exact wolf as a finished character painting, faithful to the model: the same pose and three-quarter view facing left, the same brown-black umber fur, the same tall spiky hunched mane rising behind the head, the same wide-open roaring mouth with long fangs and pink tongue, the same glowing molten-orange crescent mark on the forehead, the same glowing orange eyes and orange cracks around them, the same heavy pale steel chain hanging in a loose loop around the neck with a broken end link under the jaw, the same broad glowing molten-orange cracks across the shoulders, flanks and legs, the same thick clawed paws, the bushy tail low behind. Do not redesign it, do not change its colors, do not add anything. Clean up the model's rough spots: whole well-formed chain links, clean teeth, no stray strands in front of the muzzle. Head turned a little more towards the viewer. Exactly four legs, separate, with clear open background between them. Dark rich painterly rendering with visible brushwork, glossy highlights, deep shadows, dramatic rim light. Full body, whole creature including mane, tail and all paws in frame with space around it, on a plain flat solid light-gray background with no shadow, no floor and no scenery. Highly detailed premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

Cut out with `tools/art/import_art.py monster wolf <picture> --holes 400 --tolerance 24` (its `-round` file is not used).
