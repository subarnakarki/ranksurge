# Audio review: music and sound effects (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** The big moments sound big, nothing crackles, the music can be heard on a phone without wearing the player out,
and the game behaves politely with headphones, calls and the player's own music.

**How this was checked.** Unity cannot run here, so nobody has listened to the game. Every claim is marked:

- **[Code]** read in the code, or arithmetic on its constants.
- **[Measured]** the unchanged `Music.cs` and `Sfx.cs` were run outside Unity and their real samples measured with
  standard loudness tools. Stacked sounds were mixed in 200 runs with the game's own random pitch.
- **[Modelled]** four whole battles: the event order comes from the real battle rules, the timing is approximated from
  the review of the battle code. Good to a decibel or two, not exact.
- **[Docs]** Unity's own documentation. **[Judgement]** needs ears or a phone.

Loudness is in decibels (dB) below the loudest level a phone can play: 0 is the ceiling, and 10 dB lower sounds about
half as loud. "On a phone speaker" means everything under 350 Hz filtered out. That is a stand-in for a typical small
speaker, not a measurement of a real one. Paths are under `unity/Assets/Ranksurge/Scripts/Game/`.

## In short

The overall level is about right and sounds fire in time with hits. Three things are wrong. **The ultimate sound is
nearly silent** because of a mistake in its formula, and the same sound is used for upgrades and top summons. **Big hits
go over the ceiling** and get cut off, which crackles. And **the music is mostly bass that a phone speaker cannot
play**, on a battle loop only 13.7 seconds long. There is also no way to turn story voices down.

## What exists today

| Piece | Today | Where |
|---|---|---|
| Music | City loop 22.9 s, battle loop 13.7 s, chosen only by screen: battle, or everything else | `Music.cs:123-180`, `App.cs:231` |
| Music volume | 55% at first; steps of 10%; multiplied straight into the loudness | `Music.cs:25`, `58`, `SettingsScreen.cs:94` |
| Music dip | To 35%, only while a story voice plays | `Music.cs:30`, `58`, `CutsceneScreen.cs:191` |
| Effects | 19 sounds made in code; on or off only; pitch varies 4% | `Sfx.cs:17`, `20`, `67` |
| Final mix | Everything goes straight to the output. No groups, no limiter | no mixer or filter anywhere in the code |
| Story voices | 72 recorded clips on their own source, always at full volume | `CutsceneScreen.cs:60`, `191` |
| Pause, calls, headphones | No audio code | `App.cs:201` only saves the game |

## Findings, by player impact

### 1. Bug: the ultimate sound is almost silent

**Evidence [Measured].** `Ult` fades in over half a second (`Clamp01(t * 2)`) while its other envelope is already fading
it out (`Sfx.cs:52`). The two nearly cancel, so it never gets loud: its highest peak is **-20 dB**, against 0 for `Hit`,
`HeavyHit` and `Boom`. Loudest tenth of a second, at the volume the game plays them:

| Sound | Full range | On a phone speaker |
|---|---|---|
| **Ultimate cut-in** (`BattleScreen.cs:1428`) | **-29.1** | **-31.0** |
| Battle music under it, at the default 55% | -19.5 | -29.2 |
| Any button click | -28.8 | -28.8 |
| An ordinary punch-type hit (`HeavyHit` at 0.9) | -8.7 | -19.4 |

So the 1.29 second ultimate cut-in is quieter than the music under it, and about as loud as a button tap.

The code uses this sound in 20 places **[Code]**: half in battle, half for menu rewards, such as skill upgrades
(`RosterScreen.cs:658`, `672`), Echo rank-ups (`518`), gear evolution (`GearUi.cs:322`), and the **A and S rank card in
a summon** (`RecruitScreen.cs:374`, at -31.6 dB).

**Fix.** Let it rise for half a second, hold to 0.8 s, then fade in the last 0.2 s. A test version of this measured
**-9.2 dB** (-10.8 on a phone speaker), 18 dB louder than today. All 20 callers must then be turned down again by ear,
because their volumes were chosen for a silent sound.

**Effort** S. **Risk** medium-low: going from nothing to loud in 20 places needs one listening pass. Ship with finding
2.

### 2. Bug: strong hits go over the ceiling and crackle

**Evidence [Measured].** `Hit`, `HeavyHit` and `Boom` each already touch the ceiling alone (`Sfx.cs:42-43`, `53`). A
critical adds another `HeavyHit` (`BattleScreen.cs:849`) and a knock-out adds a `Boom` (`UnitView.cs:800`), all in the
same frame. Nothing holds the total back, so the tops of the wave are cut off.

