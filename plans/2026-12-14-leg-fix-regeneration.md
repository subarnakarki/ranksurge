# Leg-fix regeneration (Odette and Dex)

**Version 1.0** (2026-12-14): first version, from the roster audit Subarna asked for after PR 96's capture shots.

## What was wrong

A roster audit of the PR 96 captures found two hunters with defective legs:

- **Odette:** her batch 2 web model has its legs fused into a single column (confirmed on the source mesh by cross-section: one cluster at ankle height). Every pose she ships inherits it.
- **Dex:** his Meshy API model (PR 95) was generated from his approved portrait, which is a waist-up shot, so the generator invented the lower body as a folded, crouched mass. In the roster and in battle he reads as cut off at the waist.

## The fix

Both hunters were regenerated through the Meshy API and mesh-verified before import:

- **Odette:** regenerated from her approved portrait. Cross-sections of the new mesh show two separated legs at thigh, knee, shin and ankle. She joins the Meshy API batch: the shared clip library and the `Api()` slots, her weapon (her fans) in the mesh, and chest sway like the other adult women of the API batch (she was already in `ChestSwayIds`). This retires her web-only rig and with it the "Cherish Pop Dance" preset her old Skill slot used; her Skill1 and Skill2 are now the shared library's, like the other 11.
- **Dex:** regenerated from a new full-body standing reference drawn for this fix (same face, jacket, earpiece and rifle; the rifle is slung on his back in the reference, so it is slung on his back in the model). Cross-sections show two clean standing legs. He stays on the `Api()` slots with the shared clip library; only his model files and his measured weapon tip change.

Both hunters' card art (their approved portraits) is unchanged. Nothing else about either hunter changes: same ids, same skills, same stats.

## Sources

Local Meshy API packs (also in Drive `model-parts`): each holds a rigged mesh, two clip files, walking, running and the base-colour texture. Merged with `tools/models/merge_hunter.py` (the PR 96 replacement for the batch 1 script), Odette with `--chest-sway`, Dex without.

## Files

`unity/Assets/Ranksurge/Models/Hunters/<model>/` for `odette` and `dex`: `<model>.fbx` plus `<model>-base.jpg` (2K), `<model>-normal.png` and `<model>-metallic-smoothness.png` (1024, flat normal and neutral metallic-smoothness, like the rest of the API batch).

## Weapons

Tips are measured on the imported FBXs the same way as the rest of the API batch: the farthest point the weapon bone carries, at bind pose, in the model's own frame as a fraction of its height.

- **Odette:** she had no `ModeledWeapons` entry before (her web model's weapons were code-built). Her fans are part of the new mesh, so she gains an entry, measured on the new model.
- **Dex:** his old entry pointed at the v1 model's hand-held rifle muzzle. In v3 the rifle is slung on his back, so the entry is re-measured on the new model; see the PR description for what the measurement found and the judgement call it needed.

## Checks

Hunter model tests: the API batch grows from 11 to 12 (`ApiBatch` gains `odette`); the hunter totals do not move (Odette was already one of the 32 rig hunters, Dex was already in the batch). Capture shots: a hunter screen for each, and battles with each beside Kai, Eira, Odette and Sera (`BatchHunters` / `BatchTeams` in CaptureTests).

## v1.1 note (PR #98 review)

Odette was merged with `--chest-sway`, but her sway red channel came out empty: her mesh has
only 48 chest-bone-dominant verts, all inside the mask's body-hugging ramp start (max 0.103
against the 0.16 threshold — her corset hugs the torso chain). Her sway in practice is the
hair-and-cloth kind, the documented Narae/Nadia outcome, not a skipped step. Recorded here
after the PR #98 review flagged that the plan said "chest sway like the other adult women"
without this detail.
