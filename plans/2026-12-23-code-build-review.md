# Code and build review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Find real bugs in the C# code, check that the Android build is ready for Google Play at the end of 2026, and
make the automatic checks on GitHub fast enough and honest enough to rely on.

**How this was checked.** By reading the code and workflows with the `unity-build-pipeline`, `unity-csharp-scripting`
and `unity-scriptableobjects` guides, reading the last 300 GitHub runs and their logs, and opening the published APK.
Unity cannot run here. Every claim is marked:

- **[Code]** read in the code. **[Measured]** counted from GitHub runs and logs, or read out of the APK.
- **[Docs]** from public Google or Unity pages. **[Judgement]** needs a phone or a test run to settle.

Script paths are under `unity/Assets/Ranksurge/Scripts/`. Run figures cover 2026-12-16 05:13 to 2026-12-23 21:03 UTC.

## In short

The game code is in good shape: time scale, coroutines and event handlers are looked after. The trouble is around it.

1. **The screenshot jobs are not slow, they are broken, and the cause is very likely one line of setup.** It opens a
   new scene, which throws away the test runner's own scene, so the test never starts. All 58 hung jobs checked show
   it.
2. **Nothing stops a merge while checks are red or running.** None of the last 40 merged pull requests had passed the
   Unity tests at the moment it was merged.
3. The app calls itself **version 1.0** because the line meant to set 0.2.0 never applies.
4. There is **no crash reporting**.
5. After holding a fighter to read its details, **the next tap on a fighter is ignored**.

Moving game data into ScriptableObjects would not help. Leave it in code.

## What exists today

| Piece | Today | Where |
|---|---|---|
| Rules tests and compile check | every pull request, about 1.5 min | `unity.yml:32` |
| Unity edit-mode tests | every pull request and main, about 8 to 13 min; 264 tests, 8 fail | `unity.yml:64` |
| Test APK | after a merge or by hand, 21 to 49 min; published as a public pre-release | `unity.yml:117`, `195` |
| Play bundle | by hand only, needs the upload key | `unity.yml:207` |
| Screenshots | 12 jobs on some pull requests; no finished run since 2026-12-16 | `capture.yml` |
| Android settings | IL2CPP, ARM64 only, Android 7.1 and up, portrait | `Editor/ProjectSetup.cs:165-180` |

## Findings, by impact

### 1. Real bug: the screenshot tests never start

**Problem.** Capture jobs run until someone cancels them or GitHub stops them at 6 hours.

**Evidence.**

- [Measured] 98 capture runs, 0 successes. The last good run was 2026-12-16 04:42.
- [Measured] In a hung job (run 50820246656, roster) the game boots at 14:30:11 and plays the opening cutscene to its
  end in 98 seconds. Then nothing for 5 h 46 min. The first line the test itself prints, "[capture] graphics device",
  never appears. In a good run it appears 1 to 2 seconds after boot. So the game runs but the test does not.
- [Code] The capture setup calls `ProjectSetup.Apply` (`Tests/Capture/CaptureTests.cs:1789`). That ends in `Scene()`,
  which opens a new empty scene in place of the open one when `Main.unity` is missing
  (`Editor/ProjectSetup.cs:218-227`). `Main.unity` is not in the repository, so on GitHub it is always missing.
- [Measured] The log shows the order: the test runner makes its own `InitTestScene`, then the setup opens and saves
  `Main.unity` in its place, then play mode starts. All **58 of 58** jobs in five hung runs (12-16 to 12-23) have
  both, in that order. The good jobs opened (roster, before and after the pipeline change) never save `Main.unity`.
- [Measured] The fix already existed. Pull request #159 first called `Apply` and hung. Its second commit (0fd8dd6)
  assigned only the pipeline, and all nine parts then finished in 11 to 22 minutes (three with test failures). The
  larger branch had taken in the first version, and #159 was closed without merging, so the second commit was lost.

**What this overturns.** The code comments and `plans/2026-12-15-qa-fix-all.md` blame slow drawing: "5 seconds a
frame". That run used the production pipeline (without the bloom profile) and finished, so drawing speed is not the
cause. The reduced pipeline without shadows, HDR and bloom (`ProjectSetup.cs:101-144`) may not be needed, and
screenshots could show the real lighting again.

