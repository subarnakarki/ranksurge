# Monster and boss model import — real Meshy models replace the primitive bodies

2026-12-14 night, at Subarna's word ("Do the import and all work needed to get them
into the game"). Until now every monster in battle was a Monster3D: creatures built
from spheres and capsules in code. The Meshy batch (generated, rigged and clipped
earlier the same day) now replaces them wherever a real model exists.

## What lands

- **Models**: 11 merged FBXs + base textures under `Models/Monsters/<key>/` —
  regulars demon, drake, golem, orc, wraith; bosses boss-ant, boss-demon,
  boss-drake, boss-golem, boss-orc, boss-wolf. Merged with the new
  `tools/models/merge_monster.py` (the hunter merger's sibling: no bone rename —
  five creatures are on Meshy's generic skeleton and each model plays its own
  clips — and no sway mask, which is hunter-only). 15 clips each (the standard
  13 plus Walking/Running), 30–39k tris.
- **Textures**: base colour only. The Meshy GLBs carry no normal or
  metallic/roughness maps, so the models run the hunter body shader with
  `_UseMaps` off, like the hunters' unmapped path. (For the humanoid-rigged
  creatures — demon, golem, orc and their bosses — some clip files carry curves
  for five leaf "End" bones the rigged export doesn't have; those bones carry no
  skin weight and the curves simply don't bind. All deformation bones match.)
- **Registry**: `MonsterModels` — the key set, `KeyFor(id, boss)` (boss model for
  boss units and Echoes, else the regular model, else null), the shared idle
  variants and the standard slot clips.
- **Setup**: `MonsterModelSetup` + `MonsterModelImporter`, mirroring the hunter
  rig path (controller + prefab per model at `Resources/Models/Monsters/<key>`),
  except the FBXs import as **Generic** — no humanoid avatar mapping fits a
  drake or a wraith, and none is needed. `ProjectSetup` runs it beside the
  hunter setup. The controller mirrors the hunters' (idle rotation via
  IdlePhase/IdleSpeed, one-shots returning to Idle), so `HunterIdle` and
  `HunterRootLock` drive monsters unchanged. All slot clips play at speed 1:
  battle timing never reads monster clip lengths (SkillImpactDelay stays
  hunter-only), so the clips are pure presentation and damage timing is
  exactly as before.
- **Runtime**: `MonsterModel3D` (loads the prefab, builds the body material,
  normalizes to the unit's height, plays Attack/Skill/Ultimate/Hit/Death/
  Victory by trigger) and the UnitView wiring: a unit with a real model uses
  it instead of Monster3D, takes the hunters' stance facing (real models face
  +Z; the primitive bodies face −Z), ticks, flashes and knocks like a 3D
  hunter, waits out the death fall before dissolving, and hides on death.

## What deliberately stays primitive

- **Regular ant** (Meshy's rigger refused the quadruped; only its boss rigged),
  **regular wolf** and **goblin** (no models were generated for them) keep
  their Monster3D bodies, as do all goblin bosses. Boss units of the six
  covered species use the boss models; Echoes of them do too (without the
  code-built DressBoss gear, which belongs to the primitive bodies).
- **Cutscenes** keep Monster3D for now: CutsceneScreen's staging was tuned
  around the primitive boss, and swapping it is its own change.

## Verification

Blender stills of merged models against their review renders (demon and wraith
checked before shipping, one per skeleton family), the new MonsterModelTests
(every registered model loads; the KeyFor mapping incl. the ant/wolf/goblin
gaps), and the full edit-mode suite in CI. On device, Subarna's verdict is the
gate — above all facing (the +Z stance assumption) and scale in the boss slot.
