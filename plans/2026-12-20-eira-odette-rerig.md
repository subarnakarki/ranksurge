# Eira and Odette rerig, roster check, Eira's glaive (2026-12-20)

**Version 1.1** (2026-12-20): Subarna checked the build: "Eira idle still looks
messed up. Her foot is deformed", "Same with odettes face during attack and
double combo", "And her hair". Three more repair steps (boots, hair, keep
bones) and a fix for the Unity tests that PR #177's first build failed; see
"Second pass" below.

**Version 1.0** (2026-12-20): first version, from Subarna's messages of
2026-12-20: "Eira and Odette also look like they need to be rerigged.",
"Check if any other hunters could have the same issue" and "Also her weapon
doesn't match her portrait Eira". No Meshy credits are spent: every fix is a
repair of the shipped files.

Follows `2026-12-17-hunter-deformity-sweep.md` (Kai, Bao, Hollis, Toma: hand
to thigh weight bleed) and step 3 of `2026-12-17-rigging-quality.md` (coat
and skirt hems), which this plan carries out.

## What was wrong

**Eira.** Her bind is a clean A-pose, so it is not the hand bleed. Two other
faults:

- The front skirt panel hangs between her boots and carries a patchwork of
  LeftLeg and RightLeg weight, so each step pulls neighbouring vertices to
  different legs: the panel folds onto her left boot in her idles and splits
  into blades in the lunges.
- Cross-leg bleed: her boots are a few centimetres apart in bind, and 44
  right-boot vertices are dominant on LeftFoot (more carry LeftLeg), so a
  heel stays behind when she steps.

**Odette.** Meshy's rigger fitted her right arm bones hanging at her side while
the modelled arm is raised holding the upper fan: the RightHand bone sits at
hip height inside the feather skirt. So the skirt feathers and the right
thigh are weighted to a hand that is not there and fly up with it in every
clip, while the raised glove and fan ride the upper arm. Her left (lower fan)
hand also bled into the left thigh and skirt, and the lower fan was generated
fused to the skirt.

**4 bones per vertex.** Unity skins with at most 4 bones per vertex, and the
repo carries no QualitySettings asset, so the build takes Unity's defaults,
where the lower levels skin with 2. A vertex blended across more bones snaps
to its strongest ones and tears. The game now sets 4 bones at every level
(App.Awake, ProjectSetup), and every measurement below is taken at 4 bones.

**Why the 2026-12-17 sweep and its gate missed them.** Odette was skipped in
phase 2 because PR #168 was changing her model, and nothing brought her back
after it merged. Eira was put in the "hem fault, next step" list, and that
step was never done. The stretch gate added in PR #173 only compares a model a
PR changes against its own old score, so a model that shipped deformed passes
it forever; it also scores every take in the file, used or not, with all
bone influences, not the clips the game plays at 4 bones.

## The repair

`tools/models/repair_rig_weights.py`, weight-only (nothing cut except where
noted), run with Blender's Python (pip bpy 4.2):

1. **Hand to thigh** (off with `no-hand`): below the hips, a vertex that is not
   mostly one arm chain loses its lower-arm weight to the thigh on its side
   (Hips between the legs); a vertex mostly on one arm chain loses leg and
   Hips weight. `phantom-arm=Right` handles Odette's mis-fitted arm: every
   right lower-arm weight moves, below the hips to the legs, above them to the
   upper arm, so the raised forearm, glove and fan stay one rigid piece.
2. **Between-legs cloth** (`between-only`): cloth about as far from one leg as
   the other, and not inside either leg, is blended toward Hips plus both
   thighs by lateral position, so the panel moves as one piece.
3. **Relax**: the stretched edges of the game's clips mark where neighbouring
   vertices disagree; their weights (one ring around them) are smoothed toward
   their neighbours, re-measured each round, and a round that does not lower
   the total is undone. Leg skin never averages in the other leg's skin (no
   webbing) and hand, fan and sleeve vertices are held fixed.
4. **cut-prop** (Odette only): 56 faces that join the lower fan to the skirt
   are deleted, so lifting the fan no longer drags a slab of skirt with it.
5. Weights are limited to 4 bones and normalised, as Unity skins.
6. Packs that carry the empty `BindPose` stack first (Eira, Odette, Amara,
   Coralie, Mirelle, Anselm, Ezra) get it back with
   `normalize_stored_pose.py`: a Blender round trip drops it, and Unity binds
   those packs at rest through it. The stretch gate caught the missing take.

Settings used (v1.0; v1.1 settings under "Second pass"):

| Hunter | Settings |
|---|---|
| Eira | `no-cross no-hand between-only shin=0 between=1.4 relax ring=1 smooth=8` |
| Odette | `no-cross no-hem phantom-arm=Right relax ring=1 smooth=8 cut-prop`, then her modeled weapon is re-registered on LeftHand (the old RightHand tip measured her skirt) |

## Every other hunter

Each hunter was run through three variants (relax only; hand step and relax;
between-legs and relax), scored on its in-game clips at 4 bones, and the best
was rendered before and after in its idle, Attack and ultimate. A model is
kept only when the renders get clearly better and nothing gets worse.

Fixed in this PR (in-game clips, 4 bones, before -> after):

| Hunter | Before | After | What changed |
|---|---|---|---|
| Eira | 3,894 | 2,990 | skirt panel, boot heels (v1.1: left heel off the right foot) |
| Odette | 4,307 | 494 | skirt and thighs off the phantom hand, train; v1.1: hair off the arms |
| Calla | 4,301 | 892 | gown no longer torn between the legs |
| Coralie | 3,461 | 2,573 | front skirt panel |
| Amara | 4,237 | 3,764 | skirt and legs (sleeves left) |
| Mirelle | 1,533 | 767 | skirt and legs |
| Anselm | 893 | 524 | robe hem |
| Ines | 493 | 262 | legs in the attack |
| Ezra | 1,637 | 1,058 | trousers (coat sleeves left) |
| Sera | 368 | 55 | legs and coat hem |

