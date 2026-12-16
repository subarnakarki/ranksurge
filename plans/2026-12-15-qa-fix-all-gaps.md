# QA fix-all — STANCE GAPS class (missing clips)

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-gaps` (from `zara/qa-fix-all`) ·
**Status:** in progress — **DO NOT MERGE** (parent plan
`plans/2026-12-15-qa-fix-all.md` binding rules apply: per-stance validation,
screenshots in the PR, no merge without Subarna's verdict).

## What the game actually requests (established before filling)

Two different things read a pack's clips, and they fail differently:

1. **Slotted clips** — `HunterModels.Rigs` (Basic/Skill/Ultimate slot clips +
   the idle rotation) plus the fixed set `ModelQaTests.FixedClips`
   {Idle, HitReaction, Dead, Running, Walking, Victory}. The generated
   AnimatorController (`HunterModelSetup.BuildRigController`) silently
   *skips* a state whose clip is absent (`OneShot(...)` returns early,
   idle variants `continue`), and `ModelQaTests.HunterClipsCompleteAndSlotted`
   is the CI gate that names the missing clip. None of the gaps below is a
   slotted clip — every touched pack already passes the slot inventory —
   which is exactly why these gaps shipped invisibly.
2. **The canonical shared-library inventory** — the Meshy web-library packs
   all carry the same clip library (identical frame ranges per clip name at
   30 fps: CombatIdle 1–51, DoubleCombo 1–86, TripleCombo 1–131, Skill2
   1–40, RegularJump 1–57; `tools/models/merge_hunter.py` CLIP_MAP gives the
   take-name mapping: `Combat_Stance`→CombatIdle, `Skill_02`→Skill2,
   `Regular_Jump`→RegularJump). The battle-coverage run (PR #157) renders
   *every* clip in a pack, so a missing library clip is a stance the
   per-stance validation can never check, and any future rig-table change
   that slots it (e.g. adding CombatIdle to an idle rotation, or a jump
   state) would fail silently per (1).

Canonical reference packs used below: kai-e (16 clips) and goblin for the
jump, amara (18 clips) for the web-library combo/idle takes — all frame
ranges identical across packs for a given clip name.

## The gaps

| Model | Missing (canonical name; coverage spelling) | In pack today |
|---|---|---|
| mags | CombatIdle, DoubleCombo, TripleCombo, Skill2 (Skill_02) | 11 clips: Idle, Walking, Running, Attack, HitReaction, Victory, Dead, BasicJump, Skill1, Skill3, WeaponCombo |
| wren | CombatIdle | 12 clips at 60 fps (frame counts are the 30 fps library ×2) |
| amara | RegularJump (Regular_Jump) | 18 clips, no jump under either name |
| calla | RegularJump | 18 clips, no jump |
| coralie | RegularJump | 18 clips, no jump (her rig idles do not include CombatIdle, but the take exists in her pack — not a gap) |
| lio | RegularJump | 18 clips, no jump |

Rig-table consequences today: mags' slots are Attack / WeaponCombo /
BasicJump (Ultimate), wren's are Attack / DoubleCombo / ChargedGroundSlam,
amara/calla/lio slot TripleCombo as Ultimate and coralie SpellCast→
TripleCombo — all present. So today the missing takes are **silent
no-ops only in coverage**: the sheets simply have fewer rows. The risk is
prospective (see above), and the fix restores the full library so the
per-stance validation covers every stance the roster standard carries.

## How filled — shared-library retarget (method (a); no Meshy spend)

All packs share the identical 28-bone `mixamorig:` armature, identity
armature-object transform, and the same library takes (donor and target
copies of shared clips agree in frame range and key count). The takes are
therefore transferred on the pose fcurves directly
(`tools/models/fill_clip_gaps.py`):

- rotations/scales copied verbatim (bone names identical);
- the Hips location track is re-based: donor values are taken as deltas
  from the donor's own Idle first key and re-anchored on the target's Idle
  first key, scaled by the target/donor Hips rest-height ratio — each
  model's own root offset and proportions are preserved;
- armature-object fcurves are dropped from the transferred takes (they are
  identity constants in every shipped take: location 0, rotation 0,
  scale 1 — verified on the donor and target packs);
- fcurves for bones the target rig does not have are dropped (the
  merge_hunter absent-bone guard);
- **wren** runs at 60 fps with the library takes at double frame counts
  (Attack 169 vs 85, Idle 241 vs 121, …), so her CombatIdle is retimed
  ×2 in frame space (51 → 101 keys span) to keep the same 1.67 s duration
  at her pack's rate;
- donors: amara for CombatIdle/DoubleCombo/TripleCombo/Skill2 (30 fps
  library), anselm for RegularJump. (kai-e was the first-choice jump
  donor, but the API-generation packs name the leaf bones differently —
  `HeadEnd`/`LeftToesEnd`/… against the web packs'
  `mixamorig:HeadTop_End`/`mixamorig:LeftToe_End`/… — so the transfer
  carries a leaf-bone alias table for exactly those five weightless end
  bones; anselm's RegularJump is the same library take, frames 1–57.)
- raw fcurve copying was tried first and rejected on evidence: the
  donor's DoubleCombo copied verbatim onto mags drove her feet to drift
  −0.454 (donor's own take: −0.01…+0.01), because each model's rest pose
  differs. The shipped transfer is the rest-relative retarget described
  in `fill_clip_gaps.py`'s header.
- export safety: all action names are normalized to `Armature|<clip>`
  before export — the exporter prefixes takes twice more and FBX take
  names cap at ~63 chars; calla's shipped four-prefix names would
  otherwise truncate (`ArcheryShot` → `ArcherySh`) and break her slotted
  Skill clip. Cleaned names are unchanged.

No Meshy generation was needed — method (a) applied to every gap, so the
Meshy spend for this class is **0 credits**.

## mags BasicJump outlier (task item 3)

Measured on the shipped take (177 frames, 30 fps; her Ultimate slot,
C("BasicJump", 2.33, 5.87)): the coverage scan reads min-height drift
−0.047…+1.098 of bind height against the roster RegularJump cluster
+0.38…+0.47. Blender evaluated-mesh sampling of the take: at frame ~59
the whole mesh's lowest point sits +1.571 (absolute) above its start and
the Hips world height rises 0.885 → 2.392 (+1.507) — the rise is root
motion, not leg tuck (legs contribute ≈ +0.06 at the apex).

Fix: scale only the **vertical component of the Hips location track**
(deviation from the take's first key, decomposed along the world-up
direction in Hips rest space) by a factor k chosen so the measured apex
drift lands at ≈ +0.42 of bind height; timing, horizontal root tracks and
all rotation tracks are untouched. k and the before/after measurements
are recorded in the fix log (below) once measured.

## Verification (per filled take)

For every touched pack, after the fill:

1. `list_actions.py` inventory: the filled takes present with the canonical
   frame ranges (wren: ×2), and **every pre-existing take's name and frame
   range unchanged**.
2. Evaluated-mesh scan of each filled take at ≥6 fractions (the coverage
   method): span and drift inside the healthy band (healthy span tail
   ≈ 1.45 per the coverage calibration; drift within the clip family's
   own roster cluster), correct facing (front render), plays once and
   returns (first ≈ last pose for one-shots; CombatIdle is a stance loop
   in place).
3. Renders at 6 fractions per filled take, saved with the fix log.
4. Local gate: `unity/ci` CoreTests / GameCheck / UgsCheck build, 0 errors.

## Results (2026-12-16)

All gaps filled by rest-relative retarget from the shared library
(method (a)); **Meshy spend 0 credits**. Verification = evaluated-mesh
scan in Blender (coverage method: span/drift as fractions of bind
height, samples every 10 frames) + 6-fraction front renders per filled
take (`~/workspace/your_files/qa-fix-gaps-renders/`, sheets per clip) +
full `list_actions` inventory re-check (every pre-existing take's cleaned
name and frame range unchanged in all six packs; only additions).

| Gap | Filled take | Scan (span / drift) | Donor's own take, same measure |
|---|---|---|---|
| mags CombatIdle | 1–51 @30fps | 1.017–1.066 / −0.044…−0.040 | amara 1.033–1.081 / −0.041…−0.038 |
| mags DoubleCombo | 1–86 | 0.919–1.272 / −0.040…−0.006 | amara 0.871–1.309 / −0.010…+0.010 |
| mags TripleCombo | 1–131 | 0.869–1.120 / −0.038…−0.027 | amara 0.852–1.189 / −0.027…−0.002 |
| mags Skill2 | 1–40 | 0.941–1.054 / −0.010…+0.047 | amara 0.921–1.014 / +0.032…+0.049 |
| wren CombatIdle | 1–101 @60fps (retimed ×2) | 1.011–1.057 / −0.030…−0.026 | amara (30fps) as above |
| amara RegularJump | 1–57 | 0.955–1.153 / −0.007…+0.334 | anselm 0.928–1.186 / −0.002…+0.342 |
| calla RegularJump | 1–57 | 0.936–0.993 / −0.077…+0.312 | anselm as above |
| coralie RegularJump | 1–57 | 0.985–1.156 / −0.030…+0.362 | anselm as above |
| lio RegularJump | 1–57 | 0.896–1.030 / +0.009…+0.258 | anselm as above |

All spans inside the healthy band (tail ≈1.45); all one-shots start and
end on the same stance in the renders; CombatIdle renders as a steady
combat stance on both models. mags Skill2 is the library's spinning
skill take — faithful to the donor; no rig slots it (by design, see
HunterModels: Skill2 spins ~650°).

**mags BasicJump:** vertical Hips track scaled by k = 0.25 (up_local =
(0,1,0) in Hips rest space; horizontal tracks, rotations and timing
untouched — span 0.580–1.113 and horiz_max 1.054 identical before/after).
Apex drift: **+1.215 → +0.460** on this scan's scale; the coverage
scan's scale reads the same take 1.098 originally (ratio 0.904), so the
fixed apex reads ≈ **+0.42** on the coverage scale — inside the roster
RegularJump cluster (+0.38…+0.47). (First pass k = 0.41 landed at 0.621
on this scale; k was solved from the two measured points and re-run.)

Local gate after the fills: CoreTests / GameCheck / UgsCheck build with
**0 errors** (1 pre-existing warning in GameCheck and UgsCheck each; no
C# was changed).

Still owed (parent plan rules): in-engine battle-coverage captures on
this branch and Subarna's device verdict — the Blender renders here are
the fix-worker's evidence, not the merge gate.
