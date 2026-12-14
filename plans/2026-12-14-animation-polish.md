# Battle animation polish pass

Version 1.2 (2026-12-14)

History:
- 1.2 (2026-12-14): Merged on Subarna's go (PR #86, 9dcbcc1). Review fixes before the merge: staged melee skills skip their extra charge wait so the hit lands on the contact frame; results wait for falls a Skip started; models with no Victory clip keep the punch; the dissolve waits 1.4 s so the fall finishes first; generated controllers carry a version stamp so stale ones rebuild.
- 1.1 (2026-12-14): PR #86 open with all six changes. Three details settled in the build: hunters on the enemy side now face the allies (they showed the allies their backs); hit-stops that overlap last as long as the longest one instead of adding up, and every stop is held to 60-90 ms; a fallen hunter ignores later hit triggers so it stays down. The capture video now also runs on PRs that change battle movement. Waiting on Subarna's go to merge.
- 1.0 (2026-12-14): Subarna's brief from the batch-1 device playtest: bigger hunters and a closer camera, every idle in use and out of step, attack wind-up, hit-stop, lunge and swing trails, an audit of every slot clip for facing, no foot sliding, and hit, death and victory clips that show. Plan first, then one PR, merged only on Subarna's go.

## What the playtest showed

1. Hunters read small and stiff next to the golems.
2. Idles look the same: 13 of the 19 rig models and all 8 older models have one Idle clip, and the variants that exist play once every 7 to 14 seconds.
3. Attacks have no weight. The clip's contact frame lands at home, then the generic card choreography (SkillFx) squashes the body, dashes to the target and hits about 0.4 seconds later, so the swing and the hit don't line up.
4. Some clips turn the body. Facing has to hold for every clip, not just attacks.
5. Feet slide: the clips step forward, but the step is thrown away, so the feet move over the ground while the hunter stays put.
6. Hit reactions are mapped but barely show (sped up 1.3x and seen from behind with a small knock). Death dissolves at once, so the Dead clip never shows. Victory is never called.

## Clip audit (2026-12-14)

Measured from the FBX files with bpy: net and largest turn of the hips over each clip, and how far the hips travel (in hips heights).

Slot clips that turn the body:
- Pip, Ultimate, SwordJudgment: ends turned 286 degrees (a spin). Subarna named this Ultimate.
- Eira, Ultimate, EiraFrostGlaiveBlizzard: turns up to 264 degrees, ends 14 degrees off. Subarna named this Ultimate.
- Toma, Skill, HeavyHammerSwing: ends turned 68 degrees.
- Older models (baked Basic, Skill and Ultimate takes): Rin Skill (314) and Ultimate (401), Haru Skill (360) and Ultimate (191), Sera Skill (286), Doha Ultimate (191), Haru Basic (44).
- The combos (DoubleCombo, TripleCombo, WeaponCombo) twist up to 160 degrees mid-swing and end square.
- Skill2 and Skill3 (290 to 650 degrees) stay out of every slot, as before.

Travel: the combos step 1.6 to 2.4 hips heights forward by the end; the hit reaction steps back about 1.1; Dead falls back about 1.0; Attack, SpellCast, ArcheryShot, the quick draw and the ground slams stay in place.

## The changes

### 1. Size and camera
- Hunters in battle go from 3.3 to 3.9 units tall (+18%), so they stand with the golems' presence. Weapons scale with them. The Wardrobe keeps its own 3.3 framing.
- Battle camera moves closer and lower: from (0, 9, -10) to (0, 8.5, -8.9). The back row steps in from 0.9 to 0.6 and allies spread 2.25 apart instead of 2.4, so the tallest back-row hunter's head still sits below the enemies' feet on screen (1.6 degrees clear; the test keeps a 1 degree minimum) and the outer hunters stay in frame.

### 2. Idles
- Every idle clip a model has (Idle, Idle1, Idle2, Idle3, CombatIdle) is in the rotation. Each hunter starts in a random one at a random point and speed, and moves to another random idle every one to three loops with a short blend.
- Coming back from any one-shot (attack, hit, victory) lands at a random point of Idle, so a team hit by one sweep doesn't settle back in step.
- The older 8 models get the same random start, speed and return point (they only have Idle).
- No idle can freeze: a variant that doesn't loop always has a way back to Idle.

### 3. Attack feel (3D hunters)
- The battle screen moves 3D hunters itself, timed to the clip; the card choreography's squash, dash and return are skipped for them (effects, damage and shake stay).
- Anticipation: a short lean back as the clip winds up.
- Melee (blade, claw, punch, slam and sweep effects, not bow, gun or spell clips): a short lunge toward the target, about 3 units, arriving on the clip's contact frame, turning to face the target.
- Hit-stop: the whole battle freezes 60 to 90 ms on the first hit of every move (75 ms, 90 ms for crits and ultimates). Existing effect hit-stops are kept inside that range.
- Return: back to the exact home spot, facing the enemy line, after the effect.
- Weapon trails: a glowing trail on the weapon tip only from just before to just after the contact frame, melee moves only.

### 4. Facing
- Every clip on every model (rig and older) keeps the body's turn out of the pose, and root motion is never applied (a no-op root motion handler on each model), so no clip can leave a hunter turned. Pip's and Eira's named Ultimates and Toma's hammer swing keep their clips with the turn locked; the older models have no other takes, so they are locked too.
- After a lunge the hunter's facing is set back exactly to the home facing.
- An edit-mode test checks the root settings on every clip of every model.

### 5. Foot sliding
- Attack, skill, ultimate, idle, victory and death clips keep their steps in the pose (root XZ baked), so feet plant where they land. Running, Walking and the hit reaction keep root motion out of the pose (the battle moves the unit for those).
- The return to Idle blends a little longer (0.3 s) so the step back home doesn't snap.

### 6. Hits, death and victory
- Hit reaction plays at full speed, restarts on every hit, and the knock-back is stronger and always returns to the home spot.
- Death: the Dead clip plays faster (1.6x) and the dissolve waits until the hunter is down (1.1 s). Monsters still dissolve at once.
- Victory: every hunter still standing on the winning side plays Victory when the battle ends, and the results wait a moment so it shows.

## Checks
- Local: rules tests and the game compile check.
- CI: edit-mode tests (idle states, root settings, camera and size, timing) and the capture job's new battle video and roster sheet.
- Merge waits on Subarna's go, even with CI green.
