# A subtle marker for the enemy being attacked (2026-12-23)

**Status: mocks only. Waiting for the owner to pick one; no game code has changed.**

**Goal.** The owner wants the red circles gone during attacks, but still wants a mark on who is being attacked, kept subtle.

**Today.** `UnitView.TickRing` draws `Art.RingTex` plus a glow at 75-100% strength in `Palette.HpEnemy` for 1.2 s
(`FlashTarget`, called from `BattleScreen`). It is wide enough to pass under a neighbouring enemy's feet, so it can read as
marking the wrong one. The same ring in gold marks the enemy the player has focused (`SetFocused`).

**Mocks** (`plans/art/target-marker/`; painted over the owner's screenshot, not in-engine). The first round marked the
reaper behind the hit sparks and the owner said the options all looked the same. Round two marks the Sentinel, in the clear:

- A. Floor arc: a thin gold curve under the front of the feet.
- B. Pointer: a small solid arrow above the head.
- C. Outline: a thin light line around the body.
- D. Spotlight: no mark; everything else dims for the hit.

**Next, once picked.** Replace the ring and its glow in `UnitView`, size the mark to the target's own footprint, fade it in
and out, decide whether the focus mark follows the same style, then in-engine captures before merge.
