# Full-length regeneration batch 2: Diego, Gunho, Jax, Rin, Sera, Tavita, Toma, Yuna (2026-12-15)

## Why

The portrait audit (all 43 portraits viewed) found eight portraits that are not
full length: the figure's legs reach the bottom edge but the feet are cut off
by the frame — diego, gunho, jax, rin, sera, tavita, toma, yuna. Subarna's
instruction: "Generate new portrait for anyone that doesn't have a full length
and then generate models." Batch 1 (separate PR) covers the mid-thigh and
waist-up crops; this batch covers the feet-cut-off eight.

## Fix

Per hunter, the same pipeline as the broken-model regeneration
(`plans/2026-12-15-broken-model-regen.md`):

1. Full-body portrait: edit/extend `~/workspace/ranksurge-art/new/hunter-<id>.png`
   into a full-length portrait (same character, face, hair and outfit;
   complete legs AND feet/footwear fully in frame; standing pose; house
   style). Saved to `~/workspace/api-models/<id>-v2/portrait-fullbody.png`;
   the original portrait file is NOT replaced. Viewed before use; one retry
   on identity drift.
2. Image-to-3D from the full-body portrait: `meshy-t3-preview` + `meshy-7`,
   target 15,000 quads (20 cr). Render-verify the unrigged model (identity,
   complete legs/feet) before spending more; max 2 tries.
3. Rig: `unity_humanoid` (5 cr, includes Walking/Running), height matched to
   the shipped pack (diego 1.6 m, doha 1.6 m, jax 1.9 m, rin 1.6 m,
   sera 1.9 m, tavita 1.6 m, toma 1.6 m, yuna 1.6 m — jax and sera keep the
   1.9 m of their documented API rigs, the rest match their shipped bounds).
4. Animations: the standard 13 action_ids in two requests (clips-a:
   0, 4, 8, 11, 12, 17, 18, 89, 92, 105; clips-b: 178, 412, 466), 3 cr each,
   PLUS the library actions behind the custom slot clips these hunters
   already use, so their `HunterModels.cs` rig entries keep working:
   - diego: +219 Right-hand Sword Slash (his Skill slot)
   - doha (Gunho): +199 Weapon Combo (Skill), +220 Shield Push Left (Ultimate)
   - rin: +73 Fast Lightning (her Ultimate)
   - toma: +128 Heavy Hammer Swing (Skill), +127 Charged Ground Slam
     (Ultimate — one of the ultimates Subarna named)
   The extra takes are renamed to the game's clip names by a CLIP_MAP
   superset in a working copy of `tools/models/merge_hunter.py` (the repo
   tool is untouched; the standard mappings are unchanged).
5. Merge with `merge_hunter.py` (28 bones, 15+ clips expected;
   `--chest-sway` for rin, sera, yuna per `ChestSwayIds`).
6. Render-verify animated poses on the merged FBX: Idle1 standing (feet
   planted), Walking (real stride), Attack.
7. Re-measure ModeledWeapon tips (jax torch-mace, LeftHand; sera lightning
   greatsword, RightHand) on the merged FBX and update `HunterModels.cs`.
   Data changes beyond the tips, both forced by the API clip set:
   - diego: idle rotation drops "Idle3" (a 10 s web-only take with no API
     library equivalent) → {Idle1, Idle2, CombatIdle}, the Api() set. His
     slot clips and timings are unchanged.
   - yuna: Rig fps 60 → 30. Her shipped pack is the shared library baked at
     60 fps; the API bakes at 30 fps. Her slot clips and second-based
     timings are unchanged (they already equal the standard values).
8. Replace `Models/Hunters/<id>/<id>.fbx` and `<id>-base.jpg` (2K base
   colour from the new GLB). Gunho's model id is `doha`. The flat normal
   and metallic-smoothness placeholders stay.

## Cost

64 cr per standard hunter (20 gen + 5 rig + 39 clips); diego and rin 67 cr
(one extra action), doha and toma 70 cr (two extra actions). Total 530 cr
plus any generation retries. API pool balance at start: 1,401 cr (shared
with batch 1, which is spending from the same pool).

## Gate

Local builds: CoreTests, GameCheck, UgsCheck (0 errors). PR for separate
review; not merged by the author.

## Outcome (2026-12-15)

