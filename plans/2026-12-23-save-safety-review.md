# Save safety review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Find every way a player could lose progress, or get the same reward twice, before launch.

**How this was checked.** By reading the save, cloud and reward code with the `save-systems` guide, then running it. In
a scratch copy, the real `Core/`, `Game/Cloud/CloudSync.cs` and the `SaveStore` part of `Game/App.cs` were compiled with
small stand-ins for Unity (PlayerPrefs, JSON, clock, dialog) and a pretend cloud, then two pretend phones were played
against it. Claims are marked:

- **[Measured]** reproduced in that scratch copy. Real rules and sync code, but not a real phone, Unity's own JSON
  reader or the real cloud service.
- **[Code]** read in the code only.
- **[Docs]** from public Android, Google Play or Unity documentation, linked at the end.
- **[Judgement]** needs a phone or a person to confirm.

Paths are under `unity/Assets/Ranksurge/Scripts/`.

## In short

The everyday save is good: rewards and summons are written before the player sees them. The dangers are at the edges.

1. **Today** the phone holds the only copy the game controls. Cloud save is not in the build. If a save cannot be read,
   the game starts a new one without telling the player.
2. **Cloud save must not be switched on as it stands.** With two phones open, one tap on the older phone wiped the newer
   phone's cloud progress, with no question asked.
3. **An older copy of the game deletes what it does not recognise**, including hunters and skins, and saves the result.
4. **Changing the phone's date** repeats daily rewards without limit. A wrong date can also freeze energy and expeditions.
5. **There is no purchase record yet.** It has to exist before the first real-money sale.

## What exists today

| Piece | Today | Where |
|---|---|---|
| Phone save | One JSON text in PlayerPrefs, written only when something changed | `Game/App.cs:307-388` |
| When it saves | After each action, battle result and summon, and on pause and quit | `Game/Chrome.cs:294`, `Game/BattleScreen.cs:1458`, `Game/App.cs:201-205` |
| Version | 2, with a step from 1. A newer number is refused | `Core/Save.cs:58`, `876-883`, `956` |
| Unreadable save | Copied to one "broken" slot, then a new game starts | `Game/App.cs:334-342` |
| Cloud | Code only. The Cloud Save package is not in `unity/Packages/manifest.json`, so it compiles to "this phone only" | `CloudUgs/Ranksurge.CloudUgs.asmdef`, `Game/Cloud/CloudSync.cs:18` |
| Purchases | None. The monthly pass is off | `Core/MonthlyPass.cs:23` |
| Backup code | Copy and paste in Settings | `Game/SettingsScreen.cs:201-227` |

## Part A: affects players at launch

### 1. An unreadable save silently becomes a new game

**Problem.** The player opens the game and is back at the prologue. The only notice is a developer log line. The old save
may be recoverable, but only through a "Damaged save" row in Settings that nobody points to.

**Evidence.** [Code] `Game/App.cs:334-342`; the row is at `Game/SettingsScreen.cs:43`. [Measured] A save with 20 breaches
cleared and a newer version number loaded as a new game with 0 cleared and no message. There is one kept-aside slot, so a
second bad save replaced the first: the good 20-breach copy was overwritten by a cut-short fragment.

**Also.** The first write sits inside the same `try` as the read (`App.cs:332`). [Measured] When writing was made to
fail, a perfectly good save was treated as broken, and the attempt to keep it aside failed too, so start-up stopped with
an error. Whether a full phone makes Unity report the failure this way is not known.

**Fix.** Keep the last good save in a second key, refreshed once per launch after a successful load, and try it before
starting fresh. Never overwrite an existing kept-aside copy. Move the write out of the `try`. Before any new game starts,
show a plain screen: "We couldn't read your save", with Restore last good save, Paste a backup code, and Start new. For a
newer save, say "Update the game to continue" and offer no new game.

**Effort** M. **Risk** low; covered by tests.

### 2. Reinstalling or changing phone depends on Android's own backup

**Problem.** With cloud save off, a reinstall or lost phone loses everything unless Android restored it.

