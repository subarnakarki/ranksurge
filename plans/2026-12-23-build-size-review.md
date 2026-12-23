# Build size review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Get the Android download safely under Google Play's 500 MB base-module limit, then as small as it can go
without visible loss, with 200 MB (the point where Play warns players on mobile data) as the long-term target.

**How to read the numbers.** Every figure is marked. MB is 1,000,000 bytes, except where the Build Report is quoted (MiB).

- **[Measured]** read from the CI log, or from the contents of the APK that CI published.
- **[Simulated]** the repo's own source images encoded to the proposed format with mipmaps, then compressed like an APK.
  The same method reproduces today's 2048 base maps to within 0.5% (201.5 MB simulated, 201.6 MB measured).
- **[Estimate]** arithmetic from measured averages. Not tested.

## In short

1. **The APK is 547.5 MB**, four times the 135 MB in the [release readiness plan](2026-12-12-release-readiness.md).
2. **It probably cannot ship as the store build is set up.** The bundle puts the whole game in the base module, and Play's
   limit for that is 500 MB. No store bundle was found among the repo's artifacts, so this has not been seen to fail yet.
3. **Textures are 78% of the APK.** The full-body portraits ship with no compression at all: fixing that alone saves
   about 66 MB with almost no visible change.
4. **The import changes in PRs 1 to 4 bring it to about 340 MB** (308 MB with the smaller hunter textures).
5. **Under 200 MB needs content downloaded after install.** Import settings alone do not get there.

## Current size

