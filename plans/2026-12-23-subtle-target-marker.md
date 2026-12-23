# A subtle marker for the enemy being attacked (2026-12-23)

**Status: the owner picked A, the floor arc (2026-12-23). Built; the device verdict is still to come.**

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

## Build

- `Art.TargetArcTex`: a thin crescent, thickest at the front, tapering to nothing at the sides.
- `UnitView`: the arc replaces the ring and its glow. Pale gold, never red. It fades in over 0.12 s and out over 0.35 s, with
  no pulse, and keeps its curve on the camera's side of the feet.
- Size: 1.15x the body's core radius (`BattleLayout.CoreRadius`), not the full bounds, so wings and robes no longer push the
  mark under a neighbour.
- The focused enemy uses the same arc and keeps it while focused, replacing the big gold ring.
- Skill effects that use `Art.RingTex` as a shockwave are unchanged.

**Checks.** `GameCheck`, `CoreTests` and `UgsCheck` build with 0 errors; the `battle-layout` capture shows the focus arc and
`battle-video` the attack arc, in-engine.
