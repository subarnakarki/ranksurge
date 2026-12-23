# Animation and camera review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Every attack should start from where the fighter stands, reach its target when the damage lands, and settle
back without a jump. The camera should show every fighter whole on every screen shape the game supports.

**How this was checked.** By reading the code with the `unity-animation` and `camera-systems` guides, and by measuring
the model files. Unity cannot run here, so nothing was seen moving in the engine. Every claim is marked:

- **[Code]** read in the code, or arithmetic on its constants.
- **[Measured]** computed here. All 28 monster and 55 hunter files were loaded with three.js (the `agent-tools` loader),
  their attack clips stepped at 60 frames a second, and the hips, hands and front of the body tracked, scaled to battle
  height. Camera numbers come from a small copy of the camera fit, using typical body widths rather than each model's.
- **[Judgement]** how it probably looks. Needs a capture or the owner's phone.

Paths are under `unity/Assets/Ranksurge/Scripts/`.

## In short

Hunters are in good shape. **The problems are in the monsters.** Their clips are played as if every model shared one set
of moves that start on the spot, and that is not so:

1. On seven regular monsters and four of the seven bosses, the skill clip starts 2 to 4 m **behind** the monster, so
   it jumps backwards and strikes from there.
2. The Canal Lurker and Dockfang Hound pounce 5 to 8 m, about 0.4 s of clip time **after** their damage has landed.
3. Monsters keep swinging for a second or more after the hit, even once they are back home.
4. Monsters never turn to face who they attack, and can be up to 86 degrees off.

Three hunter ultimates also strike one enemy without closing in. Phones frame every tested fight cleanly. On 3:4 tablets
and unfolded phones, a boss's head goes under the boss card.

## What exists today

- Controllers are generated from code. Any attack, hit or death can start from any state on a trigger, plays once and
  blends back to idle over 0.3 s **[Code]** (`Editor/HunterModelSetup.cs:149-169`, `Editor/MonsterModelSetup.cs:111-125`).
- Hunters leave an attack 0.8 s after contact (`Game/HunterModels.cs:585-588`). Monsters leave at 95% of the clip
  (`Editor/MonsterModelSetup.cs:124`) **[Code]**.
- Damage timing is per hunter and per clip (`Game/HunterModels.cs:577`). For monsters it is one number per slot for all 28
  models: basic 1.07 s, skill 0.63 s, ultimate 0.77 s (`Game/MonsterModels.cs:135`). Both are divided by the clip speed,
  up to 1.6x while acting **[Code]**.
- The screen moves the fighter: a small lean back, then a dash that ends on the contact frame, at least 3.2 m from the
  target (`Game/BattleScreen.cs:664`, `Core/BattleLayout.cs:223-238`) **[Code]**.

## Findings, by player impact

### 1. Monster skills jump backwards before they strike (real bug)

**Problem.** The shared skill clip (`DoubleCombo`) was made with the body starting well behind its own origin and walking
forward. Played on a monster, the body moves back 2 to 4 m in a 0.1 s blend, then strikes from there.

**Evidence [Measured].** Hips position compared with idle, in metres at battle height (minus is behind):

| Model | Skill starts at | At contact | Skill |
|---|---|---|---|
| Iron Colossus (golem boss) | -3.9 | -3.3 | Quake |
| Rift Sovereign (demon boss) | -3.9 | -3.4 | Hellfire |
| Crimson Warlord (orc boss) | -3.8 | -3.3 | War Sweep |
| Goblin Warlord (goblin boss) | -3.2 | -2.7 | Rampage |
| Red Orc | -2.5 | -2.3 | War Sweep |
| Stallskulk, Rivetling, Orrery | -2.3 | -2.0 | their skills |
| Strongbox, Rift Imp | -2.1 | -1.8 | their skills |
| Tower Golem | -2.0 | -1.7 | Quake |

The raw file agrees when read with the repo's own Python reader: the Iron Colossus's hips start the skill 139 units away
from idle, on a 190-unit body. For skills that dash in (Quake, War Sweep, Vault Slam), the dash and the jump back cancel out.

The ultimate clip (`TripleCombo`) has the opposite fault: on the same body type it ends 2.4 to 4.8 m **forward** and slides
back in 0.3 s. No regular monster or boss of that type has an ultimate, but Echoes with one, such as Orrery's, would show it.

**Why it is not already handled [Code].** The import asks for root movement to be locked
(`Editor/HunterModelSetup.cs:199-208`). Monsters are imported as Generic with no root bone named
(`Editor/MonsterModelSetup.cs:200`), so by Unity's rules there is no root for that setting to act on. The 2026-12-15 check
that called clip travel harmless looked at hunters, which use a different rig type.

**Fix.** In a script, shift each affected skill clip by a constant amount so its first frame stands where idle stands. A
constant shift adds no foot sliding. Do finding 3 with it, or the walk forward stays visible. Add a test that every
monster attack starts within 0.3 m of idle.
**Effort** M. **Risk** low to medium: the model files change, so captures are needed. **Confirm first** with one in-engine
capture of the Iron Colossus's Quake, since this was measured outside Unity.

