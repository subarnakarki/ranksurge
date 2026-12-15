# Battle layout: 3/4 side camera and front-view formation (2026-12-14)

## Problem

The battle camera sits on the arena's south axis, directly behind the player's
team (`Arena.CamPos (0, 8.5, -8.9)` looking up the +Z corridor). Allies stand at
z = 0 facing +Z, so the player sees their backs for the whole fight; only the
enemies (facing the camera) show their fronts. The hunters are the product —
their fronts should be what the player sees.

## Design (from the approved mock work)

Reference frame: the Hollow Sun 7-4 mock — portrait battle, the player's four
hunters on the left in a diagonal (front pair lower-left and larger, back pair
upper and smaller), all front-three-quarter facing right; enemies mirrored on
the right with the boss anchored far upper-right.

1. **Camera**: the battle camera moves off the south axis to a 3/4 side view,
   south-east of the field, looking north-west across it. The battle axis
   (ally side to enemy side) now runs across the frame instead of away from
   the camera: allies read on the left, enemies on the right.
2. **Formation — exactly 4 player slots**: 2 front + 2 back on a diagonal
   anchored to the arena's perspective line. Slot positions are fixed world
   coordinates computed once at battle setup from two layout axes derived
   from the camera (screen-right along the ground, and away-from-camera along
   the ground): front pair = anchor ± side, back pair = anchor ± side +
   deeper. Front pair sits closer to the camera (larger), back pair farther
   (smaller, higher on screen). Enemies use the same construction mirrored
   toward the right of the frame; a boss takes the far back slot, anchored
   far-right.
3. **Stance**: a unit's home facing is no longer "away from the camera"
   (which guaranteed backs). Hunters face the enemy side, yawed ~30° toward
   the camera — the three-quarter stance. Monsters keep their built-in
   compensation (their models face local -Z) and get the mirrored stance.
   Attack facing (`UnitView.Face`) and `ReturnHome` are unchanged in
   behaviour: attacks still turn to the target, then return to the stance.
4. **Ultimates**: on 3D arenas the existing focus/push camera leans in on the
   acting unit (stronger for ultimates) — that is the cinematic close-up.
   On painted stages the camera must hold still (any move slides the fighters
   across the painted floor — see `BattleScreen.UpdateCamera`), so the
   ultimate's cinematic stays the existing full-screen cut-in. This is a
   deliberate deviation from "close-up camera on ultimates" for painted
   stages only, forced by the painted-floor constraint.
5. **Performance**: presentation only. Slot transforms are computed once in
   `BuildUnits`; facing is set once at spawn and on return-home. No new
   per-frame loops, no per-frame allocation. The painted-stage camera path
   stays a fixed pose.

## What changes

- `Arena.cs`: the battle gets its own camera constants (`BattleCamPos` /
  `BattleCamLook` / `BattlePaintedCamLook`) for the 3/4 side view — the
  shared `CamPos` stays for cutscenes; a `Formation` slot table (ally
  slots, enemy slots, boss slot) built from the layout axes;
  `CameraBackdrop.FeetPoint` moves to the new farthest feet (the boss
  slot) so the painted floor line still sits above every fighter's feet.
  `AllyZ` / `EnemyZ` / `EnemyBackZ` stay as the arena corridor markers
  the scenery is built around.
- `BattleScreen.BuildUnits`: places units from the slot table instead of the
  old row spread; heights and draw order unchanged in spirit (back slots draw
  behind front slots).
- `UnitView`: home facing comes from the stance (side + 30° yaw toward the
  camera) instead of the camera-to-unit direction.
- `HunterModelTests`: the old back-row elevation test is replaced by a
  projection test against the new camera and slot table (allies project
  to the left half, enemies to the right, the back pair rides above the
  front pair, the boss anchors far-right and tallest).
- `CaptureTests`: a dedicated `BattleLayout` capture renders the new layout
  in three districts — Old Market (1), Subway Line 9 (3) and Hollow Sun (7),
  stage 1 and the stage-4 boss fight — so the PR carries front-view renders
  of the diagonal in real stages, on top of the existing per-district
  `Screens` shots.

## Verification

- Edit-mode tests (layout projection test) in CI.
- Capture workflow renders: `screens/battle-*` for every district plus the
  new `layout/` shots; check the hunters read front-three-quarter, the
  diagonal runs lower-left → upper-right, and the boss anchors far-right.

## Implementation notes (v1.1, as built)

- The battle gets its own camera constants (`Arena.BattleCamPos` /
  `BattleCamLook` / `BattlePaintedCamLook`) instead of moving `CamPos`:
  `CutsceneScreen` stages its scenes on the old south-axis camera and keeps
  it. Only `BattleScreen`, the `UnitView` stance and the painted backdrop's
  feet point use the new view.
- Slot table, in (side, away) coordinates from the field centre (0, 0, 5),
  side = (0.7071, 0, 0.7071), away = (−0.7071, 0, 0.7071): allies
  (−4.25, 0), (−2.35, 0), (−3.75, 1.7), (−1.85, 1.7); enemies mirrored;
  boss (4.1, 1.9). Projected through the new camera at the capture aspect
  (720×1280) before coding: ally feet land at screen x 0.14–0.35, enemy
  feet at 0.63–0.84, feet at y ≈ 0.42–0.46, boss top highest at y ≈ 0.69.
- `CameraBackdrop.FeetPoint` is the boss slot: the farthest feet on the new
  field.
- The boss lair dressing in `Arena` is still centred on the old enemy line
  (0, 0, `EnemyZ`); the boss slot sits inside its rune rings, but recentring
  the lair on the boss slot is a follow-up, not part of this change.
