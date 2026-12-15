# Battle layout tuning — spread, camera, nameplates

Follow-up to `2026-12-14-battle-layout-three-quarter.md` (PR #97). Subarna's verdict on the
PR #97 capture run: "characters are too close together and it's hard to look at." A review of
all 14 battle screens from that run (every district, stages 1 and 4) confirmed it on every
stage, and found the causes:

## Findings

1. **The team reads as one blob.** The four hunters overlap at the left edge; front row vs
   back row is indistinguishable. Slot neighbours sat 1.9 apart in slot space, which the 3/4
   projection compresses to as little as 0.066 of frame width between feet — less than a
   hunter's width on screen.
2. **Ally nameplates pile up.** Ally HUDs anchored at the unit's *feet* (`Home + down 0.2`),
   so all four plates landed on nearly the same screen line and their 210px widths collided
   into an unreadable stack. Enemy plates, anchored above the head, read noticeably better.
3. **The camera is framed for the old line.** Fighters occupy a narrow band mid-frame with
   ~40% empty floor below; the formation sits small inside it.
4. **Bosses get cropped.** The boss slot (4.1, 1.9) put the boss at the right frame edge —
   cut off by the frame or hidden behind its own banner in the stage-4 captures.

## Changes

- **Slots spread and staggered** (`Arena.AllySlots` / `EnemySlots`): pair spacing 1.9 → 2.6,
  back pair 1.7 → 2.4 up the away axis and shifted half a step sideways, so heads never line
  up behind each other.
- **Boss pulled in**: `BossSlot` (4.1, 1.9) → (3.35, 2.15); `AllyAnchor` recentered on the
  new formation (−2.7, 1.2).
- **Camera in**: `BattleCamPos` (9.8, 6.9, −4.6) → (9.0, 6.5, −3.8), same look targets —
  fighters ~9% taller on screen, less empty foreground.
- **Plates above heads for everyone** (`UnitView.PlaceHud`): ally anchors move from the feet
  to `Home + up * (height + 0.25 + PlateLift)`, same +30px offset as enemies. Non-boss plate
  width 210 → 150. Back-row units (allies 3–4, enemy slots 3–4) get `PlateLift = 1.0` world
  units, set in `BattleScreen.BuildUnits`, so the back row's plates ride a full plate-height
  above the front row's.

## Verification (projection study, capture aspect 9:16, before building)

Projecting every slot through the battle camera with the new constants:

- Every foot and head lands inside the frame with margin (feet x 0.099–0.875, heads
  0.056–0.909; boss head x 0.786, never cropped).
- Minimum pairwise ally feet distance 0.066 → **0.095** of frame width.
- With 150px plates, above-head anchors and the back-row lift, **no two plates overlap** on
  either side (rect-overlap check over all pairs).
- `BattleLayoutSplitsTheField` keeps its existing assertions (all still pass) and gains:
  nothing cropped (feet/head x within [0.04, 0.96], boss head included) and ally slots at
  least 0.09 apart on screen.
- The painted-floor contract is unchanged: through the painted camera `MapArtTests` uses,
  the boss slot's feet Y is 0.441 before and after (the camera and boss-slot moves cancel),
  so `CameraBackdrop.Place` has exactly the headroom it had in PR #97. (Corrected after the
  PR #99 review — an earlier draft of this plan quoted the non-painted camera's figure.)

The visual gate is unchanged: the capture run's battle screens, then Subarna's verdict on
device. Green CI proves the geometry, not the feel.
