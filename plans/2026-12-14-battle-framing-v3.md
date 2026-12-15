# Battle framing v3 — closer camera, wider spread, boss first

2026-12-14, after the layout tuning (#99) shipped. Subarna's three asks, in his words:
"spaced out a little more", "more of the screen to be filled so we can see the characters
better", and "boss should always be the primary one to be seen on enemy side".

## What the projection study said (9:16, both battle cameras)

| Measure | Before (#99) | Framing v3 |
|---|---|---|
| Front ally screen height | 0.20 | 0.24 (+20%) |
| Min ally feet gap | 0.095 | 0.113 |
| Boss screen height | 0.24 | 0.32 (+33%) |
| Boss vs tallest guard | 1.49× | 1.94× |
| Feet span (painted cam) | 0.098–0.895 | 0.078–0.922 |

Two lessons from the search: spreading the (side, away) grid alone barely moves the
binding pair (the front/back pair in the same lane — perspective foreshortening eats
the depth), and dollied-in cameras crop the OUTER units' heads first. The shipped
constants are the widest set whose heads stay in frame: outer front slots pulled in
(−4.3→−3.65 / 4.3→4.0) while the lanes spread and the depth grows (2.4→2.9/3.0).

## Shipped constants (Arena.cs)

- BattleCamPos (9.0, 6.5, −3.8) → (7.6, 5.7, −2.3); BattleCamLook → (−0.45, 1.65, 5.7);
  BattlePaintedCamLook → (−0.45, 1.9, 5.7); new BattleHFov 42 (battle cameras only —
  cutscene/wardrobe keep Arena.HFov 43).
- AllySlots (−3.65, 0), (−1.55, 0), (−3.55, 2.9), (−0.95, 2.9); AllyAnchor (−2.43, 1.45).
- EnemySlots (4.0, 0), (1.65, 0), (1.05, 3.0), (4.15, 3.15).
- BossSlot (3.35, 2.15) → (2.8, 1.0): front-centre of the enemy side.

## Boss first (BattleScreen.BuildUnits)

With a boss present, its guards now fill the BACK slots first (EnemyBackFill: slots
2, 3, then 1) instead of the front pair, so nothing stands between the camera and
the boss. Guards keep their back-row plate lift and draw order; the boss draws above
them. BattleLayoutSplitsTheField now asserts the boss is ahead of both back slots,
≥1.6× a guard's screen height, and ≥0.09 from each guard's feet.

## Nameplate clamp (UnitView.PlaceHud)

At this zoom the front-left ally's plate overhung the left edge by ~55px at 1080
wide. PlaceHud now clamps the plate's x so the whole plate stays on screen.

## Knock-on: the v4 backdrops

The repainted backdrop set (PR #100's replacement) was overlay-verified against a
slightly wider draft of these slots; the shipped slots sit inside that verified
envelope (every foot lands closer to the middle of each painting's floor), and the
boss slot — the point backdrop placement keys off — is the same in both. One
exception, immaterial: EnemySlots[3] rides 0.15 farther up the away axis than the
verified draft (3.15 vs 3.0); its feet project ~0.003 higher, still on the same
terrace strip the overlay checked. The paintings' floor values stand as verified.