**Evidence.** [Docs] Android backs up app preferences by default, about once a day, only if the player has backup on, the
phone is idle and Wi-Fi is available. [Code] The project sets nothing about this: there is no custom manifest and no
backup setting in `Editor/ProjectSetup.cs`. [Judgement] It probably works today by luck, but the manifest inside a built
app was not checked, and up to a day or more of play can be missing.

**Fix.** Set the backup option on purpose with a small manifest, include the preferences file, and test it on a phone.
Add a one-time nudge to copy a backup code, for example after the first district boss.

**Effort** S, plus a phone test. **Risk** low.

### 3. A wrong clock can freeze energy and expeditions for as long as it was wrong

**Problem.** If the date was ahead (by mistake or on purpose) and is then corrected, timers wait for the real date to
reach the wrong one.

**Evidence.** [Measured] Clock a year ahead, 100 energy spent, clock corrected: energy was still 0 after 30 real days. An
8-hour expedition started while the clock was ahead still showed 8 hours left after 30 real days, so that hunter stays
away unless the player pays crystals. [Code] `Core/Energy.cs:58` and `Core/Expeditions.cs:107-108`. The energy rule is
deliberate and has a test (`AClockSetBackGivesNothingUntilItCatchesUp`); the open-ended wait is the unwanted part.

**Fix.** When the clock is behind the stored time, restart the timer from now and give nothing for the gap. For a trip
that starts in the future, move its start to now. Nobody gains energy and nobody waits longer than one normal timer. The
existing energy test has to be extended for the new rule, not loosened.

**Effort** S. **Risk** low.

### 4. Changing the date repeats every daily reward

**Problem.** Each daily check asks "is the saved day different from today?", not "is today later?".

**Evidence.** [Code] `Core/LoginRewards.cs:36`, `Core/Missions.cs:76`, `Core/Save.cs:417`, `Core/Energy.cs:103`,
`Core/Ladder.cs:106`, `Core/MonthlyPass.cs:48`. The day is the phone's local date (`Game/Guide.cs:121`). [Measured]
Switching between two dates 70 times gave 10,500 crystals, 10 S-rank tickets and 10 energy refills. One daily mission was
claimed 10 times the same way.

**Fix.** Now: treat an earlier date as the same day, so only a later date resets. The dates are written year first, so
they compare correctly as text. That stops switching back and forth; stepping forward one day at a time still works.
To avoid locking out a player whose clock was far ahead, accept an earlier date again once it is more than two days
behind. That leaves a slower version of the trick open. Later: use the server's time once the game is online.

**Effort** S. **Risk** low. Travellers going west wait up to a few hours longer, which is right.

### 5. Finished daily missions vanish at midnight

**Evidence.** [Measured] A finished but unclaimed "Beat a district boss" was claimable on one date and gone on the next.
[Code] `Core/Missions.cs:76-79`. The Missions screen does show the time left (`Game/MissionsScreen.cs:62`).

**Fix.** Pay finished, unclaimed missions when the day changes and show "Yesterday's rewards" once. Many games simply
expire them, so this is a kindness, not a bug. **Effort** S. **Risk** low.

### 6. Closing the game on the boss result screen skips the first bind

[Code] The story says Kai binds the boss. The bind happens when the player leaves the result screen
(`Game/ResultPanel.cs:271-285`), after the win is already saved. If the game is closed there, the win stays but the Echo
is missing until the player beats that boss again, which costs energy. The guaranteed first try is kept, so nothing is
lost for good. **Fix:** on the next launch, offer any beaten boss that has had no bind try. **Effort** S. **Risk** low.

## Part B: must be fixed before cloud save is switched on

### 7. Real bug: a phone left open overwrites the other phone's progress

**Evidence.** [Measured] Phones A and B shared a save at 4 breaches, 1,000 crystals. B played to 12 breaches and 3,000
crystals and uploaded. A, still open from before, changed one small thing. The cloud became A's: 4 breaches, 1,000
crystals. No question. B then restarted and was told everything was in step while the two copies differed.

**Why.** [Code] The cloud copy is only compared in `Start` (`Game/Cloud/CloudSync.cs:49-75`). Later uploads replace it
without looking (`148`, `152-168`), coming back from the background does not check again (`Game/App.cs:201`), and the
upload carries no safety lock (`CloudUgs/UgsCloudSave.cs:41-42`). Each phone also counts its own saves, so a lower number
from another phone reads as "the cloud has not moved" (`Core/SaveSync.cs:108-110`).

