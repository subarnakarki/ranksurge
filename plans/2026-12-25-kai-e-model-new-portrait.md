# Kai's E-rank model from his new portrait

**Version 1.1** (2026-12-25): built, waits for review and Subarna's look on a phone.

Subarna, 2026-12-25: "lets regenerate kais E ranks model in meshy. it's currently using a model from an outdated portrait"

## Why

`kai-e` was built on 2026-12-19 from the portrait where Kai looks worried. `kai-cutin.png` was replaced on 2026-12-25 with the
version Subarna picked: a steady half-smile, a cleaner jacket and warm brown boots. The outfit is otherwise the same. This
replaces the line "his D to S pictures and his models stay" in the [anime backdrops plan](2026-12-25-story-and-anime-backdrops.md)
for the E model only.

## Steps

1. **A-pose sheet** from `kai-cutin.png`, front, true side and back, plain light grey, in the game's painted look. Arms 30 to 45
   degrees out, hands empty and clear of the body, legs apart, whole body with boots. No blade, because the blade is a prop
   (rule 12). The chain round his right wrist stays, without the loose end. No brand marks (rule 13).
2. **Subarna approves the sheet** before any 3D credits are spent.
3. **3D model** in Meshy from the three views, A-pose, textured. Checked before rigging: face and outfit against the portrait,
   separate legs, both hands and boots whole.
4. **Reduce to about 35,000 triangles** with welded seams, then Meshy's humanoid rig and the same clips as today.
5. **Merge** with `tools/models/merge_hunter.py` on Blender 4.2 under the same file names, so no game code changes. The rank E
   blade, its grip and size are checked again on the new hand.
6. **Checks:** height, grounding, every clip present, stretch gate, `ModelQaTests` and `HunterModelTests`, the C# checks.
   The files keep their `.meta` files.
7. **Previews** of the shipped files: idle and attacks, front, at battle scale, beside the portrait, with the blade. Then a pull
   request, a review by another agent, and Subarna's look on a phone.

## Cost, from the 2026-12-19 run (API pool)

| Step | Credits |
|---|---|
| Sheet | 9 to 12 a try |
| 3D model with textures | 30 |
| Rig | 5 |
| 13 clips | 39 |
| **One clean pass** | **about 86** |
| **Limit, with one retry of the sheet and of the model** | **130** |

Nothing is bought. If the balance is too low, the work stops and says so.

## As built (1.1)

- Subarna approved the first sheet, and the first 3D model was kept. **83 credits** from the API pool: sheet 9, model 30, rig 5,
  13 clips 39. Balance after: 434.
- `tools/models/reduce_glb.py` took the model from 1.5 million to 35,000 triangles and painted most of the skin-coloured hair
  tips dark. Then `merge_hunter.py --weld 0.0001`, `author_clips.py kai-e` and `curl_hand.py kai-e`, as for the other Kai ranks.
- The new rig stretched the jacket at the armpits: 162 stretched edges against 45 on the old model.
  `tools/models/smooth_armpits.py` spreads the weights there and brings it to **31**. More smoothing made it worse.
- `HunterGrips.cs`: only the `kai-e` row changed. `grips_cs.py` also shifted six other hunters by about a
  millimetre, unrelated to this change; those rows were left as they were.

| Check | Result |
|---|---|
| Clips | all 15 |
| Feet off the ground in idle | 0.0006 (old model 0.0003) |
| Attack height against idle | 0.973 (old model 0.972) |
| Unity edit-mode tests, on a Mac | 407 of 407 |
| Core tests, GameCheck, UgsCheck | 350 of 350, 0 errors, 0 errors |

Previews of the shipped files, not in-engine screenshots: [poses beside the portrait](art/kai-e-model/poses-beside-portrait.jpg)
(plain light, skin looks too white), [poses in the game's shading](art/kai-e-model/poses-game-shading.jpg),
[battle scale](art/kai-e-model/battle-scale.jpg), [face](art/kai-e-model/face-close.jpg).

**Known flaws:** a few skin-coloured hair tips are left by the ears and at the nape, seen only close up. The mouth is straighter
than the portrait's half-smile.
