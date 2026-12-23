# Balance review (2026-12-23)

**Version 1.0** (2026-12-23): review and proposal only. Nothing is built; the owner picks what goes ahead.

**Goal.** Check whether the numbers do what they should: stages that ask something of the player, upgrades that matter,
hunters worth having at every rank, and something left to do after the first week.

**How this was checked.** The rules in `Core/` were read, then copied to a scratch folder and run without Unity by a
simulator that plays the real rules: real rewards, energy, summons, gear drops, missions, Ladder and expeditions. The
copy was identical to the repository at commit d364d96. Every claim is marked:

- **[Code]** read in the code, or arithmetic on its constants.
- **[Measured]** from simulated battles; the sample size is given.
- **[Judgement]** an opinion. Needs players or the owner.

"Break-even level" is the enemy level a team beats half the time, averaged over all 28 story line-ups. It turns every
upgrade into one unit: **+1 means the team can face enemies one level higher**. Paths are under
`unity/Assets/Ranksurge/Scripts/Core/` unless they start with `Game/`.

### The simulated players

All are free players: two sessions a day, story fights on Auto, no crystals spent on energy, no monthly pass.

| Player | What they do | Story fights a session | Sample |
|---|---|---|---|
| Ordinary | Auto-equips gear, trains the lowest teammate, summons, spends Kai's points 3 Strength : 1 Vitality : 1 Agility. Never upgrades skills, enhances, evolves or infuses | up to 8 | 200 players, 60 days |
| Eager | As above, plus spends gold on whatever adds most Power, evolves and infuses | no limit | 200 players, 60 days |
| No summons | The ordinary player after the free tutorial ten, never summoning again | up to 8 | 100 players, 30 days |
| No gear | The ordinary player, wearing nothing | up to 8 | 100 players, 30 days |
| Careless | Never summons again, trains, equips or spends a point | up to 8 | 200 players, 60 days |

These habits are assumptions, not data from real players. Days depend directly on how many fights a player does; win
rates and losses depend on it much less.

## In short

The combat rules are sound: ranks matter, no single team breaks the game, Auto plays well, and the shown summon odds are
exactly what the code does. The problem is **the story is far too easy for anyone who equips gear and trains**. The
ordinary player finishes Normal, Medium and Hard, 84 stages, in six days and practically never loses. After that nothing
in the game is harder, while gold and gear keep piling up.

There are also four real bugs: Surge Sigils cannot be spent after the tutorial, the last Echo rank's ultimate bonus does
nothing for six of seven Echoes, the Echo training preview shows stats going down, and two hunters sell skill upgrades that
do nothing. And two traps: Vitality is by far Kai's best stat, and Auto often makes Kai worse when he wears a Relic.

## What exists today

### Difficulty curve [Measured]

Ordinary player, 200 runs. Turns are single actions by anyone, median. "Spare" is how many levels above the stage the
team could still win half the time (24 of the saves from a 40-player run, 280 fights per step).

| Boss stage | Enemy level | Day | Kai / team level | First-try wins | Turns | Spare levels |
|---|---|---|---|---|---|---|
| Normal 1-4 | 4 | 1 | 10 / 2 | 100% | 20 | +6 |
| Normal 3-4 | 12 | 1 | 13 / 11 | 100% | 22 | +14 |
| Normal 5-4 | 20 | 2 | 17 / 19 | 100% | 49 | +16 |
| Normal 6-4 | 24 | 2 | 18 / 22 | 100% | 49 | +9 |
| Normal 7-4 | 28 | 2 | 22 / 27 | 100% | 51 | +14 |
| Medium 1-4 | 14 | 2 | 22 / 28 | 100% | 10 | +45 |
| Medium 7-4 | 38 | 4 | 33 / 43 | 100% | 54 | +22 |
| Hard 1-4 | 24 | 4 | 36 / 46 | 100% | 14 | +64 |
| Hard 7-4 | 48 | 6 | 46 / 59 | 100% | 59 | +33 |

Normal takes about 640 turns in all, and all three tiers about 1,930.

### What an upgrade is worth [Measured]

16 eager-player saves, 280 fights per step. The range is 95% uncertainty across saves.