**Fix.** Send the service's write lock with each upload. [Docs] The service then refuses an upload if the stored copy
changed. On a refusal, load and compare. Also compare when the game returns to the front. Give each upload a random id
that the phone remembers, and compare ids, not counts.

**Effort** M. **Risk** medium: this is the core of sync, so it needs two-phone tests.

### 8. Real bug: false "Choose a save" questions

**Evidence.** [Measured] Two everyday cases asked the player to choose for no reason:

- The game is closed while the pause upload is on its way. The upload arrives, the reply does not. On the next launch the
  phone sees its own upload as someone else's progress.
- A phone is only opened, offline, while the other phone played on. Reading the energy meter and the arena tickets
  changes the save (`Core/Energy.cs:59-64`, `Core/Ladder.cs:106`), which counts as progress.

A false question matters because one of the answers throws real progress away.

**Fix.** Write the upload id to the phone before sending, so a lost reply is recognised. Do not count timers and daily
resets as progress. **Effort** S to M, with finding 7. **Risk** low.

### 9. The losing copy is destroyed

**Evidence.**

- [Measured] "Keep cloud" left no trace of the phone's copy. The dialog does not show crystals or shards, though crystals
  are already worked out (`Core/SaveSync.cs:76`, `117-122`).
- [Measured] When a different account signed in, a phone with 20 breaches not yet uploaded was replaced by that account's
  1-breach save without a question (`SaveSync.cs:98`).
- [Measured] When the new account was empty, the previous account's save was uploaded into it, so one save became two
  (`SaveSync.cs:92`).
- [Measured] A phone that had never synced, at 4 breaches, replaced a cloud save at 3 breaches with 50,000 crystals and
  5,000 shards, without a question. The score ignores currencies and gear (`SaveSync.cs:78`, `101-106`).
- [Code] The dialog can open over a battle, and "Keep cloud" is the highlighted button (`CloudSync.cs:109`).

**Fix.** Before replacing either copy, keep it on the phone for 30 days with an Undo in Settings. Ask whenever both
copies have real progress. Show crystals, shards and gear count. On an account change, always ask, and never upload one
account's save into another without a clear yes. Only ask on the title or home screen, with neither button highlighted.

**Effort** M. **Risk** low.

### 10. Cloud sync can stop without the player knowing

**Evidence.** [Measured] If the choice dialog disappears with a screen change, sync stays on "Waiting": 20 minutes later
there had been no upload and no new question (`CloudSync.cs:100-102`, `148`). [Measured] A cloud save from a newer game,
or an unreadable one, shows "Offline... It uploads when you're back online" and retries forever (`CloudSync.cs:73`,
`124-129`). [Code] A late reply can also swap the save and jump to the home screen in the middle of a battle, losing that
fight (`Game/App.cs:208-214`).

**Fix.** Ask again on the next home visit. Give "update needed" and "cloud copy unreadable" their own messages. Hold any
swap until the battle ends. **Effort** S. **Risk** low.

### 11. Cloud save will not survive a reinstall as written

**Evidence.** [Code] Sign-in is guest only (`UgsCloudSave.cs:31`). [Docs] Unity says a guest account that is not linked
cannot be recovered once its sign-in token is lost, and gives uninstalling as the example. The player would get a new
empty account while the old save sits out of reach.

**Fix.** Google Play Games sign-in, already in the [backend plan](2026-12-11-backend.md), has to ship together with cloud
save, not after it. Until an account is linked, Settings should not suggest the save is safe on a new phone.

**Effort** M, plus the owner's console setup. **Risk** medium.

### 12. An older game version deletes newer content

**Evidence.** [Measured] A save with the current version number but newer content was loaded. The unknown hunter (level
40, 6 stars), Echo and skin were gone, an unknown Relic had become a different one, a new currency was dropped, and the
result was saved at once with nothing kept aside. Gear worn by the removed hunter stayed "worn": auto-equip skips it and
it cannot be salvaged. The player can still move it by hand.
[Code] `Core/Save.cs:914-921`, `Core/Skins.cs:111`, `Game/App.cs:332`.

