# Kai's E-rank model from his new portrait

**Version 1.3** (2026-12-25): built, reviewed by a second agent, then repainted; waits for Subarna's look on a phone.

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
  tips dark (the rest after the review, below). Then `merge_hunter.py --weld 0.0001`, `author_clips.py kai-e` and `curl_hand.py kai-e`, as for the other Kai ranks.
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

**After the review** by a second agent, which found nothing that blocks: `agent-tools/glb_textures.py` rebuilds the three
textures and lifts the shine of cloth and hair from 13 to 72 (his other ranks: 85 to 103), and
`agent-tools/paint_hair_slivers.py` paints the skin-coloured hair tips dark. The Unity tests passed again on the
new textures, 407 of 407; the other checks do not read them.

| Also run on a Mac | Result |
|---|---|
| Battle, license card and client tests, design targets, client build and smoke test | all pass |
| Hunter roster stretch check | all 55 hunters pass |
| Deformation scan in the engine, 15 clips | none flagged |

**Repainted (1.3)** because Subarna found the model cheap-looking: one flat shine made cloth look like vinyl, the trousers were
nearly black and the face washed out. `agent-tools/bake_folds.py` maps the folds and edges of the full Meshy model, and
`agent-tools/paint_kai_e.py` paints them in, with colours closer to the portrait and a shine for each material (skin 62,
scarf 20, jacket 32, T-shirt 34, trousers 46, leather 84, hair 100, knee guards 125). This replaces the even shine above.
No Meshy credits. [Before and after](art/kai-e-model/repaint-before-after.jpg). On the new textures: Unity edit-mode tests
407 of 407, 15 clips in the engine, none flagged. The repaint has not had a second agent's review.

**In the engine**, on a Mac with the game's own lighting: [beside the portrait](art/kai-e-model/engine-beside-portrait.jpg),
[close, next to rank D](art/kai-e-model/engine-close-e-and-d.jpg), [in a fight](art/kai-e-model/engine-battle.jpg),
[every animation](art/kai-e-model/engine-every-animation.jpg).
Taken with `CaptureTests` in a scratch copy with four local changes: its own save, the real lighting instead of CI's cheaper
one, Kai alone in the fight, and `forceMatrixRecalculationPerRender` for the animation sheet. Without that last one the sheet
drew the body in one pose while the blade moved.

**Previews** without Unity: [poses beside the portrait](art/kai-e-model/poses-beside-portrait.jpg) (plain light, skin looks too
white), [game shading](art/kai-e-model/poses-game-shading.jpg), 
[face](art/kai-e-model/face-close.jpg).

**Known:** the mouth is straighter than the portrait's half-smile. `ScreensUi` in `CaptureTests` fails on a Mac on `main` too:
its own empty test picture is darker than its limit. The menu pictures themselves are fine.
