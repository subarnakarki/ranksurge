# QA fix-all — MONSTERS class (branch `zara/qa-fix-monsters`)

**Date:** 2026-12-15 · **Parent plan:** `plans/2026-12-15-qa-fix-all.md` ·
**Status:** fixes complete, local gate green (CoreTests / GameCheck /
UgsCheck, 0 errors) — **DO NOT MERGE** (parent rule: no merge until the
coordinator's in-engine per-stance capture validation is complete and
Subarna reviews).

Scope: the 8 monster items from the Model QA strip inventory
(`~/workspace/your_files/model-qa-strip-review-2026-12-15.md`) plus the
boss-orc Attack facing residual from the back-facing arbitration
(`~/workspace/your_files/qa-fix-facing-report.md`). All measurements are on
the shipped FBXs in `unity/Assets/Ranksurge/Models/Monsters/` unless noted;
Blender 4.2.3, scripts in `~/workspace/scripts/` + session diag scripts.
Renders: `~/workspace/your_files/qa-fix-monsters-log.md` (before/after).

## 1. golem — BROKEN (Attack "completely upside down"; idle T-pose-like)

Diagnosis: **no FBX defect found — do not fabricate a fix.** Dense
per-frame scan of the Attack take (85 frames, evaluated mesh): head z
never below 1.12, never inverted. Head-vs-hips inversion check across all
15 clips: min(headz − hipsz) = +0.29…+0.53 in every clip except Dead
(−0.10 at f68, by design — the corpse falls). Hips quaternion track: no
sign flips, no low-dot steps in any clip (same method reads clean on the
demon/boss-orc controls). Hand span in Idle = 1.72 on 2.40 height (ratio
0.72; boss-golem 0.55, orc 0.68, demon 0.42) — a wide-armed brute, not a
T-pose; textured renders show a hunched arms-down pose, and the small
sunk head matches his portrait (head small, sunk between shoulders).
Verdict: the upside-down cell is a single-run capture artifact of the
same family the facing arbitration proved for 19 other models.
Fix: none to the model. Confirmation gate: the coordinator's fresh
per-stance capture run; if inversion reproduces there, the suspect is
Unity's Body-Orientation root bake at import (MonsterModelSetup /
RootSettings), not the take.

## 2. boss-golem — BAD (both QA cells back views)

Diagnosis: **harness artifact — no model fix.** Arbitrated by the
back-facing report: boss-golem reads front in both cells in the pr-157/109
capture run, toes +64…+82° throughout the Attack take, chest profile
roster-normal (+68/+44/+27/+110/+80/+68, the shared library profile), idle
absolute yaw 47° inside the 8–71° roster band. Blender renders of the
shipped FBX (Idle f1, Attack 38%) from the front camera show the front of
the model in both poses. A clip property cannot flip between capture runs;
the manual/110 run's presentation did. Largest hip drift of the roster
(0.84, an in-place lunge step) — noted, not a facing defect.
Confirmation: coordinator's fresh capture run on `zara/qa-fix-all` should
show front/front; if it shows back/back again, reopen with the two runs'
harness diff as the suspect.

## 3. boss-orc — BAD (banner cloth missing in idle)

Diagnosis: the whole banner assembly is skinned to the right arm chain.
Rest-pose island decomposition of the shipped mesh (16,517 verts, 78
islands): island 4 (398 v) = pole (thin x/y, z 1.09–2.73), island 13
(169 v) = crossbar (z 2.44–2.53), island 3 (587 v) = cloth (z 1.33–2.52,
hanging at his right side x −1.08…−0.75). Dominant weights: pole/crossbar
~100% `RightShoulder`; cloth split `RightShoulder` 297 / `RightUpperArm`
290. Nothing is weighted to the back (`Chest`/`UpperChest`). In the idle
variants the hanging right arm leaves the banner slumped directly behind
the torso, so the front QA camera sees only the pole tip + crossbar above
the head; in Attack the arm swing flings the cloth across the body (see
item 3b). The cloth geometry exists and is fully weighted — to the wrong
bones.
Fix: re-weight the full banner assembly rigidly to `UpperChest` (weight
1.0) in the source pack's `rigged.fbx`, re-merge with
`tools/models/merge_monster.py` (pipeline unchanged otherwise). The three
large islands (587+398+169) plus the small crossbar hardware islands
(#33 n=32, #67/#68 n=14, #70/#71 n=13, #77 n=5 — found after a first pass
left a floating "barbell" piece in renders) = **1,245 verts** total.
Confirmation: banner islands stay in one coherent cluster behind the
torso in Idle/Idle1/Idle2/CombatIdle/Attack (island bounds per stance);
after-renders show the complete banner (cloth + pole + crossbar + knobs)
attached in idle and riding the back in attack — no floating pieces, no
cloth wrap. Body island bounds identical to shipped (1.533×1.343×1.908);
all 15 actions, 28 bones preserved.

