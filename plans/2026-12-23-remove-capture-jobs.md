# Remove the capture jobs from CI

Version 1.0, 2026-12-23. Asked for by the owner: "Let's remove all capture jobs in CI. They take too long and are not helping."

## Change

- Delete `.github/workflows/capture.yml`: all twelve `Capture (...)` jobs, their license check, and publishing to the
  `captures` branch.

## What stays

- The Unity edit-mode tests, the C# rules tests and compile checks, the model stretch checks and the Android build.
- `Tests/Capture/CaptureTests.cs`, so captures can still be run by hand from a Unity editor.
- The `captures` branch and the pictures already on it.

## What is lost

- CI no longer makes in-engine pictures. The capture tests' own checks (battle layout, the tutorial played start to finish,
  clip deformation) no longer run on pull requests either.
- CLAUDE.md, AGENTS.md, GEMINI.md and the pull request template still ask for in-engine screenshots before a merge. Those are
  the owner's rules, so they are unchanged here until the owner decides what replaces that step.
