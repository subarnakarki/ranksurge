# Broken model regeneration: Nadia, Pip, Ines (2026-12-15)

## Why

The full stance audit (`~/workspace/your_files/hunter-stance-audit.md`, 611 clip
renders) found three models that no clip or idle change can fix:

- **nadia** — mesh malformed: idle is seated cross-legged on the ground, the
  lower body is a fused coat-and-legs cone in every clip (glides, never
  strides), and the left arm is grossly oversized.
- **pip** — mesh truncated at mid-thigh: no knees, shins or feet in any stance;
  the body ends in two stumps and hovers.
- **ines** — rig defect in every clip: both shins fold ~90° backward at the
  knee, feet pointing behind her; she never plants a foot (idle, walk,
  victory all hover).

## Fix

Regenerate all three from their portraits (the source of truth,
`~/workspace/ranksurge-art/new/hunter-<id>.png`) through the Meshy API, the
same pipeline as the batch-1/API imports:

1. Image-to-3D: `meshy-t3-preview` + `meshy-7`, target 15,000 quads (20 cr).
2. Render-verify the unrigged model against the portrait before spending more
   credits: identity, full legs with feet (pip), two separate legs and normal
   arms (nadia), straight legs (ines). Regenerate on a wrong result (max 3
   tries per hunter).
3. Rig: `unity_humanoid`, height 1.9 m (nadia, pip — same as their original
   rigs) / 1.7 m (ines — same as her shipped rig, keeps her game scale).
   Rigging (5 cr) includes the Walking/Running clips.
4. Animations: the standard 13 action_ids in two requests (clips-a:
   0, 4, 8, 11, 12, 17, 18, 89, 92, 105; clips-b: 178, 412, 466), 3 cr each.
5. Merge with `tools/models/merge_hunter.py` (28 bones, 15 clips expected;
   `--chest-sway` for ines and nadia, as in `ChestSwayIds`).
6. Render-verify animated poses on the merged FBX: Idle1 standing (legs
   visible, feet planted), Walking (strides, not glides), Attack. Ines's knees
   must bend forward; Pip must have complete legs; Nadia must stand on two
   separate legs with normal arms.
7. Re-measure each ModeledWeapon tip on the merged FBX (ines staff crystal,
   RightHand; nadia lantern, LeftHand; pip ice knife, RightHand) and update
   `HunterModels.cs` — a regenerated model moves the tip.
8. Replace `Models/Hunters/<id>/<id>.fbx` and `<id>-base.jpg` (2K base colour
   from the new GLB). The flat normal and neutral metallic-smoothness maps are
   content-independent placeholders and stay as they are.

New packs land in `~/workspace/api-models/<id>-v2/` with a `tasks.json`
recording gen/rig/clips task ids; the old packs stay untouched as fallback.

## Cost

64 cr per hunter (20 gen + 5 rig + 39 clips), 192 cr for the three, plus any
regeneration retries. API pool balance at start: 1,645 cr.

## Gate

Local builds: CoreTests, GameCheck, UgsCheck (0 errors). PR for separate
review; not merged by the author.