This needs an older game to open a newer save, so on one phone it is unlikely. With cloud save and two phones on
different versions it is ordinary. Renaming or removing an id in a future update would do the same to everyone.

**Fix.** Raise `PlayerSave.Version` whenever content or a field is added, so older games refuse the save. Keep unknown
entries in a "parked" list instead of deleting them, and bring them back when known. Free gear from units that are gone.
Add a test that fails if a released id disappears without a rename entry.

**Effort** M. **Risk** low.

## Part C: must exist before the first real-money sale

### 13. Nothing records which purchases were already paid out

**Evidence.** [Code] `MonthlyPass.Grant` takes no purchase id, and the save has no list of handled purchases
(`Core/MonthlyPass.cs:40-46`). [Measured] Calling it twice for one purchase paid 600 crystals and 60 days. If the pass is
off when a paid purchase arrives, it refuses. [Docs] Google Play refunds a purchase not acknowledged within three days,
and says to check that each purchase token was not used before.

Findings 7 and 9 apply here as well: a purchase kept only in the save disappears when the other copy wins.

**Fix.** In this order: the server checks the purchase, records its token and adds the balance; the phone shows it; then
the purchase is acknowledged. Check for unfinished purchases at every launch and return. Bought crystals and skins should
live on the server, outside the save that gets swapped. **Effort** L. **Risk** high; test with Google's test purchases.

### 14. Backup codes can be edited and reused

[Measured] A code decoded, changed to 2,000,000,000 crystals and encoded again was accepted (`Core/SaveCode.cs`). A code
copied before a summon can also be loaded to try again. For a single-player game with no sales this is acceptable. Once
crystals are sold, a code must not carry bought balances. **Effort** S once finding 13 exists. **Risk** low.

## Leave alone

- Saving before the reveal for summons, and in the same step as battle rewards and tutorial steps. [Code]
- Resuming the free tutorial summon: it shows the same cards and gives nothing twice (`Core/Tutorial.cs:111-123`). [Code]
- Rules that check first and then change the save, so a refused action costs nothing. [Code]
- Saving on pause. Phones often close a paused game without a quit message. [Code]
- The backup code's damage check. [Code]
- PlayerPrefs as the store. The save is small and there is no evidence of half-written files. A second copy (finding 1)
  gives more safety than moving to a new file format. [Judgement]

## How to verify

1. Add each [Measured] case above as a test in the C# test job. `CloudSync` needs a small seam for its clock and storage
   so it can run there with a pretend cloud.
2. Keep one real save from each released version in the tests and load all of them on every change.
3. On a phone: force-close during a win, a summon and a pause; fill the storage and play; set the date forward and back;
   uninstall and reinstall with Android backup on.
4. With cloud on: two phones, both open, in every order of play, offline and back.

## Suggested PR split

1. Safe loading: last good copy, no silent new game, message screen (finding 1). **Before launch.**
2. Clock rules: stuck timers and date switching (3, 4), with 5 and 6 if wanted. **Before launch.**
3. Android backup setting and phone test (2). **Before launch.**
4. Version and unknown-id safety (12). **Before the first content update.**
5. Sync rewrite: write lock, upload ids, kept copies, clearer states (7 to 10), then linked sign-in (11). **Before cloud
   save is switched on.**
6. Purchase record on the server (13, 14). **Before any sale.**

## Questions for the owner

1. Is it acceptable to launch with cloud save off, relying on Android's backup and the backup code? If not, PR 5 and
   Google Play Games sign-in become launch work.
2. Should finished daily missions be paid out after midnight, or expire as they do now?

## Not checked

A real phone, a full disk, Unity's own JSON reader, the backup setting inside a built app, and the live cloud service.

## Sources

- [Android Auto Backup](https://developer.android.com/identity/data/autobackup)
- [Unity guest sign-in](https://docs.unity.com/ugs/en-us/manual/authentication/manual/use-anon-sign-in)
- [Unity Cloud Save write locks](https://docs.unity.com/en-us/cloud-save/concepts/write-locks)
- [Google Play Billing](https://developer.android.com/google/play/billing/integrate)
