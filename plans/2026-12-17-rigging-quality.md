# Rigging quality: A-pose, a stretch gate, and hem weights (2026-12-17)

**Version 1.0** (2026-12-17): first version. Subarna asked "How can we improve
the.rigging?" and, offered three steps, answered "Yes, do both" to the stretch
check and the coat/skirt hem fix; A-pose for new models goes with them. No
Meshy credits are spent on any of this; re-rigging an existing hunter in Meshy
needs his yes first.

**Version 1.1** (2026-12-20): step 3 (hems) is carried out, more generally, in
`2026-12-20-eira-odette-rerig.md`, which also adds a roster-wide stretch check
beside the per-PR gate and forces 4 bones per vertex in the game.

Follows `plans/2026-12-17-hunter-deformity-sweep.md`, which found the cause of
Kai's deformed look: Meshy's auto-rigger leaks skin weights wherever a hand
rests on or near the body in the generated pose.

## 1. New models: A-pose with the hands clear of the body

The leak starts at contact, so the cheapest fix is to never give the rigger a
contact. For every new hunter model, rank variant or regeneration:

- The turnaround sheet used as Meshy's multi-view input shows the character in
  an A-pose with the arms held out about 30 to 45 degrees and each hand at
  least a hand's width from the hips and thighs, weapon held away from the
  body. A sheet with a hand on a hip, thigh or holster goes back for a redo
  before any credits are spent.
- Meshy settings keep **Pose ON: A-Pose** (`--pose-mode a-pose` on the CLI),
  as in `plans/2026-12-11-hunter-3d-models.md`.
- Long coats and skirts are fine, but the hands must not rest on them.
- Every new FBX passes the stretch gate below before it merges.

Existing hunters are not re-rigged under this plan.

## 2. The stretch gate (new CI check)

`tools/models/stretch_check.py` measures what Subarna sees as "deformed":
mesh edges pulled to more than 3x their bind length and longer than 3% of the
model's height, sampled at 8 points in every clip, worst frame per clip,
summed over the clips (the metric of the deformity sweep). It also reads the
take names stored in the file.

A new workflow, `.github/workflows/model-stretch.yml`, runs it in Blender
(pip `bpy` 4.2, no Unity licence, so it reports in minutes) on every PR that
changes a hunter FBX, comparing each changed file with its version on the
base branch. The check fails when:

- a changed model's stretch score rises above its base score (5% plus 25
  edges of noise allowed);
- a new model scores above 1,500 (Kai rank E after repair is 1,361; most
  clean models sit far lower);
- a take present on the base is missing or renamed (this catches cut names
  like `CombatIdl`, which the game cannot find and which fail silently).

The scores go into the job summary so a reviewer sees the numbers.

## 3. Coat and skirt hems

The sweep found a second fault behind most of the remaining stretch: hem
panels of coats, skirts and jackets weighted to an arm, a shin or a foot, so
the hem flies out with the limb. `repair_cloth_weights.py` already holds
weight-only fixes for some of them (Silas, Calla, Mina, Odette, Dex). The
work here:

1. Measure each listed hunter (Calla, Coralie, Kofi, Mina, Dex, Eira, Corvin,
   Brigid, Mirelle, Haru, Nadia, Ezra, Mags, Diego, Suki, Wren, plus Pip and
   Tavita) for which bones the stretched edges belong to.
2. Move hem weight from the arm, shin and foot bones onto the hips and
   thighs, feathered by height, keeping the leg and arm surfaces themselves
   untouched (the Silas pattern, made general).
3. Keep a model only when its Blender renders get clearly better with no
   holes or loose pieces, and its stretch score drops. List every model left
   as is with the reason.
4. One PR with before and after pictures, the in-engine captures, and the
   stretch gate passing.

Ines, Odette and Anselm wait for PR #168.