**Fix.**

1. Split `Apply` in two: assets (pipeline, bloom profile, models, weapons) and project (player settings, scene).
   Capture setup calls only the assets half.
2. In capture setup, fail at once if the open scene changed, so this cannot return unseen.
3. Add `timeout-minutes` to every job. There is none in either workflow. 35 fits most parts and 75 fits
   battle-coverage. The `Timeout` marks on the tests cannot help when the test never starts.
4. Prove it with the roster job alone, then run all twelve. Keep that order for good: twelve jobs start only after
   roster passes. One hung run costs up to 72 machine hours today.

**Effort** S. **Risk** low; only the test setup changes. The cause is [Judgement] until one job passes, but the
evidence is strong.

### 2. A merge can go in while checks are red or still running

**Evidence [Measured].**

- `main` has no protection and no required checks.
- At the moment of merging, of the 40 latest merged pull requests: Unity tests still running in 22, already failed in
  11, never started because of a billing stop in 2 (#208, #209), no checks at all in 5 (mostly documents). Passed:
  **0**.
- 50 runs from pushes to main: 0 green. The last green one was 2026-12-16 02:33.
- Pull request #211 merged 94 seconds after its last push.
- Several jobs in the last week died in under a minute with GitHub's message that payments failed or the spending
  limit must be raised. To anyone looking quickly, that looks like one more red check.

When red is normal, a new failure is invisible. Eight tests fail now (weapon, grounding, dip and death timing checks).

**Fix, in this order.**

1. Settle the billing message. Nothing else matters while jobs cannot start.
2. Fix the eight failing tests, as already planned. Do not weaken or skip them.
3. Protect `main`: require the rules tests and the Unity edit-mode tests. Do not require captures until finding 1 has
   been green for a week.
4. Checks that only run for some files never report on a documents-only pull request, and a required check that never
   reports blocks the merge. Add a small job that always runs and reports the result.

**Effort** S, after the tests are fixed. **Risk** low; merges wait about 10 minutes.

### 3. The public APK can come from an untested build or a side branch

**Evidence.**

- [Code] The APK job waits for the rules tests and licence, not the Unity tests (`unity.yml:122`). It publishes on any
  run that is not a pull request, including one started by hand from another branch (`unity.yml:196`).
- [Measured] Build 532 was public for about an hour on 12-23. It came from a feature branch, not main. Build 534 then
  replaced it from main. The Unity tests failed in both runs.
- [Code] The old release is deleted before the new one is made (`unity.yml:202-203`). If the upload fails, there is no
  download.
- [Code] A newer merge cancels an older main build (`unity.yml:23-25`), so in a busy hour no APK is finished.
- [Code] Only this job builds with IL2CPP. A build-only fault shows after the merge, never before.

**Fix.** Publish `unity-latest` only from main, and give branch builds their own release name. Upload the new file
over the old one instead of deleting first. Put "Unity tests failed" in the release notes when they did. Do not cancel
builds on main. Build an APK on a pull request when it carries a "build" label. **Effort** S. **Risk** low.

### 4. No crash reporting

**Evidence [Code].** Nothing listens for errors, and the tutorial events only go to the phone's own log
(`Game/TutorialFlow.cs:33`). `App.Show` closes the old screen, then opens the new one with no guard
(`Game/App.cs:217-234`), so an error while opening leaves an empty or half-built screen with no message and no record.
No debug symbols are kept from the builds, so a native crash could not be read later. The release plan already lists
this gap.

**Fix, in two steps.**

1. Now, with nothing leaving the phone: keep the last 20 errors with the build number, and add "Copy error report" in
   Settings. If a screen fails to open, record it, show a short message and go to home (once, so it cannot loop). Save
   the build's symbols next to the bundle. **Effort** S. **Risk** low.
2. Before the open launch: add one crash service. Play Console shows crashes and freezes by itself for store installs,
   but C# errors that do not close the game will not appear there. **Effort** M. **Risk** medium: it adds a package, a
   privacy policy line and a data safety entry.

### 5. Real bug: the app says version 1.0

**Evidence.** [Measured] The version name is "1.0" in both APKs opened (builds 532 and 534). [Code]
`ProjectSetup.cs:178` sets 0.2.0 only when the version is empty or "0.1", but a fresh project starts at "1.0" and the
repository keeps no project settings file. Settings shows this number (`Game/SettingsScreen.cs:54`), so every build so
far looks the same apart from its build number.

**Fix.** Set the version always, from one constant in the code. **Effort** S. **Risk** none.

### 6. Real bug: the tap after a hold is ignored

**Evidence [Code].** Holding a fighter opens its details and tells the game to ignore one tap for the next 10 seconds
(`Game/LongPress.cs:37-38`). That is meant for the finger lifting. But the details sheet now covers the fighter
(`Game/UnitSheet.cs:18-21`), so lifting does not count as a tap on the fighter and the "ignore" stays unused. The
player closes the sheet, taps an enemy to attack, and nothing happens (`Game/BattleScreen.cs:211`). The second tap
works.

**Fix.** End the ignore window a moment after the finger lifts, instead of 10 seconds after the hold. **Effort** S.
**Risk** low. Confirm on a phone: hold an enemy, close the sheet, tap an enemy within 10 seconds.

### 7. Vibration permission: it works, but it would fail silently

**The question.** `Game/Haptics.cs` never calls Unity's own `Handheld.Vibrate`. It keeps a method that mentions it,
marked "Preserve", so that Unity adds the phone's vibrate permission.

**Verdict: it works in Unity 6.** [Measured] The first APK with this code (build 534, from main) has the vibrate
permission; build 532, made before it, does not. [Docs] Unity's Android manifest page describes the same behaviour.
The weak point is that it depends on Unity's scan of the code. If the permission ever went missing, the error is
caught and vibration turns off with only a log line (`Haptics.cs:33-37`).

**Safer.** Keep it, and let the build check for the permission (finding 8). If it ever breaks, state the permission in
a small Android library manifest instead. **Effort** S. **Risk** none. How it feels still needs a phone.

### 8. Nobody checks the finished app file

The version bug above sat in every build because no step opens the result. Add a short step after each Android build
that reads the file and fails if any of these is wrong:

- package name, version name, version code, Android target, vibrate permission, no unexpected permission;
- 16 KB memory page alignment of every native library;
- **which key signed it.** [Code] If the key file is missing, the build falls back to Unity's debug key with only a
  warning (`Editor/BuildScript.cs:54`, `75-76`). On GitHub that should be an error. Testers could not update over such
  a build.

**Effort** S. **Risk** none.

### 9. The build being tested is not the build being sold

**Evidence [Code].** The test APK targets Android 15 (`unity.yml:167`); the Play bundle targets Android 16
(`unity.yml:261`). Android 16 changes behaviour for apps that target it, including the Back key; see finding 2 of
`plans/2026-12-23-ui-ux-review.md`. The owner's phone never sees that until the store build.

**Fix.** Target Android 16 in both. **Effort** S. **Risk** low, and it brings any surprise forward.

### 10. Smaller items

- **Cloud save, before it is switched on** [Code]. `Push` remembers the save, waits for the upload, then writes that
  save to the phone (`Game/Cloud/CloudSync.cs:156-165`). If the player erased or restored a save during the wait, the
  old one is written back over it on the phone, until the next normal save. Write `App.I.Save` only if it is still the
  same one. The other cloud faults are in `plans/2026-12-23-save-safety-review.md`.
- **Order slip** [Code]. `Core/Save.cs:917` loops over `s.inventory`, but the guard for a missing list is at line 936.
  Unity's reader normally fills the list, so this is tidying, not a live bug. Move the guard up.
- **Version code** [Code]. It is the workflow's run number (`unity.yml:172`, `265`). It always rises and is shared by
  the APK and bundle, which is good. If the workflow file is ever renamed or replaced the count starts again at 1 and
  Play refuses the upload. Leave a note in the file and add a fixed offset if that happens.
- **Outside actions** [Code]. Steps that receive the licence and signing keys are named by a movable tag such as
  `@v4`. Pin them to exact commits. Give write access to the publishing job only, not the whole workflow
  (`unity.yml:17-20`).

## Google Play, end of 2026

| Requirement | State |
|---|---|
| Target Android 16 (API 36) for new apps and updates since 2026-08-31 [Docs] | Met by the bundle [Code] |
| 16 KB memory pages [Docs] | All 7 native libraries in build 534 are aligned [Measured]. Bundle not checked |
| App bundle, 64-bit | Met [Code] |
| Permissions | Internet and vibrate only, in build 534 [Measured] |
| Data safety form | [Code] No service that sends data is in the build today. Redo it when cloud save or crash reports go in |
| Size | See `plans/2026-12-23-build-size-review.md` |

## Code removal ("stripping")

[Code] No project setting is made, so Unity's default for IL2CPP applies: Minimal, which leaves the game's own code
alone. The game barely looks code up by name: saves use Unity's JSON reader and one effect name is parsed. No
`link.xml` is needed now. If the level is raised for size, do it alone in one pull request and test save, load,
vibration and one battle on a phone.

## Making the checks faster

1. Fix finding 1. This is by far the largest saving.
2. Run roster first, the other eleven after it (finding 1).
3. [Measured] One edit-mode run found no saved Unity library at all and spent about 5 minutes importing 3,322 files;
   the tests themselves take 2 minutes. [Code] Every run saves a new copy, pull requests included (`unity.yml:90`,
   `109-115`). [Judgement] These probably push each other out of GitHub's storage limit. Save only from main and let
   pull requests read it.
4. [Code] The capture file list misses files that change the picture, such as `ProjectSetup.cs`, `MonsterModels.cs`,
   `Fx.cs` and the other `SkillFx.*.cs` parts (`capture.yml:30-61`). Add them once captures work.

## ScriptableObjects: no

[Judgement] Hunters, skills, monsters and prices live in plain C# (`Core/GameData.cs`). That lets the rules tests run
in under two minutes without Unity, the compiler catches a wrong name, and every balance change is readable in a pull
request. Asset files would lose all three and gain an editing window nobody here uses. The game already uses assets
where they fit (tutorial pacing and model tables). Look again only if someone who does not write code starts tuning
numbers in Unity.

## Leave alone

- `App.Show` stops coroutines, resets time scale, camera, effects and bloom on each screen change. Hit-stop always
  restores the chosen speed. Tweens check that their object still exists.
- Settings adds and removes its cloud listener in pairs. Music is made in the background and its errors are handled.
- Battle results are saved before the victory animation, so closing the game there loses nothing.
- A broken save is kept aside, not deleted.
- The build script checks the build result and never ships a development build. The Play key is separate from the test
  key and the store job stops if it is missing. Secrets are passed by name; none was found written in the workflows.
- One rules project that compiles without Unity. It is the only check that has stayed fast and green.

## How to verify

1. Finding 1: run the roster part alone. It should print "[capture] graphics device" within seconds of boot and finish
   in about 12 minutes. Then run all twelve.
2. Finding 2: open a pull request with a failing rules test and see that it cannot be merged; open a documents-only
   one and see that it can.
3. Findings 5, 7, 8: read version, permission and key from the new APK in the build step itself. Break one on purpose
   once.
4. On a phone: feel vibration in battle; hold, close, tap (finding 6); check the version in Settings.
5. Finding 4: throw an error on purpose while opening a screen in a test build and copy the report.

## Suggested PRs

1. **Captures start again**: finding 1. First, because every model change is waiting on it.
2. **Small fixes**: findings 5 and 6 and the two code items in 10.
3. **Build checks**: findings 7, 8 and 9.
4. **Publishing rules**: finding 3, pinned actions, write access, library saving.
5. **Error report on the phone**: finding 4, step 1.

Protecting `main` is a GitHub setting, not a pull request. Turn it on when the eight tests pass.

## Questions for the owner

1. GitHub refused to start some jobs because of a payment or spending limit. Can you check the billing page?
2. May `main` be protected so a merge waits for the rules and Unity tests? You would still be able to override it.
3. Which version number should players see at launch: 0.2.0 or 1.0.0?
4. Is a crash service that sends error reports acceptable before launch, given the data safety entry it needs?