| Change | On reaching Normal 6-4 | On reaching Medium 7-4 |
|---|---|---|
| Take all gear off | -15.5 ±1.4 | -32.6 ±2.1 |
| Kai's points all in Vitality instead of 3:1:1 | **+5.6 ±0.6** | **+10.1 ±1.6** |
| +5 levels on Kai | +3.3 ±0.3 | +3.6 ±0.4 |
| +3 enhance on every worn piece | +2.7 ±0.4 | +5.1 ±0.8 |
| +5 levels on the three teammates | +2.5 ±0.3 | +2.9 ±0.6 |
| +1 level on every skill | +0.8 ±0.1 | +0.8 ±0.3 |
| +1 star on every hunter | +0.6 ±0.2 | +0.8 ±0.5 |
| Remove all set bonuses | -1.0 ±0.2 | -2.2 ±0.7 |
| Remove all Relics | 0.0 ±0.7 | -1.6 ±1.1 |

## Findings, by player impact

### 1. The whole story is won in six days, almost without a loss

**Evidence [Measured].** The ordinary player had fewer than 10 losses across about 16,800 story fights (200 players, 84
stages). All 200 finished Hard, on day 6. The eager player, with no limit on fights, finished all three tiers on day 1
with 2.1 losses on average. Without gear, stage 6-4 needs about level 36 (finding 11); gear covers the gap. The player
who wore no gear lost about 48 fights and still finished around day 9.

**Evidence [Code].** First clears cost no energy (`Energy.cs:49`), so nothing paces the story. Medium and Hard only add
10 and 20 levels (`Difficulty.cs:24`), so each new tier starts *below* where the last one ended: level 28 to 11, then 38
to 21. Hunters grow 9% a level and enemies much faster, but gear grows with the stage and closes the gap.

**Effect [Judgement].** Medium and Hard are a victory lap. Summons, stars, skills and team choice are not needed.

**What was tried [Measured].** 60 ordinary players per setting, 21 days, changing only the two tier offsets:

| Medium / Hard offset | Hard finished | First-try wins at Hard 7-4 | Turns, all tiers | Losses per player |
|---|---|---|---|---|
| +10 / +20 (today) | day 6 | 100% | 1,918 | 0.0 |
| +20 / +45 | day 6 | 100% | 2,839 | 0.0 |
| +28 / +56 | day 6 | 97% | 3,245 | 0.1 |
| +35 / +75 | day 6 | 97% | 3,853 | 0.3 |

Higher tiers alone make fights longer, not harder, because better drops arrive with them.

**Change.** Two steps, each checked with the simulator before it ships:
1. Raise the offsets to about **+28 / +56**, so each tier starts where the last one ended. This removes the drop and
   makes fights longer, but it does not fix the pace.
2. Slow the power that comes with the stage. The first thing to test is the size of gear stats per item level, since gear
   is worth more than everything else. Aim for the 70% first-try win rate on boss stages that the economy simulator plan
   already uses as its "winnable" line, for a player who equips and trains.

**Effort** M. **Risk** medium: every player feels it, and saves already past Hard must keep their clears.

### 2. After Hard there is nothing left to push against

**Evidence [Measured].** The ordinary player's hunters are near level 94 by day 14 and at the cap of 99 (`Breach.cs:45`)
by day 28. Unspent gold goes from about 8,000 on day 7 to 120,000 on day 14 and 1.1 million on day 30. Those players do
leave skills and enhancing unbought, but the eager player, who buys both, still holds 840,000 on day 30.
Crystals keep coming (about 5.5 ten-pulls a week from day 7 to day 28), with 44 to 46 of the hunters owned and nothing
that needs the rest.

**Evidence [Code].** Ladder tiers from Bronze to Surge give no reward; they are only a name and a colour
(`Ladder.cs:78-84`, `186-190`, `Game/ArenaScreen.cs:62-71`).

**Change.** One endless mode is worth more than more stages: a tower whose floors keep rising in level, using today's
line-ups and rules, with a first-time reward per floor. The break-even table shows teams at very different strengths, so
every player would find their own wall. Then add a small weekly reward for the Ladder tier reached.
**Effort** L for the tower, S for Ladder rewards. **Risk** low.

### 3. Bug: Surge Sigils cannot be spent after the tutorial

**Evidence [Code].** Each Medium and Hard boss pays one Surge Sigil on first clear, 14 in all (`Save.cs:387-391`), and
the result screen shows them (`Game/ResultPanel.cs:69`). The comment there says they cover Kai's path from E to S. But
the screen that spends them, `RankUpScreen`, opens only from the tutorial (`Game/TutorialFlow.cs:60`) and from itself
(`Game/TeamUpScreen.cs:178`). No other screen leads to it.

