# Review fixes — Game/presentation (2026-12-15)

The Game-side findings of the 2026-12-15 full game review (Core findings shipped in
PR #113). Two PRs: B1 is code-only; B2 replaces Ines's model.

## B1 — cutscene bosses, monster attack sync, breach-sheet note

### Cutscene bosses were still primitives
`CutsceneScreen.ShowMonster` built every story boss from `Monster3D` code primitives,
even though all seven real boss models shipped in PRs #105/#110. **Fix:** prefer
`MonsterModels.KeyFor(id, boss: true)` and stage a `MonsterModel3D` at the same spot,
height and facing; keep the primitive as a fallback for an id with no model. The Echo
bind effect and the idle tick follow whichever body is on stage.

### Monster damage landed before the strike
`UnitView.SkillImpactDelay` was hunter-only (0 for monsters) and `BattleScreen`
staging (the lunge that arrives on the contact frame) required `HasHunterModel`, so a
rigged monster's damage and effects fired the instant its clip started — about a
second before the visible hit — and melee monsters never stepped in. Monster slot
clips are the same Meshy library clips as the hunters' API rig (Attack / DoubleCombo /
TripleCombo), with the same measured impact frames. **Fix:** `MonsterModels.ImpactDelay`
carries those measured impacts (1.07 / 0.63 / 0.77 s), `MonsterModel3D.ImpactDelay`
divides by animator speed like `Hunter3D`, `UnitView.SkillImpactDelay` includes the
rig, and staging accepts a rigged monster (`HasRigModel`). Presentation only — the
Core battle outcome math is untouched.

### Breach sheet hid the tier-seal bonus
PR #112's 900-crystal bonus for sealing Medium/Hard wasn't mentioned anywhere until
the result panel paid it. **Fix:** the breach sheet for a tier's final breach shows
the bonus on that tier while it is still unclaimed.

### Deliberately untouched: Hollow Sun's pool
`GameData` Hollow Sun pool is `wraith, drake, wraith` — the only duplicated pool
entry. It may be deliberate weighting (the district blurb is wraith-heavy) and
changing it alters stage composition, so it stays as-is pending Subarna's call.

## B2 — Ines leaves the old model path
Ines is the last hunter on the pre-API model path: a 24-bone FBX with six clips
(Basic, Dead, Hit_Reaction, Idle, Skill, Ultimate) — no Victory (she scale-punches
instead of cheering), no Walk/Run, no idle variants. **Fix:** regenerate her from her
portrait through the Meshy API pipeline (gen → rig → the standard 13 clips),
import with `merge_hunter.py` like the other API hunters, verify the render against
her portrait, and move her `HunterModels` entry from the legacy table to `Api()`.
The legacy `Models/Ines` assets are removed once nothing references them.
