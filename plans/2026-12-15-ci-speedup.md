# CI speedup — measured baseline and changes (2026-12-15)

Subarna's complaint: builds and tests take too long. This plan first measures where the
wall-clock actually goes (GitHub API timings, 2026-12-15), then changes only what the
numbers support.

## Baseline (measured)

### unity.yml — PR run (PR #134, run 49653243462, success): wall 8m36s

| Job | Duration | Notes |
| --- | --- | --- |
| C# rules tests and game compile check | 1m26s | checkout alone 43s; `dotnet test` 22s; the two builds 8s |
| Check for Unity license | 3s | runs parallel to the C# job |
| Unity edit-mode tests | 7m06s | **starts only after the C# job ends** (`needs: [code, license]`); steps: checkout 25s, free-disk-space 1m08s, Library restore 12s (exact hit), test runner 5m15s |

Critical path = C# job (1m26s) + edit-mode job (7m06s). The edit-mode job consumes none of
the C# job's outputs — the `needs` is pure serialization.

### unity.yml — main run (49625854713): wall 26m50s

| Job | Duration | Notes |
| --- | --- | --- |
| C# rules tests | 1m08s | |
| Unity edit-mode tests | 7m07s | parallel with the APK job, after the C# job |
| Android APK | 25m38s | checkout 40s, free-disk-space 2m23s, Library restore 19s (exact hit), Gradle restore 22s (exact hit), **unity-builder 21m06s**, upload 13s, publish release 25s |

The APK build itself is the floor for main runs; caches are healthy (exact hits, saves
skipped). No safe YAML change shortens a 21-minute IL2CPP build.

### capture.yml — PR run (49625398004, model PR): wall 66m34s

One single job does everything:

| Step | Duration |
| --- | --- |
| checkout | 45s |
| free-disk-space | 3m13s |
| Library restore (reuses the test Library, read-only) | 15s |
| unity-test-runner (playmode, category Capture) | **59m11s** |
| Join frames into videos (ffmpeg) | 59s |
| Publish to the captures branch | 1m52s |

The 59 minutes run six independent tests in `CaptureTests` back to back in one Unity
session: `BattleVideo`, `RosterSheet`, `Screens`, `BattleLayout`, `NewHunters`,
`TutorialPlaythrough`. Each sets up its own save and writes to its own output folder
(`frames/`, `roster.png`, `screens/`, `layout/`, `new-hunters/`, `tutorial-frames/`), so
they can run as separate jobs selected with `-testFilter`.

### client.yml — PR run (48556736170): wall 3m08s

`web` 55s, then Android (2m06s) and iOS (48s) start only after it (`needs: web`) — but
neither job downloads the web artifact; both run `npm run client:build` themselves. The
dependency is false. battle.yml runs take 24–29s total; left alone.

### Already in place (verified, not re-done)

- Concurrency groups with `cancel-in-progress: true` in unity.yml and capture.yml —
  superseded runs already cancel (several cancelled runs in the list above).
- Path filters: unity.yml only fires on `unity/**` (docs excluded); capture.yml only on
  model/map/tutorial paths; battle.yml and client.yml are path-scoped too. Docs-only PRs
  already skip every Unity job.
- Library and Gradle caches keyed on packages/settings with restore-keys — exact hits on
  the measured runs.

## Changes

1. **unity.yml — edit-mode tests drop the false `needs` on the C# job**
   (`needs: [code, license]` → `needs: license`). The C# job still runs on every PR and
   still gates merging as its own check; it just no longer delays the Unity tests.
   Android APK and the Play bundle keep `needs: [code, license]` on purpose: they publish
   artifacts (the `unity-latest` prerelease APK), and a red C# check should not ship a
   "latest" APK. Their start delay (~1 min) is minor next to a 21-minute build.
   **Expected saving: ~1.4 min on every PR run** (8m36s → ~7m10s); on main runs the
   edit-mode result lands ~1 min earlier (APK wall unchanged).

2. **capture.yml — split the one 66-minute job into three parallel jobs** (matrix):
   `battle` (BattleVideo + BattleLayout), `stills` (RosterSheet + Screens + NewHunters),
   `tutorial` (TutorialPlaythrough). Each job restores the same read-only Library cache,
   runs only its tests via `-testFilter`, and publishes to its own folder on the captures
   branch (`pr-N/<run>-battle` etc.) with a push-retry loop so the three jobs cannot lose
   a race on the shared branch; artifact and check names are per-part.
   Cost: each job pays the fixed overhead (~4.5 min: checkout, free-disk-space, restore,
   Unity start) — total runner minutes rise, wall-clock falls.
   **Expected saving: ~30–40 min per capture run** (66m → roughly the longest single
   part, est. 25–35m; the tutorial playthrough is expected to be the long pole).
   Nothing is skipped: the same six tests run on the same PR paths.

3. **client.yml — drop the false `needs: web`** from the Android and iOS jobs (they
   rebuild the client themselves and consume no web output), and add the same
   concurrency group the other workflows already have.
   **Expected saving: ~1 min per client run** (3m08s → ~2m10s).

## Considered and rejected (with the numbers)

- **Splitting the edit-mode tests into parallel jobs**: the runner step is 5m15s
  including Unity launch and project import; a second job pays launch + import +
  free-disk-space (~2–3 min) to save at most ~2 min of test execution. Net ≈ 0 or worse.
- **Removing free-disk-space** (1m08s–3m13s per Unity job): the unity.yml comment records
  a deliberate decision — image + Library + build output is exactly the disk-full
  scenario. Left as is; revisit only with disk-usage data.
- **Sparse checkout for the C# job** (checkout 43s of its 86s): the csprojs compile
  `Scripts/**` and `Tests/EditMode/**` globs; a sparse cone risks silently compiling a
  subset. After change 1 the job is off the critical path anyway.
- **Speeding up the Android build itself**: 21m06s of IL2CPP + asset work with warm
  caches. Levers are bigger runners (paid) or build-pipeline changes, out of scope here.

## What still runs when (no deciding check is skipped)

- PR touching `unity/**`: C# checks + edit-mode tests (parallel). Model/map/tutorial PRs
  additionally run all six capture tests (now in 3 parallel jobs).
- Push to main: the above + Android APK (still gated on the C# job by `needs`).
- Docs/plans-only PRs: no Unity jobs at all (unchanged).
