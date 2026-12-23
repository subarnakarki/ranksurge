# Remove the capture jobs from CI

Version 1.1, 2026-12-23. 1.1: the owner replaced the in-engine screenshot rule. Asked for by the owner: "Let's remove all capture jobs in CI. They take too long and are not helping."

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

## The screenshot rule

The owner agreed the same day that a model pull request attaches rendered previews of the shipped files, and that the
owner's check on a phone stays the final gate. CLAUDE.md, AGENTS.md, GEMINI.md and the pull request template say so now.

## If captures are wanted again

They may have been stuck rather than slow: the setup seems to replace the test's own scene, so nothing starts
(finding 1 of the [code and build review](2026-12-23-code-build-review.md)). Not proven yet.
