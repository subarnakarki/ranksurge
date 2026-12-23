# Battle feel review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Make every hit in battle read clearly and feel weighty: the blow, the number, the sound and the knock-out land
together, big moments feel bigger than small ones, and it still reads at 2x and 3x and for players who want less motion.

**How this was checked.** By reading the code from the rules event to the screen, using the `game-feel` and
`camera-systems` guides. Unity cannot run here, so nothing was seen in motion. Every claim is marked:

- **[Code]** read in the code, or arithmetic on its constants.
- **[Judgement]** how it probably looks or feels. Needs a capture or the owner's phone.

Paths are under `unity/Assets/Ranksurge/Scripts/Game/` unless they start with `Core/` or `Editor/`.

## In short

The base is good: the 2026-12-14 polish pass gave hunters wind-up, lunge, hit-stop, trails and reactions, and those
should stay. What is left is mostly **order and proportion**. Knock-outs start about half a second after the killing
blow, eight group moves only show a hit on the first target, status pills cover the damage numbers, Kai's own chain moves land after his swing, and how hard a hit feels
depends on which effect it uses, not on whether it was a critical or a kill. There is no vibration, and there are no
motion or flash settings.

## What exists today

### One hit, in order [Code]

1. `Battle.Act` returns all the events; `BattleScreen.Animate` plays them (`BattleScreen.cs:531`, `687`).
2. An ultimate, or any boss move that is not its basic, opens with a cut-in: 0.18 + 0.95 + 0.16 = **1.29 s**
   (`BattleScreen.cs:697-703`, `1355-1365`).
3. The clip starts. The wait to its contact frame is 0.5 s for hunters (`HunterModels.cs:32`, `577`) and 1.07 / 0.63 /
   0.77 s for monsters (`MonsterModels.cs:128`). Both are divided by the animator speed, up to 1.6x while acting
   (`Hunter3D.cs:334`, `382`), so about **0.31 s** for hunters and 0.67 / 0.39 / 0.48 s for monsters.
4. `Lunge`: 0.25 m lean back over 0.12 s, then in to arrive on the contact frame (`BattleScreen.cs:655`, `662-685`).
5. `SkillFx.Play` runs the effect and calls `impact(i)`, which applies that target's damage, number, flash, knock and
   statuses in one frame (`BattleScreen.cs:713-731`).
6. The attacker walks home in 0.3 s, then leftover events play, then knock-outs, then a 0.2 s gap (`757-780`).

### Current values [Code]

| Piece | Today | Where |
|---|---|---|
| Hit-stop | 75 ms; 90 ms for a critical or ultimate; held to 60-90 ms; overlaps take the longest; time scale 0.03, real-time clock | `Fx.cs:273-287`, `BattleScreen.cs:649`, `728` |
| Shake | trauma squared x 0.45 m, fades 1.8 a second in real time, cap 1.2, position only | `Fx.cs:258-269`, `App.cs:186` |
| Shake per effect | claw 0.2, slash 0.25, punch 0.4, sweep 0.4 / 0.7, meteor-fist 0.8, tether-storm 0.9, meteor 1.1 | `SkillFx.cs` |
| Knock-back | 0.3 m, 0.5 m on a critical; out 0.07 s, back 0.3 s with overshoot | `UnitView.cs:733-752` |
| Body flash | full, fades in 0.17 s | `UnitView.cs:613`, `737` |
| Damage number | size 58; critical 78, strong 66, weak 48; pops from 1.6x; rises 110 px in 0.9 s | `BattleScreen.cs:795-810`, `1254-1267` |
| Critical extras | gold spark, "Critical" label, extra heavy-hit sound. No extra shake | `BattleScreen.cs:797-802` |
| Knock-out | fall 1.4 s (boss 2.23 s), dissolve 0.9 s, quiet boom; each monster has its own death effects | `UnitView.cs:757-790`, `MonsterModels.cs:49-52`, `SkillFx.Deaths.cs` |
| Sound | 19 made-in-code sounds, 10 voices, pitch varies 4%, on or off only | `Sfx.cs:17`, `30`, `67` |
| Vibration | none anywhere in the game code | search for vibrate, haptic |
| Camera | still on painted stages apart from shake; leans and pushes only in the 3D arena | `BattleScreen.cs:1081-1094` |
| Speed | 1x and 2x, 3x on cleared stages, through `Time.timeScale` | `BattleScreen.cs:393-398`, `App.cs:30` |
| Motion or flash settings | none (Settings has music volume and sound on/off) | `SettingsScreen.cs:23-39` |

