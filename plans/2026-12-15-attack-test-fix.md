# Fix edit-mode test: attacks play once without spinning (2026-12-15)

## Symptom

Full CI run 49625854713 on main (head = PR #131 merge): the Android APK job
succeeded, but "Unity edit-mode tests" failed on exactly one of 198 tests:

```
Ranksurge.Tests.HunterModelTests.AttacksPlayOnceWithoutSpinningAndReturnToIdle
  kai-e Ultimate
  Expected: not null
  But was:  null
  at HunterModelTests.cs:71
```

The local gate (CoreTests / GameCheck / UgsCheck builds) does not run the
Unity edit-mode tests, which is why the regeneration PRs looked green locally.

## What the test asserts (HunterModelTests.cs:54-79)

For every model in `HunterModels.RigModels`:

1. Every clip in the FBX importer settings: `loopTime` is set exactly for
   Idle / Running / Walking (attacks above all play once), and
   `lockRootRotation` is false for every clip (no root turn baked in — the
   "without spinning" half).
2. The generated AnimatorController has states **Basic, Skill, Ultimate, Hit,
   Victory**; each has a transition back to Idle with an exit time, and its
   clip does not loop.

`HunterModelSetup.BuildRigController` builds the one-shot states with
`OneShot(...)`, which **silently returns without creating the state** when the
slot's clip name is not found in the model's FBX
(`if (clipName == null || !clips.TryGetValue(clipName, out var clip)) return;`).
So a rig-table slot pointing at a clip the pack does not contain produces a
missing state, not a build error.

## Diagnosis (Blender probe over the shipped FBXs + rig-table cross-check)

Method: listed the animation takes of every FBX under
`Assets/Ranksurge/Models/Hunters/` with headless Blender, cleaned the names
the way Unity does (part after the last `|`), parsed every rig entry in
`HunterModels.cs`, and checked that each model's Basic / Skill / Ultimate
slot clip plus HitReaction, Victory and Idle exist in its pack. 42 rig
entries checked; the only offenders are the Kai ranks regenerated in PR #131:

| model | missing clip(s) | slot |
|---|---|---|
| kai-e | ChargedGroundSlam | Ultimate |
| kai-d | ChargedGroundSlam | Ultimate |
| kai-c | ChargedGroundSlam | Ultimate |
| kai-b | WeaponCombo, ShieldPushLeft | Skill, Ultimate |
| kai-s | WeaponCombo, ChargedGroundSlam | Skill, Ultimate |
| kai-a | — (standard set matches its rig entry) | — |

All six new Kai packs contain exactly the standard 15-clip library
(Attack, CombatIdle, Dead, DoubleCombo, HitReaction, Idle, Idle1, Idle2,
RegularJump, Running, Skill1, Skill2, TripleCombo, Victory, Walking).
PR #131 regenerated Kai from the standard 13 Meshy actions and merged with
the repo `merge_hunter.py`, whose CLIP_MAP only knows the standard takes —
so the custom slot clips the Kai rig entries have always used were never
requested and silently dropped. In game this is not just a test failure:
at ranks E/D/C/B/S Kai currently has **no Ultimate state** (and no Skill
state at B/S), so those skills cannot play.

The old packs (pre-#131, commit 36adb15) did contain the clips, with frame
ranges that match the rig table's second-based timings exactly:

- kai-e (60 fps bake): ChargedGroundSlam 180 frames = 3.00 s (table 1.62/3.00)
- kai-b (30 fps): WeaponCombo 110 frames = 3.67 s (0.53/3.67),
  ShieldPushLeft 71 frames = 2.37 s (1.10/2.37)
- kai-s (30 fps): WeaponCombo 110 frames, ChargedGroundSlam 90 frames = 3.00 s (1.63/3.00)

Batch 2 (PR #130) hit the same trap and avoided it by requesting the extra
library actions behind the custom slot clips. The Meshy library takes are
the same animations: action 199 → take `Weapon_Combo` (111 frames @30 fps),
220 → `Shield_Push_Left` (72), 127 → `Charged_Ground_Slam` (91) — verified
against the downloaded batch-2 clip files (doha, toma). For kai-e/d/c the
library bake is 30 fps instead of the old web packs' 60 fps, but the clip
is the same 3.0 s animation and every timing in the rig table is in
seconds (`Speed` / `StartOffset` / `ExitTime` never use the Fps field), so
no `HunterModels.cs` change is needed.

## Fix

Restore the missing clips into the five Kai packs — the same recipe batch 2
used, applied after the fact:

1. Request the missing actions on each pack's recorded Meshy rig task
   (animations endpoint, 3 cr per action; 7 actions, 21 cr total):
   kai-e/d/c: +127; kai-b: +199, +220; kai-s: +199, +127.
2. Save each result as `clips-c.fbx` in the pack dir
   (`~/workspace/api-models/kai-<rank>-v2/`).
3. Re-merge each pack with a working copy of `tools/models/merge_hunter.py`
   (repo tool untouched) whose CLIP_MAP is a superset adding
   `Weapon_Combo → WeaponCombo`, `Shield_Push_Left → ShieldPushLeft`,
   `Charged_Ground_Slam → ChargedGroundSlam`, and whose CLIP_FILES also
   loads `clips-c.fbx`. No `--chest-sway` (Kai is not in ChestSwayIds),
   matching PR #131's merges.
4. Verify per pack with the Blender probe: the restored takes land with the
   expected frame ranges (91 / 111 / 72 at 30 fps) and the original 15 clips
   keep the frame ranges of the currently shipped packs; then re-run the
   full 42-rig cross-check — every slot clip present.
5. Replace only the five FBX files in
   `Assets/Ranksurge/Models/Hunters/kai-<rank>/`. Textures, rig entries and
   timings are unchanged. The test is not modified.

## Gate

Local builds: CoreTests, GameCheck, UgsCheck (0 errors). The edit-mode test
itself can only run in Unity CI; the Blender cross-check above replicates
its state-existence assertions (the loop/lock assertions are set by
`HunterModelImporter.RigModel()` from the clip names, which do not change).
PR for separate review; not merged by the author.

## Outcome (2026-12-15)

Done as planned; the test itself is untouched and no `HunterModels.cs`
change was needed.

- **Extra animation tasks** (one per pack, on the PR #131 rig tasks):
  kai-e `01a27b9c-f916-75d3-8e38-0cd71dc8ff0c` (+127),
  kai-d `01a27b9d-0bf6-72ad-94c4-5af396ebcb04` (+127),
  kai-c `01a27b9d-0bde-728e-ac98-8965a340cf25` (+127),
  kai-b `01a27b9d-0bf5-77a0-b118-2aafd43a65b7` (+199, +220),
  kai-s `01a27b9d-0b85-70ac-8105-35030fe4696b` (+199, +127).
  All SUCCEEDED; 21 cr total. Results saved as `clips-c.fbx` in each
  `~/workspace/api-models/kai-<rank>-v2/` pack dir and recorded in its
  tasks.json (`clips_c_fix_2026_12_15`). Downloaded takes verified before
  merging: `Charged_Ground_Slam` 1–91 on e/d/c/s, `Weapon_Combo` 1–111 and
  `Shield_Push_Left` 1–72 on kai-b, `Weapon_Combo` 1–111 on kai-s. (The
  e/d/c downloads name the take `Armature|Charged_Ground_Slam|BaseLayer` —
  the same `|BaseLayer` suffix variant batch 1 met on Teo; the working
  merge copy strips it when extracting the take name.)
- **Re-merge**: working copy of `merge_hunter.py` with the three superset
  CLIP_MAP entries and `clips-c.fbx` added to CLIP_FILES (repo tool
  untouched). Every merge: 28 bones, rest-pose check clean against the rig
  for all five clip files, triangle counts identical to PR #131's merges
  (kai-e 31,821; kai-d 28,104; kai-c 28,319; kai-b 29,585; kai-s 29,395).
- **Verification**: Blender probe over the five re-merged packs — the 15
  pre-existing clips are frame-for-frame identical to the shipped packs,
  and the restored clips land at the library ranges (ChargedGroundSlam
  1–91, WeaponCombo 1–111, ShieldPushLeft 1–72 at 30 fps = 3.03 / 3.70 /
  2.40 s against the table's 3.00 / 3.67 / 2.37 s lengths; the restored
  animations are the same ones the old packs carried). The full 42-rig
  cross-check (every rig entry's Basic/Skill/Ultimate slot clip +
  HitReaction + Victory + Idle present in its pack) now passes for the
  whole roster; before the fix it failed on exactly the five Kai ranks
  above. The test's loop/lock assertions are driven by
  `HunterModelImporter.RigModel()` from clip names, which are unchanged
  apart from the restored non-looping takes.
- **Diff**: only the five `kai-<rank>.fbx` files plus this plan. The
  edit-mode test can only execute in Unity CI, so CI on the PR is the
  final confirmation.