All eight hunters regenerated and imported. Every full-body portrait passed
identity review on the first try except Gunho's, whose first extension closed
the honeycomb dome into a full oval around him; the retry kept the dome as a
partial arc behind the shield (as in the original) and is the version used.
Every unrigged model passed render review on the first generation — no Meshy
retries. All merges: 28 bones; animated Idle1 / Walking / Attack renders
verified per hunter (standing with feet planted, real walking stride, attack
lunge). The custom slot clips' frame ranges on the new packs match the
shipped packs exactly (RightHandSwordSlash 46, WeaponCombo 111,
ShieldPushLeft 72, FastLightning 326, HeavyHammerSwing 56,
ChargedGroundSlam 91 frames at 30 fps), so every existing slot timing in
`HunterModels.cs` carries over unchanged.

- **diego — DONE.** Portrait: kneeling stance cropped at the knees → standing
  full-length, same face, red jacket, twin swords. Gen
  `01a27af4-0746-706c`, rig `01a27afb-69f2-7227` (1.6 m), clips
  `01a27afe-c87f` / `01a27aff-1ba4` (+219). Merged 29,756 tris, 16 clips
  incl. RightHandSwordSlash. Idle rotation drops Idle3 as planned. 67 cr.
- **doha (Gunho) — DONE.** Portrait: cropped at the shins → full-length
  (retry, see above). Gen `01a27af4-1f2d-73ac`, rig `01a27afb-704c-765a`
  (1.6 m), clips `01a27afe-d002` / `01a27aff-2592` (+199, +220). Merged
  34,169 tris, 17 clips incl. WeaponCombo and ShieldPushLeft. Known visual
  change: the translucent honeycomb dome generated as a solid honeycomb
  shield face fused over the tower shield — bulky, reads as an oversized
  tower shield; flagged for Subarna's device verdict. 70 cr.
- **jax — DONE.** Portrait: cropped at the shins → full-length, same apron
  and torch-mace. Gen `01a27af4-338b-764b`, rig `01a27afb-771a-701e`
  (1.9 m), clips `01a27afe-d5df` / `01a27aff-2d9e`. Merged 31,047 tris,
  standard 15 clips. Torch-mace tip re-measured on the new model:
  (-0.2318, 0.9785, 0.1683), `HunterModels.cs` updated. 64 cr.
- **rin — DONE.** Portrait: cropped at the shins → full-length, same purple
  hair, coat and twin lightning daggers. Gen `01a27af4-4cda-772d`, rig
  `01a27afb-7cf8-7548` (1.6 m), clips `01a27afe-dc17` / `01a27aff-34c6`
  (+73). Merged 30,389 tris, 16 clips incl. FastLightning; merged with
  `--chest-sway`. 67 cr.
- **sera — DONE.** Portrait: cropped at the knees → full-length, same silver
  hair, white-and-navy coat, lightning greatsword. Gen
  `01a27af4-67fb-753c`, rig `01a27afb-915b-749b` (1.9 m), clips
  `01a27afe-fb2e` / `01a27aff-520e`. Merged 30,443 tris, standard 15 clips,
  `--chest-sway`. Greatsword tip re-measured: (-0.0603, 0.7513, 0.1932),
  `HunterModels.cs` updated. 64 cr.
- **tavita — DONE.** Portrait: cropped at mid-thigh → full-length, same
  beard, tattoos, bomber jacket and spiked war club (the club reads small
  in the bind pose, resting on his shoulder). Gen `01a27af4-8450-756c`,
  rig `01a27afb-984e-739d` (1.6 m), clips `01a27aff-031c` /
  `01a27aff-58b9`. Merged 28,785 tris, standard 15 clips. 64 cr.
- **toma — DONE.** Portrait: cropped at the knees → full-length, same orange
  hi-vis jacket and steel gauntlets. Gen `01a27af4-a3eb-77dd`, rig
  `01a27afb-9f1f-70fe` (1.6 m), clips `01a27aff-0e10` / `01a27aff-626d`
  (+128, +127). Merged 27,879 tris, 17 clips incl. HeavyHammerSwing and
  ChargedGroundSlam — his Subarna-named ultimate is preserved. 70 cr.
- **yuna — DONE.** Portrait: cropped at the shins → full-length, same
  ponytail, corset armor, katana and scabbard. Gen
  `01a27af4-bd6b-714a`, rig `01a27afb-a9a3-77ee` (1.6 m), clips
  `01a27aff-149d` / `01a27aff-6834`. Merged 31,880 tris, standard 15 clips,
  `--chest-sway`. Rig fps 60 → 30 in `HunterModels.cs` (the API bakes the
  shared library at 30 fps; her second-based timings are unchanged). 64 cr.

Credits spent: 530 (160 gen + 40 rig + 330 clips), exactly the plan's
estimate; the pool was topped up mid-batch and batch 1 spends from the same
pool. Packs and task records: `~/workspace/api-models/<id>-v2/`.