**Shake in pixels.** At the painted camera's look distance (11.8 m, 42 degrees across) one metre is about 119 px on a
1080 px wide phone. The *most* each shake can move the picture: 0.25 = 3 px, 0.4 = 9 px, 0.6 = 19 px, 0.9 = 43 px,
1.2 = 77 px. Real movement is lower, because the noise rarely reaches its limit. The fit can back the camera off up to
15%, which lowers these further.

## Findings, by player impact

### 1. Knock-outs start late, then hold up the fight

**Evidence [Code].** `ApplyFor` skips Death events (`BattleScreen.cs:720`). They play only after the effect ends, the
attacker has walked home (`760`) and another 0.15 s has passed (`775`). For a killing slash that is 0.075 stop + 0.08 +
0.30 + 0.15 = **about 0.6 s** between health reaching 0 and the fall starting. In between, the victim plays the normal
Hit reaction and its knock settles back on its home spot (`UnitView.cs:735`, `751`), while its plate has already gone
(`524`). Then the battle waits for the whole fall and dissolve (`777`): **2.3 s**, or 3.1 s for a boss.

**Effect [Judgement].** The victim looks as if it survived, then falls over by itself. It is the biggest payoff in a
fight and it is detached from the blow that earned it.

**Change.**
- Start `Die()` when that target's killing hit is applied, right after the hit-stop. Trigger it from the Death event,
  not from health, so the prologue's can't-die rule still holds. Skip the Hit clip for a killing hit.
- Give the killing hit the 90 ms stop, shake 0.6, a 0.8 m knock with no return, and the boom at 0.7 volume instead of 0.4.
- For regular units, let the next turn start **0.5 s** after the attacker is home while the body finishes falling.
  `Finish` already waits for anyone still `Falling` (`BattleScreen.cs:1391`). Boss deaths and the last kill still hold.

**Effort** M. **Risk** medium: check a kill by reflected damage, burn or poison, a kill during Skip, several kills at once,
and a lunge crossing a falling body. Death clips and their effects do not change.

### 2. Eight group moves only show a hit on the first target

**Evidence [Code].** `Petals`, `Acid`, `Spirit`, `Ice` and `Claw` play on `ts[0]` and call `impact(0)` only
(`SkillFx.cs:242`, `464`, `503`, `523`, `541`), but these skills hit everyone (`Core/GameData.cs`):

| Skill | Line | Skill | Line |
|---|---|---|---|
| Eira, Corona Freeze (ultimate) | 239 | Odette, Grand Finale (ultimate) | 394 |
| Corvin, Miasma | 371 | Coralie, Siren Song | 404 |
| Corvin, Black Remedy (ultimate) | 372 | Calla, Last Dance (ultimate) | 427 |
| Mirelle, Crimson Rapture (ultimate) | 383 | Tunnel Broodling, Swarm Surge | 680 |

The other targets' damage waits for the leftover pass (`BattleScreen.cs:764-770`). It lands about half a second later,
after the attacker is home, with no effect on them. The rules are right; only the picture is wrong.

**Change.** When the skill hits everyone, play the travel and impact on each target, 0.08 s apart, and call `impact(i)`
for each. Add a CI test that every skill's effect calls `impact` for every target, so new content cannot bring this back.

**Effort** S-M. **Risk** low. Four targets means more particles, so check the busiest one on the phone.

### 3. Status pills cover the damage numbers

**Evidence [Code].** Damage and its statuses are applied in the same frame, damage first (`Core/Battle.cs:453`, `605`).
The number starts at the head and rises 110 px. The status pill is 470 x 96 px, 88% opaque, centred 45 px higher
(`BattleScreen.cs:1218-1223`), drawn later, so on top. It covers from 3 px below to 93 px above the number's start, for
1.5 s against the number's 0.9 s. Kai's Surge Hook always adds Defense down, so its number is always affected. Two
statuses on one hit (Event Horizon: stun and Defense down) land on exactly the same spot and only the last can be read.

Both also run on scaled time, so a number lasts 0.45 s at 2x and **0.3 s at 3x**, and a pill 0.75 s and 0.5 s.

