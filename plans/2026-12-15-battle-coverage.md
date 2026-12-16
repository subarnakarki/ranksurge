# Battle coverage: every character, every clip, before a build exists

**Status:** in this PR — **not merged**. Per the owner's direction
(2026-12-15 23:08 ET), nothing merges to main until everything looks
correct; this tooling is the validation engine for the fix-all pass and is
carried into branch `zara/qa-fix-all` by the coordinator.
**Owner ask (2026-12-15, device testing the 5885afc APK):** "Pretty much every
character is deformed in some way in battles. How can I test them before
building the sdk?" He should not have to install an APK to find a broken clip.
**Hard requirement (2026-12-15 23:08 ET):** all models and weapons must be
validated for **each stance** — every clip: idles, locomotion, Attack,
DoubleCombo, TripleCombo, Skill_01, Skill_02, HitReaction, Victory, Dead,
jumps — with weapons equipped across stances.

## The gap

Everything visual we check before a build samples a character standing still:

- The **roster sheet** renders every model in its idle only.
- **ModelQaShots** renders idle + the Basic attack at its impact frame.
- The **edit-mode QA gate** (plans/2026-12-15-model-qa-gate.md) measures the
  stored pose, the standing idle at three fractions, and the Attack at 55%.

Battle plays *every* clip at battle camera and scale, and the deformations
that shipped this week live exactly in the frames nobody samples:

