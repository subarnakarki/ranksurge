# CI speedup — measured baseline and changes (2026-12-15)

> **Status: APPLIED by PR (branch `zara/ci-speedup-apply`, 2026-12-15).** The
> owner approved a `gh auth refresh` adding the `workflow` scope to the repo
> token, so the prepared files are applied in `.github/workflows/` by that PR
> instead of by hand. See the "Application" section at the end of this plan.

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

## Round 2 — parallelize even more (2026-12-15, later)

Subarna asked for more parallelism. Round 1's capture estimates were built on
two guesses; both were wrong, and this section replaces them with measurements.

### Per-test durations (run 49625398004, NUnit results embedded in the job log)

Test execution was 54m01s of the capture job's 66m23s wall:

| Test | Duration | Share |
| --- | --- | --- |
| **Screens** | **21m44s** | 40% |
| BattleVideo | 9m41s | 18% |
| BattleLayout | 9m28s | 18% |
| NewHunters | 8m08s | 15% |
| TutorialPlaythrough | 4m28s | 8% |
| RosterSheet | 0m33s | 1% |

(The run had a 7th case, TutorialPacingAssetLoads, at 0.004s — a plain unit
test in the same assembly, irrelevant here.)

- **The long pole is Screens, not the tutorial** (round 1 guessed the
  opposite). Inside Screens, the 14 battle-stage shots — 7 districts ×
  first/last breach × 180 frames at 30 fps ≈ 2,520 of its ~2,700 rendered
  frames at ~0.48 s/frame in software GL — are roughly 20 of its 21m44s. The
  map/UI/item shots are only ~2–4 min of it.
- **Per-job overhead measures ~11–12 min, not ~4.5 min**: job start → first
  test was 9m15s (checkout, free-disk-space 3m13s, Library restore, ~5 min of
  Unity launch/import inside the runner step), plus ~3 min after the tests
  (ffmpeg, publish, upload). Every matrix job pays this.

### Corrected split math

| Configuration | Wall (est.) | Runner minutes (est.) |
| --- | --- | --- |
| Single job (measured) | 66m23s | ~66 |
| 3-way (round 1 file) | ~42 min — the stills job (Screens + NewHunters + RosterSheet = 30m25s of tests) is the pole | ~90 |
| **6-way (new capture-6way.yml)** | **~33 min — the Screens job alone** | **~122** |
| 6-way + Screens split in two | ~22 min — BattleVideo becomes the pole | ~133 |

`capture-6way.yml` sits next to the 3-way file in
`~/workspace/your_files/ci-speedup/`: six matrix parts, one test each,
everything else identical. Apply one file or the other, not both. The Screens
split (UI/maps/items in one test, the 14 stage shots halved by district in
another) needs a small `CaptureTests.cs` change — ordinary code, pushable
without the workflow scope — and is the only remaining split that buys real
wall-clock. Below ~22 min, the ~11–12 min fixed overhead is half of every
job, so further splitting buys almost nothing; free-disk-space (3m13s of
every job) is the next lever after that.