Left as is: a different fault the weight repair does not fix (cloth bound to
an arm or a held prop), listed in `tools/models/stretch_known.json` with the
reason: Kofi, Mina, Aya, Dex, Corvin, Teo, Pip, Brigid, Haru, Tavita, Nadia,
Doha, Lio (the variants made Aya, Dex, Teo, Tavita and Doha worse by eye). The
rest score under the limit and show no visible change: Yuna, Rin, Juno,
Hollis, Jax, Silas, Lucien, Mags, Diego, Toma, Suki, Bao, Wren and Kai's six
ranks (rebuilt 2026-12-19, left alone).

Renders: `plans/art/rerig-2026-12-20/` (front views; the `-torn` sheets paint
stretched edges red).

## Second pass (v1.1)

**Eira's foot.** The cross-leg step was left off for Eira (on its own it made
her worse), so her left heel still carried about 0.2 of RightFoot and
RightToeBase. In her idle, where the feet move apart, the heel was dragged off
the boot and showed as a loose block on the ground. New `boots` step: each
boot is found by connectivity from the lowest vertex under its toe (own leg
only, up to a quarter of the way from ankle to knee, `boot-top`); the other
leg's weight in it moves to the same bone on this side, and under the ankle
the shin weight fades to the foot so the heel turns with the foot. Her score
does not move (the heel was never pulled past 3x its length, so the edge
count could not see it); the foot close-ups show the fix.

**Odette's face and hair.** Meshy weighted her long hair to whatever bone it
hangs past: both arms, both shoulders and her right thigh (3,570 hair vertices,
the largest share on LeftArm). In her attacks the hair spread out like wings
and swept across her face. New `hair=<base texture>` step: hair is found by its
texture colour (hue, saturation, value range; defaults fit blonde), kept only
where it hangs from the scalp (flood from head and neck vertices through hair
colour, so fan sticks and gold trim of the same colour are left out) plus loose
curls that are mostly hair colour; its limb weight moves to the nearest of
Head, Neck, Spine2, Spine1, Spine, Hips and is smoothed among hair vertices.
89 faces where her hair was generated fused to the raised fan and glove are
cut, as with the lower fan.

**Odette's avatar.** PR #177's first build failed 28 Unity tests: "Required
human bone 'RightLowerArm' not found". The phantom-arm step had left
RightForeArm with no weight, and Unity strips a bone no vertex uses, so her
Humanoid avatar broke. Every bone that had weight now keeps 0.01 on the four
vertices nearest its head among those its parent carries (a few millimetres of
pull at most).

Settings now:

| Hunter | Settings |
|---|---|
| Eira | `no-cross no-hand between-only shin=0 between=1.4 boots relax ring=1 smooth=8 clips=<game clips>` |
| Odette | `no-cross no-hem phantom-arm=Right hair=odette-base.jpg relax ring=1 smooth=8 cut-prop clips=<game clips>` |

In-game clips at 4 bones: Eira 3,894 (shipped) to 2,990; Odette 4,307 (shipped)
to 1,212 (v1.0) to 494.

**Review fixes (CodeRabbit on PR #177).** The roster check now also measures
Dead (the death state battles play), fails when a clip the game plays is
missing, and maps action names Blender cuts at 63 characters back to their
takes (Jax's CombatIdle, DoubleCombo, HitReaction and TripleCombo were being
skipped; he scores 1,357). Every known score was re-measured with Dead
(Eira 3,388, Odette 564 with it). The workflow fails when a measurement worker
dies or a hunter is missing from the merged results. The repair tool keeps
exactly 4 influences per vertex, writes rows whose bone membership changed,
and re-indexes its bind snapshot when a cut drops vertices. Eira's glaive
texture is saved as a real JPEG without the render view transform (the old
file was a PNG under a .jpg name and about 18% too dark).

## The tighter check

`stretch_check.py roster-measure` / `roster-check`, as a new job in
`model-stretch.yml` that runs on any PR touching a hunter model, the rig table
or the check, and weekly: every hunter is measured in the clips the game plays
(from the HunterModels.cs rig table) at 4 bones. A hunter over 1,500 fails
unless `stretch_known.json` lists it with its reason and the score it is held
to; a listed hunter fails when it rises past that score. Eira at 3,894 and
Odette at 4,307 would have failed it.

## Eira's glaive

The shipped Meshy prop had a short wrapped grip and a wide blue scimitar blade
about half the weapon's length. Her portrait and spec (`plans/hunters/eira.md`)
show a long polearm slightly taller than she is: white lacquered pole, two
leather grip wraps, a fluted gold collar with curls clamping a thin pale
faceted crystal blade about forearm and hand long, and a gold butt cap with a
blunt spike. `tools/models/rebuild_eira_glaive.py` keeps the Meshy gold collar
(slimmed, shortened), drops the old blade and grip, and builds the pole,
wraps, butt cap and a slim faceted crystal blade, with a swatch strip added to
the base texture. The tip stays at the registered +2.03; the butt moves from
-0.74 to -1.40 (about 1.9 m in game).

## Evidence and merge

The capture workflow publishes in-engine screenshots (model QA, battle
coverage) as AGENTS.md requires; the PR merges when those and CI are green.
Subarna's device verdict is final.
