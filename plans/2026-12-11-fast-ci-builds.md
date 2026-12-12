# Fast CI builds

Version 1.0, 2026-12-11. History: 1.0 first version, workflow change ready in ci/fast-builds branch, pending workflow token scope to push.

## Problem

Unity workflow runs were taking 18 to 29 minutes. Every PR ran the full Android
APK build (IL2CPP in a large Unity Docker image) plus edit-mode tests in a
second Unity image, each importing the project from a mostly cold Library
cache.

## Applied

- **No APK on PRs.** The Android job runs on push to main and manual dispatch
  only. PRs keep the fast C# rules tests and compile check plus Unity
  edit-mode tests, and every merge still produces an APK and the
  `unity-latest` prerelease.
- **Library cache keys fixed.** They hashed all of `unity/Assets/**`, so any
  asset change (for example a new hunter model) was an exact cache miss and
  triggered a giant cache re-save that evicted older caches. Keys now hash
  only `unity/Packages/**` and `unity/ProjectSettings/**` plus the Unity
  version, with the same restore-keys prefix fallback. Unity reimports
  changed assets incrementally on top of the warm Library. Tradeoff: the
  cached Library no longer refreshes on asset-only changes, so each run
  reimports the asset delta since the cache snapshot; that is far cheaper
  than a cold import plus a multi-gigabyte cache save.
- **Gradle cache key fixed.** It included `github.run_id`, an exact miss and
  a fresh cache save on every run. The key is now stable (Unity version plus
  Packages hash) and the cache saves only on a miss, like the Library cache,
  so Gradle runs incrementally.
- **Free-disk-space step kept.** It costs about a minute, but the Unity
  Android image plus Library plus build output is exactly the disk-full
  scenario on standard runners. Saving a minute is not worth a broken build.

Already correct, no change needed: IL2CPP with ARM64 only (set in
ProjectSetup.cs, no committed ProjectSettings.asset), so there is no
multi-architecture IL2CPP doubling, and the build script itself is lean. The
APK step's cost is IL2CPP compile plus Gradle plus Library import.

## Expected savings

PR checks drop the slowest job entirely, roughly halving PR wait. Main-branch
APK builds keep a warm Library and incremental Gradle instead of cold
imports and cache churn. Exact numbers come from the first runs after merge.

## Tradeoffs documented, not applied

- **Mono test builds.** A Mono-backend APK builds dramatically faster than
  IL2CPP and is fine for on-device iteration, but Google Play requires
  IL2CPP ARM64 for release. Adopting it means a separate build path and
  signing care; it is Subarna's call if iteration speed still hurts.
- **IL2CPP faster code generation and managed stripping changes.** Unity
  defaults are in use. "Faster (smaller) builds" code generation and
  stripping levels affect the shipping config and runtime behavior, so they
  need a deliberate decision and on-device testing, not a CI tweak.
- **Larger or self-hosted runner** with the Unity image pre-pulled. Real
  speedup, real cost or maintenance. Revisit if the cache fixes are not
  enough.