### 2. Lurker and Dockfang pounce after their damage lands (real bug)

**Problem.** These two use a cat pounce as their basic attack, but share the 1.07 s contact time measured on a punch.

**Evidence [Measured].** At 1.07 s both are still crouched back. The leap peaks at 1.47 s: 0.40 s of clip time late, or
0.25 s at full acting speed.

- **Dockfang** ("Maul", up close): its front is 1.1 m ahead of its feet when the damage lands, with the target 3.2 m or
  more away. It then leaps 5.0 m, through the hunter, and slides back.
- **Lurker** ("Frost Spit", a **ranged** attack, `Core/GameData.cs:661`): it spits, then throws itself 7.6 m into the team
  and is home again about 0.3 s later. Its skill clip is a pounce too, but a short one.

**Fix.** Lurker: use a clip that stays in place, such as its roar, for the ranged basic. Dockfang: allow a contact time per
model in `MonsterModels.ImpactDelay`, set 1.47 s, and take the travel out of the clip, since the screen already does the dash.
`BattleScreen.cs:781` caps the wait at 0.8 s of real time, so also start the clip later, as hunters do.
**Effort** M. **Risk** low.

### 3. Monsters keep swinging long after the hit

**Evidence.** Clip time left between contact and the exit **[Measured]**: on the shared body type, basic 1.6 s, skill
2.1 s, ultimate 3.4 s. On the hand-made rigs, 0.8, 1.8 and 2.6 s. Even at 1.6x, that is 1.0 s for a basic and 1.3 s for a
skill. After contact the screen allows only the effect, 0.3 s to walk home and a 0.2 s gap
(`Game/BattleScreen.cs:794`, `809`), so the monster throws its second punch at home, at nobody, while the next fighter
acts **[Code]**. This happens on almost every monster turn.

A side effect: an attack cannot restart itself (`Editor/MonsterModelSetup.cs:122`). A monster that acts twice in a row
with the same move can have its second swing start late while the damage keeps its time. The margin is under 0.2 s
**[Judgement]**.

**Fix.** Use the hunters' rule: leave 0.8 s after contact. The multi-hit clips lose their later swings, which deal no
damage anyway. **Effort** S. **Risk** low: animators only, no model files.

### 4. Monsters never turn toward their target

**Evidence [Code].** `UnitView.Face` returns at once unless the unit is a hunter (`Game/UnitView.cs:688`). The dash still
moves monsters toward the target, so they slide in sideways. Angle between a monster's stance and each hunter
**[Measured]** from the slot tables:

| Attacker | Front-left | Front-right | Back corner | Back inner |
|---|---|---|---|---|
| Front enemy | 53 | 29 | 85 | 86 |
| Second enemy | 26 | 2 | 69 | 59 |
| Third enemy | 13 | 33 | 51 | 10 |
| Fourth enemy | 11 | 27 | 37 | 4 |
| Boss | 8 | 15 | 62 | 41 |

**Fix.** Let `Face`, `StepTo` and `ReturnHome` turn whichever 3D model the unit has, with the easing hunters use.
**Effort** S. **Risk** low. Check wide bodies (drake, Hive Soldier) for wings passing through a neighbour.

### 5. Three single-target ultimates hit from across the field

**Evidence [Code].** A hunter only dashes when the effect is in `MeleeFx` (`Game/BattleScreen.cs:649`). The older dash inside
each effect is switched off for 3D models (`Game/SkillFx.cs:102-113`). These two are missing from the list:

- `topper-nova`: Estelle's **Topper Nova** (`Core/GameData.cs:509`). The effect's own note says she thrusts and it goes
  nova on the target, but she thrusts at home and the enemy bursts.
- `rampage`: Diego's **Final Take**, "a spinning stunt finish on one enemy" (`:273`), and Wren's **Widow's Descent**
  (`:482`). This effect is the boss roar, so the damage also lands 0.71 s after contact (`Game/SkillFx.cs:350-364`),
  when the hunter is already settling.

**Fix.** Add `topper-nova` to `MeleeFx`. Give the two `rampage` ultimates a single-target strike effect that lands on
contact and dashes; `meteor-fist` is the nearest existing one. Leave the bosses' Rampage alone.
**Effort** S. **Risk** low.

### 6. Tablets and unfolded phones: bosses go under the boss card

**Evidence [Measured].** The fit keeps heads below 0.83 and feet above 0.21 of the screen height, on every shape
(`Core/BattleLayout.cs:28-30`). The interface has a fixed height for a fixed width, so it fills more of a squarer screen.
With a boss, the header takes 410 units and the skill tray 380 (`Game/BattleScreen.cs:1079`, `439`).

| Screen | Clear band | 5.3 m boss alone | Wyrm with two adds |
|---|---|---|---|
| 9:16 | 0.20 to 0.79 | 0.24 to 0.70 | 0.26 to 0.80 |
| 9:19.5 | 0.16 to 0.82 | 0.25 to 0.64 | 0.27 to 0.72 |
| 9:22 | 0.14 to 0.84 | 0.28 to 0.62 | 0.30 to 0.69 |
| 3:4 tablet | 0.26 to 0.72 | 0.24 to 0.82 | 0.15 to 0.84 |
| 0.9 unfolded | 0.32 to 0.66 | 0.19 to 0.83 | 0.08 to 0.90 |