| Moment, with music at the default level | Peak over the ceiling | Runs that clip |
|---|---|---|
| Normal slash | none | almost never |
| Punch-type hit | none, usually | 20% |
| Punch-type hit, critical | +3.6 dB | 100% |
| Punch-type hit, critical and knock-out | +6.6 dB | 100% |
| Tether Storm with one critical and one knock-out | +6.4 dB | 100% |
| Tether Storm, two criticals, three knock-outs | +11.5 dB | 100% |
| Skip, three enemies falling together (`BattleScreen.cs:422-423`) | +6.5 dB | 100% |

In the modelled boss fight this happened **47 times in one battle**. Turning music off does not help. 3x speed barely
changes it: the cause is several sounds in one frame, not speed. (The knock-outs now landing on the killing blow is the
right design; it just made this stack more common.)

**Effect [Judgement].** A short crackle or flattened thump on the best hits, worst on headphones.

**Fix.** Three small parts that belong together:
- Turn all effects down 3 dB in one place, `Sfx.Play`.
- If the same clip was started in the last 40 ms, do not start it again.
- Add a limiter (a safety net that briefly turns the mix down before it reaches the ceiling) as an audio filter on the
  camera's listener, with a 3 ms look-ahead, a ceiling at -1 dB and an 80 ms release.

Tested on the modelled battles, the peak stays at -1 dB and the limiter never has to turn anything down more than 2.5
dB. The limiter alone would need up to 6.7 dB and could be heard pumping.

Merging would swallow the extra sound of a critical on punch-type hits. So give the critical its own short bright "ting"
(2 to 4 kHz, which phones play well) instead of a second `HeavyHit`. That also makes criticals recognisable by ear.

**Effort** M. **Risk** low to medium: the filter runs on the audio thread, so it must allocate nothing, and the owner's
older phone should be checked for dropouts.

### 3. On a phone speaker the music mostly disappears

**Evidence [Measured].** 77% of the city music's energy and 78% of the battle music's is below 150 Hz: the bass notes
and the kick drum. Through the phone filter the music loses 9 to 10 dB, while most effects lose under 1 dB. At the
default setting the battle music then sits about **10 dB under the effects**. What is left is mostly the plucked notes,
hats and hook.

The impact sounds have the same weakness: `HeavyHit` loses 10.8 dB, `Boom` 6.8 and `Hit` 6.3.

**Fix.**
- Music: lower the bass and kick, raise the arpeggio, chords and hook, and add overtones to the bass so the ear fills in
  the low note. Aim for a loss under 5 dB through the same filter, at the same overall loudness.
- Impacts: a gentle saturation of the three clips. A quick test gained 5.7 dB for `Hit`, 3.2 for `HeavyHit` and 2.9 for
  `Boom` on a phone speaker with no higher peak.

**Effort** M. **Risk** low in code. It changes how the music sounds, so the owner should hear before and after clips.

### 4. The battle music repeats every 13.7 seconds, for every fight

**Evidence [Code].** Eight bars at 140 beats a minute (`Music.cs:146-148`). The second four bars repeat the first four's
chords, drums and bass and only add a hook, which itself plays twice (`171-176`). The modelled boss fight lasts about
218 seconds at 1x: **16 times round** the same loop. Bosses, the arena and the first tutorial fight all share it. It
starts at bar one each time.

Everything that is not a battle uses the calm city loop, including the prologue and boss story scenes (`App.cs:231`).

**Fix**, in order of value:
1. Make the battle loop 32 bars (55 s): A, A with hook, B with new chords, and a thinner break.
2. A boss version: the same tempo with an added low pulse and a darker hook, chosen when the enemy team has a boss.
3. A quiet tense loop for story scenes, no drums.

Making both of today's loops took 0.31 s on this computer, on a background thread. A phone is slower, and longer loops
need more. A 55 second loop takes about 5 MB of memory. Build the boss loop only when it is first needed.

**Effort** M to L. **Risk** low. Layers that follow health are not worth it yet: loop length comes first.

### 5. Story voices cannot be turned down or off

**Evidence [Code].** The voice source uses neither setting (`CutsceneScreen.cs:60-62`, `191`). With music at 0% and
sound effects Off, story scenes still speak aloud. A new player's first screen is the voiced prologue.

**Evidence [Measured].** The clips run from -19.4 to -12.7 dB in average loudness, a 6.7 dB spread. The quietest four
are the first lines of chapter openings.

