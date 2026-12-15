# Meshy API batch import (9 regenerated hunters)

**Version 1.3** · history:

- 1.3 (2026-12-14): Anselm and Bao imported, completing the 11. Their clips landed after the API credit top-up, so both join the shared clip library and the `Api()` slots, weapons in the mesh. The batch 1 merge script was never committed to the repo, so the merge ran on a replacement, `tools/models/merge_hunter.py`, committed with this PR and validated first on Sera's pack against PR 95's shipped file: same bones, clips and mesh, sampled poses identical, sway mask matching group by group. Anselm is 37,333 triangles, above the batch's 29k to 33k; nothing is decimated (batch 1 only decimated models over 80k). Bao's model was generated in a dynamic pose, so his rig still needs the in-engine check before his clips are trusted; he is not verified in-game.
- 1.2 (2026-12-14): PR 95 merged on Subarna's go.
- 1.1 (2026-12-14): PR 95 opened. Each model ships a flat normal map and a neutral metallic-smoothness map instead of running with `_UseMaps` 0, so it shades like the other hunters. The screenshot save no longer recruits the starters twice. CI green; waiting on Subarna's go.
- 1.0 (2026-12-14): first version, from Subarna's brief "Import the 9 API-generated hunter models". One PR, merged only on Subarna's go.

## What Subarna asked for

The 11 hunters whose Meshy web exports were wrong or missing were regenerated from their approved portraits through the Meshy API, checked render by render, rigged (Humanoid skeleton, 1.9 m) and given the standard clip set. Nine are ready now and replace whatever these names had before:

**Hunters (9):** sera, narae (model id `mina`), haru, pip, silas, jax, dex, suki, nadia.

Wire them like the previous batch: Idle as the idle, the animation audit's timing and speed rules (no spin cycles, damage on the impact frame, effects from the weapon tip or hand). Weapons are in the meshes this time, so no code-built weapons, except Narae's crystal top and green vine wrap, which her modeled staff lacks. Nothing for these 9 names comes from an older source. Anselm and Bao have models but no clips yet (API credits), so they stay on 2D card placeholders; Bao's rig gets a sanity check in-engine when his clips arrive. Acceptance: a team-screen shot of each of the 9, a battle shot showing facing and scale next to an already verified hunter, CI green. No merge without Subarna's go.

## Source

Drive `ranksurge > model-parts`: `hunter-<name>.part-NN` (sera 3, narae 4, haru 3, pip 4, silas 3, jax 3, dex 3, suki 3, nadia 4), joined in order and unzipped. Each pack holds a rigged mesh, two clip files, walking, running and a 2K base-colour texture. Silas's walking and running are the re-pulled 4.9 MB skinned files.

## Pipeline

1. **Merge (Blender):** the rigged mesh plus every clip file into one armature (rest poses match exactly), bones renamed to the `mixamorig:` names the game's sockets and sway use, clip actions kept and object-level keys dropped so the model stays upright.
2. **Slim (batch 1 script; for Anselm and Bao the replacement in `tools/models/merge_hunter.py`, see v1.3):** materials stripped, clip names normalized, sway mask painted (chest for adult women, hair, loose cloth). All 9 are 29k to 33k triangles, so nothing is decimated. 15 clips each: Attack, CombatIdle, Dead, DoubleCombo, HitReaction, Idle, Idle1, Idle2, RegularJump, Running, Skill1, Skill2, TripleCombo, Victory, Walking.
3. **Files:** `unity/Assets/Ranksurge/Models/Hunters/<model>/<model>.fbx` and `<model>-base.jpg` (2K). The packs carry no normal or metallic map, so each model ships a flat normal map and a neutral metallic-smoothness map (`<model>-normal.png`, `<model>-metallic-smoothness.png`, 1024) and shades like the other hunters.
4. **Older sources retire:** the batch 1 dex, jax and pip files are replaced; the older three-clip Haru, Narae, Sera and Suki models under `Resources/Models/` are deleted and leave the older-model table. Ines keeps hers.

## Clips and timing

All 9 share the same clip library, measured at 30 fps (impact = the frame where the weapon hand moves fastest):

| Slot | Clip | Impact (s) | Length (s) |
|---|---|---|---|
| Basic | Attack | 1.07 | 2.80 |
| Skill | DoubleCombo | 0.63 | 2.83 |
| Ultimate | TripleCombo | 0.77 | 4.33 |

Idles rotate through Idle1, Idle2 and CombatIdle. Skill2 turns the body about 650 degrees, so no slot uses it. DoubleCombo and TripleCombo twist and come back to face forward, and the import already strips the body turn, so every attack ends facing the enemy. The batch 1 Pip (Sword Judgment), Dex (Spell Cast, Weapon Combo) and Jax (Skill1, Weapon Combo) clips are not in the new packs, so those three move to the shared set.

## Weapons and effects

- Weapons are part of each mesh and follow the hand they are skinned to. The code-built weapon is skipped for these 9.
- A `weaponTip` socket sits at each weapon's measured tip (the farthest mesh point the weapon bone carries, at bind pose), on that bone. The swing trail runs from it. Hands: right for Sera, Narae, Pip, Suki; left for Silas, Jax, Dex, Nadia.
- **Haru:** his greatsword was skinned across his upper arm, shoulder, neck and head, so it stayed on his shoulder while he swung. The import binds the whole sword to his right upper arm and cuts the few faces where the blade was welded to his collar and hair, so it now swings with the arm in every clip (checked in Blender renders of Idle, Attack, DoubleCombo and TripleCombo).
- **Narae:** a glowing crystal at the staff's top and a green vine wrap along the shaft, built in code on her right hand.

## Sway

Chest sway for adult women: Sera, Suki and Nadia (Nadia was already listed). Narae is added too, though her robe has no chest region in the mask, so in practice it is hair and cloth only; the same holds for Nadia's coat. Pip stays out.

## Anselm and Bao

Imported in this PR (v1.3), the last two of the 11. Both take the shared clip library and the `Api()` slots, and their code-built weapons are skipped like the other 9: Anselm's golden censer hangs from his right hand (tip 0.3153, 0.4929, 0.3178) and Bao's rope dart is in his right hand (tip −0.0647, 0.4939, 0.3227), measured on the imported FBXs like the rest. Neither gets chest sway. Their packs are in Drive `model-parts` too (3 parts each).

Bao's model was generated in a dynamic pose rather than a bind pose. The rig and clips applied cleanly, but his rig is checked in-engine (this PR's capture shots, then on device) before his clips are trusted; he is not verified in-game yet.

## Checks

GameCheck, CoreTests and the capture job: a team-screen shot of each of the 9 and a battle shot of the new hunters beside an already verified hunter. For Anselm and Bao: a hunter-screen shot of each and a battle shot of each beside Kai, Eira and Odette.
