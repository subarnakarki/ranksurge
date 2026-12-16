# QA fix-all — Idle2 closure, roster-wide (section: idle2)

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-idle2` (from `zara/qa-fix-all`) ·
**Scope:** every hunter rig whose idle rotation still contained `Idle2` after
the idle section (`plans/2026-12-15-qa-fix-all-idle.md`, branch
`zara/qa-fix-idle`) fixed juno, nadia, rin, tavita, mina, ines, anselm.
Excluded here, per the coordinator: those 7 (idle section owns them) and
bao/dex (cloth section owns them). **Not merged** — lands on the integrated
branch only; the integrated capture is the confirmation gate.
**Meshy credits spent:** 0. **Merges to main:** none.

## Method

Same as the idle section: Blender 4.2.3 on each shipped FBX, evaluated bounds
sampled at fractions 0 / 0.25 / 0.5 / 0.75 / 1.0 of each take. A keeper take
is standing (height ≈ the model's Idle1 standing height; CombatIdle runs
0.86–0.93× standing roster-wide, the accepted combat-stance pattern of
rin/tavita/juno) and grounded (no positive root lift — ines's defect was
minz +0.042..+0.052 at every frame; negative minz down to ≈ −0.09 is the
bound-box skirt/weapon-tip artifact seen on accepted takes, not lift).
Take frame counts are the shared library's everywhere: Idle 121f, Idle1 57f,
Idle2 129f, Idle3 300f, CombatIdle 51f at 30 fps.

Helper decision (per the task rule): `Api()` users do **not** all share one
verified keeper set — ines (idle section) keeps only base Idle, and bao is
unmeasured here (cloth section) — so `Api()` and `ApiStanding()` are left
untouched and the in-scope models move to a new helper `ApiNoIdle2()`
{Idle1, CombatIdle} or explicit Rig entries. `ApiStanding()` still serves
anselm/mina/nadia for the idle section; haru/sera/silas get explicit
{Idle1} entries (their CombatIdle stays out — the ApiStanding leg-visibility
precedent for long coats).

## Per model — hunters (measured h range / minz range, metres)

Standing reference = Idle1 height. Rotation shown as before → after.

### Explicit rotations

- **amara** — Idle 1.818–1.853 / −0.010..0.000; Idle1 1.888–1.894 /
  −0.002..0.000; Idle3 1.893–1.903 / −0.027; CombatIdle 1.678–1.747 /
  −0.048..−0.046. Idle2 peaked 2.128 (arch). → {Idle1, Idle3, CombatIdle}.
  Normalized.
- **calla** — Idle 1.844–1.879 / −0.016..−0.009; Idle1 1.930–1.945 /
  −0.038..−0.023; Idle3 1.907–1.924 / −0.034..−0.028; CombatIdle
  1.736–1.795 / −0.047..−0.046. → {Idle1, Idle3, CombatIdle}. Normalized.
- **eira** — Idle 1.785–1.818 / −0.005..+0.002; Idle1 1.878–1.892 /
  −0.007..−0.005; Idle3 1.892–1.903 / −0.037..−0.033; CombatIdle
  1.650–1.719 / −0.041..−0.039. → {Idle1, Idle3, CombatIdle}. Normalized.
- **aya** — Idle 1.774–1.808 / −0.001..+0.003; Idle1 1.868–1.881 /
  −0.006..−0.004; Idle3 1.878–1.888 / −0.034..−0.030; CombatIdle
  1.628–1.697 / −0.031..−0.029. → {Idle1, Idle3, CombatIdle}. Normalized.
- **coralie** — Idle 1.799–1.834 / −0.001..+0.010; Idle1 1.860–1.866 /
  +0.005..+0.007; Idle3 1.881–1.890 / −0.033..−0.029. (CombatIdle
  1.656–1.720 / −0.038..−0.036 also verifies, but it was never in her
  rotation and stays out.) → {Idle1, Idle3}. Normalized.
- **diego** — Idle 1.575–1.592 / −0.010..0.000; Idle1 1.605–1.617 /
  −0.007..−0.004; CombatIdle 1.419–1.483 / −0.043..−0.042 (the rin-pattern
  deep combat stance, feet planted). No Idle3 take in pack. →
  {Idle1, CombatIdle}. Normalized.
- **lio** — Idle 1.768–1.863 / −0.010..−0.002; Idle1 1.936–1.939 /
  −0.008..−0.007; Idle3 1.903–1.932 / −0.036..−0.033; CombatIdle
  1.636–1.717 / −0.049..−0.048. → {Idle1, Idle3, CombatIdle}. Normalized.
- **ezra** — Idle 1.947–1.989 / −0.026..0.000; Idle1 2.006–2.012 /
  −0.020..−0.013; CombatIdle 1.864–1.918 / −0.086..−0.082 (deepest bound-box
  dip of the explicit group — his lunge-trained stance; no lift). →
  {Idle1, CombatIdle}. Already normalized (PRs #153/#155) — skipped.
- **mirelle** — Idle 1.808–1.853 / −0.005..+0.006; Idle1 1.902–1.909 /
  −0.002..+0.001; CombatIdle 1.663–1.734 / −0.038..−0.036. Idle2 dipped to
  1.697 mid-take (the tavita-style stretch collapse). → {Idle1, CombatIdle}.
  Normalized.

### Api() → ApiNoIdle2() {Idle1, CombatIdle}

All ten verified: Idle standing/grounded, Idle1 standing/grounded,
CombatIdle 0.86–0.93× standing with no lift.

- **brigid** — Idle 1.878–1.925 / −0.028..−0.002; Idle1 1.969–1.981 /
  −0.031..−0.025; CombatIdle 1.803–1.857 / −0.080..−0.078. Idle2 peaked
  2.381, the roster's largest arch excursion. Normalized.
- **corvin** — Idle 1.822–1.856 / −0.001..+0.009; Idle1 1.903–1.907 /
  −0.006..−0.002; CombatIdle 1.721–1.777 / −0.033..−0.031. Normalized.
- **kofi** — Idle 1.881–1.929 / −0.010..+0.011; Idle1 1.947–1.957 /
  +0.001..+0.004; CombatIdle 1.762–1.829 / −0.053..−0.051. Normalized.
- **lucien** — Idle 1.833–1.883 / −0.002..+0.002; Idle1 1.893–1.903 /
  −0.007..−0.003; CombatIdle 1.691–1.748 / −0.035..−0.032. Normalized.
- **teo** — Idle 1.852–1.885 / −0.022..−0.009; Idle1 1.901–1.910 /
  −0.004..+0.002; CombatIdle 1.734–1.790 / −0.055..−0.054. Normalized.
- **hollis** — Idle 1.820–1.843 / −0.013..−0.006; Idle1 1.845–1.861 /
  −0.013..−0.009; CombatIdle 1.618–1.694 / −0.045..−0.042. Normalized.
- **jax** — Idle 1.836–1.861 / −0.019..−0.009; Idle1 1.885–1.896 /
  +0.003..+0.008; CombatIdle 1.709–1.770 / −0.054..−0.052. Idle2 peaked
  2.311. Normalized.
- **odette** — Idle 1.782–1.849 / −0.035..−0.016; Idle1 1.867–1.882 /
  −0.025..−0.018; CombatIdle 1.677–1.751 / −0.091..−0.084 (deepest minz of
  the roster — her feather-skirt bound box, the known solid-skirt mass from
  the stance audit; no lift, height in the stance band). Normalized.
- **pip** — Idle 1.837–1.867 / −0.010..0.000; Idle1 1.888–1.899 /
  −0.004..0.000; CombatIdle 1.681–1.748 / −0.038. Normalized.
- **suki** — Idle 1.724–1.775 / −0.012..+0.003; Idle1 1.805–1.819 /
  −0.013..−0.002; CombatIdle 1.670–1.695 / −0.057..−0.055. Normalized.

### ApiStanding() → explicit {Idle1}

- **haru** — Idle1 2.287–2.306 / −0.025..−0.022, standing (his greatsword
  span sets the height). Base Idle 2.140–2.217 also standing. →
  {Idle1}. Already normalized — skipped.
- **sera** — Idle1 1.890–1.901 / −0.000..+0.002. → {Idle1}. Normalized.
- **silas** — Idle1 2.018–2.025 / +0.002..+0.008 (scythe span; no lift —
  his Idle2 was the one already showing +0.003..+0.026). → {Idle1}.
  Already normalized — skipped.

### Kai (item 4)

All six rank rigs (kai-e/d/c/b/a/s) already carry empty idle lists
(`new string[0]`) — Idle2 is not in any Kai rotation, so no change. Their
FBXs also lack a BindPose stack, but stored-pose normalization for Kai was
not in this section's scope (no rotation defect); flagged for the
coordinator as an observation, not applied.

## Additional bad takes found

None beyond Idle2 itself. No kneeling CombatIdle (the ines pattern) and no
root-lifted variant (the ines Idle1 pattern) in any in-scope hunter pack:
every CombatIdle sits in the 0.86–0.93× combat-stance band with minz ≤ 0,
and every Idle1 is within 0.038 of the ground. Two bound-box outliers are
recorded above for the capture reviewers, not treated as defects:
odette's CombatIdle minz −0.091 (feather-skirt mass) and ezra's −0.086.

## Stored pose (item 5)

Checked by `grep -a "Armature|BindPose"` on each in-scope FBX. Already
normalized (skipped): haru, ezra, silas. Lacking it: the other 19 —
amara, calla, eira, aya, coralie, diego, lio, mirelle, brigid, corvin,
kofi, lucien, teo, hollis, jax, odette, pip, suki, sera — all normalized
with `tools/models/normalize_stored_pose.py`. Post-run verification, per
pack: BindPose stack present, 28 bones, and the full take list (names and
frame ranges, via `list_actions.py`) byte-identical to the pre-run list;
sampled clip bounds unchanged (spot check amara/sera: Idle1 and CombatIdle
ranges identical before/after). No model lacks a clean replacement
rotation — every in-scope model had at least Idle1 verified, so there is
no no-clean-rotation case in this section.

## Monsters (item 6)

`MonsterModels.Idles` was {Idle1, Idle2, CombatIdle} for all 14 models,
and the monster packs carry the **same shared library** (identical take
names and frame counts: Idle 121f, Idle1 57f, Idle2 129f, CombatIdle 51f).
Measured on all 14 FBXs, Idle2 shows the stretch signature on the bipeds —
height excursions far outside each model's Idle1 band: demon dips to
1.941 (Idle1 2.229–2.279), golem peaks 2.988 (2.329–2.334), orc peaks
2.594 (2.159–2.179), boss-golem peaks 3.953 (3.592–3.621), boss-orc dips
to 2.177 (2.669–2.730), goblin peaks 2.033 (1.790–1.805), boss-goblin
dips to 2.396 (2.689–2.701), boss-demon peaks 3.219 (3.119–3.178). The
quadrupeds (wolf, drake, boss-wolf, boss-drake, boss-ant) show near-static
Idle2 heights — the humanoid arch does not manifest on those rigs — but
the take is the same library clip and leaves the shared rotation with the
rest. Idle1 and CombatIdle verified for all 14: stable heights, no
positive lift (wraith CombatIdle minz +0.023..+0.027 is the wraith's own
float — its base Idle spans −0.011..+0.012 — not the ines pattern;
boss-demon's negative minz −0.221..−0.186 is wing/horn bound box, shared
by its base Idle at −0.141..−0.109). Fix: `MonsterModels.Idles` →
{Idle1, CombatIdle}, comment updated. Monster FBXs were **not**
stored-pose normalized (out of this section's scope).

## Files changed

- `unity/Assets/Ranksurge/Scripts/Game/HunterModels.cs` — Idle2 dropped
  from 22 hunter rotations (9 explicit, 10 via new `ApiNoIdle2()`, 3 via
  explicit {Idle1} entries replacing `ApiStanding()`), per-model comments
  citing this plan; `Api()` / `ApiStanding()` themselves unchanged.
- `unity/Assets/Ranksurge/Scripts/Game/MonsterModels.cs` — shared monster
  idle rotation drops Idle2, comment updated with the measured evidence.
- 19 hunter FBXs — stored-pose normalization only (rest `Lcl` + empty
  BindPose first stack; geometry, skin, and every take byte-identical).
- This plan file.

Local gate: `unity/ci` CoreTests / GameCheck / UgsCheck — 0 errors.

## What the integrated-branch capture must show

- Repeated model-qa runs (random idle start): no in-scope hunter or
  monster ever presents the Idle2 arch; idle cells are standing poses from
  the verified sets above.
- The 19 newly normalized packs bind standing (no first-take crouch in any
  frozen/bind frame) and ModelQaTests grounding residuals stay inside
  ±0.030 of height.
