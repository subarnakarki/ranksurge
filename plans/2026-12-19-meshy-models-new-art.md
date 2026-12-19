# Meshy models for the new art: Kai's six ranks and the seven bosses — 2026-12-19

**Version 1.3** (2026-12-19): CI's stretch gate failed kai-b 6231 (was 153), kai-c 2697, kai-s 957 and
kai-a 834. The fur cloak and the coat skirts were weighted to the thighs and arms, so the swinging limbs
dragged them. The new `tools/models/repair_cloak_weights.py` moves the thighs' weight on cloth well clear of
the leg onto the spine, then smooths every deform group (kai-a, kai-b, kai-s: 70 passes; kai-c: 100). New
scores: kai-b 109, kai-c 181, kai-a 137, kai-s 77, all inside the gate's allowance; kai-d and kai-e already
passed. Also from the independent review:
- The creature clips' hits now land on the game's damage frames (`MonsterModels.ImpactDelay`).
- Combo strikes return every bone they move to rest.
- The ant walks on a tripod gait, and the quadrupeds on a diagonal trot.
- The capture prop strip includes the boss props.
- The prop test fails when a boss prefab is missing.
- `merge_monster.py` drops repeated takes.
CI's edit-mode run on the first head failed `ModelQaTests.MonstersStayGroundedAndArticulated`: boss-drake's
attack/idle span was 1.113 against the 1.1 limit. The wing rotations in `rig_creature.py` were authored with
the wrong sign, so the strike raised the wings at impact. With the sign fixed, the ratio is 0.918, and the wings
beat down at impact and lift in Victory. The same run's `AttacksDipLikeTheSharedClip` failure (ines, 0.938) is
red on main too (run 50433710593), and ines is not touched here.
Still failing the gate: the removed Kai takes (ChargedGroundSlam, WeaponCombo, ShieldPushLeft), which
need an owner decision.
**Version 1.2** (2026-12-19): the goblin's cleaver and the orc's club are now Meshy generations, made by
Subarna through Claude in Chrome with Meshy agent credits (the API can only spend general credits). They
were made from crops of the bosses' battle art, then fitted with `tools/models/fit_prop.py`: 6k triangles,
grip at the origin, and tips on the same registered reach, so neither the code nor the test changed. The
banner followed in a second Chrome run, fitted the same way (8k triangles, pole bottom at the origin, top on
2.92). The wolf retexture is still pending.
**Version 1.1** (2026-12-19): built. What changed against 1.0, and why, is in "As built" at the end.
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

## As built (v1.1)

Subarna approved the deformation-safety plan ("okay do that"). In short: weapons as props, reduce
before rigging, cloth repair, small fixes, custom creature rigs, and the usual gate.

- **References:** Kai C and S were redone once each, because their arms were buried in the cloak
  (rule 2), at 9 cr each. Six references cost 72 cr in total.
- **Generation:** 30 cr per model, not the planned 20. 13 models cost 390 cr. The goblin's cleaver and
  the orc's mace and banner did not survive the A-pose generation.
- **Reduced before rigging:** the generations were 1.5–3.6 million triangles, and Meshy's rigger takes
  at most 300k. Each was decimated to 35k (40k for the creatures) in Blender, keeping its UVs and
  textures. The first pass decimated without welding the glTF's UV-seam splits, which opened gaps of
  up to 2 mm along every seam. Seven models (Kai's six ranks and the goblin) had been rigged on those
  meshes before this was caught. Their merges seal the gaps with `merge_hunter.py` /
  `merge_monster.py --weld 0.002`, and the rest were re-decimated with welded seams. Every shipped mesh
  is checked as one solid body plus its designed loose parts.
- **Rig and clips (humanoids):** Meshy's rigging now returns a 24-bone skeleton whose spine runs
  Hips > Spine02 > Spine01 > Spine. `merge_hunter.py` maps it to the mixamorig names (`BONE_MAP_24`).
  The CLI's animate takes one action per task, so the packs hold `anim-<Take>.fbx` files, and both
  merge tools now read those. All 10 humanoids carry the standard 15 clips. Kai's rig table now uses
  Attack / DoubleCombo / TripleCombo at every rank, since the older per-rank takes are not in the new
  packs. Cost: 5 cr per rig plus 39 cr per 13 clips.
- **Blender version:** the merge tools must run on Blender 4.2. On 4.4 and later, the FBX exporter bakes
  the active action into every clip (slotted actions), which froze every clip in the first test merge.
- **Custom creature rigs:** `tools/models/rig_creature.py`. It squares up the three-quarter-pose
  generations and builds a skeleton from measurements of each mesh. Legs hang from a ground-level root,
  so the feet stay planted. It uses heat weights with nearest-bone fill and authors 15 clips under the
  game's names. Wolf: 22 bones; ant: 25; drake: 28 (with wings). The wolf's breath puff was cut off
  before rigging. No credits.
- **Textures:** each model's own Meshy maps. Kai's old normal and metallic maps were baked for the old
  models' UVs, so they are replaced. The bosses gain normal and metallic-smoothness maps, which
  MonsterModelSetup already reads.
- **Boss props:** `tools/models/make_boss_props.py` builds `goblin-cleaver`, `orc-mace` and `orc-banner`
  (low-poly, painted atlas). They are registered in `MonsterModels.Props` and set up by WeaponPropSetup.
  MonsterModel3D attaches them (cleaver and mace on RightHand; banner upright behind the chest), and
  `MonsterModelTests.BossPropsExistAndMeasureTheirRegisteredTips` checks their size numerically.
- **Measured in Blender:** every model's idles keep the lowest point within ±0.07 of the ground (Meshy's
  combat stance crouch is the deepest), and heights run 1.80–1.92. Pose renders of idle, attack,
  combos, hit and walk show no tearing.
- **Credits:** 908 spent of the 918 at the start. Of that, 161 cr went on rigs and clips for the
  seam-gapped meshes; those were kept and sealed, not redone. 10 cr are left.

Not verified: the in-engine look. That covers prop grip alignment, banner placement, facing, scale in
the boss slot, and cloak and coat deformation at battle scale. In-engine captures and Subarna's device
verdict are the gate (CLAUDE.md: no screenshots, no merge).
