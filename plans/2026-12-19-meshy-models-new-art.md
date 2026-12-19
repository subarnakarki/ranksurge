# Meshy models for the new art: Kai's six ranks and the seven bosses — 2026-12-19

**Version 1.0** (2026-12-19): first version. Subarna asked: "lets build the meshy models for these
now. Use the meshy connector or API. for non humanoid bosses use custom rigging and bones and
animations". This follows PR #174, which replaced Kai's six portraits and all seven boss images, so
every one of these 3D models now disagrees with its art.

## Scope (13 models)

| Model key | Source image (PR #174) | Body plan | Rig |
|---|---|---|---|
| kai-e, kai-d, kai-c, kai-b, kai-a, kai-s | `kai-cutin.png`, `kai-{d,c,b,a,s}-cutin.png` | humanoid | Meshy `unity_humanoid` |
| boss-goblin | `goblin-boss.png` | humanoid | Meshy `unity_humanoid` |
| boss-golem | `golem-boss.png` | humanoid | Meshy `unity_humanoid` |
| boss-orc | `orc-boss.png` | humanoid | Meshy `unity_humanoid` |
| boss-demon | `demon-boss.png` | humanoid (robed) | Meshy `unity_humanoid` |
| boss-wolf | `wolf-boss.png` | quadruped | **custom skeleton, Blender** |
| boss-ant | `ant-boss.png` | many-legged hunched insect | **custom skeleton, Blender** |
| boss-drake | `drake-boss.png` | winged quadruped with a tail | **custom skeleton, Blender** |

The keys, folders and registries stay the same (`HunterModels.KaiModels`, `MonsterModels`), so the
game picks up the new files without any wiring change, except where a measurement below requires one.

## Pipeline

All work packs stay outside the repo, in the session scratchpad. Only the final FBX and textures
are committed.

1. **Kai references (2D, Meshy image-to-image).** The portraits are dynamic scene paintings. Each one
   becomes an A-pose, full-body, plain light-gray reference that keeps the outfit and identity of that
   rank, **with empty hands**: Kai's chain blade is the per-rank prop (`kai-blade-*`), so a blade in
   the mesh would ship two weapons (CLAUDE.md rule 12). Each reference is checked against its
   portrait before any 3D spend.
2. **Generate (image-to-3d, API pool).** Textured. Humanoids use the A-pose mode. Kai is generated
   from the step 1 references; bosses from their battle art, which is already full-body on light gray.
   Before any further spend, an unrigged render check covers identity against the art, separate legs,
   feet present and the weapon present (bosses). At most 2 generation tries per model.
3. **Rig and animate humanoids.** Meshy `unity_humanoid` (Kai 1.9 m like his shipped packs; bosses at
   their shipped heights), then the standard 13-action library in two animate calls, the same as the
   2026-12-17 regen (clips-a `[0, 4, 8, 11, 12, 17, 18, 89, 92, 105]`, clips-b `[178, 412, 466]`).
   Merge with `tools/models/merge_hunter.py` (Kai) or `tools/models/merge_monster.py` (bosses).
4. **Custom rig for the non-humanoid bosses (Blender, `bpy` 5.3).** Meshy's rigger has only the
   humanoid template, which folded the old wolf into a blob and refused the ant (rule 8). Instead, each
   of these three gets its own armature built to its body plan in a new committed tool,
   `tools/models/rig_creature.py`, with automatic skin weights:
   - wolf: spine chain, neck and head, jaw, four 3-bone legs, tail chain;
   - ant: thorax and abdomen chain, head, mandibles, six 3-bone legs, two blade forelimbs, antennae;
   - drake: spine, long neck and head, jaw, four legs, two 3-bone wings with membrane spread, tail chain.
   Clips are authored in code on that armature, under the take names the monster pipeline already
   plays: Idle, Idle1, Idle2, CombatIdle, Attack, DoubleCombo, TripleCombo, HitReaction, Dead,
   Victory, Walking, Running, plus the remaining standard names as holds. Every clip is root-locked
   and returns to the rest pose (rule 10).
5. **Intake checks (every model).** Stored pose normalized; height and grounding measured in Blender
   against the roster conventions (rules 3 and 4); weapon islands rigidified to one bone (rules 6, 12);
   every slot clip present (rule 5, `HunterModelTests` and `MonsterModelTests` in CI); Kai's in-mesh
   blade remnants checked and stripped; Blender pose renders of idle and attack beside the source art
   for review.

## Cost (Meshy API pool)

These are estimates from the 2026-12-17 regen's measured charges; the actual charge is reported per task.

- Humanoid: 20 (generate) + 5 (rig) + 39 (13 clips) = 64 cr × 10 = **640 cr**.
- Custom-rigged creatures: 20 (generate) × 3 = **60 cr** (rig and clips are made locally).
- Kai references: 6 image-to-image calls, price per the Meshy price list at run time.
- Plus at most one retry per model where a render check fails.

The balance is checked before the first paid call, and no credits are bought: a shortfall is
reported, not filled. The API pool and the web pool are separate, and this job uses the API pool only.

## Gate

- **No screenshots, no merge** (CLAUDE.md): this session has no Unity licence, so the in-engine
  captures (idle and attack, front, battle scale, beside the portrait) come from the CI capture job
  or the owner's editor before merge. Blender renders are review aids, not the gate.
- Local gate: CoreTests, GameCheck and UgsCheck build with 0 errors. CI runs the edit-mode model tests.
- Independent review by a different agent, then Subarna's device verdict. A model is never called done
  on renders alone.

## Known risks

- Custom-rigged creatures use automatic weights; wing membranes and the ant's leg cluster may need
  weight cleanup after the first pose renders.
- Kai's per-rank blade props were sized to the old models' hands; tip sockets are re-measured on the
  new FBXs.