One correctness fix folded into both capture files: the publish step now
copies `capture/layout/` (BattleLayout's shots) to the captures branch. The
current workflow never published them — they existed only inside the
artifact zip — and in a per-test split the battle-layout job would have
published nothing at all.

### Recommendation

**Apply the 6-way.** This repo is public and standard GitHub-hosted runners
are free and unlimited for public repositories, so the ~32 extra
runner-minutes over the 3-way cost $0; wall-clock is the only currency that
matters. 66m → ~33m on every model/map PR, ~22m with the Screens split.

Interaction with the model QA gate (`zara/model-qa-gate`): its
`ModelQaShots` test joins this workflow and renders **every** model's QA
sheet each run on purpose — the change-scoping is in which sheets the PR
author attaches, not in what CI renders. It must get its own 7th matrix part
(a commented entry is in capture-6way.yml): the explicit `-testFilter` lists
would otherwise silently exclude it. As its own job it runs parallel to the
six, adds only runner minutes (free here), and its render cost (~0.5 s/frame
× ~120 frames plus scene loads) keeps it far under the ~33 min pole.

### Main runs: APK/AAB and larger runners

- **APK and AAB are already parallel.** In unity.yml, `android` and `store`
  both need only `[code, license]`; neither waits for the other. The AAB job
  is opt-in (manual dispatch, "store" ticked, upload-key secrets set) and is
  skipped on ordinary pushes — the measured 26m50s main wall is the APK job
  alone (25m38s; edit-mode's 7m07s already overlaps it). On a store dispatch
  the two builds run concurrently: wall = the slower build, not the sum.
  There is no split left to prepare.
- **Larger runners: not recommended, and not currently available.** Per
  GitHub's published rates, standard runners are free for public repos but
  larger runners are billed even there (Linux x64: 8-core $0.022/min,
  16-core $0.042/min), and larger runners are only offered on GitHub Team /
  Enterprise Cloud plans — this repo is on a personal account, so they are
  off the table today. Hypothetically, 16 cores might cut the 21m06s
  unity-builder step to ~14–16 min (compilation parallelizes; linking and
  Gradle do not) for ~$0.60–0.70 per main run — real money at this repo's
  merge cadence, to speed up a downloadable APK rather than a blocked
  reviewer. Revisit only if release builds become the bottleneck.

## Round 2 addendum — the Screens split, implemented (2026-12-15)

The one remaining split round 2 identified is now done in `CaptureTests.cs`
(this PR). The old `Screens` test (21m44s measured, 40% of capture test time)
is three tests sharing one implementation (`ScreensImpl`):

| New test | Content | Test time (est.) |
| --- | --- | --- |
| `ScreensUi` | World/route maps (incl. the Medium variants) + item list/details shots | ~2–4 min |
| `ScreensStagesA` | Battle-stage shots, districts 1–4 (Old Market–Skyline), first + last breach = 8 shots × 180 frames | ~11–12 min |
| `ScreensStagesB` | Battle-stage shots, districts 5–7 (Red Spire–Hollow Sun), first + last breach = 6 shots × 180 frames | ~8–9 min |

Choice: the stage shots halved **by district** (4 districts / 3 districts),
not by shot count — the loop is district-major, so the seam is one loop bound,
and each half stays self-describing. The 8/6 imbalance (~3 min) is accepted:
with ~11–12 min of per-job overhead on both, the two stage jobs land within
~3 min of each other either way.

Behaviour preserved, one deliberate exception:

- Same shots, same `screens/` folder, same filenames; the publish step and the
  captures-branch layout are untouched (including the round-2 `layout/` fix).
- The old test deleted the whole `screens/` folder on entry. Three tests
  sharing the folder cannot do that — each now deletes only the files it owns
  before shooting, so the parts compose in any order, in one job or three.
- Timeouts retuned per part: UI 10 min, each stage half 20 min (was one
  30 min for the combined test).

`capture-6way.yml` in `~/workspace/your_files/ci-speedup/` is updated in step:
the `screens` matrix part is now `screens-ui`, `screens-stages-a`, and
`screens-stages-b` (8 parts total), so the explicit `-testFilter` names match
the new tests. The 3-way file's `stills` filter is updated the same way, so
applying it instead does not silently drop the screens shots. Expected
capture wall with the 6-way + this split: **~22–23 min** (the StagesA job,
~11–12 min of tests + ~11–12 min overhead, is the pole, with BattleVideo's
job ~1 min behind it), down from ~33 min unsplit and 66m23s measured for the
single job. Runner minutes rise to ~140; free on this public repo.

Verification note: the playmode capture tests run only in CI. This PR's own
capture run (still the in-repo single-job workflow, which selects by
`-testCategory Capture`) exercises all three new tests back to back and is
part of the verification; the matrix wall-clock above is only measurable once
the owner applies the 6-way file.

## Application (2026-12-15, branch `zara/ci-speedup-apply`)

The owner approved a `gh auth refresh` that added the `workflow` scope to the
token used for this repo (scopes now: gist, read:org, repo, workflow), which
removed the blocker described in the original status note. The prepared files
in `~/workspace/your_files/ci-speedup/` are applied by PR:

- `unity.yml` → `.github/workflows/unity.yml`, unchanged from the prepared
  version (edit-mode no longer waits on the C# job; android keeps its `needs`
  on purpose).
- `client.yml` → `.github/workflows/client.yml`, unchanged (android/ios no
  longer wait on web; concurrency group added).
- `capture-6way.yml` → `.github/workflows/capture.yml` (the 6-way variant,
  per the recommendation above — not the 3-way file), with two changes from
  the prepared file:
  - The `model-qa` matrix part is uncommented and live: `CaptureTests.ModelQaShots`
    has landed (PR #142), so the part is no longer optional/future. The header
    comment says so.
  - The publish step now handles the `model-qa` output folder. The test writes
    `capture/model-qa/*.jpg`, and the publish step enumerates folders, so the
    step gained a `model-qa` copy block in the same pattern as `layout/` and a
    matching `[ -d capture/model-qa ]` in the "nothing to publish" guard —
    otherwise the QA sheets would have existed only inside the artifact zip.

Verification before pushing: all three files parse as YAML
(`yaml.safe_load`); the capture matrix lists 9 parts — battle-video,
battle-layout, roster, screens-ui, screens-stages-a, screens-stages-b,
new-hunters, tutorial, model-qa — and every part's `-testFilter` names a test
that exists in `CaptureTests.cs` on main (ScreensUi/ScreensStagesA/
ScreensStagesB from PR #139, ModelQaShots from PR #142, the rest pre-existing).

Expected effect once merged: unity PR wall ~7m10s (from 8m36s), client runs
~2m10s, capture wall ~22–23 min (from the measured 66m23s single job).
