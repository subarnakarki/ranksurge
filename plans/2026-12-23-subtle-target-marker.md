# A subtle marker for the enemy being attacked (2026-12-23)

**Status: no target marker during attacks (owner, 2026-12-23: the star "looks weird", just shake and red effects). Built as in
"Final direction" at the end; the sections before it are the history. Owner's device verdict on build d1714e9, before the merge with main: "It looks really
good". The merged version (below) has not been on a device yet.**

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

**Checks.** `GameCheck`, `CoreTests` and `UgsCheck` build with 0 errors; 220 core tests pass.

**Not yet seen in-engine.** Capture run 217 was cancelled after about 40 minutes with no pictures: in the four jobs whose logs
were read (roster, home, battle-video, battle-layout) the test never logged its first line. Run 50061201678 (2026-12-17) stopped
at the same point until the 6-hour limit, so this predates the arc. The cause is not known. The arc still needs an in-engine
picture (focus and attack) or the owner's device check before merge.

## Round three: marks that work in the back row (mocks only)

Animated previews in `plans/art/target-marker/new-ideas/`, on the back-row reaper:

- 1. Eclipse (recommended): a small black sun over the head. Its gold corona closes as the blow winds up and flares when it lands.
- 2. Thread: light from the attacker to the target, slack, then taut; it snaps on the hit.
- 3. Fracture: the air behind the target cracks like glass and bursts on the hit.

Five more directions, asked for by the owner, in `plans/art/target-marker/more-ideas/` (mocks only):

- 4. Moths: moths of light fly in, settle on the head, and scatter on the hit.
- 5. Falling star (recommended of these five): one star falls and arrives exactly when the blow does.
- 6. Broken crown: gold slivers circle the head, tighten, and drive down on the hit.
- 7. Gold veins: gold spreads through the target's body and blazes on the hit.
- 8. Night sky: the body fills with stars from the feet up and bursts on the hit.

The owner asked to see 5 in motion: `plans/art/target-marker/falling-star/falling-star.mp4` (painted over the screenshot; back row,
front row, then a slow replay). The fall takes 0.8 s, the longest wind-up `BattleScreen` allows; shorter attacks need a faster fall.

## Final direction: the hit shows the target

- Attacks draw no floor mark. The red ring came from `plans/2026-12-21-universal-battle-layout.md`, which replaced the Focus tag
  with a ring and also flashed it under attack targets.
- `UnitView.Hit`: an attack flashes the struck unit red (about 0.3 s) and throws red sparks from its body, more on a critical.
  Burn and poison ticks keep their quick pale flash.
- `UnitView.Knock`: a 0.45 s side-to-side shake that dies down on the home spot, in place of the single push. A new hit restarts it.
- Both sides react the same way, in any row.
- The gold floor arc stays only under the enemy the player tapped to focus.

### Merged with main's battle feel work (`2026-12-23-battle-feel-and-size-build.md`)

- How far a hit pushes comes from `BattleFeel`, which differs a little from the build the owner tried.
- The red flash obeys Reduce flashing. Screen shake Half or Off calms the rattle; at Off the body is pushed once and eases back.
- A killing hit flashes red and pushes the body without the shake, because the fall starts at once. A hook still pulls.
- The animated previews of the rejected ideas are left out of the repo for size; `agent-tools/mock_target_ideas.py` makes them
  again, but it needs the owner's battle screenshot, which is not in the repo.
- A unit killed by an attack dissolves with a faint red tint, because the dissolve reuses the hit's colour (as in the build the owner tried).