**A button alone is not enough [Code, Measured].** Kai's rank is only his level (`GameData.cs:749`), and ranking up
jumps him to that level. The ordinary player gets the first sigil at Kai level 23 and holds all 14 by about day 6, when
Kai reaches level 50, S rank, by himself. From there sigils can never be used (`Save.cs:847`).

**Change.** Give sigils a use that levels cannot replace, and a button on Kai's page. Simplest: each sigil buys a
permanent bonus for Kai, such as +1% attack and health, or one level of a skill. Keep the tutorial's rank-up as it is.
**Effort** S to M. **Risk** low; players keep the sigils they hold.

### 4. Vitality is far better than Strength or Agility for Kai

**Evidence [Measured].** Kai at level 20 with 95 points and the starting team, no gear, 8 independent runs of 1,120
fights per level:

| Points | Break-even level |
|---|---|
| All Vitality | **27.8** ±0.1 |
| Half Strength, half Vitality | 26.6 ±0.1 |
| 3 Strength : 1 Vitality : 1 Agility | 24.8 ±0.1 |
| All Agility | 23.3 ±0.1 |
| All Strength | 22.9 ±0.1 |

The gap grows with level and gear (the table above). **[Code]** One point gives 42 health *and* 1.8 defence, or 3.2
attack, or 0.35 speed and 0.25% critical chance (`GameData.cs:782-786`). Points cannot be moved later: the only call
adds them (`Save.cs:547-552`).

**Effect [Judgement].** A player who picks Strength, the natural choice for a hero with a blade, is about five levels
weaker for good, and the game never says so.

**Change.** Vitality to about 24 health and 1.0 defence, Strength to 4.5, Agility to 0.9 speed. Measured, this cuts the
gap from 4.9 levels to 3.2 and leaves a 3:1:1 Kai almost unchanged (24.8 to 24.6). It still favours Vitality, so a second
pass is needed. Also add a points reset. **Effort** S. **Risk** medium: Kais built on Vitality get weaker, so give every
player one free reset with it.

### 5. A Relic on Kai is wasted or harmful on Auto

**Evidence [Measured].** Same team, an Epic +5 Relic on one unit. Change in break-even level, ±0.1:

| Relic | On Kai | On Sera | On Narae | On Gunho |
|---|---|---|---|---|
| Rift Lantern | 0.0 | +1.2 | +0.9 | +1.0 |
| Warden Seal | **-0.2** | +0.9 | +0.6 | +1.0 |
| Hunter's Mark | **-0.7** | +0.5 | +0.3 | +0.4 |
| Storm Idol | **-1.1** | +0.1 | -0.1 | 0.0 |

**Evidence [Code].** Auto uses a Relic whenever it is charged, before Kai's four inherited moves and his skill
(`Battle.cs:364`, `367-380`). Kai has better things to do with the turn. Storm Idol helps nobody here.

**Change.** Move Relics after the inherited moves in `AutoOrder`, or skip one when a ready skill does more. Raise Storm
Idol. **Effort** S. **Risk** low, but it changes Auto results, so the fixed-seed tests may need new expected values.

### 6. Bug: the "Sworn" Echo bonus does nothing for six of seven Echoes

**Evidence [Code, Measured].** Rank 5 promises "a 20% stronger ultimate" (`EchoRank.cs:39`, also `Tips.cs:63`). The
bonus only applies to a move in the ultimate slot (`Battle.cs:198`). Listing every district boss's moves shows only the
ant has one. The goblin's and wolf's Rampage lands in the skill slot (`Battle.cs:139-148`); the golem, orc, demon and
drake have only a basic and a skill. The +28% stats of that rank do work.

**Change.** Apply the 20% to the Echo's strongest move, whichever slot it is in, and say "strongest move" in the text.
**Effort** S. **Risk** none.

### 7. Bug: training a ranked Echo previews a loss

**Evidence [Code, Measured].** The preview works out the next level without the Echo's rank (`UpgradePreview.cs:75`). For a
rank 3 drake at level 45 it shows health 8,003 to **7,150**, attack 1,058 to **945** and defence 416 to **371**. The real
result is 8,151 / 1,078 / 423. It also checks the hunters' level cap, not the Echo's own (`UpgradePreview.cs:72`).