## 3b. boss-orc — Attack take facing residual (coordinator addendum)

Reported: feet ≈ −150° vs own Idle at fractions 0/.17/.5/.83/1.0 while the
chest follows the shared +67→+115→+68 profile; back read in both QA runs.
Diagnosis: **the leg reversal does not reproduce in Blender by any of
three independent methods; the reproducible defect was the banner wrap
(item 3), now fixed.** Toe-bone axis, mesh-centroid foot direction, and a
source-pack (`clips-a.fbx`) check all give boss-orc Attack feet identical
to the orc/demon controls: mesh-centroid Attack L+113/R+61 vs Idle, trunk
+17…+48 (orc L+112/R+59; demon L+113/R+60). The shipped FBX is identical
to the source pack (last touched by 419e4e5 "Restore missing monster
clips"). What the captures actually show is fully accounted for by the
arm-weighted banner: in Attack the giant cloth sheet wraps the whole
body (before-render, log), reading as a twisted/back-facing mass. The
post-fix foot measurement is byte-identical (leg tracks untouched).
Fix: none to the leg tracks — re-authoring a track that measures
identical to controls would be fabricating a defect. The banner fix
(item 3) is the fix at this layer. Open flag: if the coordinator's toe
metric still reads ≈−150° on the fixed file, the remaining suspect is
that metric's toe-bone choice; it needs re-measurement against the
mesh-centroid method before any leg work is authorised.

## 4. demon — BAD (hand flame a tiny nub vs portrait fireball)

Diagnosis: the flame is in-mesh geometry, not an effect — one connected
bright-pink component of 1,170 verts (texture threshold r>0.72, b>0.6,
r−g>0.3), weighted RightUpperArm 757 / RightLowerArm 330 / RightHand 83.
Rest size 0.352×0.303×0.541 = 22% of the 2.42 body height; the portrait
flame is ≈40%. Meshy's own review render of the model shows the large
flame — it shrank in the rig/merge path, not in generation.
Fix: scaled that component in the source pack's `rigged.fbx` about the
RightHand head anchor (−0.483, −0.537, 0.871) by ×1.35 horizontal /
×1.75 vertical (weights unchanged, so it follows the arm in every stance
exactly as before), re-merged with `merge_monster.py`.
Confirmation: post-merge flame bounds 0.475×0.409×0.947 = 39% of body
height (portrait scale); after-render (Attack) shows the visibly larger
pink plume above the raised hand vs the before render.

## 5. orc — MINOR (sword undersized vs portrait cleaver)

Diagnosis: **measured, not undersized — no change.** Blade verts
(dominant group RightHand, >0.28 m from the RightHand head at
(−0.57, 0.104, 0.983)): 666 verts, length along its axis 0.949 m = 43%
of the 2.2 m body height (portrait ≈45%); max width ~0.35 m
(width/length 0.37 vs portrait ~0.28 — if anything wider than the
portrait cleaver). The QA read is the Idle pose: the blade is held low
behind the leg line and foreshortens in the cell.
Fix: none. Confirmation: the measurement above; a fresh capture with the
blade raised (Attack mid-swing) should read at portrait proportion.

## 6. wolf + boss-wolf — MINOR (small in frame; idle ≈ attack)

Diagnosis: **attacks are real and substantial; small-in-frame is
framing/proportions — no change.** Vertex-group centroid metric (Idle
self-travel vs Attack): wolf headfront travel 0.655 m, max deviation
from idle-mean pose 0.42 (avg over groups), headfront dev 0.50, impact
frame (f33) dev 0.37; boss-wolf travel 0.436, dev 0.48. Idle
self-travel ≤0.02 for both. (Earlier bbox/head-bone sampling that looked
near-static was misleading: the headfront group moves via spine/neck
drivers while the Head bone barely translates.) Scale: wolf rest bounds
1.345 long × 4.323 × 2.0 tall — height is roster-normal; the body is
horizontal, so in a portrait cell framed on height the mass sits in a
middle band. There is no per-monster scale registry to change
(`MonsterModels.cs` has none; Hunter3D height-normalises every unit by
bounds). Boss-wolf Attack already dips to minz −0.20, so amplifying the
takes would risk floor penetration.
Fix: none. Confirmation: the centroid numbers above; side renders in
the log (head cropped at frame edge by horizontal FOV — the numeric
metric is the primary evidence).

## 7. boss-ant — MINOR (attack ≈ idle)

Diagnosis: **attack is real — no change.** Centroid metric: Attack
headfront travel 0.222 m, max deviation from idle-mean 0.26 (smallest
of the measured group — he is an upright biped brute, authored in the
PR #145 ant profile), impact-frame (f33) headfront dev 0.216. Idle
self-travel 0.018. The Attack render shows a coherent claw-lunge
distinct from idle.
Fix: none. Confirmation: the numbers above + before-render pair in the
log.

## 8. drake + boss-drake — MINOR (idle ≈ attack)

Diagnosis: **attacks are real — no change for similarity.** Centroid
metric: drake Attack headfront travel 0.297 m, dev 0.35; boss-drake
travel 0.438, dev 0.26; idles ≤0.04 for both. The authored PR #148
takes move. (Their Dead takes are a separate, real defect — item 10.)
Fix: none for Attack/Idle. Confirmation: the numbers above.

## 9. boss-orc — compression flags (coordinator addendum, PR #157 scan)

Reported: Idle2 span-min 0.697, Skill2 0.683, TripleCombo 0.726 of bind
height — he crushes far deeper than peers.
Diagnosis: **not crushed legs, not the Attack retarget — it is the
banner (same root cause as item 3).** The scan's ratios reproduce on
the shipped file (Idle2 0.695, Skill2 0.679, TripleCombo 0.701).
Body-only spans (the banner's 1,245 verts excluded): Idle2 0.997,
Skill2 0.914, TripleCombo 0.948 of the 1.902 body bind — vs orc
controls 1.072 / 0.871 / 0.964, i.e. boss-orc's body crushes the same
or *less* than orc. Hips z at the crush frames is level with or higher
than orc's. Mechanism: total-span bind height (2.739) is
banner-inflated; in takes where the arm-weighted banner is not fully
raised, total span falls to the body-only ~1.90 → ratio ~0.70.
Fix: the item-3 banner re-weight (banner → UpperChest). On the fixed
file (bind 2.498) the total span-min ratios are Idle2 0.761, Skill2
0.700, TripleCombo 0.782, Attack 0.706 — the residual ratio is banner
ride height per take, not body deformation.
Confirmation: crush-frame renders (Idle2 f41, Skill2 f~40) before/after
in the log — body pose identical, banner coherent and attached after;
no body crush in either version.

## 10. Dead takes sink below the floor (coordinator addendum, PR #157 scan)

Reported: drake −0.333, boss-drake −0.264, goblin −0.205 of height
(lowest-point drift); drake's Dead additionally never falls.
Measurements (evaluated mesh, whole take): drake Dead minz −0.667
(=−0.333 of 2.0), span-min 0.998 — he never compresses, the whole body
sinks standing; boss-drake Dead minz −0.780 (=−0.26 of 3.0), span-min
0.991 — but his renders show a genuine slump (head bowed, coil down,
wings drooped), only the floor penetration is wrong; goblin Dead minz
−0.321 (=−0.207 of 1.553), span-min 0.490 — he falls properly and only
the face-plant overshoots (headfront group −0.321 in the last third).
Lowest groups: drake RightLeg/RightFoot chain (the fold drives it
through the floor), boss-drake feet/toes, goblin headfront.
Fixes (all via sample-and-rebake of the Dead action only, exported
with merge_monster.py's exact settings; other 14 actions untouched in
content):
- **drake — fall re-authored at the root.** Two attempts in the drake
  profile of `author_quadruped_clips.py` were measured and rejected:
  a Hips-roll design reared the head UP (headz 1.15→1.75) and a pitch-
  chain design was undone by its own floor clamp (net headz 1.19) —
  the tool file is therefore left unchanged. The shipped take's own
  head bow (headfront centroid 1.15→0.66) is real; what it lacks is a
  body fall. Applied instead on the shipped take: a progressive root
  pitch of +1.25 rad about the armature X axis (ramped f10→f50) plus a
  per-frame floor clamp (smoothed, non-monotonic — a falling body
  needs lift up and down). Result: minz 0.000 across the take, head
  centroid ends at z 0.75 pitched forward to y −1.09, and the renders
  show him lying on his side, wings splayed on the ground, head down —
  an unambiguous corpse resting ON the floor.
- **boss-drake — floor clamp only** (his fall already reads): per-
  frame Hips lift, smoothed and monotonic. Result: Dead minz −0.000.
- **goblin — head dampen + floor clamp:** the Head (and Neck at half
  rate) rotation is slerped back toward its f40 value for f>40
  (ramp to 55%), removing the face-plant overshoot, plus the same
  monotonic floor clamp. Result: Dead minz −0.016, span-min 0.423
  (the fall itself unchanged).
Confirmation: Dead lowest point ≥ −0.05 across the whole take for all
three (measured: 0.000 / −0.000 / −0.016); before/after renders at
0/50/100% in the log; all 15 actions still present in each file.
