# Edit-mode Destroy fix (PR #218 CI failure)

## What failed

CI on PR #218 head `1ed1731`: Unity edit-mode tests 368 of 369 passed.
The one failure was `ScreenRuleTests.AFadedButtonSaysWhy`.

## Why

The test disables an orange button, then re-enables it. Re-enabling calls
`OrangeOff.On()` in `unity/Assets/Ranksurge/Scripts/Game/Ui.cs`, which ended
with a plain `Destroy(this)`. Unity bans `Destroy` in edit mode ("Destroy may
not be called from edit mode! Use DestroyImmediate instead"), logs an error,
and the test framework fails the test on that unhandled error. The test is
written correctly; the game code is at fault.

## Fix

- `OrangeOff.On()`: `DestroyImmediate` when not playing, plain `Destroy`
  in play. Runtime behaviour is unchanged.
- `Ui.Clear()`: same guard. It had the identical latent defect (a plain
  `Object.Destroy` on children) and would fail any edit-mode test that
  exercises it the same way.

## Gate

Local gate (CoreTests, GameCheck, UgsCheck) must build with 0 errors.
Edit-mode tests do not run locally; the PR's CI edit-mode job is the verdict.