**Change.** Pass the Echo's rank and use its own cap. Add a test that the preview equals the real result for every kind
of unit. **Effort** S. **Risk** none.

### 8. Bug: two skill upgrades take gold and change nothing

**Evidence [Code, Measured].** A skill level scales only damage and healing (`Battle.cs:199-200`). A scan of all hunters
finds two skills with neither: Lucien's "A Toast to You" (`GameData.cs:294`) and Nikolai's "Open the Sack"
(`GameData.cs:520`). The page leaves out the "Next level" line but still sells the upgrade
(`Game/RosterScreen.cs:645-663`), 7,500 gold to the top level (`Save.cs:581`).

A smaller case: the shield part of six healing ultimates never grows with skill level (`Battle.cs:564`); only the heal does.

**Change.** Let levels raise the attack bonus or shorten the wait for those two, and scale the shield part too.
**Effort** S. **Risk** low.

### 9. The Ladder stops being a contest after the first districts

**Evidence [Measured].** Eager-player saves, 2,400 fights per rival type per row:

| Save taken on reaching | Easy | Even | Hard |
|---|---|---|---|
| Normal 2-4 | 99% | 87% | 49% |
| Normal 4-4 | 100% | 98% | 87% |
| Normal 7-4 | 100% | 99% | 95% |
| Hard 7-4 | 100% | 100% | 99% |

The ordinary player won 97% of 60,000 "Even" fights.

**Evidence [Code].** Rivals copy the team's Power (`Ladder.cs:135`), but Power counts only health, attack and defence
(`Save.cs:272-277`). Rivals get no bonus speed or critical chance (`Ladder.cs:148`), no sets, infusions, forged perks or
Relics, and none of Kai's inherited moves. They also bring three hunters against four.

**Change.** Give rivals the team's average bonus speed and critical chance, and raise the three shares until a mid-game
team wins about 90 / 65 / 40%. **Effort** S. **Risk** low; players earn fewer Ladder crystals (five Even wins pay 150 a day now).

### 10. A few hunters stand out, and several damage dealers are weak for their rank

**Evidence [Measured].** Kai, the hunter and two random teammates, all level 20, one star, no gear, 4,000 fights each
(±1.6 points at 95%). The average is 45%.

| Rank | Average | Strongest | Weakest |
|---|---|---|---|
| S | 55% | Liv 69%, Ezra 64% | Sera 50% |
| A | 50% | Hollis 65%, Estelle 64% | Yuna 42%, Silas 42% |
| B | 46% | Gunho 57% | Lucien 37% |
| C | 42% | Oren 55% | Lio 36%, Dex 36% |
| D | 35% | Tamsin 38% | Pip 32%, Rowan 32% |

Rank order is right. The pattern is by role: with everyone given equal base stats, tanks average 61% and healers 56%,
while damage dealers average 49% and debuffers 47%. Oren (C) beats Sera (S). The best team found among 6,000 random ones,
Kai with Hollis, Ezra and Liv, breaks even at 32.8 against 24.9 for the starting team: strong, but not game-breaking.

**Change.** Leave the top alone and lift the bottom: about +10% on the skill and ultimate of Yuna, Silas, Lucien, Dex,
Lio, Pip and Rowan, then measure again. This suits a game where people already own these hunters. Slightly lower Oren's
blind or shield only if he still stands out. **Effort** S. **Risk** low.

### 11. Stage difficulty jumps up and down

**Evidence [Measured].** Level the starting team needs, without gear, to win 90% (400 fights per level):

| Stage | 5-3 | 5-4 | 6-1 | 6-2 | 6-3 | 6-4 | 7-1 | 7-2 | 7-3 | 7-4 |
|---|---|---|---|---|---|---|---|---|---|---|
| Level needed | 18 | **27** | 21 | **30** | 30 | **36** | 25 | **38** | 40 | **47** |

In the last two districts the first stage is 6 to 10 levels easier than the boss before it, and the second stage jumps by 9 to 13.
District 1 needs nothing at all. Nobody who equips gear notices today (finding 1), but the careless player lost at 5-4
about 34 times and at 6-4 about 81 times, reaching 7-1 around day 14.

**Change.** When finding 1 is worked on, give first stages a third enemy or stronger ones, and soften 5-4, 6-2 and 7-2.
**Effort** S. **Risk** low.

### 12. Small things

