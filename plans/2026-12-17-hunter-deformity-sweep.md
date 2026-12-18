# Hunter deformity sweep: hand-to-thigh weight bleed (2026-12-17)

**Version 1.0** (2026-12-17): first version, from Subarna's messages of
2026-12-17: "Also can we fix kais model so that its not deformed looking? Its
also like that in the game, so that is a bug." and "Can it also look at all
the other hunter and make sure they all look good and have not deformities".
No Meshy credits are spent on this: it is a repair of the shipped FBX files.

**Version 1.1** (2026-12-17): phase 2 results. The tool now leaves
torso-weighted islands (jacket panels) alone; Kai's six ranks score the same
with it. Three more hunters are fixed (Bao, Hollis, Toma) and every other
model is listed below with the reason it is left as is.

## What is wrong

Meshy's auto-rigger binds every hunter in the pose of the generated model,
and many of those poses rest a hand on, or close to, the thigh. The rigger
then leaks skin weights across the contact:

- thigh and trouser vertices pick up Hand or ForeArm weight, so every arm
  swing pulls a strip of trouser off the leg;
- hand and sleeve islands pick up UpLeg or Hips weight, so every step drags
  the wrist toward the hip.

Kai at rank E (the default battle model, and the one in the Lantern plaza
renders) is the worst case the owner sees: his 1,905-vertex trouser island is
14% LeftHand-weighted and his left fist is modelled resting on a thigh
cargo pouch, fused into the same surface. In CombatIdle and every attack a
black sheet of trouser hangs from his raised fist; at rest his left thigh
bulges out toward the hand.

## How it is measured

A posed-stretch count (`stretch.py`, run outside the repo, and built into the
repair tool): for every clip, sample 8 points, and count mesh edges longer
than 3x their bind length and longer than 3% of body height. A clean skinned
body scores in the low hundreds summed over all clips (Wren 96, Suki 244);
Kai rank E scores 6,847.

Roster scan before any edit (sum over clips):

| Score | Hunters |
|---|---|
| > 9,000 | kofi, dex, aya, mina, calla, eira, amara, coralie, toma, corvin |
| 4,000-9,000 | odette, teo, bao, pip, brigid, kai-e, hollis, doha, haru, lio, mirelle |
| 2,000-4,000 | kai-a, nadia, ezra, tavita, kai-d, kai-c, anselm, jax, kai-s, yuna |
| < 2,000 | rin, juno, kai-b, ines, silas, lucien, sera, mags, diego, suki, wren |

A high score is not always this bug: long skirts and coats (calla, coralie,
mirelle, kofi) stretch between the legs for a different reason, and need
their own look. Each model is judged on before/after renders, not the number.

## The repair

`tools/models/repair_limb_bleed.py` (weight-only, plus a small face cut):

1. Islands that are >= 60% one arm chain (sleeves, hands, held props) lose
   their leg and Hips weight.
2. Islands under 1,500 vertices that hang between hand and thigh (chain loops,
   straps) go whole to the side carrying most of their weight, so they move
   rigidly instead of being cut.
3. Other vertices with both lower-arm and leg weight are classified by shape
   (distance to the hand bones vs the leg bones, each scaled by that limb's
   measured radius), with an optional colour cue from the base texture: bare
   skin is hand, near-black cloth away from the hand is trouser (never a
   black glove hugging the hand bones). Hand vertices lose leg weight;
   trouser vertices lose arm weight.
4. Faces that still join a hand vertex to a leg vertex (the palm-to-pouch
   contact patch) are cut, and crumbs under 60 vertices left by the cut are
   removed.

Export follows `facelevel_kai_remnants.py`: bare clip names, all actions
baked, same axes. Take names, frame ranges and bone count are verified
identical to the source.

## Phase 1: Kai, all six ranks (this PR)

| Rank | Stretch before | After | Settings |
|---|---|---|---|
| E | 6,847 | 1,361 | `tex=kai-e-base.jpg cap=3000 hug=1.1` (bare hands: a lower hug keeps the pouch off the fist) |
| D | 3,123 | 706 | `tex=... cap=3000` |
| C | 2,984 | 242 | `tex=... cap=3000` |
| B | 1,142 | 153 | `tex=... cap=3000` |
| A | 3,926 | 363 | `tex=... cap=3000` |
| S | 2,248 | 580 | `tex=... cap=3000` |

Known leftovers on E: small notches in the jacket hem at the left hip where
the contact patch was cut; they read as torn cloth at battle scale. Kai's
design text is unchanged: this restores the model to the existing spec, so
`plans/hunters/kai.md` and GameData need no edit.

## Phase 2: the rest of the roster (second PR)

Every hunter was run through the same tool (texture cue on, cap 3000) and
rendered before and after in Idle, Skill1 and Attack. A model is fixed only
when the renders get clearly better with no detached hands, holes or loose
pieces. Stretch score before -> after:

| Hunter | Before | After | Result |
|---|---|---|---|
| Bao | 7537 | 171 | fixed: trouser sheet off the hand gone |
| Hollis | 6381 | 1470 | fixed: overalls leg no longer pulled by the free hand |
| Toma | 9755 | 509 | fixed: trouser sheet off the gauntlet gone |

Left as is, with the reason:

- Ines, Odette, Anselm: another open PR is changing these models; they wait
  for it and get the same check afterwards.
- Doha: the trouser strand goes, but the forearm plate breaks into loose bits
  at the knee; needs a hand-made weight fix.
- Pip, Tavita: the tool tears holes in the coat or jacket.
- Amara, Aya, Juno, Lio, Lucien, Sera, Silas, Yuna, Jax, Teo, Rin: little or
  no visible change; their stretch is mostly elsewhere.
- Calla, Coralie, Kofi, Mina, Dex, Eira, Corvin, Brigid, Mirelle, Haru,
  Nadia, Ezra, Mags, Diego, Suki, Wren: the stretch comes from a skirt, coat
  or jacket hem pulled by the arm or leg, a different fault from the hand
  bleed. That needs its own fix (hem weights moved to the hips) and is the
  next step of this sweep.

## Evidence and merge

The capture workflow runs on the PR and publishes in-engine screenshots
(model-qa, battle-coverage) as AGENTS.md requires. The PR merges when those
and CI are green; the owner's device verdict is final.