| What | Size | Source |
|---|---|---|
| APK, version code 531, commit `403402f` | 547,485,691 bytes | [Measured] `unity-latest` release and [run 51346049835](https://github.com/subarnakarki/ranksurge/actions/runs/51346049835) |
| APK artifact from `main`, same day | 545,966,424 bytes (zipped) | [Measured] run 51242175441 |
| Assets before APK compression | 769.9 MiB | [Measured] Build Report in the same CI log |
| Store bundle (AAB) | unknown | No `ranksurge-play-bundle` artifact found |

The measured build came from a branch that differs from `main` in three game scripts and one test, and no game assets.
"Complete build size 1.9 GB" in the log is Unity's own total and is not the download.

**Growth** (APK artifacts): 44 MB on 12-11, 134 MB on 12-12, 186 MB on 12-13, 315 MB on 12-14, 445 MB on 12-15, 547 MB now.

**Google Play limits** ([Play Console help](https://support.google.com/googleplay/android-developer/answer/9859372), read
2026-12-23): base module 500 MB; one asset pack 1.5 GB; all modules plus install-time packs 4 GB; on-demand and
fast-follow packs 30 GB; apps still published as APKs 100 MB. Above 200 MB, players on mobile data see a warning they can
dismiss. The "about 200 MB" base limit in the readiness plan is out of date. Play counts the compressed download it
builds from the AAB, so 547 MB is our best stand-in, not Play's own number.

## Breakdown

[Measured] from the APK, compressed size:

| Part | In the APK | Notes |
|---|---|---|
| Model base maps | 217.8 MB | 102 at 2048 (hunters 104.1, monsters 56.6, weapons 40.9) and 32 weapon maps at 1024 (16.3) |
| Portrait cut-ins and loading banner | 111.4 MB | 63 cut-ins and the banner, all uncompressed RGB24 |
| Meshes and animation | about 81 MB | Meshes 54.6, clips 26.2; 3.45 million triangles in total |
| Metallic and normal maps | 37.0 MB | 62 of each at 1024 (21.7 and 15.3) |
| Backdrops and maps | 36.1 MB | 36 paintings, ASTC 6x6 |
| Native code (`lib/`) | 25.0 MB | `libil2cpp.so` 15.3, `libunity.so` 9.0; ARM64 only |
| Monster and boss 2D art | 5.8 MB | 21 of the 27 creature paintings are uncompressed RGBA32 |
| Lantern Plaza textures | 5.7 MB | ASTC 6x6 |
| Everything else | about 28 MB | Icons, plaza mesh data, engine shaders, `classes.dex` 2.4; voices 1.2 |

**Why the settings look like this.** The repo has no texture or model `.meta` files. Import settings come only from
`ArtImporter`, `HunterModelImporter`, `MonsterModelImporter` and `WeaponPropImporter` in `Scripts/Editor/`. The skill's
project checker reads `.meta` files, so its "0 warnings" here means nothing.

- Hunters, monsters, weapons and portraits have **no Android override**, and come out as ETC2, not ASTC.
- ETC2 needs sides divisible by 4. Cut-ins are 717, 721, 761 or 765 wide, so Unity leaves them raw. The banner is 1184x2096;
  the 2048 cap shrinks it to 1157x2048, which breaks it the same way.

## Findings, by saving

| # | Change | Now | After | Saves | Visual risk | Effort |
|---|---|---|---|---|---|---|
| 1 | Hunter base maps: **A** ASTC 8x8 at 2048, or **B** ASTC 6x6 at 1024 | 104.1 | A 63.9, B 31.4 | **A 40, B 73 MB** [Simulated] | A low to medium, B medium | S |
| 2 | Cut-ins and banner to ASTC 4x4 | 111.4 | 45.1 | **66 MB** [Simulated] | Very low | S |
| 3 | Monster base maps to 1024, ASTC 6x6 | 56.6 | 16.4 | **40 MB** [Simulated] | Medium | S |
| 4 | 2048 weapon base maps to 1024, ASTC 6x6 | 40.9 | 11.1 | **30 MB** [Simulated] | Low to medium | S |
| 5 | Metallic and normal maps to 512 | 37.0 | about 10 | **27 MB** [Estimate] | Low to medium | S |
| 6 | Lighter meshes: 18 weapons, 8 hunters | | | **about 12 MB** [Estimate] | Medium | M |
| 7 | Drop the unused Running and Walking clips | 4.4 | 0 | **about 4 MB** [Estimate] | None in game today | S |
| 8 | Monster and boss 2D art to ASTC 4x4 | 5.8 | 2.4 | **3 MB** [Simulated] | Very low | S |
| 9 | Code stripping and Java minify | 27.4 | ? | A few MB, not estimated | None visual; crash risk | M |
| 10 | Play Asset Delivery | | | Changes the limit, not the total | None if done well | S, then L |

### 1. Hunter base maps

- **Evidence:** 55 maps, each 2048x2048 ETC2 with mipmaps, averaging 1.9 MB in the APK [Measured]. `HunterModelImporter`
  sets `maxTextureSize = 2048` and `CompressedHQ`.
- **Proposed:** start with **A**. Hunters are seen close up, and A keeps every pixel of detail. Try **B** on three hunters
  in the same PR and let the owner compare; if it passes on a phone, take B.
- **Quality:** against the source, A scores 38 dB. B scores 32.5 dB after scaling back up, so faces and fine trim will soften first.
- **Trap:** changing only the block format does not help. ASTC 6x6 at 2048 simulates at 120.5 MB, **larger** than today's
  104.1, because ETC2 squeezes better inside an APK. The size cut must come from 8x8 blocks or from 1024.

### 2. Portrait cut-ins and the loading banner

- **Evidence:** the 63 cut-ins and `loading-banner.png` are RGB24 in the APK [Measured]. The banner is the largest single
  asset, 5.7 MB compressed.
- **Proposed:** an explicit Android ASTC 4x4 override in `ArtImporter` for `*-cutin` and `loading-banner`. ASTC takes any size,
  and the backdrops already ship as ASTC, so this adds no new device requirement.
- **Why 4x4 and not the backdrops' 6x6:** `Art.BuildRound` crops a small face area from the cut-in and enlarges it to 512 for
  the round card. 6x6 would save 25 MB more, but its marks would show on faces first (38 dB against 45 dB).
- **Also helps memory:** a 717x956 portrait drops from about 2.1 MB to 0.7 MB when loaded.

### 3 and 4. Monster and weapon base maps

- **Evidence:** 28 monster maps and 19 weapon maps are 2048; the other 32 weapon maps are already 1024 and accepted.
- **Proposed:** cap both at 1024 with an ASTC 6x6 override. Bosses are the ones to look at hardest; keep any that fails at
  2048 with 8x8, which still saves about 40% on that map.
- **Middle option:** 2048 with 8x8 on all of them saves 23 MB on monsters and 17 MB on weapons.

### 5. Metallic and normal maps

- **Evidence:** 62 pairs at 1024. For 24 hunters both maps are one flat colour (for example Anselm, Aya, Bao), so they
  add no detail. They cost almost nothing to download, but about 2 MB of graphics memory per hunter on screen.
- **Proposed:** cap at 512; import the 24 flat pairs at 32. Do not remove them: that switches off `_UseMaps` in the hunter shader
  and could change the look.
- **How estimated:** encoding to ETC2 at 512 gives 26 to 28% of the 1024 size, applied to the measured 37.0 MB.

### 6. Lighter meshes

- **Evidence:** 18 weapon props have 20,000 to 31,500 triangles, against a median of 6,000 for all 51. They are 10.4 MB of the
  13.3 MB of weapon meshes. Eight hunters (Wren, Juno, Calla, Eira, Mags, Coralie, Amara, Mirelle) have 55,000 to 67,000,
  against a median near 30,000.
- **Proposed:** weapons to about 6,000 (saves about 8 MB), then hunters to 30,000 (about 4 MB).
- **How estimated:** measured compressed bytes per triangle times triangles removed.
- **Risk:** hunters need weights and seams kept, and earlier decimation opened gaps
  ([2026-12-19 plan](2026-12-19-meshy-models-new-art.md)). Do weapons first; hunters are optional. Rule 7 needs prop size checked in numbers.

### 7. Unused run and walk clips

- **Evidence:** `PlayRun()` and `PlayWalk()` have no callers, but every controller has both states, so 166 clips ship.
- **Needs an owner decision:** `ModelQaTests` requires both states, and AGENTS.md rule 5 forbids weakening a test to pass.
  Do this only if the owner agrees walking and running are not planned. The clips stay in the FBX files either way.

### 9. Code size

- **Evidence:** nothing in the repo sets a stripping level, and Unity's default for IL2CPP is
  [Minimal](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/managed-code-stripping/configure). Minify is not set either.
- **Proposed:** wait until cloud save, payments and analytics are in, then try Low with a `link.xml` and a full device pass.
  Those packages use reflection, which stripping can break only in the player.

### 10. Play Asset Delivery

- **Now, effort S:** `BuildScript.cs` sets `splitApplicationBinary = false` for the bundle. Setting it to `true` moves game
  data into an install-time pack, so the 4 GB limit applies in place of 500 MB. It is a safety net, not a saving: players download the same amount.
- **Later, effort L:** to get under 200 MB, move later-district monsters, backdrops and less common hunters into
  fast-follow or on-demand packs ([Android guide](https://developer.android.com/guide/playcore/asset-delivery)). The game loads
  everything with `Resources.Load`, which cannot read those packs, so this needs AssetBundles or Addressables and a download screen.
  It deserves its own plan.

## Where that lands

| After | APK, about |
|---|---|
| Today | 547 MB |
| Findings 2 and 8 (portraits and 2D art) | 478 MB |
| Findings 3 and 4 (monsters and weapons) | 408 MB |
| Finding 1 | 367 MB with A, 335 MB with B |
| Finding 5 | 340 MB with A, 308 MB with B |
| Findings 6 and 7 | 324 MB with A, 292 MB with B |

## Leave alone

- **ARM64 only and IL2CPP:** already right.
- **Voices:** 72 clips, 1.2 MB, already Vorbis.
- **Shaders:** 1.6 MiB in the Build Report. Not worth the risk of missing variants.
- **Backdrops, maps and plaza:** the owner's art plans chose ASTC 6x6. 8x8 might save about 16 MB [Estimate] but these fill the screen.
- **Duplicate files:** four `nav-` icons match `line-` icons, and the flat maps repeat. The download saving is under 0.1 MB.
- **Mesh compression:** already Medium on every model.
- **Unreferenced models:** none found. All 51 weapon FBX files and all 55 hunter folders are in the build. Icons load by
  built-up names, so a text search cannot prove one unused; all 376 are only a few MB.

## How to verify

1. **Bump the importer version.** CI reuses its imported Library, so a settings change can be skipped silently. Raise
   `GetVersion()` in `ArtImporter`, `HunterModelImporter` and `MonsterModelImporter`, and add one to `WeaponPropImporter`, which has none.
2. **Compare the Build Report** in the Android job log before and after, with
   `.agents/skills/unity-build-size/scripts/build_report.py`, and the `.apk` size in bytes. The touched group must drop by about the amount above.
   The Android job runs only on `main` or by hand, so start it by hand on the branch before merging.
3. **Screenshots before merge (AGENTS.md).** Findings 1 to 6 and 8 change textures or models, so each PR needs in-engine
   screenshots of every changed model: idle and attack, front view, battle scale, beside its portrait. CI captures run
   on a Linux renderer, so confirm they use the Android texture formats; if not, they show the size cut but not ASTC marks.
4. **Owner's phone is the final gate:** round cards, ultimate cut-ins, loading screen, hunter page, a boss fight.
5. **Store bundle:** run a "store" build and measure it with `bundletool get-size total`. That is the number Play limits.
6. **Known red:** Unity edit-mode tests already fail in the measured run (for example `HuntersStandOnTheGround` and
   `AttacksDipLikeTheSharedClip`). Fix or explain those first, or a new failure from this work will be hidden.

## Suggested PRs

1. **Portraits and 2D art** (2, 8). Biggest saving for the least risk.
2. **Monsters and weapons** (3, 4).
3. **Hunters** (1), with A on all and B on three hunters for the owner to compare.
4. **Metallic and normal maps** (5).
5. **Store bundle safety net and a size check:** `splitApplicationBinary = true`, a measured AAB, and a CI warning when the APK
   passes an agreed size. Can go first if a store upload is close.
6. **Weapon meshes** (6), then hunters only if still wanted.
7. **Separate plans:** on-demand content (10) and code stripping (9).

## Decisions for the owner

- **Hunter textures: A or B?** Recommended: ship A, then decide B from phone screenshots. B saves 33 MB more.
- **Is running and walking planned?** If not, finding 7 can go ahead with its test change.
- **Is 300 to 340 MB acceptable for launch?** It fits Play's limit but shows the mobile data warning. If not, plan on-demand content now.