**Change.**
- Numbers get their own layer above pills, and rise 150 px instead of 110.
- A pill waits 0.35 s after the number; a second pill sits 104 px above the first.
- Under the header or boss card, where positions are clamped (`1191`), put the pill 150 px below the number.
- Run combat text on unscaled time, with its length divided by the square root of the speed: number 0.9 / 0.64 / 0.52 s
  and pill 1.5 / 1.06 / 0.87 s at 1x / 2x / 3x.

**Effort** S. **Risk** low. More text can be on screen at 3x, so check a four-target ultimate.

### 4. Kai's chain moves land after his swing

**Evidence [Code].** `SkillFx.Play` starts once the lunge has arrived on the contact frame. Some effects then spend more
time before `impact()`:

| Effect | Damage lands after the contact frame | Used by |
|---|---|---|
| slash, claw, punch, meteor-fist, sweep | 0 s | most melee moves |
| slam on a group | 0.15 s | ground slams |
| **chain, surge-hook** | **0.16 s** (`SkillFx.cs:137`) | Kai's basic and skill, Bao, Malik, Ezra |
| nine-lives | 0.34 s (`SkillFx.Signature.cs:512-517`) | Jola |
| verdict | 0.35 s (`SkillFx.cs:583`) | one ultimate |
| **tether-storm** | **1.1 s** (`SkillFx.cs:174-218`) | Kai's ultimate, Ezra |

Kai's ultimate clip starts back to idle 0.5 s after contact (0.8 s follow-through at 1.6x, `HunterModels.cs:34`, `588`).
So he is **already standing in idle when his own ultimate hits**. Arrows and bolts also land later, but that is flight
time and reads correctly.

**Change.** Add a lead time per effect, so the effect starts that much before the contact frame: chain and surge-hook
0.16 s, group slam 0.15 s. The chain must follow Kai's moving hand, since it now flies during the lunge. For
tether-storm, shorten the storm from 1.1 to **0.55 s** and start it 0.15 s early, so the burst comes 0.4 s after contact,
inside his follow-through. Leave nine-lives and verdict: the build-up is the move.

**Effort** M. **Risk** medium: this is Kai's signature ultimate, so the owner should see it before and after.

### 5. A hit's weight depends on its effect, not on what happened

**Evidence [Code].**
- A critical adds 15 ms of hit-stop over a normal hit (90 against 75), about one frame at 60 fps, and no shake.
- These damaging effects never shake: `chain` (**Kai's basic**), `arrow`, `petals` (Yuna's ultimate, Thousand Petals),
  `spirit`, `acid`, `candle-hymn`, `spindle-prick`, `star-thrust`, `umbral-mark` and single-target `flash`.
- A slash shakes 0.25, at most 3 px, and is gone in 0.14 s, over half of it inside the 75 ms freeze.
- Only the first damaged target sets the hit-stop (`BattleScreen.cs:725`), so a critical on the second target gets none.

**Change.** One table in a new `Core/BattleFeel.cs`, applied where damage is applied:

| Result | Hit-stop | Shake | Knock | Vibration (finding 7) |
|---|---|---|---|---|
| Normal basic | 60 ms | 0.35 | 0.3 m | none |
| Skill, or strong type | 75 ms | 0.45 | 0.4 m | light |
| Critical | 90 ms | 0.60 | 0.5 m | medium |
| Ultimate | 90 ms | 0.80 | 0.5 m | medium |
| Knock-out | 90 ms | 0.60 | 0.8 m | heavy |

The strongest result in an action decides its stop. The guide suggests 100-150 ms for big hits; this stays inside the
**60-90 ms range already settled** (DECISIONS 2026-12-14, held by `HunterModelTests.HitStopStaysShort`). Use the higher of
the table and the effect's own shake, never the sum. Death cues keep adding, because their long rumbles rely on it.

**Effort** M. **Risk** low to medium: more shake on every hit, so it should ship with findings 6 and 7.

### 6. On painted stages, shake moves the fighters but not the floor

**Evidence [Code].** The backdrop is placed from the shaken camera's own position every frame (`Arena.cs`, class
`CameraBackdrop`, `LateUpdate`), so it stays fixed on screen sideways. The fighters shift against it: up to 43 px for a
0.9 shake. All 28 stages are painted, so this is every story battle. Up and down it can follow in part, because it is
keyed to the farthest feet.