**Fix.** Settings gets three rows with the same - and + control: Music, Sound effects, Voices. Effects are stored as a
volume, and an old "Off" becomes 0%. Even the clips out to within 1.5 dB when they are next made (`tools/voices`), or
with a small per-clip gain table. Subtitles already carry every line, so voices off loses nothing.

**Effort** S to M. **Risk** low. Keep reading the old `sfx-muted` value so nobody's choice is lost.

### 6. Music gives no room to big moments, and argues with the victory tune

**Evidence [Code].** `Music.Duck` is set only by story scenes. In battle the music stays level through cut-ins, the last
knock-out, victory and defeat, and the battle loop keeps driving under the results panel until the player leaves
(`BattleScreen.cs:1447-1494`, `App.cs:231`).

The victory sound climbs through C, D and E major chords (`Sfx.cs:58`) over a loop in D minor. **[Judgement]** Those
notes clash. It also has a fault **[Measured]**: at each chord change the wave jumps, by 0.45 at 0.2 s, as large as the
sound's own height at that point. That is a click.

**Fix.**
- Dip the music to 50% over 0.1 s when a cut-in starts, back over 0.5 s. (The battle feel review already suggested using
  the dip here; it was not built.) Make the dip a level with an owner, not one shared on/off switch.
- When the battle ends, fade the battle loop out in 0.4 s, play victory or defeat alone, then bring in the city loop.
- Carry the phase across the chord changes in `Victory`, and move it to a key that fits the loop (D or F major).

**Effort** S. **Risk** low.

### 7. Music can cut instead of crossfade when a battle loads

**Evidence [Code].** The fade step is the last frame's real time divided by 1.2 (`Music.cs:59`), and nothing limits it.
The default battle level is 0.44, so any frame longer than 0.53 s finishes the whole fade at once: the old track stops
dead and the new one starts at full level. Opening a battle is where long frames happen (see the performance review).

Even with no hitch the fade is shorter than the 1.2 written there, because the step is on an absolute scale: about 0.53
s at the default setting, and 0.1 s at 10%.

**Fix.** Limit the step to 1/20 s per frame, and fade a 0-to-1 amount that is multiplied by the target level, so every
fade takes the intended 1.2 s. **Effort** S. **Risk** none.

### 8. Useful events that make no sound

**Evidence [Code].**

| Event | Today | Suggestion |
|---|---|---|
| Damage soaked by a shield, about 16 per battle | Same hit sound; only a small number (`BattleScreen.cs:858`) | Short glassy tick when any damage is absorbed |
| Status added, about 14 per battle | Silent (`879-891`) | Two sounds only: a rising "good" and a falling "bad", one per action |
| Poison tick | Plays the fire sound, like burn (`618`) | A low bubble |
| It is your turn (manual play) | Silent (`514`) | Soft two-note chime; not on Auto |
| Ultimate ready | Silent; the button only bounces (`1556`) | Short rising tone, once when it fills |
| Level up, rank up and loot in the results | Silent (`ResultPanel.cs:60-93`) | Coin for loot, `Reveal` for a level, `RevealBig` for a rank |
| Hunter down or enemy down | The same boom (`UnitView.cs:800`) | A lower, sadder tone for your own hunter |

Per-battle counts come from 300 simulated battles **[Measured]**. A miss still plays the full hit sound; that is finding
9 of the battle feel review, left out of its build on purpose, and is still open.

**Effort** M. **Risk** medium: more sounds in the same frame, so finding 2 must ship first.

### 9. The player's own music plays on top of ours

**Evidence [Docs, Code].** The project never sets `muteOtherAudioSources` (`Editor/ProjectSetup.cs:162-178`). With it
off, which is Unity's usual starting value (worth one check in the build), other apps' audio keeps playing beside the
game. Someone listening to a podcast hears it and our loop together.

**Fix.** At start and on return to the game, ask Android whether other music is already playing. If so, keep our music
silent and leave the effects on, with a line in Settings: "Paused while your own music plays". Do not turn on
`muteOtherAudioSources`: it would stop their music, and lose the call behaviour listed under "Leave alone".

**Effort** S to M. **Risk** medium: Android may count our own sound as "music playing", so it must be asked before our
music starts, and tested on a phone.

### 10. Small ones

