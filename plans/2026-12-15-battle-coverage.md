# Battle coverage: every character, every clip, before a build exists

**Status:** in this PR.
**Owner ask (2026-12-15, device testing the 5885afc APK):** "Pretty much every
character is deformed in some way in battles. How can I test them before
building the sdk?" He should not have to install an APK to find a broken clip.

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

## Outcome

_Filled in from this PR's capture run: the flagged list, the distribution
summary, and the part's measured runtime._
