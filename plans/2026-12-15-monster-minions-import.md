# Monster minions import — goblin, boss-goblin and the regular wolf

Follow-up to plans/2026-12-14-monster-model-import.md (PR #105), at Subarna's
request (2026-12-15): model and import the remaining monsters and minions, so
every monster unit except one uses a real 3D model.

## Scope

- **goblin** (regular) — no model existed. Generated from the game's own
  goblin art (Drive `goblin.jpg`, now `~/workspace/monster-art/monster-goblin.png`).
- **boss-goblin** (Goblin Warlord) — the only district boss without a dedicated
  model. Generated from Drive `goblin_warlord.jpg`
  (`~/workspace/monster-art/boss-goblin.png`).
- **wolf** (regular, "Breach Wolf") — no model existed, and the game has no
  regular wolf art: Art.MonsterBody already falls back to the boss art for the
  wolf ("the wolf has only boss art"). Generated from `boss-wolf.png`, the
  same art the boss wolf model came from, so the minion and the Moonfang Alpha
  read as the same creature at different scales.
- **ant** (regular, Hive Soldier) — generation GLB already existed locally.
  Rigging was retried with the generic meshyrig skeleton named explicitly
  (task 01a27915-d6cb-721b-aeed-8687ca86e04a): FAILED, the same refusal as the
  first attempt. Meshy will not rig this quadruped; the regular ant stays a
  code-built Monster3D body. Hand-rigging it in Blender is the only remaining
  route and is out of scope here.

## Meshy tasks (API, 2026-12-15)

| model | generation | rig | clips |
|---|---|---|---|
| monster-goblin | 01a27915-a871-7776-9b70-7a6f5ca8c312 (18,499 faces) | 01a27916-a996-7221-8b63-243a902882b1 (unity_humanoid, 1.7 m) | 01a27917-200f-7451-99ba-e859d03865a5, 01a27917-2368-7147-aaf9-50d9637209a0 |
| boss-goblin | 01a27915-b775-7516-9bfd-325ee081d379 (18,742 faces) | 01a27916-ae77-7435-a388-02d77d9a269e (unity_humanoid, 2.4 m) | 01a27917-25ac-778a-bad3-578979ad8db0, 01a27917-28ef-723d-9ca4-8184ee60ace9 |
| monster-wolf | 01a27915-cafa-747b-8b85-47b31deec375 (18,080 faces) | 01a27916-b3bf-70ad-8878-edb85b774733 (meshyrig, 2.0 m) | 01a27917-2bff-7303-b157-03fb8d54bc6d, 01a27917-2e75-770c-a1d9-ce8b1f8337f0 |

All generations ran meshy-t3-preview + meshy-7 at the 15,000 target. Clips are
the standard 13 actions; Walking/Running came with each rig. Total spend:
197 credits (3 generations 60, 3 rigs 15, ant rig retry 5, clips 117).

## Import

Merged with tools/models/merge_monster.py (same settings as PR #105: no bone
rename, no sway mask) into `unity/Assets/Ranksurge/Models/Monsters/<key>/`
with the base texture extracted from each rigged GLB at 2048:

- goblin: 28 bones, 15 clips, 33,970 tris
- boss-goblin: 28 bones, 15 clips, 33,788 tris
- wolf: 28 bones, 15 clips, 32,131 tris

All three were render-verified in Blender (Idle pose, textured) before import:
identities match their source art and deformation is coherent. One caveat:
the wolf mesh includes the sculpted rock base from its source art (the boss
wolf generated from the same art has the same characteristic); the driver
normalizes by bounds, so whether the base reads as a ground patch or lifts
the wolf is a device-verdict question, same as boss-wolf's pending check.

`MonsterModels` gains the three keys (14 total: 7 regulars, 7 bosses);
MonsterModelSetup builds their controllers and prefabs from the registry as
with the PR #105 batch. MonsterModelTests updated: registry count 14, and
KeyFor now resolves wolf and goblin at both ranks. The MonsterModels doc
comment's coverage note is updated; the regular ant is the only monster left
on a primitive body.

## Ant resolution (2026-12-15, follow-up PR)

Subarna asked for one more ant attempt: a fresh generation from
monster-ant.png (task 01a27921-f571-76c5-b0ba-f09fa69eb65d) was rigged
(task 01a27922-d150-755b-8358-39ccd892fa28) and refused a third time. The
rejection is a deterministic input validation: the source art is a dynamic
action pose and Meshy's rigger only accepts a neutral stance, so further
regenerations from the same art are a lottery with bad odds.

Subarna's call: regular ants use the boss-ant model. `MonsterModels.KeyFor`
now falls back to the boss key when no regular model exists (the ant is the
only id this reaches — every other monster has both), so Hive Soldiers render
the Hive Knight's model at regular scale and no monster unit is left on a
code-built primitive. The registry still holds 14 keys; MonsterModelTests
pins the ant fallback. If a riggable ant model ever lands, adding the "ant"
key and folder is all it takes — KeyFor prefers the regular model first.