Shake also **grows with speed**. Hits come faster at 3x but shake fades in real time and adds up. Thunder-rain on four
targets peaks near 0.64 at 1x (22 px at most) and near 1.15 at 3x (71 px), before counting its hit-stop.

**Effect [Judgement].** It probably looks like the fighters skating on a photo, not an impact shaking the scene. Small
shakes may hide it.

**Change.** Shift the painting by the same number of screen pixels as the fighters, with 3% extra size so its edges never
show, and limit the shift to 1.5% of the screen each way. Key the floor from the unshaken camera. For combat hits use
`trauma = max(trauma, amount)` instead of adding, which also removes the 3x growth.

**Effort** S-M. **Risk** medium: the 3% zoom touches approved framing. Fighters and camera do not move; the floor line
must be re-checked on all 28 stages with the existing captures.

### 7. No vibration, and no way to reduce motion or flashing

**Evidence [Code].** None of these exist. Vibration was listed on 2026-12-12 (improvement plan, "Vibration on hits and
rewards, with a setting") and light button haptics on 2026-12-17 (UI polish, item 8); neither is built. Strong flicker
exists: nine-lives draws nine slashes in 0.34 s, thunder-rain strikes every 0.14 s (0.05 s at 3x), and every cut-in raises
bloom from 1.35 to 3.85 (`BattleScreen.cs:1353`, `PostFx.cs:40`). Whether any of it covers enough screen to break the
three-flashes-a-second guideline was not measured.

**Change.** A "Battle feel" section in Settings, saved on the phone like the sound setting:
- **Screen shake:** Off / Half / Full (default Full).
- **Reduce flashing:** body flash capped at 35%, no bloom pulse, at most three effect flashes a second per target, still
  speed lines in cut-ins.
- **Vibration:** On / Off. Android effects: light = tick, medium = click, heavy = heavy click; on versions before
  Android 10, 10 / 20 / 35 ms pulses. At most one per action. On Auto, only criticals, ultimates and knock-outs.

With everything reduced and sound off, the number, health bar and hit clip must still tell the story.

**Effort** M (settings S, vibration M). **Risk** low. The minimum Android version is 7.1 (`Editor/ProjectSetup.cs:171`), so
old phones need the fallback, and the built app must be checked for the vibrate permission. `Handheld.Vibrate` is one long
buzz, too blunt for hits.

### 8. Surge Hook's pull fights the knock-back

**Evidence [Code].** `impact(0)` starts a knock moving the target **away** and then home over 0.37 s
(`UnitView.cs:742-751`). In the same frame `Chain` starts a move pulling it 0.8 m **toward** the attacker
(`SkillFx.cs:146-152`). Both write the same position every frame, so whichever runs last wins.

**Effect [Judgement].** The yank may flicker or barely show.

**Change.** One owner for a target's reaction: a hook asks `Hit` for a pull (0.8 m in over 0.12 s, hold 0.12 s, back over
0.25 s) and no knock starts. Ezra's basic, a boomerang throw, also uses `surge-hook`; it should knock, not pull.

**Effort** S. **Risk** low.

### 9. A miss looks and sounds like a hit

**Evidence [Code].** Effects play their spark, hit sound and shake whether or not the hit lands (for example
`SkillFx.cs:231-236`). Only the "Miss" text and the lack of a flash and knock differ (`BattleScreen.cs:790-794`).

**Change.** Tell the effect which targets are missed. For those, no impact burst, hit sound or shake; play the whoosh at
0.5 volume and step the target 0.4 m aside for 0.2 s.

**Effort** S-M. **Risk** low. Only matters when the attacker is Blinded.

### 10. The freeze shows the hit spark at its smallest

**Evidence [Code].** `Fx.Impact` starts its glow at 0.6 growing to 2.6 on scaled time (`Fx.cs:248-251`), and the freeze
begins in the same frame. During the 75 ms stop it moves about 2 ms along, so the held picture is the small first frame.

**Change.** Start the glow at 1.6 and the ring at 1.2, with the same end sizes. **Effort** S. **Risk** low
**[Judgement]** on the exact sizes.

### 11. Repeated cut-ins slow long fights

