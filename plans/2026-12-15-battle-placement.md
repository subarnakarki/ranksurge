# Battle placement — feet on Subarna's dots (2026-12-15)

Subarna's device feedback on the PR #117 build: the units sit too high — the
bottom third of the screen is empty street. He annotated a battle screenshot
(945x2048) with the ground point he wants under each unit's feet, boss on the
big yellow ellipse. Mock v2 (feet measured from his marks, not eyeballed) was
approved 2026-12-15 11:10 ET: "That's better, apply this."

## The dots (screen fractions, x right / y down, measured from his marks)

| slot | x | y (down) |
|---|---|---|
| Hunter 1 (back-outer) | 0.180 | 0.560 |
| Hunter 2 (back-inner) | 0.361 | 0.609 |
| Hunter 3 (front-outer) | 0.101 | 0.678 |
| Hunter 4 (front-inner) | 0.230 | 0.762 |
| Enemy back-outer | 0.739 | 0.573 |
| Enemy front-outer | 0.780 | 0.760 |
| Boss (yellow ellipse centre) | 0.690 | 0.671 |

The two inner enemy slots are not in his drawing (his stage had 2 regulars +
boss): back-inner (0.620, 0.590) and front-inner (0.855, 0.668) extend the
same right-side diagonal, keeping >= 0.09 projected daylight from the boss
(the BattleLayoutSplitsTheField test floor).

## Method

Slots stay in Arena's Slot(side, away) basis. Each (side, away) is solved so
the slot's ground point projects onto its dot through the painted battle
camera (BattleCamPos, BattlePaintedCamLook, BattleHFov 42) at his screen
aspect 945/2048, using the same projection as HunterModelTests.Project.
AllyAnchor moves to the new ally centroid. No camera change.

Array order keeps the staging contract: AllySlots/EnemySlots are
{front-outer, front-inner, back-outer, back-inner} (BattleScreen treats
EnemySlots[2..3] as the back row for render order).

## Gate

Local builds (CoreTests/GameCheck/UgsCheck compile), CI tests
(BattleLayoutSplitsTheField must still pass at its 9/16 non-painted
projection), and a CI battle capture measured against the dots before the
build is called done. Device verdict is the final gate.
