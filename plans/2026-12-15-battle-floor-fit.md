# Battle floor fit: every fighter on each stage's open floor, no rings, no gold glow

Version 1.1 · 2026-12-15

History
- 1.1 (2026-12-15): Shipped in PR #109, merged by Subarna after a reviewer check found no
  blockers. The back-right enemy stays at 4.15 (3.95 crowded the boss). Hunters on the painted
  fallback (no 3D model loaded) lose their rim glow too.
- 1.0 (2026-12-15): Subarna asked, with a screenshot of Hollow Sun 7-4: "Update it so that for each
  battle, the characters placements are slightly adjusted to fit on the floor properly for the
  stages image. Also remove the circle glowing placement ring so it's not visible and remove the
  yellow glow around all the hunters. I want the hunters to pop out more." One PR, merged when its
  checks pass (his standing merge rule for Ranksurge code).

## What is wrong now

- **Fighters stand on the back ledge, not the open floor.** `CameraBackdrop` raises or zooms each
  painting until its measured floor line sits just above the **boss's** feet. The boss stands
  front-centre, so every back-row unit (allies and guards) projects above that line, onto the
  paintings' ledges, walls and steps. In Hollow Sun 7-4 the whole team stands on the raised ledge in
  front of the skull gate while the big tiled floor below is empty.
- **Some floor lines sit on a ledge's top edge**, not where the flat floor starts (Hollow Sun 7-4 at
  0.615, Subway 9-2, Skyline 7-3, Rift Core 1 and 2, Red Spire 2 and 4).
- **The front-left ally is cut by the screen edge** on tall phones (Subarna's screenshot shows Kai
  half off the left side).
- **Gold rings and gold glow wash the hunters out**: a spinning ring under the acting unit and every
  targetable enemy, a big battle circle in the middle of the field, the star layers (aura, rune
  ring, motes, halo, wings) on 2★ and up, and a gold rim light on every hunter.

## The fix

1. **Key the painting to the farthest feet.** The floor line sits a margin (0.025 screen) above the
   highest feet on screen across every ally slot, enemy slot and the boss slot, so every fighter
   stands in front of where the open floor starts.
2. **Re-measured floor lines, per stage.** Each of the 28 paintings gets the line where its flat,
   open floor starts (past ledges, steps, walls and railings), read off an overlay grid of every
   painting. Most move 0.01 to 0.02 lower:

   | District | 1 | 2 | 3 | 4 |
   |---|---|---|---|---|
   | Old Market | 0.56 | 0.61 | 0.67 | 0.65 |
   | Harbor 7 | 0.66 | 0.56 | 0.52 | 0.51 |
   | Subway 9 | 0.66 | 0.69 | 0.74 | 0.70 |
   | Skyline | 0.71 | 0.67 | 0.74 | 0.73 |
   | Red Spire | 0.56 | 0.68 | 0.53 | 0.63 |
   | Rift Core | 0.74 | 0.74 | 0.53 | 0.67 |
   | Hollow Sun | 0.60 | 0.61 | 0.60 | 0.655 |

3. **Lower the field on screen.** The painted-stage battle camera looks a little higher
   (`BattlePaintedCamLook` y 1.9 to 2.5), so the fighters sit lower, deeper into each painting's
   floor, and the painting needs less lift. The front pair's feet stay well above the skill bar.
4. **Pull the outer slots in.** Front-left ally side -3.65 to -3.35, back-left -3.55 to -3.3, the
   two inner allies -1.55 to -1.45 and -0.95 to -0.85; front-right enemy 4.0 to 3.8; back-right stays at
   4.15, since 3.95 put it too close to the boss. The front-left ally's feet move from 8% to 11% in from the left edge.
5. **No rings.** The unit ring and the battle circle are gone. The acting unit's name glows gold and
   targetable enemies' names pulse red instead, so turn and targeting stay readable without anything
   on the floor.
6. **No gold glow on hunters.** On the 3D battlefield hunters get no star layers and no rim light.
   Echoes keep their gold ghost edge (that is what an Echo is), and hit flashes stay.

## Checks

- `EveryFighterStandsOnThePaintedFloor` uses the farthest feet over every slot, at 9:16, 9:19.5,
  9:20 and 3:4, for all 28 stages.
- `BattleLayoutSplitsTheField` keeps its framing limits with the new slots and camera look.
- The battle captures (14 stages) are reviewed by eye before merge.
