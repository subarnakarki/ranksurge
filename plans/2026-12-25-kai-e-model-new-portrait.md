# Kai's E-rank model from his new portrait

**Version 1.0** (2026-12-25): plan, before any credits or asset changes.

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
