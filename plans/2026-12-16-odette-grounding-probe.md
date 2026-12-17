# Odette grounding — in-engine probe and fix (2026-12-16)

Branch: `zara/odette-grounding-probe` (fresh from main @ a92b47d, PR #162 merged).
Owner instruction, 2026-12-16 21:36 ET: "Run the Odette in-engine probe and fix."

## Established facts (PR #162 diagnosis, plans/2026-12-16-blender-session-fixes.md)

- The shipped `odette.fbx` is file-side clean: all 28 cluster TransformLink
  matrices == BindPose exactly, weights clean (16,061 verts, sums 1.000000),
  and a validated hand-rolled LBS evaluator with Unity-style influence
  truncation never moves her Idle1 minimum from −0.0045 m. Blender reads her
  skinned lowest vert at −0.45 cm.
- Unity reads −9.42 cm natively (residual −9.4228 native against bind,
  constant at fracs 0 / 0.5 / 1 while the true min varies) — a fixed offset
  on a vertex subset inside Unity's bake. No Blender-side edit can fix it.
- `ModelQaTests.HuntersStandOnTheGround` is red on odette only (suite
  baseline 207/208); residual −0.0496 vs the ±0.030 band. **The gate band
  is not to be bent.**

## Owner device evidence (2026-12-16 evening, current shipping APK)

- Battle (Old Market 1-1): Odette at the far left edge, partially cropped,
  feet not reading as planted on the street plane next to the wolves. The
  left-edge crop is battle placement/camera framing — a separate question
  from the grounding offset; this PR does not change placement. The
  grounding residual (−9.42 native ≈ −5% of her height, sunk) is the
  part of the read this probe addresses.
- Home (Lantern House): her feather train pools around her feet and the
  grounding reads less obviously broken. The gate quantity is measured on
  Idle1, the registered idle the home presentation also uses, so the
  offset is present in both presentations; on the home screen the pooled
  train (the lowest verts are train/feather verts) masks a ~9 cm sink
  that the battle street plane exposes. Also observed on the home shot,
  out of scope here: her model reads pale/washed-out against her
  portrait's richer tones (materials/lighting), and the Lantern House
  facade carries large glowing placeholder-like shapes (background art).
  Neither is acted on in this PR.

## This pass

1. **Probe** — a new edit-mode diagnostic test,
   `unity/Assets/Ranksurge/Tests/EditMode/OdetteGroundingProbe.cs`,
   following ModelQaTests' patterns (instantiate the generated prefab,
   `AnimationClip.SampleAnimation`, `SkinnedMeshRenderer.BakeMesh`).
   Per take in her pack, at fracs 0 / .25 / .5 / .75 / 1, it reports:
   the lowest baked vertex (renderer, vertex index, height), its
   dominant bone and full weight set, the same vertex's bind-pose
   height, and a CPU LBS re-evaluation of that vertex from the live
   bone transforms + bindposes (baked-vs-CPU delta separates "the bake
   data is offset" from "a bone pose is offset"). It also inventories
   the offset subset at Idle1 mid-clip (every vert baked more than
   2 native below the bind minimum, grouped by dominant bone) and the
   structural facts: renderer/mesh inventory, bindposes vs bones
   counts, null bones, duplicate bone names, out-of-range weight
   indices, blendshape count. The full table is written to the test
   output; the test asserts the gate's own residual math for odette
   (fracs 0 / 0.5 / 1, offset included), so it fails with the table
   attached until the fix lands and then stands as the regression test.
2. **Fix**, in the PR #162 plan's preference order:
   a. If the probe isolates a defective cluster/bind element repairable
      in the FBX, repair it with the repo's model tooling discipline
      and re-probe.
   b. Otherwise the measured `GroundOffsets` entry for odette,
      **+9.42 native units** (HunterModels.GroundOffsets, where
      anselm/ines already live), which zeroes the Idle1 residual
      (−9.4228 + 9.42 ≈ 0.000 of height, band untouched). Hunter3D
      applies the same offset at runtime.
3. **Verify**: CI edit-mode run on this branch — probe table read from
   the first run's log; after the fix, `HuntersStandOnTheGround` green
   and the full suite passing (208 pre-existing tests + the new probe).
   Local gate (CoreTests / GameCheck / UgsCheck) at 0 errors.

No design change: no model, outfit, weapon, or proportion changes, so
no character-description sync is needed (a GroundOffset is a grounding
correction of the Ines/Anselm kind, not a design change). The PR stays
UNMERGED for the owner's device verdict — per AGENTS.md, green CI alone
never calls a model done.