Phones are fine; the Wyrm only touches the line on 9:16. On a tablet the top fifth of a boss sits behind its card.

**Fix.** Do not touch the tuned camera. On screens wider than 9:16, make the interface smaller by matching height as
well as width (`Game/Ui.cs:46`), so the header and tray keep their phone share. **Effort** M, as every screen needs a look.
**Risk** medium. Only worth doing if tablets matter for launch (question 1).

### 7. Some monsters stop short of the hunter they hit

**Evidence.** The dash always stops at least 3.2 m away, whatever the attacker's reach **[Code]**. Front of the body at the
basic's contact, from its own feet **[Measured]**: Anchorback 1.4 m, Broodling 1.7, Starfall Drake 1.8, Whelp 1.8. That is
1.4 to 1.8 m short of the hunter's middle. Making the Drake smaller added about 0.45 m to its gap. The other resized
monsters are fine: Hive Soldier 2.4 m, wolf 2.3, golem 2.9.

**Fix.** Give monsters a reach per model and stop at that distance, never closer than both bodies' edges.
**Effort** S to M. **Risk** low. How bad it looks is **[Judgement]**; capture it before building.

### 8. Skin preview, before skins are switched on

Skins are off (`Core/Features.cs:13`), so no player sees this today.

- **Queued moves [Code].** The Attack and Ultimate buttons set a trigger with no check (`Game/WardrobeScreen.cs:178`). An
  attack cannot restart itself, so a second tap on Attack waits, and then plays after the first or cuts into an Ultimate
  tapped next. Fix: clear the other attack triggers before setting one. **Effort** S.
- **Framing [Measured].** The bottom panel covers the feet on a 3:4 tablet (panel top 0.44, feet 0.37) and about a third
  of the model on an unfolded phone. Phones are fine.

## Leave alone

- **Hunter contact timing.** Their clips were rewritten on 2026-12-22 around the same contact times the game uses
  (`tools/models/author_clips.py:813-817`) **[Code]**.
- **Hunter dash against the smaller minions.** The stop distance follows the target's size, so the gap to the wolf, Hive
  Soldier, lurker, drake and golem changed by about 0.25 m or less **[Measured]**.
- **Hunter exits and idles.** They leave soon after the hit. Four return points, random speeds and random phases keep a
  team out of step.
- **Hits and deaths.** A second hit restarts the reaction. The killing blow skips it and goes straight to the fall, and
  nothing plays after a death **[Code]**.
- **2x and 3x.** Clips, dashes and waits all follow game time, so their proportions hold **[Code]**.
- **The battle camera, its fit on phones, and the still camera on painted stages.** The fit re-runs when the screen shape
  changes.
- **The home orbit.** The hunter card covers the screen before a drag could pull the close-up through the team **[Code]**.
- Lean back, hit-stop, locked root motion, attacks once, the shared Attack dip, and monsters' longer wind-up.

The late chain and group slam effects were left out on purpose in
[the battle feel build](2026-12-23-battle-feel-and-size-build.md), so they are not raised again.

## How to verify

**Edit-mode tests in CI.** For every monster and attack slot: the first frame's hips are within 0.3 m of idle; the front of
the body is furthest forward within 0.1 s of the registered contact time (for moves that strike up close); the exit is
0.8 s after contact. Every single-target strike effect used by a melee hunter is in `MeleeFx`.

**In-engine captures, before merge.** At start, contact, +0.3 s and +0.8 s, with the home spot marked: Iron Colossus's Quake,
Goblin Warlord's Rampage, Stallskulk's Venom Nick, Lurker's and Dockfang's basics, Topper Nova, Final Take and Widow's
Descent. Also the front enemy attacking the back corner, and a boss fight at 3:4.

**Only the owner's phone can settle** whether shorter monster swings still feel heavy, and whether turning reads well.

**Not checked here:** anything in motion in Unity, weapon reach on hunters, animator cost on a device, and exact blend
behaviour when two triggers arrive within a few frames.

## Suggested PRs

| PR | Contents | Findings | Effort |
|---|---|---|---|
| 1 | Monsters turn to their target and leave 0.8 s after contact | 3, 4 | S |
| 2 | Skill clips start on the spot; Lurker and Dockfang clips and timing; the new tests | 1, 2 | M |
| 3 | Three ultimates close in and land on contact | 5 | S |
| 4 | Reach per monster | 7 | S to M |
| 5 | Tablet interface scale, only if wanted | 6 | M |

Finding 8 goes with the work that turns skins on. PR 1 changes no model files, so it can go first. PRs 1, 2 and 4 all touch
the monster code, so merge them one at a time.

## Questions for the owner

1. **Do tablets and unfolded phones matter for launch?** Recommended: not yet. Phones are clean, and the fix touches
   every screen.
2. **Should Final Take and Widow's Descent get new effects of their own?** Recommended: reuse an existing strike now, and
   leave custom effects for later.
