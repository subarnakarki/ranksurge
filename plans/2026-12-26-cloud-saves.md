# Cloud saves: from dormant code to live

**Version 1.1** (2026-12-26): PR 1 is merged (#229). PR 2 is split: guest saves now ("start on guest cloud saves while i sign up"), Google sign-in once the Play account exists.
1.0: approved by Subarna ("start implementation of the plan").
Replaces [cloud save, at a later date](2026-12-23-cloud-save-for-launch.md).

**Goal:** progress survives a reinstall or a new phone, and no phone ever silently overwrites another.

**Where it stands:** sync code, a Settings row and a Unity Cloud Save adapter exist but are switched off. Safe loading and parking of unknown content are done. The [2026-12-23 review](2026-12-23-save-safety-review.md) measured one phone wiping another's cloud progress, so the sync gets fixed before it is switched on.

**Who this affects:** only you have progress today; everyone else starts new. So there is no migration to build: your phone's save uploads at your first sign-in, and you copy a backup code before that. The fixes in PR 1 still matter, because any new player with two phones would hit the same bugs.

## PR 1: make sync safe (no accounts needed, still off)
- First commit is the dated plan in `plans/`, on a new branch from `main`. Your uncommitted Unity settings changes stay out of it.
- **Write lock:** each upload says which cloud copy it replaces. If that copy changed, load and compare instead of overwriting.
- **Upload ids:** a random id, stored on the phone before sending, replaces comparing save counts. A lost reply no longer looks like another phone's progress.
- **Check again** when the game returns to the front, not only at launch.
- **Fewer false questions:** energy timers and daily resets don't count as progress.
- **Nothing destroyed:** the losing copy stays on the phone for 30 days, with Undo in Settings.
- **Clearer choice:** ask whenever both copies have real progress or the account changed. Show crystals, shards and gear; highlight neither button; never ask or swap mid-battle.
- **Honest messages** for "update the game" and "cloud copy unreadable", instead of "Offline".
- **Tests:** every measured failure becomes a two-phone test against a pretend cloud, run by `CoreTests`. `CloudSync` needs its clock, storage and dialogs made replaceable for that.

## PR 2: connect Unity and Google Play Games
- Add the Unity Authentication and Cloud Save packages and the Google Play Games plugin; link the Unity project that already hosts the videos.
- Start as a guest, then link to Play Games. If that Play account already has a save, compare the two and ask.
- Settings shows "Guest: not safe on a new phone" until linked, plus Sign in and **Delete account and cloud data**, which Google requires.
- Beta builds use a separate Unity `beta` environment, so testers never touch real players' saves.

**Split 2a, guest saves (now):**
- The two Unity packages, the project ID, and a guest account made at launch. Every build saves to `beta` until PR 4 adds `production`.
- Settings says a guest save is lost with the app, and has Delete for the cloud data. Deleting also switches cloud save off on that phone, or the next launch would upload the game again. The game on the phone stays. The wish to delete is written down first and tried until it is done, so a lost connection or a closed game never brings the data back.
- For the privacy policy (PR 4): the SDK sends a random installation ID with the player ID, the save holds a random device ID, and Android's own backup can carry a guest to a new phone.
- Never connects from the Unity editor, so tests and play mode don't make accounts.

**Split 2b (after the Play account):** the Google Play Games plugin, linking, and moving to a new phone.

## PR 3: promo codes for beta testers
- **Redeem code** row in Settings, shown in beta builds only. One code to start, giving **100,000 crystals** (the game's gems, about 1,100 summons) and **1,000,000 gold**.
- The code is checked on Unity's server (Cloud Code), not stored in the app, where anyone could dig it out. You can change the amounts, set an end date or switch it off without a new build.
- Each tester can use it once a day, so they can refill while testing. The server keeps the record, so reinstalling doesn't reset it.
- Every redemption has an id that is also kept in the save. A dropped connection neither loses the reward nor pays it twice.
- The code exists only in `beta`, so it can't work in the store game. Google Play's own promo codes don't fit: they give away paid products, and the game has none yet.
- A save that used a code is marked as a tester save.
- Tests: wrong, expired and already-used codes, a lost reply, and no connection.

## PR 4: switch on for the store
- Remove backup codes from the store build only, as you decided, including from the "couldn't read your save" screen. Check the bundle for them.
- Update the privacy policy draft and the Play data safety answers.

## Needed from Subarna (before PR 2)
- Unity Cloud: turn on Authentication, Cloud Save and Cloud Code, and add a `beta` environment.
- Play Console: set up Play Games Services with the app's signing key fingerprints and a web client. Put its secret straight into Unity's dashboard, never in chat or the repo.

## Done when
- `CoreTests`, `GameCheck`, `UgsCheck` and CI pass, and a different agent has reviewed each PR.
- On real phones: reinstall gets the save back; two open phones, offline and online in any order, lose nothing; Undo works; a tester redeems the code and keeps the reward after a reinstall.

## Not included
- Cheat protection: an edited phone save can still be uploaded. Server-run crystals and receipts come before the first real-money sale.
- iPhone sign-in.

## Assumed until Subarna says otherwise
- **Tester saves at launch:** anyone who used a code starts fresh in the store game, so nobody launches with 100,000 free crystals. Your own save carries over as long as you don't redeem a code on it. The alternative is letting testers keep everything as a thank-you.
- **Sign-in prompt:** the game connects Play Games automatically at launch, with guest as the fallback. The alternative is a button in Settings only, which more players would miss.

## Notes from building PR 1
- The rules are in `Core/CloudEngine.cs`, without Unity, so `CloudSyncTests` plays two pretend phones against a pretend cloud.
- `SaveMeta` gains the upload ids, so `PlayerSave.Version` is 4. An older build refuses a save this one has written.
- **Known limit 1:** the service has no "only if empty" upload. Two phones making an account's first save in the same moment can cross. The replaced one then follows the other on its next check, and its own copy stays in Settings for 30 days.
- **Known limit 2:** after an update that adds save fields, a phone can't tell whether it had played on. If the other phone played meanwhile, it asks once instead of deciding.