**Evidence [Code].** 1.29 s before every ultimate and every non-basic boss move, each time.

**Change (needs the owner's yes).** Full cut-in the first time each unit uses a move in a battle, then a 0.6 s version
with the same art. **Effort** S. **Risk** low in code, but it is a taste call on art the owner has invested in.

### 12. Small bug: bloom can get stuck high

**Evidence [Code].** `PostFx.Pulse` reads the current bloom as its resting value (`PostFx.cs:61`), and `App.Show` stops
every coroutine (`App.cs:210`). Leaving a battle during a cut-in's 0.9 s pulse keeps the raised bloom until the app
restarts, and the next pulse builds on it. Summon and team-up screens use the same pulse.

**Change.** Rest at the configured 1.35 and reset it in `App.Show`. **Effort** S. **Risk** none.

### Sound

Hit sounds fire in the same frame as the damage, so sync is fine **[Code]**. The sounds are placeholders by their own
note (`Sfx.cs:8`). Two cheap wins to ride along: pitch variation from 4% to 8% on `Hit` and `Slash`, and a music dip during
cut-ins using the existing `Music.Duck`. A real sound set is its own project.

## Leave alone

- The tuned battle camera, full-size fighters, slots and the still camera on painted stages. No zoom, push or roll added.
- Hit-stop between 60 and 90 ms, on a real-time clock, with overlaps taking the longest. It works.
- Root motion locked, attacks once and back to idle, and the shared Attack clip's dip (not a defect).
- Lean back, lunge distances, stopping at the target's edge, swing trails and their contact window.
- The 28 monster death clips and their cues, and boss deaths at full length.
- No rim glow or rings on hunters. Pops start above the head, not over faces.
- Monsters' longer wind-up (0.67 s on a basic): it warns the player.

## How to verify

**Local gate.** CoreTests, GameCheck and UgsCheck with 0 errors. The numbers live in `Core/BattleFeel.cs`, so CoreTests
can check: stops stay within 60-90 ms, critical is never weaker than normal, text length per speed, shake never sums.

**CI edit-mode.** Each effect's damage lands within 0.05 s of contact, except a named list. Two hits 30 ms apart return the
time scale to the battle's speed. Bloom is 1.35 after leaving mid-pulse. `HitStopStaysShort` stays as it is.

**In-engine captures (needed before merge).** Before and after frames of: a killing slash at contact, +0.1, +0.3 and
+0.6 s; Surge Hook's number and pill, on a normal enemy and a boss; Tether Storm's burst with Kai in pose; the largest
shake on every painted stage, looking for bare edges. Today's battle video cannot judge hit-stop: it steps game time at a
fixed rate, while the freeze uses the real clock.

**Only the owner's phone can settle:**
- whether hits feel heavier without being tiring over ten minutes of Auto at 2x
- whether shake now looks like the scene shaking
- vibration strength, on at least one Android 10+ phone and one older
- whether 3x is readable, and comfort with shake at Off, Half and Full

## Suggested PRs

| PR | Contents | Findings | Effort |
|---|---|---|---|
| 1 | Readable text and small fixes: numbers, pills, bloom, hook pull, spark size, group moves hitting everyone | 2, 3, 8, 10, 12 | M |
| 2 | Knock-outs on the killing blow, and shorter waits | 1 | M |
| 3 | Settings for shake, flashing and vibration, then vibration itself | 7 | M |
| 4 | Weight by result, painting moves with shake, no build-up at 3x | 5, 6 | M |
| 5 | Kai's chain and Tether Storm timing, misses | 4, 9 | M |
| 6 | Shorter repeat cut-ins, only if wanted | 11 | S |

PR 3 comes before PR 4, so the setting to turn shake down ships before shake goes up. PRs 1, 2, 4 and 5 all touch
`BattleScreen.Animate` or `SkillFx`, so they should merge one at a time.

## Questions for the owner

1. **Next turn while a regular enemy is still falling?** Recommended: yes, 0.5 s after the attacker is home. It saves about
   1.8 s per knock-out at 1x. Bosses and the last kill still get their full moment.
2. **Tether Storm cut from 1.1 to 0.55 s?** Recommended: yes, so it hits while Kai is still in the move. The alternative is a
   longer Kai clip, which means animation work.
3. **Shorter repeat cut-ins?** Recommended: yes, full the first time in each battle.
