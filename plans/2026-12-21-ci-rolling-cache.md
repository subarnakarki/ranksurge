# CI rolling cache — 2026-12-21

## Problem: the Library and Gradle caches are frozen snapshots

The `editmode` and `android` jobs in `.github/workflows/unity.yml` restore the
Unity `Library` (and, in the android job, the Gradle home) with
`actions/cache/restore` using a key hashed only from `unity/Packages/**` and
`unity/ProjectSettings/**`, and the matching `actions/cache/save` steps are
gated on `steps.<id>.outputs.cache-hit != 'true'`.

That combination freezes the cache:

- When only code or art changes, the restore is an exact hit on the same key,
  so every run starts from the *same* Library snapshot — the one saved the
  last time Packages or ProjectSettings changed.
- Because the restore was an exact hit, the save step is skipped, so the
  Library the run actually produced (with this run's imports and IL2CPP/Bee
  incremental state) is thrown away.

IL2CPP and Bee are incremental build systems: their speedup comes from
starting where the last build stopped. With a frozen snapshot, that state
never accumulates between builds, so code/art-only changes pay close to the
full import + IL2CPP cost every run. The Gradle cache has the same pattern
and the same problem.

## Change: rolling cache keys

Convert the Library and Gradle caches to a rolling scheme:

- **Restore** uses a primary key that is unique per run: the existing key
  plus `-${{ github.run_id }}-${{ github.run_attempt }}`. `restore-keys`
  falls back first to the hashed prefix (the most recently created entry
  with the same Packages/ProjectSettings, among the scopes visible to the
  run — its own branch first, then the base/default branch), then to the
  bare versioned prefix
  (`Library-test-<version>-`, `Library-Android-<version>-`,
  `gradle-unity-<version>-`), so a restore always picks up the newest prior
  entry even after a Packages/ProjectSettings change.
- **Save** always runs (no `cache-hit` gate) and saves under the restore
  step's `cache-primary-key` output — the new unique key. Each run therefore
  leaves behind a fresh entry built from the previous run's state plus its
  own work, and the next run restores that one. The one exception is a
  *cancelled* run (`if: always() && !cancelled()`): with
  `cancel-in-progress` concurrency, a run killed mid-import or mid-IL2CPP
  must not publish a half-built Library as the chain head every later run
  restores from. Failed runs still save — Bee/IL2CPP state from a failed
  build is valid incremental state.

Applied to:

- `editmode` job: Library cache (restore + chown + save).
- `android` job: Library cache and Gradle cache (restore + saves).
- `store` job: its two restore steps get the same keys/restore-keys so it
  restores the android job's rolling saves. The store job still never saves
  (it runs rarely, on manual dispatch only; its Library state should not
  become the chain head).

Nothing else changes: no job structure, image, or build changes. The NuGet
cache in the `code` job is small and content-addressed by its lock files, so
it is left alone.

One consequence to know: with a unique primary key, `cache-hit` is always
`'false'` (it only reports an *exact* primary-key match, and a fallback
restore-keys match does not set it). Nothing may gate on `cache-hit`
anymore — that is why the save conditions are removed rather than inverted.

## Trade-off

Every run now creates a new cache entry instead of reusing one. GitHub's
cache storage is capped at 10 GB per repository: past that, GitHub evicts
least-recently-used entries, and entries not accessed for 7 days are evicted
automatically. The Library entries are the large ones (one per prefix chain),
so the quota will hold only the most recent handful of entries per chain —
which is exactly the set the rolling scheme reads. The frozen-snapshot scheme
used less storage but bought nothing with it. This is acceptable.

Cache scoping rules are unchanged, but one effect is new and accepted: the
`editmode` job runs on pull requests, and previously a PR run almost never
saved (only on a hash-change miss). Now every PR push saves a full Library
entry scoped to that PR branch. `main` can never restore those entries (a
run restores only its own branch scope, the base branch, and the default
branch), so they are dead weight against the repo-wide 10 GB quota and add
LRU eviction pressure next to the `main` chain heads. Accepted because a PR
chain speeds up repeat pushes to the same PR, and eviction is by last
access, so actively used `main` heads are relatively safe. If the volume
ever matters, gating the editmode save on
`github.event_name != 'pull_request'` is a one-line follow-up. The
`Library-Android` and Gradle chains are unaffected — the android job does
not run on PRs.

## Honest status

The saving is **unproven** until measured. The first `main` run after this
merges restores the old frozen entry (via the restore-keys fallback) and
saves the first rolling entry, so it should look like today's runs. The
benefit, if any, shows from the **second** consecutive `main` run onward,
when a run restores a Library that already contains the previous run's
IL2CPP/Bee state. Measure by comparing the `unity-builder` /
`unity-test-runner` step durations across two consecutive main runs with
code/art-only changes, against the ~21 min IL2CPP step measured on
2026-12-15 (see `plans/2026-12-15-ci-speedup.md`).
