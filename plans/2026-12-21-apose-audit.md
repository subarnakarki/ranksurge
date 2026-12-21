# A-pose audit of the older hunters, and which to remake (2026-12-21)

**Version 1.0** (2026-12-21): first version. Subarna asked: "Review the older hunters that didnt have A pose in meshy and see if any are deformed", added "I know Odette looks very off", then "If we need to let's just regenerate and rerig the older hunter to have an a frame pose. Give me a prompt for all of them to generate". This is the audit and the remake list. The prompts are in [hunters/apose-remake-prompts.md](hunters/apose-remake-prompts.md). No Meshy credits are spent until Subarna says yes once the images are in.

## How it was checked

Main at 8fb447c, every hunter FBX in `unity/Assets/Ranksurge/Models/Hunters/`, Blender 4.2 (pip `bpy`):

1. **Bind pose.** Arm angle from the body and the smallest gap between the hand surface and the hips or thighs, as a fraction of height. A gap under about 1.5% means a hand rests on the body, which is where Meshy's rigger leaks weight (plans/2026-12-17-hunter-deformity-sweep.md).
2. **Weight leaks.** Count of leg vertices carrying hand or forearm weight, arm vertices carrying leg weight, and head vertices carrying arm weight.
3. **Stretch.** `tools/models/stretch_check.py roster-measure`: the game's own clips at 4 bones per vertex, as the roster check measures.
4. **Renders.** Each hunter at the worst frame of every clip the game plays (idles, Basic, Skill, Ultimate, HitReaction, Victory, Dead) plus a stretch pose with both arms raised and one leg out. Edges stretched past 2x are painted red. Sheets for the hunters below are in `plans/art/apose-audit/`.

The 13 hunters made from A-pose sheets on 2026-12-20 are the yardstick: their hands sit 4.7% to 9.7% of height clear of the body and most score 165 to 940.

## Result

| Group | Hunters | What shows |
|---|---|---|
| Remake in A-pose (17) | odette, mina, kofi, aya, dex, corvin, teo, amara, pip, brigid, haru, tavita, nadia, doha, lio, jax, ezra | Coats, jackets, aprons, skirts or sleeves tear into sheets when the arms move. All but kofi, lio and jax were generated with a hand or a weapon against the body. Mina, kofi and dex tear even in idle. Odette's left arm is baked raised with her fan at her head, and her feather train balloons between her legs. |
| Skirt or robe issue, not the pose (3) | coralie, eira, liv | Hands are already clear (liv and eira were made in A-pose), but a long skirt or tabard is weighted to both legs and balloons in Attack and Dead. A weight fix fits better than a remake. Liv scores 2872 and is not on `stretch_known.json`, so the roster check should flag her. |
| Mild, keep (6) | yuna, rin, calla, mirelle, ines, anselm | Some coat or skirt stretch in Attack. Scores 281 to 1081, the same range as the new A-pose hunters, so a remake would not clearly help. |
| Clean (11) | bao, diego, hollis, juno, lucien, mags, sera, silas, suki, toma, wren | Only the usual shoulder stretch when the arms go up. |

Stretch scores (game clips, 4 bones): kofi 9776, mina 6105, aya 5966, dex 5715, corvin 5361, teo 4658, amara 4221, pip 4092, brigid 4058, eira 3388, coralie 3005, liv 2872, haru 2530, tavita 2107, nadia 2040, doha 2035, lio 1904, jax 1357, ezra 1221, calla 1081, yuna 1004, rin 982, mirelle 897, juno 831, hollis 776, anselm 605, odette 564, silas 549, lucien 492, mags 386, diego 311, ines 281, toma 254, suki 122, bao 89, wren 78, sera 62.

Odette's score is low because her worst fault is not stretch: her raised fan arm is part of the mesh, so it stays posed by her head in idle while the rest of the arm follows the bones, and her feather train is one sheet with her legs.

## Remake pipeline (per hunter, as the 13 new hunters on 2026-12-20)

1. Subarna makes the A-pose sheet and the weapon sheet in Gemini from the prompts and drops them in `ranksurge/hunters/<id>/` on Drive.
2. Cut the sheet into front, side and back (`ranksurge-meshy/cut_sheets.py`), check each against the portrait.
3. Meshy multi-image to 3D (30 cr), remesh to 30k (5), rig (5), 13 clips (39): 79 credits. Weapon: multi-image (30) and remesh to 8k (5): 35 credits. Teo has no weapon prop (his gauntlets are worn).
4. Merge with `tools/models/merge_hunter.py`, fit the prop with `fit_prop.py`, register it in `HunterModels.HeldProps`, stretch gate, roster check, in-engine captures, Subarna's device check.

Estimate for all 17: 17 x 79 + 16 x 35 = **1,903 credits**. The balance was about 3,578 after the clips run on 2026-12-20 (not rechecked). Spending waits on Subarna's yes.

## Not changed here

No model, weight or code change. The skirt fixes for coralie, eira and liv and the `stretch_known.json` entry for liv are separate asks.