- **Too much critical chance is wasted.** Anything over 100% does nothing (`Battle.cs:440`). Kai averages 99% on
  reaching Hard 7-4 for the ordinary player, and the eager player has 196% by day 60. **[Measured]** Show "max" at 100%,
  or turn the extra into critical damage. **Effort** S.
- **The Shard Shop gear crate falls behind.** Its level stops at 28 even for players on Hard, where drops reach 48
  (`Ascension.cs:165`). **[Code]** Use the highest level cleared on any tier. **Effort** S.
- **The Howl perk does nothing for 44 of 49 recruitable hunters**: it strengthens a turn push that only Lio, Aya, Rin, Dex
  and Eira have on their skill (`Battle.cs:185-186`). **[Code]** Give it a small push of its own. **Effort** S.
- **The type of one hunter hardly matters.** Changing only Sera's type moved the break-even level by 0.4 at most. Turning
  types off for everyone cost 1.4 to 3.9 levels, so types work, but as a team-wide effect. **[Measured]** No change needed
  now; look again when stages are harder.

## Good already, leave alone

- **Summon odds are honest [Code, Measured].** The screen reads the same table the summon uses
  (`Game/RecruitScreen.cs:59`, `85`). 20 million rolls gave S 1.00%, A 5.00%, B 20.00%, C 40.01%, D 33.99%, against
  1 / 5 / 20 / 40 / 34 shown. With the guarantee, S is 1.81% of 4 million calls and the longest wait was 80. Hunters
  within a rank are equally likely, and all 49 can be summoned.
- **Auto is good [Measured].** A sensible hand player, choosing targets and moves by expected value, did 0.4 to 2.7 levels
  better than Auto on real saves. Basic attacks only are 9 to 24 levels worse, so skills matter a lot.
- **No stun or poison lock [Measured].** A team built on stuns takes away 51% of a boss's turns, and one built on poison does
  59% of its boss damage that way, yet both break even below the starting team.
- **The damage formula [Code].** Defence shrinks damage by a ratio, so nothing becomes immune, and the ±8% spread is small.
- **Free players are treated well.** The player who never summoned again finished Hard on the same day as the one who did.

## How to verify

- **Local gate:** CoreTests, GameCheck and UgsCheck with 0 errors.
- **New edit-mode tests, run by CI:** training preview equals the real result for every unit; every sellable skill upgrade
  changes at least one number; rank 5 raises one move for all seven Echoes; an earned sigil always has a use before S rank.
- **The simulator**, before and after each number change: first-try wins per boss, day of each tier, break-even table.
- **Only players can settle** how many fights they really do in a day, and whether losing now and then feels fair.

### The simulator

It is two small console programs that compile `Core/` directly: one plays whole accounts day by day, the other measures
hunters, upgrades, relics, odds and the Ladder. 200 accounts for 60 days take one to three minutes. It would fill the
gap left by `plans/2026-12-13-economy-simulator.md`, which was never built. It is not in the repository. To keep it, move it to
`agent-tools/` with a usage line and a README row, as the project rules ask.

**Limits.** Player habits are assumed. The hand player is a simple rule, not an expert. Hunters were compared at level 20
without gear, so late-game order may differ. Nothing was checked in Unity or on a phone.

## Suggested PRs

| PR | Contents | Findings | Effort |
|---|---|---|---|
| 1 | Bug fixes: Echo rank bonus, training preview, empty skill upgrades, gear crate level | 6, 7, 8, 12 | S |
| 2 | Simulator into `agent-tools/` | | S |
| 3 | Sigils get a use and a button | 3 | S to M |
| 4 | Kai's points and a reset, Relic order on Auto, weak hunters | 4, 5, 10 | M |
| 5 | Story and Ladder difficulty | 1, 9, 11 | M |
| 6 | Endless tower and Ladder tier rewards, with its own plan | 2 | L |

PR 2 comes before 4 and 5, so their numbers are measured and not guessed. PR 5 comes after 4, because Kai's points change
how hard every stage is.

## Questions for the owner

1. **How long should the story last for a free player?** Today it is about 6 days for all three tiers. Recommended: about a
   week for Normal and a month for Hard. The answer sets every number in finding 1.
2. **What should Surge Sigils buy?** Recommended: small permanent bonuses for Kai, since levels already give him his ranks.
3. **Is it fine to weaken Vitality for existing players, with one free reset?** Recommended: yes. The alternative is only
   raising Strength and Agility, which makes the story even easier.
