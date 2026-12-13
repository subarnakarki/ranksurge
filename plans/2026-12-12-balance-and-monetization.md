# Balance and monetization plan

**Version 1.2** · history:

- 1.2 (2026-12-13): built and merged: energy, no replay crystals, refills, the Shard Shop tonic and extra Ladder tickets (PR #73), monthly pass rules switched off (PR #73), and expeditions (PR #74). As-built notes below. Energy is still counted on the phone; the move to server time comes with the backend.
- 1.1 (2026-12-12): Subarna picked energy, then asked to add four extras to the build: the Shard Shop energy item, expeditions for benched hunters, extra Ladder tickets at a modest cost, and the monthly pass, built but switched off until Google Play payments are set up. The other choices take this plan's defaults: no crystals on replays, refills at 50, 100, then 150 crystals up to 10 a day, the pass kept separate from the season pass, daily gates and daily deals later, no rewarded ads for now. Free refills come from the daily mission chest (one a day) and the day 7 login reward (one a week); the 1.0 text said two a day, which was wrong.
- 1.0 (2026-12-12): first version. Subarna said players can repeat Auto ×10 without paying anything, asked to limit it and see how to monetize it, and asked for a plan covering anything else that could use timed waits or paid upgrades with money or shards. Plan only; nothing here is built.

## What's wrong today

Repeat on Auto (PR #65) plays a cleared breach up to 10 times in one tap, instantly, with no cost and no daily limit. Every win pays the full replay reward.

| What a replay win pays | Old Market 1-1 (level 1) | Rift Core boss (level 28) |
|---|---|---|
| Crystals | 62 | 386 |
| Gold | 85 | 760 |
| Kai and team XP | 44 | 422 |
| Gear, Evolve stones, Echo cores, Echo shards | yes | yes |

So one Repeat ×10 on the last boss pays about 3,860 crystals, which is four ten-pulls (900 each) or two Signature skins (1,600 each), and it can be pressed again straight away. Everything else that gives crystals adds up to about 1,000 a day at most:

| Other free crystals | Per day |
|---|---|
| Login calendar (1,150 over 7 days) | about 165 |
| Daily missions (80 + 50) and their chest (150) | 280 |
| Daily quest (3 breach wins) | 300 |
| Ladder (5 tickets, 15 to 50 per win) | up to 250 |

The crystal faucet in replays is the real problem, more than the speed of Repeat. While it stays, any paid crystal pack or skin price in the [skins and shop plan](2026-12-12-skins-and-shop.md) means little, because a player can make a pack's worth in seconds. Gold, gear, stones and cores from replays are fine to keep, because those are what farming is for.

## Principles

1. **Story progress is never gated.** A first clear of a breach is always free. Limits apply to farming cleared content.
2. **Crystals stay the one premium currency.** Every paid speed-up, refill and extra entry costs crystals, and crystals come from play or from crystal packs. This matches the skins and shop plan, keeps one price list and needs only crystal packs in Play Console at first.
3. **Paying saves time, it doesn't sell power directly.** Money buys more runs, faster timers and cosmetics. Stats still come from playing those runs. No random paid boxes beyond summons, which already show their odds.
4. **Honest timers and prices.** Every wait shows the real time left, every speed-up shows its exact crystal cost before the tap, and nothing pretends to be scarce when it isn't.
5. **Instant upgrades stay instant.** Enhance, skill upgrades, Evolve, infusion and training stay instant and are gated by materials. A timer on the upgrade button itself feels like a paywall in a hunter RPG; the limit belongs on how fast materials come in.

## Part 1: limit Auto ×10 (and replays in general)

### Options

| Option | How it works | Good | Bad |
|---|---|---|---|
| **A. Energy (recommended)** | Replaying a cleared breach costs energy, by hand or on Auto. Energy refills over time. | The genre standard, easy to explain, one number limits every kind of farming, and the most natural thing to monetize (refills). | A new meter on screen; players who like long sessions hit it. |
| B. Daily repeat cap | Repeat on Auto allows, say, 30 runs a day; replays by hand stay free. | Simple, no new meter. | Hand replays still farm without limit; harder to sell (buying "more repeats" feels odd). |
| C. Repeat tickets | Each Auto run uses a ticket. Tickets come from missions, login and the shop. | Clear item, works with B. | Hand replays still unlimited; one more inventory item. |
| D. Real-time hunts | Repeat runs play out over real time (about a minute each) in the background, with a crystal "Finish now". | Fits "timed waits", feels idle-game. | Doesn't cap the total, only slows it; finish-now is the only thing to sell. |

**Recommendation: A, energy, plus cutting replay crystals.** Repeat stays instant, because it was the biggest quality-of-life win and a timer there would undo it.

### Energy, starting numbers

The economy simulator (below) tunes these before release.

- **Cost:** 5 + the district number for a replay (Old Market 5, Rift Core 11), +2 for a boss breach. A first clear costs nothing. A loss refunds all but 1, so an unlucky run isn't a full loss.
- **Refill:** 1 energy every 6 minutes, 240 a day. Cap 100, +2 per Kai rank reached, so it grows with the player.
- **Over the cap:** login rewards, missions, rank-ups and refills can push energy past the cap (up to 999); only the timer stops at the cap.
- **Repeat:** ×3, ×5 and ×10 check energy for all the runs before starting, and the confirm sheet shows the total ("10 runs · 110 energy"). Short on energy offers "Run 6" or "Refill".
- **That works out to:** about 18 Rift Core boss replays a day from the timer alone (13 energy each), versus unlimited today.
- **Existing players:** the update gives a full meter. Nothing already earned is taken away.

### Cut replay crystals

| Option | Rift Core boss replay | Effect |
|---|---|---|
| **No crystals on replays (recommended)** | 0 | Crystals come from first clears, missions, login, the daily quest, the Ladder and (later) packs. Free play is about one ten-pull a day. |
| A fifth of today | 77 | About 1,400 more crystals a day from the energy timer, roughly doubling free income. |
| Keep them | 386 | About 7,000 a day from energy; skins and packs stay cheap next to it. |

The first-clear crystal bonus (three times the replay amount) stays as it is, so progressing still pays well.

### Clock cheating

Until the server economy is live, energy runs on the phone's clock. The save keeps the last time energy was counted; if the clock goes backwards, no energy comes in until it catches up, and a jump forward gives at most one full meter. Once Unity Gaming Services is live (see the [release readiness plan](2026-12-12-release-readiness.md)), energy, refills and replays move into Cloud Code with server time, alongside crystals and summons.

## Part 2: monetizing it

### Crystal refills (on the phone, needs no Play setup)

- **Refill:** a full meter (100 energy) for 50 crystals the first time each day, then 100, then 150 for every refill after, up to 10 a day. The price on the button is the price you pay.
- **Free refills:** one from the daily mission chest each day and one from the day 7 login reward, saved until used, so free players get a top-up.
- Crystal packs from the skins and shop plan are what turn this into money: at the suggested $0.99 for 120 crystals, a refill costs roughly $0.40 to $1.25.

### Monthly pass (needs Google Play payments)

A 30-day pass bought once at a time, not an auto-renewing subscription, so there is nothing to cancel and Play's subscription rules don't apply. Suggested $4.99:

- 300 crystals at once, then 100 crystals a day for 30 days if the player logs in (3,300 in all, against 650 in the $4.99 pack).
- +40 energy cap and one extra free refill a day.
- Repeat ×20 as well as ×3, ×5 and ×10.
- A 4th expedition slot (Part 3).

The skins plan already has a season pass planned for later, with skins on a paid track. The two can stay separate (monthly pass for convenience, season pass for cosmetics), or the monthly perks can become part of the season pass. That's an open choice.

### Rewarded ads (not in the first version)

"Watch an ad for 30 energy, 3 a day" is common and earns from free players, but it adds an ads SDK, a consent prompt in the EU, new lines on the Data safety form and the privacy policy, and a bigger APK. Worth revisiting after launch numbers come in.

### Using shards

Hunter shards come only from duplicate summons and pay for the Shard Shop. Making them a speed-up currency would tie energy to the gacha and blur the one-premium-currency rule. The middle option is an **Energy tonic** in the Shard Shop: 20 shards for 30 energy, twice a day, so spare shards have a use without becoming a second premium currency. That's an open choice.

## Part 3: other places for timed waits or paid extras

| Idea | How it works | Paid part | Size | Recommendation |
|---|---|---|---|---|
| **Expeditions** | Send benched hunters on 2, 4 or 8 hour trips from the Lantern House for gold, Evolve stones, skill books and Echo cores, scaled to the furthest district cleared. They also earn XP. 3 slots. | "Return now" for 1 crystal per 2 minutes left, shown before the tap; 4th slot with the monthly pass. | M | **Yes, first.** Gives the bench a purpose, a reason to come back, and a timer that's a bonus rather than a wall. |
| **Extra Ladder tickets** | Keep 5 free a day. | Up to 5 more a day at 50 crystals each. | S | **Yes.** Small, clear, already a daily limit. |
| **Daily resource gates** | From the improvement plan: one gate per weekday that drops one material in bulk. 3 free entries a day. | Up to 3 more entries at 50, 100, 150 crystals. Uses energy instead, if preferred. | M | **Yes, after expeditions,** tuned with the simulator. |
| **Daily deals** | One Evolve stone, skill book or Echo core bundle a day at a fixed crystal price, once a day. | Crystals. | S | Optional. It's paying for progress, so keep it small and capped. |
| Timers on Evolve or Echo rank-ups | The upgrade takes hours, with a crystal speed-up. | Crystals. | S | **No.** It slows the moments players enjoy most and reads as pay-to-win. |
| Echo bind retry cooldown | A failed bind can only be retried after the next boss win. | None. | S | No paid part; only worth it if binds turn out too easy. |

## Economy simulator first

The improvement plan's top item, never built: a Core simulator that plays a typical player for 30 days (first clears, replays with energy, missions, login, Ladder, expeditions) and reports crystals, gold, stones, books and cores per day, how many days to each district, and how many ten-pulls a free player gets a week. It runs in CI like the balance tests, so later reward changes can't quietly break the economy. Every number in this plan goes through it before release.

## How it fits the other plans

- **Skins and shop:** crystals stay the one shop currency; refills, tickets and the monthly pass are new things to spend crystals or money on. Crystal pack products and the server receipt check are unchanged. The starter pack question still stands there.
- **Release readiness and backend:** energy, refills and expedition timers join summons and the Shard Shop in the move to Cloud Code with server time. Real-money items (the monthly pass, crystal packs) still wait on the Play Console account and the Unity Cloud project.
- **Store and policy:** the content rating already lists in-game purchases. Every price is shown in crystals, and Play shows real-money prices in the player's own currency. No random items are sold for money beyond summons, whose odds stay on the Recruit screen.

## As built (1.2)

| Part | What shipped |
|---|---|
| Energy | One point every 6 minutes. Cap 100, plus 2 per Kai rank (110 at S). A new or updated save starts full. A clock set back gives nothing. |
| Replay cost | 5 + district number, +2 for a boss. First clears are free. A lost replay costs 1. Replays pay gold and XP but no crystals; first clears pay three times the base crystals. |
| Refills | 50, 100, then 150 crystals, up to 10 a day. A refill adds a full cap and can go past it, up to 999. Free refills from the daily mission chest and login day 7 are saved and don't count toward the 10. |
| Shard Shop tonic | 20 shards for 30 energy, twice a day, can go past the cap. |
| Extra Ladder tickets | Up to 5 more a day at 50 crystals each, once the free ones are used. |
| Monthly pass | Rules only, switched off: +40 cap, 300 crystals on purchase, 100 crystals and a free refill a day, Repeat ×20, a 4th expedition slot. Nothing shows in the game. |
| Expeditions | Open after breach 4, from the Lantern House on the home screen. Hunters off the team go for 2, 4 or 8 hours. Per trip: gold 0.4 × a breach's gold per hour, XP 0.5 × a breach's XP per hour, 1 Evolve stone per 4 hours, 1 core of the hunter's type per 2 hours, and a skill book on 8 hour trips, at the level when the trip left. Three at once. Return now costs 1 crystal per 2 minutes left. Away hunters can't join the team. |

These numbers go through the economy simulator (next) before release.

## What was picked (1.1)

| Choice | Picked |
|---|---|
| Limit | Energy, as in Part 1 |
| Replay crystals | None on replays; first clears unchanged |
| Refill prices | 50, 100, then 150 crystals, up to 10 a day |
| Shards | Energy tonic in the Shard Shop: 20 shards for 30 energy, twice a day |
| Extras | Expeditions and extra Ladder tickets (up to 5 more a day at 50 crystals) now; daily gates and daily deals later |
| Monthly pass | Built, switched off until Google Play payments and the server receipt check exist; separate from the season pass |
| Rewarded ads | Not now |

## Order of work

1. **Energy and replay crystals (M), built (PR #73):** the energy meter, costs, refill timer and clock guard, crystal and free refills, the Shard Shop energy tonic, extra Ladder tickets, the Repeat confirm showing energy, migration with a full meter, and tests. On the phone only.
2. **Expeditions (M), built (PR #74).**
3. **Monthly pass rules (M), built and switched off (PR #73); the screen waits for payments.** Turning it on needs Google Play payments and the server receipt check from the skins and shop plan.
4. **Economy simulator (M):** next, to check these numbers before release. Subarna asked for energy to be built straight away, so it comes after rather than first.
5. **Daily resource gates (M).**
6. **Server-run energy (part of the backend's server economy, L).**

## Questions for Subarna

1. Energy (recommended), a daily repeat cap, repeat tickets, or real-time hunts?
2. Replays: no crystals (recommended), a fifth of today, or keep them?
3. Crystal refills at 50, then 100, then 150 crystals, up to 10 a day: about right?
4. The monthly pass: yes at $4.99, and separate from the season pass or part of it?
5. Shards: an Energy tonic in the Shard Shop, or keep shards out of energy?
6. Which extras: expeditions, extra Ladder tickets, daily resource gates, daily deals?
7. Rewarded ads later, or never?