- **Double clicks.** Every button already plays a click (`Ui.cs:190`, `217`). At least 11 handlers play a second one in
  the same frame (`SettingsScreen.cs:97`, `113`, `126`, `145`, `208`; `HomeScreen.cs:335`, `372`, `430`;
  `MapScreen.cs:205`; `WorldMapScreen.cs:115`; `GearUi.cs:379`), so those taps are roughly 8 dB louder than the rest.
  Remove the second. **[Code]** S.
- **Volume steps feel uneven.** 100% to 90% is 0.9 dB, which nobody hears; 20% to 10% is 6 dB. Square the setting, and
  move saved values across so nothing changes for current players (55% becomes about 75%). **[Code]** S.
- **Falling tones fall twice as far as written.** The formula multiplies a changing pitch by time, so `Hit` "180 to 60"
  really passes through 0 and comes back up, and `HeavyHit` and `Boom` do the same near their end. `Ult` "110 to 440"
  reaches 770. `Stun` and `Zap` wobble wider as they go on, by several thousand hertz. Add up the phase instead. It
  changes their character, so do it together with findings 1 and 3, not alone. **[Code]** S.
- **Repetition.** `Hit`, `HeavyHit` and `Whoosh` are single recordings with 4% pitch change; the boss fight plays
  `HeavyHit` 61 times and `Whoosh` 55. Make three takes of each with a different noise seed, never the same one twice in
  a row, plus 1.5 dB of volume change. **[Modelled]** S.
- **Headphones or Bluetooth changing.** Nothing listens for an audio device change, and Unity's own example restarts its
  sound after one. If Android stops the loop, `Music.Update` never restarts it, because it only acts when the wanted
  track changes (`Music.cs:49`). Restart it whenever a wanted track is not playing. Whether this really happens needs a
  phone. **[Code, Docs]** S.

## Leave alone

- **Overall loudness.** Modelled battles come out near -18 at 1x, the usual mobile target, and -14 to -15 at 3x. Do not
  add a general boost. The fixes in finding 2 lower it about 2 dB, and finding 1 gives some back.
- **Loop joins.** The step from the last sample to the first is smaller than ordinary steps inside the music. No click.
- **Voice count and priority.** At most 8 effects overlap in the model; Unity mixes 32. The pool of ten sources is not a
  limit of ten sounds, because one-shots do not cut each other off. No priority system is needed.
- **Sound in time with the blow**, sounds at normal pitch at 2x and 3x, and music unaffected by hit-stop.
- **Music on a background thread**, and the smooth dip under story voices.
- **Incoming calls.** With today's setting Unity documents that the game goes silent while the phone rings, on Android 6
  and later. No code needed; check it once.
- **Pausing the app.** Unity pauses the player and its audio in the background, and the code does not override that.
- `Click`, `Coin`, `Heal`, `Shield` and `RevealBig` survive a phone speaker well.

## How to verify

**Edit-mode tests in CI.** Read the made clips back and check: no clip has cut-off tops; `Ult` at least as loud as
`Hit`; no jump inside `Victory`; both loops lose under 5 dB through the 350 Hz filter; the limiter keeps five stacked
hits under -1 dB; a 2 second frame does not finish a fade; the old effects setting becomes 0% or 100%.

**Before merge.** Save each changed clip and a mixed 60 second battle as sound files, before and after, for the owner to
play on a phone.

**Only the owner's phone can settle:**
- ultimate, critical and knock-out on the speaker and on headphones, with no crackle
- whether the music can be heard on the speaker without being tiring over ten minutes of Auto
- unplugging headphones and switching Bluetooth mid-battle; a call while playing; Spotify before and during the game
- leaving the app and coming back during a battle and during a voiced line

## Suggested PRs

| PR | Contents | Findings | Effort |
|---|---|---|---|
| 1 | Ultimate sound, headroom, merging, limiter, critical "ting", tone formulas, tests | 1, 2, part of 10 | M |
| 2 | Music, effects and voice volumes; even steps; double clicks | 5, part of 10 | S to M |
| 3 | Music manners: dips, battle end, victory tune, fades, restart, player's own music | 6, 7, 9, part of 10 | M |
| 4 | Phone-friendly balance, longer battle loop, boss and story loops | 3, 4 | M to L |
| 5 | Missing event sounds and three takes of common hits | 8, part of 10 | M |

PRs 1 and 2 are the ones worth having before launch. PR 5 must come after PR 1.

## Questions for the owner

1. **Should the game's music stay silent while the player's own music is playing?** Recommended: yes, effects stay on.
2. **Keep music made in code, or use recorded tracks later?** Recommended: improve the code-made loops now (PR 4), since
   they cost no download size and no licences, and decide on recorded music after launch.
