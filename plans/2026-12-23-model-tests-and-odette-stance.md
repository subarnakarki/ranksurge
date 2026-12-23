# The eight failing model tests, and Odette's stance

Subarna, 2026-12-23: "fix the 8 failing tests" and "straighten Odette … She look a little slanted in idle standing battle".

No test is loosened to get a pass. Each failure is either a real fault, fixed in the game, or a check written for models and
clips that have since been replaced, given a check at least as strict for today's.

`agent-tools/measure_models.py` (new) measures every model the way the tests do, without Unity. It agrees with the CI log of
2026-12-23: Odette's stored height 189.62 against Unity's 189.63, Silas 174.795 against 174.797, Amara's attack 0.993, Lurker
1.367 against 1.371. The tests stop at their first failure, so this also shows what they were hiding.

| # | Test | Cause | Fix |
|---|---|---|---|
| 1, 2 | `ApiBatchReplacesEveryOlderModel`, `ModeledWeaponBonesExistInTheirPrefabs` | Dex, Haru, Jax, Mina, Nadia, Odette and Pip were remade without weapons in the mesh on 2026-12-21 and hold props now | Every hunter in the batch must have exactly one weapon: in the mesh on a bone that exists, or a held prop whose prefab loads |
| 3, 8 | `HuntersStandOnTheGround`, `OdetteGroundingProbe` | Real: ground offsets for Anselm (0.065), Odette (0.078) and Ines (0.05) made up for old clips that sank. The 2026-12-22 clips stand level, so the offsets lift them. Ines passed only because her staff tip hangs lower than her feet | Remove the three offsets. New check on the soles themselves, so a low prop or hem can no longer hide floating feet |
| 4 | `AttacksDipLikeTheSharedClip` | Written for the shared Attack clip, which crouched. Every hunter has their own upright attack since 2026-12-22 | `AttacksMoveTheBodyWithoutCollapsing`: height within 0.80–1.15 of idle (measured 0.907–1.071; the old floor was 0.55), and the busiest tenth of the body must travel at least 5% of the hunter's height (measured from 8.6%), which a frozen or fused pose cannot |
| 5 | `ModeledWeaponsReachTheirRegisteredTips` | Teo's file stores its mesh Y-up, the others Z-up, and the check assumed Z. Hollis's registered tip was from before his weights were repaired: it points at his shoulder | Read the up axis from the skeleton (hips to head). Register Hollis's tip again |
| 6 | `MonstersStayGroundedAndArticulated` | Real for the Canal Lurker: his ranged Frost Spit played a pounce of more than two body lengths. Dockfang (1.12, hidden behind him) only stands up from a crouched idle | Lurker's basic plays his roar, on the spot. The upper limit stays 1.1, measured from the taller of the idle and the stored stance |
| 7 | `DeathsAreOverBeforeTheDissolve` | The fixture reads a prefab that another fixture has regenerated, so its controller is a destroyed object | Read the controller afresh from its asset, and check that the prefab points at it |

## Odette

Her standing pose came from the shared `POISE` stance: hips pushed 5.5% of a leg to one side and tipped 6 degrees, chest
tipped 10 degrees back the other way, one foot 22% of a leg ahead of the other. She gets a level version of her own: hips
over her feet, shoulders level, the same fans and arms. Only the clips that use the standing pose change (Idle, Idle1, Idle2,
Victory). Her guard, attacks, mesh, weights, face and grips do not. Her design is the same, so no description needs a change.

## Not in this change

- Dockfang's pounce still lands after its damage (`plans/2026-12-23-animation-camera-review.md`).
- CLAUDE.md rule 11 still describes the old shared Attack clip. That is the owner's file.
- Unity cannot run here. The previews are renders of the real files, not in-engine shots; CI and the owner's phone decide.
- The swing trail of a weapon in the mesh starts away from the weapon's end for most of the ten hunters who have one (Sera's by
  half her height): the tip is registered in the bind pose and applied in the stored one. Older than this change.

## Checked

- All 83 models pass every rewritten rule in a replay of the test maths outside Unity. The old faults still fail it: Ines's
  offset gives 0.029 against the 0.025 sole limit, Lurker's pounce 1.26 against 1.1.
- CoreTests 226 of 226; GameCheck and UgsCheck 0 errors. The edit-mode tests compile against a Unity 2021 reference; only CI
  can run them.
- Odette's stretched edges, before and after: Idle 37 and 34, Idle1 39 and 36, Idle2 62 and 64, Victory 75 and 68.
- Previews, not in-engine: [Odette](art/model-tests-2026-12-23/odette-front.png), [Lurker](art/model-tests-2026-12-23/lurker-basic.png).