- **Tavita** (PR #151): Meshy's auto-rigger split her in-mesh club's verts
  between hand and thigh; Idle was clean, but Idle2, DoubleCombo and Attack
  tore a sail of stretched geometry from hand to hip (worst deviation 0.499).
- **Wraith** (PR #150): gate numbers passed at the sampled frames (drift
  −0.017, span 1.045), while per-clip measurement found Attack at 1.41× bind
  height, Idle2 at 1.51×, DoubleCombo at 1.40× — an unrecognizable smear at
  the impact frame.
- **Wolves** (PR #141): correct quadrupeds at rest; any playing clip folded
  them into a blob, because Meshy rigged them on its humanoid template.

## What this PR builds

A new capture test, `CaptureTests.BattleCoverage`, in the capture workflow as
its own matrix part (`battle-coverage`), publishing to
`capture/battle-coverage/` on the captures branch. For **every** hunter rig
model (42: 36 hunters + Kai's six ranks) and **every** monster (14) it
produces two things:

### 1. A per-character battle sheet (`<model>.jpg`)

The character is built through the game's own views (`Hunter3D` /
`MonsterModel3D`) at battle height (allies 3.9, monsters 3.3, bosses 5.3),
with its weapon, and shot with the ModelQaShots camera (front, a little from
the side, framed on the battle height). The view's Animator and `HunterIdle`
are disabled and each clip is posed directly
(`AnimationClip.SampleAnimation`, the gate's technique) at six frames:

- columns: fractions **0, 0.2, 0.4, impact, 0.8, 1.0** of the clip — for a
  clip no skill slot uses, the fourth column is the 55% stance-audit sample
  instead of an impact frame;
- rows: the model's **full clip inventory**, enumerated from the FBX (the
  AnimatorController only carries the slotted clips; Skill_01/Skill_02, the
  jumps and the spare idles exist only in the pack), in a fixed canonical
  order (idles, locomotion, Attack, DoubleCombo, TripleCombo, skills, hit,
  victory, death, jumps, then the rest alphabetically).

Cells are 300×460. `battle-coverage.txt` indexes every sheet: for each model,
each row's clip and each column's frame number (frame = fraction × the clip's
frame count, impact columns marked), so any cell maps back to clip + frame
without guessing.

### 2. A per-clip deformation scan (`deformation-scan.txt`)

The wraith technique, generalized. On a raw prefab instance (the gate's
measurement setup: stored pose = bind), every clip is sampled every 10 frames
(at the clip's own frame rate; at most 20 samples per clip) and the skinned
meshes are baked per sample. Per (model, clip) the report records, all
normalized by bind height:

- **span ratio** — full height span (max−min baked Y) over bind height, worst
  low and high across the clip;
- **drift** — lowest baked point relative to the bind's lowest point (the
  ground the game grounds by), worst low (sinks through the floor) and high
  (floats);
- **horizontal ratio** — the larger of the X/Z baked extents over bind
  height, worst high (a mostly-horizontal tear, the Tavita class, barely
  moves the height span, so it gets its own number).

The report carries the full per-(model, clip) table plus a flagged section.

### Stance coverage — nothing silently skipped

Sampling "the full inventory" is only honest if the inventory itself is
complete, so the scan report also carries a **STANCE COVERAGE** section:
for every model, which of the canonical battle stances are *absent from the
pack* (Idle, CombatIdle, Walking, Running, Attack, DoubleCombo,
TripleCombo, Skill1, Skill2 — the packs' take names for the rig's
Skill_01/Skill_02 slots — HitReaction, Victory, Dead, and a jump, satisfied
by BasicJump or RegularJump). An absent stance has no frames to sample; it
is named in the report and in the sheet index instead of passing silently.
Spare idles (Idle1–Idle3) and signature extras (Skill3, SpellCast, named
ultimates) are sampled whenever present but are not required. The empty
BindPose stack left by the stored-pose normalization is not a stance and is
excluded from the inventory.

A local audit of the shipped FBXs (take names read straight from the
files, cross-checked against run 1's sheet row counts) shows why this
section exists — most packs carry the standard 15, but:

- **mags (11 clips)** has no CombatIdle, DoubleCombo, TripleCombo or
  Skill2 at all;
- **wren (12 clips)** has no CombatIdle;
- **amara, calla, coralie and lio (18 clips each)** carry Skill3 /
  SpellCast / WeaponCombo extras but **no jump clip** in either name.

Weapons across stances: every sheet is built through `Hunter3D` /
`MonsterModel3D` with the character's weapon equipped — since the
`WeaponPropSetup` prebuild fix (below), the sculpted prop — and the prop is
parented to the hand, so it is present and posed in **every stance row** of
every sheet. The numeric scan measures the model's own skinned geometry,
which includes in-mesh weapons (Tavita's club class); standalone props are
covered per-stance visually in the sheets and numerically by the gate's
prop-size / reach checks.

### Flag rule — derived, not invented

Two layers, both computed from measurements that already exist or that this
run itself produces:

1. **Absolute backstops**, from the gate's calibrated in-engine quantities:
   span ratio above **1.25** or below **0.50** (the gate's monster span band
   edge is 1.25; its hunter Attack-dip floor is 0.55 at the 55% sample and
   the shared-Attack healthy cluster is 0.61–0.87; the wraith broke at
   1.35–1.51× and the wolf collapsed to ~0.5×), drift below **−0.10** of
   height (the gate's monster ground band; the roster's idle settle clusters
   within −0.0275…+0.0196 and the worst legitimate hem reached −0.0428), or
   horizontal ratio above **1.30**. Dead clips are exempt from the span-low
   backstop only: lying down is the correct pose, so a Dead span of ~0.2 is
   not a defect. Drift and span-high still apply to Dead.
2. **Clip-relative outliers**: the same clip exists across most of the
   roster (one shared Meshy library), so each clip name has its own
   distribution. A (model, clip) is flagged when one of its extremes sits
   more than **3× the clip's interquartile range** from the clip's roster
   median for that extreme (floors of 0.10 span / 0.05 drift / 0.15
   horizontal, so near-identical clips don't flag noise). This is the layer
   that catches a tear one model has in a clip where every other model is
   clean, even when the tear stays inside the absolute backstops.

The scan's numbers land in the capture output as a **report, not a gate
assertion**, deliberately: this run establishes the per-clip in-engine
distribution baseline, and a capture part that goes red on content findings
would stop publishing the very sheets that are the evidence (the workflow
publishes on `always()` but a red part trains everyone to ignore it). Flags
are follow-up work for model PRs; once the bands prove stable across runs, a
later PR can promote them into `ModelQaTests`. The test asserts only
infrastructure: every model produced a sheet and a scan row.

**Known blind spot, stated plainly:** the numeric scan reads baked extents;
a tear that stays inside the bind silhouette (a limb twisting in place, a
weapon dissolving) moves no extent and flags nothing. The sheets are the
catch for those — which is why this PR ships both, and why AGENTS.md's
screenshot rule still stands.

## Workflow changes

- `.github/workflows/capture.yml`: new matrix part `battle-coverage`
  (filter `Ranksurge.Tests.CaptureTests.BattleCoverage`), and the publish
  step learns the folder — both the "nothing to publish" guard and an
  explicit copy block for `battle-coverage/*.jpg` + `*.txt`. The publish
  step enumerates folders by name; the model-qa part's index file is the
  cautionary tale (its sheets publish, its `model-qa.txt` does not — this
  part's index and scan report are `.txt`, so the copy must name them).

## Cost

56 models × ~13–16 clips × 6 sheet renders ≈ 4,700 cell renders at 300×460,
plus ~9k scan bakes. Expected to land in the same envelope as the other
parts (~20–35 min wall including the ~11–12 min fixed overhead); the PR
reports the part's actual runtime and frame counts from its own run.

## Run 1 findings and the revision they forced (PR #157, run 49704969186)

The first version of this test **hit its own 30-minute timeout**: 20 of 56
sheets written (amara … kai-s), ~91 s per model for scan + sheet, and the
scan report — written last in that version — never existed. `BakeMesh`
dominates the scan and software-GL renders dominate the sheets; the original
sampling (~18k bakes) was sized for a faster runner than CI's. Revisions:

- The scan now runs **first, for every model, and its report is written
  before any sheet renders** — the flagged list can no longer be held hostage
  by the sheet phase. The sheet index is likewise rewritten after every
  model, so a timeout leaves an index matching the sheets on disk.
- Scan sampling halved (every 10 frames, max 20 samples/clip): the
  deformations on record persist across wide frame ranges (the wraith's
  smear held for most of its Attack), and the sheets carry the fine visual
  check at six frames per clip.
- Per-model timing is logged for both phases, and the test timeout is
  60 minutes (the job timeout is 90).

Run 1 also surfaced a **pre-existing failure in the model-qa part**, root
cause unrelated to this PR: the repo carries *no* generated prefabs at all
(`git ls-files | grep -c prefab` = 0) — hunter/monster prefabs are generated
in CI by `CaptureSetup`, but `WeaponPropSetup` was never in its list, so
ModelQaShots' weapon-prop section asserts on prefabs that don't exist in CI
("weapon prop prefab not generated: kai-blade-e") and **every CI capture has
been showing Hunter3D's procedural fallback weapons instead of the sculpted
props** (AGENTS.md rule 6: the weapon must be visible in the captures).
`CaptureSetup` now runs `WeaponPropSetup.Apply` alongside the other two,
which fixes the model-qa section and puts the real props in every capture,
this part's sheets included.

## Outcome — run 2 (PR #157, run 49712038585, job 51m16s, test PASSED)

The battle-coverage part completed green: **test 40m39s** (scan phase ~25 s
for all 56 models; sheets ~40 min — the renders are the entire cost, ~43 s
per sheet on the software-GL runner), job 51m16s wall including ~10.5 min
of checkout/prebuild/publish overhead. All **56 sheets** published plus
`battle-coverage.txt` and `deformation-scan.txt` (captures branch,
`pr-157/111-battle-coverage/battle-coverage/`). The model-qa part went
green on the same run — the WeaponPropSetup prebuild fix works.

**Scan totals:** 56/56 models, 870 (model, clip) rows, 8,103 samples,
**300 flagged pairs**. Distribution of per-clip extremes: span-max median
1.144 / p95 1.424 / worst 1.664; span-min worst 0.203 (a Dead pose);
drift-min worst −0.333; drift-max worst +1.098; horiz-max median 0.914 /
p95 1.468 / worst 2.251.

**Calibration finding (the honest headline):** the layer-1 backstops,
carried from the gate's narrower sampling, sit *inside* this roster's
healthy full-clip distribution — span-max p95 (1.424) exceeds the 1.25
backstop and horiz p95 (1.468) exceeds 1.30, so 203 span-high and 80
horiz-high hits are mostly weapon arcs, raised arms, jumps and Kai's chain,
not deformations. The backstops must be recalibrated from this measured
distribution before they can gate anything (span-max healthy tail ≈1.45;
the >1.55 tail — golem DoubleCombo 1.664, goblin DoubleCombo 1.634, Kai
DoubleCombo ~1.60 at three ranks — is the eyeball list). The horiz ratio
also needs a quadruped frame: wolf and boss-wolf flag all 15 clips on
horiz ≈2.17–2.25, which is simply a quadruped's length÷height *at bind*
(2.17 in Idle) — their span (≤1.08) and drift (≥−0.14) are clean, i.e. the
authored wolf clips hold; the metric's denominator is wrong for
four-legged models, not the wolves.

**High-signal findings for the fix-all pass** (numbers in
`deformation-scan.txt`):

- **Dead clips sink below the floor**: drake −0.333, odette −0.328,
  boss-drake −0.264, kai-a −0.223, goblin −0.205, silas −0.204 of height.
  The drake's Dead sheet row shows the companion defect: it never falls —
  it stands through all six frames.
- **kai-c ChargedGroundSlam** sinks −0.196; **doha ShieldPushLeft** −0.154.
- **mags BasicJump** rises +1.098 of height — 2.3× the roster's jump
  cluster (+0.38…+0.47).
- **boss-orc** compresses far beyond peers in the same clips (Idle2
  span-min 0.697, Skill2 0.683, TripleCombo 0.726, HitReaction 0.930 —
  clip-relative deviations 0.16–0.37).
- **doha** reads span ≥1.17 at *minimum* in Idle2/Victory/WeaponCombo —
  his bind (stored pose) sits ~15% below his animated poses, the
  stored-pose class of PR #153; his pack was never normalized.
- **odette** drift-low outliers in 5+ clips fit her known feather-fringe
  floor-reference artifact (PR #143) — sheets are the judge.
- **wraith** Attack/Idle2/DoubleCombo no longer flag (PR #150's fix
  holds); its authored glide floats in Running (drift +0.130, span-min
  0.862 vs peer median 1.091).
- **tavita** has exactly one flag — DoubleCombo span 1.253 against the
  1.25 line, horiz 0.908, no tear signature: PR #151's fix holds under
  full-clip sampling.

**Stance gaps** (confirmed in-engine by the sheet index): mags 11 clips —
no CombatIdle, DoubleCombo, TripleCombo, Skill2; wren 12 clips — no
CombatIdle; amara, calla, coralie, lio — no jump clip under either name.
The STANCE COVERAGE report section that names these automatically was
added after run 2 (same commit as this outcome); run 3 validates it.

**Prop material defect (new, found by these captures):** with the props
finally generated in CI, every sculpted prop renders **flat magenta** in
the in-engine captures — Kai's kai-blade-s and chain links, Kofi's spear
in both this part's sheets and ModelQaShots' portrait-framed shots —
while the portrait art shows the intended textured weapons. Leading
hypothesis for the fix-all pass: `WeaponPropSetup.BuildMaterial`'s
`Shader.Find("Universal Render Pipeline/Lit")` returns null in the
batch-mode prebuild on a cold Library, so props keep null materials
(the engine's error magenta); it works on a warm dev machine, which is
why it shipped unseen. This is plausibly the same pipeline behind the
owner's "Kai's battle dagger is not gold" device report.
