# No save files: every player's progress in the database

**Version 1.2** (2026-12-31): PR 1 is merged (#245). PR 2, the server, is built and live in `beta`. The game doesn't use it yet: that is PR 3.
**Version 1.1** (2026-12-31): approved ("1 yes, 2 yes"). PR 1, the trial, passed on Subarna's phone. PR 2, the server, is next.
**Version 1.0** (2026-12-31): plan only.

Subarna, 2026-12-31: "I would want to remove save files altogether before launch. Everything in the db".

Once approved, this replaces the two-phone sync, Undo and backup codes of [cloud saves](2026-12-26-cloud-saves.md). It keeps that
plan's Google sign-in, promo codes and Delete, and it is the base for [payments](2026-12-12-release-readiness.md).

## What changes for a player

- **The game needs a connection.** Without one it shows "No connection" and Try again. No screen or fight can be played offline.
- Progress is the same on every phone signed in to the same Google account. There is no question about which copy to keep.
- Uninstalling loses nothing once signed in. A guest who uninstalls can still lose the account, and Settings keeps saying so.
- Backup codes, "Undo" and "couldn't read your save" go away.

## What stays on the phone

Nothing that is progress: volume, shake and similar settings, the downloaded videos, the error list and the sign-in token.
Which hints were seen and the Night Post marks move to the database only if losing them would annoy someone on a new phone.

## How it works

**Database: Unity Cloud Save, Protected data.** The player can read it, only our server code can write it. It is in the Unity
project we already use, so there is no second service to run. It allows 5 MiB for each player.

**Server code: Unity Cloud Code, C#.** It runs the same `Ranksurge.Core` rules as the game.

1. The game sends what the player did ("recruit 10", "enhance item 57"), never the result.
2. The server loads the player's record, runs the same rule, and writes the record back with its write lock.
3. It returns what changed, and the screen shows that.

- **Each request has an id.** The server remembers them, so a repeat after a lost reply never pays or charges twice. Older requests are refused.
- **Random results and the clock are the server's:** summons, loot, energy, daily resets, expeditions.
- **Small free changes** (team, equip, lock, hints seen) show at once and are sent together. If the server disagrees, its answer wins.
- **Fights.** The server gives the seed at the start. The phone plays the fight, then sends the list of moves. The server plays the
  same moves again and pays only for the result it gets itself. A changed game can't invent a win.
- **Lost connection in a fight.** The fight can be finished and the result is sent when the connection returns. If the game is closed
  first, that fight is lost. Nothing was charged for it, because energy is taken with the result.
- **Old game versions.** The server says "please update" when a game is too old for its rules. The rules in the game and on the
  server must match, so they are released together.

## Measured, 2026-12-31

A throwaway program ran the current Core rules on .NET 8 in a Linux container, not in Cloud Code.

| | Result |
|---|---|
| New player's record | 2 KB |
| Full stash (600 items) and 45 hunters | 172 KB |
| Reading and writing that full record | about 16 ms |
| Replaying a recorded fight | 5,000 of 5,000 identical, 0.2 ms each |

**Not known yet:** that a phone's processor gives exactly the same fight as the server. Both ran on one machine here. PR 1 checks it
on Subarna's phone, because the whole fight check depends on it.

## Cost

Listed free each month: 1 million Cloud Code calls, 20 compute hours, 1 million Cloud Save writes and 1 million reads. At a guessed 40 calls
a player a day, that is about 800 daily players. After that, calls cost $1.50 a million, plus compute and storage traffic.
**Billing must be set up before launch:** Unity's docs say that passing a free limit blocks all its services, and now that would stop
the whole game. Prices were read from search results, so check them on Unity's page first.

## Work, in order

Each PR is reviewed by a different agent and passes CoreTests, GameCheck and UgsCheck.

1. **Prove it.** A small Cloud Code module with the Core rules, in `beta`: load, one summon, one fight replayed from a real phone.
   Measure waiting time and cost. **Stop and rethink if fights differ or a tap takes over about half a second.**
2. **The server.** Every action as a request, with request ids, server time and server randomness. Tests: lost reply, the same request
   twice, two phones at once, out-of-order requests, made-up fights.
3. **The game.** `Persist` and `Chrome.Try` are used on 89 lines in 29 files under `Scripts/Game`. Each one that changes progress sends a request
   instead. Waiting, retry and "No connection" are built once and shared. First launch and the tutorial are included.
4. **Google Play Games sign-in**, linking a guest, and Delete account. Needs the Play account.
5. **Remove the old way:** `SaveStore`, `SaveVault`, `SaveKeeper`, `SaveCode`, `SaveSync`, `CloudEngine`, `SaveTroubleScreen`, and their
   Settings rows. Subarna's own progress is copied in once before this. The old save on a phone is deleted only after the server confirms its copy.
6. **Switch on `production`**, a daily backup of the database we can restore from, an alert when errors rise, and the privacy policy and data safety answers.

Payments come after 6, in an update. Purchases get their own list in the database, so none can pay out twice.

## Risks

- **Unity's service down means the game is down.** Today it would still run. Accepted by going online only.
- **Launch moves back.** This touches every screen that spends or earns. The 14-day closed test should start after PR 3, so testers
  try the real thing.
- **Waiting on taps.** The first call after a quiet 15 minutes can be slow. PR 1 measures it.
- **A bad server release reaches everyone at once.** Every release goes to `beta` first, and the last one can be put back.

## Rejected

- **Our own database (Postgres) and server:** more freedom, but we would run logins, security, backups and scaling ourselves.
- **Keep the phone's save and only move crystals:** less work, but it leaves the save files Subarna wants gone.
- **Uploading the whole record from the phone:** easy, but an edited phone could still upload anything.

## Decided by Subarna, 2026-12-31

1. "No connection, no game" is fine, fights included.
2. Testers start fresh at launch and only Subarna's progress is copied.

## PR 2: how the server is built

**One list of actions, run on both sides.** `Core/Actions.cs` holds every way progress can change, about 60 by name. The server runs one with its
own dice and time and answers with just those; the phone then runs the same one and gets the same result. So answers are tiny, and
the screens keep the result objects they draw today. `Account.Mark` compares the two after every action. If they ever differ, the
phone takes the server's copy.

| File | What it is |
|---|---|
| `Core/Actions.cs` | Every action, with its checks |
| `Core/Account.cs` | What the server keeps: progress, the fight in progress, the last sale (for Undo), time and day |
| `Core/OnlineGame.cs` | The messages, and the phone's side: one request at a time, repeats, a second phone. PR 3 puts the screens on it |
| `Core/GameClock.cs` | Holds the server's time while an action runs, also for rules that used to read the phone's clock |
| `unity/server/Module` | The server: `Game.cs` (the rules of a request), `Records.cs` (the database), `Endpoints.cs` (Open, Play, Delete, Wake) |

- **Nothing twice.** Each start of the game is a session with numbered requests. The server knows the last one and its answer; an older
  number is refused. This replaces the trial's list of 50. Four phones can be open at once.
- **Free choices** (team, gear on and off, hints) show at once and are sent with the next action.
- **Your day** starts at the player's own midnight, as now. The day never goes back, so changing the time zone gives at most one day early, once.
- **A new player's record** gets a name of its own, and the oldest is used, because the database can't write "only if there is none".
- **After any change to the rules or actions, raise `GameRequest.RulesNow`** and release game and server together. An older game is told to update.

**Closed while building:** the same oath sent twice would have added its attack bonus twice; the free ten summons could be taken again by
an account that skipped the guide; energy could be spent elsewhere between starting and winning a replay.

**From the independent review (2026-12-31).** It found no way to make crystals, pay twice or roll again, and these, now fixed:

| Finding | Fix |
|---|---|
| The dice are known once a fight starts, and the team could still be changed: Hard arena wins went from 5 to 26 of 30 | A fight counts only with the team and gear that started it |
| A choice made while an answer was on its way could make a finished sale look refused | The phone goes back to before the choice, does what the server did, then makes the choice again |
| More than 60 waiting choices were lost with a wrong message | They go in several requests, and stay until the server has them |
| One small request could keep the server busy for most of a second | At most 40 actions and 3 heavy ones in a request |
| Selling and taking back could fill the stash past 600 | Taking back needs room |
| Ending an old arena fight reset today's tickets | Rivals of an older day are drawn without touching today |

**Still true:** a changed game knows the dice of its own fight, so it can try moves offline and send the best ones (15 of 30 Hard arena wins
instead of 5). It can't invent a win. Closing that would need an answer from the server for every move.

The reviewer checked the fixes again and would merge. Two small cases from that second look are fixed too: a request the server never accepts
is no longer sent for ever, and a choice made while only some were sent no longer reloads the account.

**Still to check on a phone:** arena rivals. They are worked out from the player's team, and the first phone test only had breach fights. The
"Server test" now has 50 arena fights among its 200, and compares every fighter too.

**Before launch:** a limit on requests per player, a billing alert, and a rule for "Start a new game" that keeps bought crystals once they exist.

**Checked:** 75 server tests, one of which fails when an action has no test. They cover lost answers, late requests, made-up wins, cheating, the
time zone, and two phones doing random things in any order. Live in `beta`, an automatic player went through the guide, first fights, summons and
two phones at once: 9 of 9 runs ended the same on both sides. An action usually takes 80 to 95 ms from a cloud computer.

**The slow first call, measured after 21 quiet minutes:** 15.2 s in all, of which our own code took 0.4 s. The server process had been up for
11 s by then, so nearly all of it is Unity starting a sleeping server. Faster code can't fix that. The server must be kept awake
(a scheduled call at least every 10 minutes, which needs one more role on the Unity key), and the game calls `Wake` as soon as it opens.

**Not measured yet:** a full account (600 pieces, 172 KB) on the real server, and all of this from a phone.

**Arena tickets** are used when the fight starts, so leaving one is no free second try (Subarna, 2026-12-31). A crash costs the ticket too.

## PR 1: what the trial is

- **`unity/server`:** the Cloud Code module `RanksurgeServer` with three calls: load, ten summons, and check fights. It works in `beta` only
  and keeps its own `trial` record. It never reads or changes anyone's save.
- **`Core/FightProof.cs`:** a fight as two characters per move of the player's team. Enemy moves are not sent; the server works them out,
  or a changed game could make the enemies play badly. The mark compares every number in the fight to the last bit.
- **"Server test" in Settings**, in beta builds: the phone plays 200 fights with 10 teams, over all chapters and tiers, and the server
  replays them. It also times 8 summons and sends one of them twice. The result has a Copy button.
- **`agent-tools/deploy_server.py`** puts the module online. **`agent-tools/server-check`** runs the same test from a computer.
- No new Unity package: the calls are plain HTTPS with the sign-in we already have.

**To run it:** Cloud Code on and a `beta` environment in the Unity dashboard, and a Unity service account that may edit Cloud Code in
`beta`. Then deploy, run `server-check`, build the game, and Subarna taps "Server test".

**First run, from a cloud computer, 2026-12-31** (`server-check`, right after the upload):

| | Result |
|---|---|
| Fights the same on the server | 200 of 200 |
| A summon | usually 120 ms, slowest 244 ms |
| Loading | 68 to 80 ms once awake |
| A repeated request | paid once |
| **The very first calls** | **13.4 s, then 4.2 s** |

The slow start needs an answer before launch. After 19 quiet minutes the first call took 14.8 s again, so it is not only after an upload. Ideas: start the server's wake-up while the loading screen shows, and keep it awake with a scheduled call.

**On Subarna's phone, build 662, 2026-12-31** (Samsung SM-S948U, ARM64, Wi-Fi, test number 522132): **passed.**

| | Result |
|---|---|
| Fights the same on the server | 200 of 200 |
| A summon | usually 266 ms, slowest 4.4 s |
| Loading | 133 to 183 ms once awake |
| A repeated request | paid once |
| The very first call | 12.2 s |

So a phone's processor and the server get exactly the same fights. One summon of eight took 4.4 s; the cause is not known. PR 2 must
deal with slow answers: wake the server early, keep it awake, and show that the game is waiting.

**Passes when** all 200 fights match on Subarna's phone, a repeated request pays once, and a usual summon takes under half a second.


Sources, read 2026-12-31 through search results:
[Cloud Save player data](https://docs.unity.com/en-us/cloud-save/concepts/player-data),
[Cloud Code limits](https://docs.unity.com/en-us/cloud-code/modules/reference/limits),
[prices](https://unity.com/products/gaming-services/pricing), [billing](https://docs.unity.com/en-us/services/pricing-and-billing).
