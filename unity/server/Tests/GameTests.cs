using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Ranksurge.Core;
using static Ranksurge.Server.Tests.Wire;

namespace Ranksurge.Server.Tests
{
    /// <summary>The phone's side and the server's, talking as text. After everything both must hold the very same account.</summary>
    public class GameTests
    {
        static void Same(Wire w, OnlineGame p)
        {
            Assert.AreEqual(0, p.Differences, "the phone got another result than the server");
            Assert.AreEqual(w.Store.Record.account.Exact().Mark(), p.Account.Mark());
            CollectionAssert.IsEmpty(w.Broken);
        }

        static async Task<string> Refused(Func<Task> what)
        {
            try { await what(); } catch (RulesException e) { return e.Message; }
            Assert.Fail("it was not refused");
            return null;
        }

        // ---------- the whole game ----------

        [Test]
        public async Task ANewPlayerCanPlayTheGuideAndTheFirstChapter()
        {
            var (w, p) = await Start();
            await p.Do("guide-prologue-start"); await p.Do("guide-prologue-end");
            Assert.AreEqual(Side.Ally, (await Fight(p, "fight-prologue")).winner);
            Assert.AreEqual(10, ((List<RecruitResult>)await p.Do("guide-summon")).Count);
            await p.Do("guide-summon-end");
            await p.Do("guide-team");
            FightResult r;
            do r = await Fight(p, "fight-breach", "0", "0", "0"); while (r.winner != Side.Ally);
            Assert.IsTrue(r.breach.firstClear);
            Assert.AreEqual(9, (int)await p.Do("guide-boost"));
            await p.Do("login");
            await p.Do("guide-end");
            Assert.AreEqual(TutorialStep.Done, Tutorial.Step(p.Save));
            for (int breach = 1; breach < 4; breach++)
                for (int tries = 0; p.Save.cleared == breach; tries++)
                {
                    Assert.Less(tries, 60);
                    p.Choose("dress-team");
                    foreach (var key in p.Save.team.Where(k => k != "" && k != "kai").ToList())
                        if (Training.Reach(p.Save, key) > Progression.LevelOf(p.Save, key)) await p.Do("train", key, (Progression.LevelOf(p.Save, key) + 1).ToString());
                    await Fight(p, "fight-breach", "0", breach.ToString(), "0");
                }
            Assert.IsTrue((bool)await p.Do("bind", "0"));
            Same(w, p);
        }

        /// <summary>Every action there is, at least once, so none can be added without a test.</summary>
        [Test]
        public async Task EveryActionGivesBothSidesTheSame()
        {
            var (w, p) = await StartStrong();
            var used = new HashSet<string>();
            Task<object> Do(string name, params string[] words) { used.Add(name); return p.Do(name, words); }
            object Choose(string name, params string[] words) { used.Add(name); return p.Choose(name, words); }
            string Bench() => Expeditions.Bench(p.Save).First();

            used.Add("fight-breach"); used.Add("fight-arena"); used.Add("fight-end");
            for (int i = 0; i < 4; i++) { await Fight(p, "fight-breach", "0", i.ToString(), "0"); await Fight(p, "fight-arena", (i % 3).ToString()); }
            await Do("energy", "0");
            await Do("repeat", "1", "3", "0", "3", "1");
            await Do("catch-up");
            w.Store.Change(a => { a.progress.echoes.RemoveAt(0); });
            for (int i = 0; i < 20 && !(bool)await Do("bind", "0"); i++) { }
            await Do("recruit", "10"); await Do("recruit", "1"); await Do("s-ticket");
            await Do("train", p.Save.hunters[0].id, (p.Save.hunters[0].level + 3).ToString());
            p.Save.hunters[1].skillLevels[0] = 1; w.Store.Quietly(a => a.progress.hunters[1].skillLevels[0] = 1);
            await Do("skill", p.Save.hunters[1].id, "0", "1");
            await Do("stat", "agi", "7"); await Do("stat-reset");
            w.Store.Quietly(a => a.progress.kai.level = 25); p.Save.kai.level = 25;
            await Do("kai-boost");
            w.Store.Quietly(a => a.progress.echoes[0].shards = 40); p.Save.echoes[0].shards = 40;
            await Do("echo-rank", p.Save.echoes[0].id);
            await Do("sigil", "kai", "1"); await Do("sigil-refund", "kai");
            StringAssert.Contains("available", await Refused(() => Do("skin-buy", Skins.All[0].id)));

            var weapon = p.Save.inventory.First(g => g.slot == GearSlot.Weapon && g.enhance == 0);
            await Do("enhance", weapon.id);
            w.Store.Quietly(a => a.progress.inventory.Find(g => g.id == weapon.id).growXp = 100); p.Save.inventory.Find(g => g.id == weapon.id).growXp = 100;
            await Do("evolve", weapon.id);
            await Do("infuse", weapon.id, "1");
            var spare = p.Save.inventory.Where(g => !g.Equipped && !g.locked).Take(3).Select(g => g.id).ToArray();
            await Do("sell", spare); await Do("sell-undo");
            Assert.IsTrue(spare.All(id => p.Save.inventory.Any(g => g.id == id)));
            var h = p.Save.hunters[2];
            await Do("advice", ((int)TeamFix.Kind.Train).ToString(), h.id, "", "0", "0", "2", (Training.CostAt(h.level) + Training.CostAt(h.level + 1)).ToString());

            await Do("login");
            Assert.IsNotEmpty((System.Collections.IList)await Do("collect", "Daily0"));
            await Do("collect-all");
            w.Store.Quietly(a => a.progress.missions.achievementsClaimed = 0); p.Save.missions.achievementsClaimed = 0;
            await Do("goal", "0"); await Do("goals");
            await Do("arena-ticket");
            w.Clock += 8 * 86400;
            Assert.Greater((int)await Do("arena-week"), 0);
            await Do("shop", "crate", ""); await Do("shop", "tonic", ""); await Do("shop", "book", "");
            await Do("trips", Bench(), "2"); await Do("trip-now", p.Save.expeditions.trips[0].hunterId);
            await Do("trips", Bench(), "2");
            w.Clock += 7201;
            await Do("trip-collect", p.Save.expeditions.trips[0].hunterId);
            await Do("trips", Expeditions.Bench(p.Save).Take(2).SelectMany(x => new[] { x, "2" }).ToArray());
            w.Clock += 7201;
            Assert.AreEqual(2, ((System.Collections.IList)await Do("trips-collect")).Count);

            // Free choices, all sent together.
            var worn = Actions.Worn(p.Save);
            Choose("team", "kai", p.Save.hunters[3].id, p.Save.hunters[4].id, "");
            Choose("best-gear", "kai"); Choose("dress-team");
            var free = p.Save.inventory.First(g => !g.Equipped);
            Choose("equip", free.id, "kai"); Choose("move-gear", free.id, p.Save.hunters[3].id, "1"); Choose("equip", free.id, "");
            Choose("worn", worn);
            Choose("keep-safe", free.id, "1"); Choose("drop-rule", "1", "3", ((int)ItemGrade.C).ToString(), "1", "0", "0");
            Choose("look", "kai", ""); Choose("tier", "1");
            Choose("seen-hunters"); Choose("seen-guide", "5"); Choose("seen-tip", Tips.All[0].id); Choose("tips-again"); Choose("seen-story", Story.PrologueId);
            await p.Send();
            Assert.IsFalse(p.Unsent);
            Same(w, p);

            await Do("reset");
            Assert.AreEqual(0, p.Save.cleared);
            await Do("guide-prologue-start"); await Do("guide-prologue-end");
            used.Add("fight-prologue"); await Fight(p, "fight-prologue");
            await Do("guide-summon"); await Do("guide-summon-end"); await Do("guide-team");
            while ((await Fight(p, "fight-breach", "0", "0", "0")).winner != Side.Ally) { }
            await Do("guide-boost"); await Do("guide-end");
            Same(w, p);
            CollectionAssert.IsEmpty(Actions.Names.Except(used), "actions without a test");
        }

        // ---------- a bad connection ----------

        [Test]
        public async Task LostAnswersNeverPayOrChargeTwice()
        {
            var (w, p) = await StartStrong();
            int crystals = p.Save.crystals, recruits = p.Save.stats.recruits;
            for (int i = 0; i < 5; i++) { w.LoseAnswer.Add(w.Calls + 1); w.LoseRequest.Add(w.Calls + 2); w.LoseAnswer.Add(w.Calls + 3); await p.Do("recruit", "10"); }
            Assert.AreEqual(15, w.Lost_);
            Assert.AreEqual(crystals - 5 * Recruit.CostTen, p.Save.crystals);
            Assert.AreEqual(recruits + 50, w.Store.Progress.stats.recruits);
            Same(w, p);
        }

        [Test]
        public async Task ALostOpenMakesOnePlayer()
        {
            var w = new Wire(new PretendStore()); w.LoseAnswer.Add(1);
            var p = w.Phone();
            await p.Open();
            await p.Do("recruit", "1");
            Same(w, p);
        }

        [Test]
        public async Task ALateRequestIsNotDoneAgain()
        {
            var (w, p) = await StartStrong();
            await p.Do("recruit", "10");
            var r = w.Store.Record;
            var late = new GameRequest { session = r.sessions.Last().id, number = 1, version = r.version, actions = { new ActionCall { name = "recruit", words = new[] { "10" } } } };
            await p.Do("recruit", "1"); // number 2
            Assert.AreEqual(ReplyKind.Reopen, (await w.Server.Play(late)).kind);
            await p.Open(); // the same start of the game asks for everything again
            late.number = 2;
            int before = w.Store.Progress.crystals;
            await w.Server.Play(late);
            Assert.AreEqual(before, w.Store.Progress.crystals);
            await p.Do("recruit", "1");
            Same(w, p);
        }

        // ---------- two phones ----------

        [Test]
        public async Task TwoPhonesOnOneAccountStayRight()
        {
            var (w, a) = await StartStrong();
            var b = w.Phone();
            await b.Open();
            int start = b.Save.stats.recruits, redrawn = 0;
            a.Replaced += () => redrawn++;
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(10, ((List<RecruitResult>)await b.Do("recruit", "10")).Count);
                a.Choose("tier", (i % 3).ToString());
                Assert.AreEqual(1, ((List<RecruitResult>)await a.Do("recruit", "1")).Count);
                Same(w, a);
            }
            Assert.AreEqual(start + 44, w.Store.Progress.stats.recruits);
            Assert.AreEqual(4, redrawn);
        }

        [Test]
        public async Task TwoRequestsAtTheSameMomentBothCount()
        {
            var (w, a) = await StartStrong();
            var b = w.Phone();
            await b.Open();
            int start = b.Save.stats.recruits;
            w.Store.Between = () => b.Do("recruit", "10");
            await a.Do("recruit", "1");
            Assert.AreEqual(start + 11, w.Store.Progress.stats.recruits);
            Same(w, a);
        }

        [Test]
        public async Task AnAnswerLostWhileAnotherPhonePlaysIsStillNotDoneTwice()
        {
            var (w, a) = await StartStrong();
            var b = w.Phone();
            await b.Open(); await b.Do("recruit", "1"); // a is out of date now
            int start = w.Store.Progress.stats.recruits;
            w.LoseAnswer.Add(w.Calls + 1);
            StringAssert.Contains("went through", await Refused(() => a.Do("recruit", "10")));
            Assert.AreEqual(start + 10, w.Store.Progress.stats.recruits);
            Same(w, a);
        }

        [Test]
        public async Task TooManyPhonesMakesTheOldestOpenAgain()
        {
            var (w, a) = await StartStrong();
            for (int i = 0; i < PlayerRecord.MostSessions; i++) await w.Phone().Open();
            int crystals = w.Store.Progress.crystals;
            await Refused(() => a.Do("recruit", "10"));
            Assert.AreEqual(crystals, w.Store.Progress.crystals);
            await a.Do("recruit", "10");
            Same(w, a);
        }

        /// <summary>Starts an action, makes choices while its answer is on the way, then lets the answer through.</summary>
        static async Task<object> Meanwhile(Wire w, Task<object> going, Action choices)
        {
            Assert.IsFalse(going.IsCompleted, "nothing is on its way");
            choices();
            var hold = w.Hold; w.Hold = null;
            hold.SetResult(true);
            return await going;
        }

        static Task<object> Held(Wire w, OnlineGame p, string name, params string[] words) { w.Hold = new TaskCompletionSource<bool>(); return p.Do(name, words); }

        [Test]
        public async Task ChoicesMadeWhileWaitingComeAfterTheAnswer()
        {
            var (w, p) = await StartStrong();
            p.Choose("team", "kai", "", "", "");
            // Recruits fill empty places; the choice, made second, must win on both sides.
            var a = p.Save.hunters[0].id;
            Assert.AreEqual(10, ((List<RecruitResult>)await Meanwhile(w, Held(w, p, "recruit", "10"), () => p.Choose("team", "kai", a, "", ""))).Count);
            await p.Send();
            CollectionAssert.AreEqual(new[] { "kai", a, "", "" }, p.Save.team);
            Same(w, p);
        }

        [Test]
        public async Task AChoiceTheAnswerMadeImpossibleIsDropped()
        {
            var (w, p) = await StartStrong();
            var piece = p.Save.inventory.First(g => !g.Equipped).id;
            var sale = (Sale)await Meanwhile(w, Held(w, p, "sell", piece), () => { p.Choose("equip", piece, "kai"); p.Choose("tier", "2"); });
            Assert.AreEqual(1, sale.items.Count, "the sale was done and is told so");
            Assert.IsFalse(p.Save.inventory.Any(g => g.id == piece));
            await p.Do("recruit", "1");
            Assert.AreEqual(2, w.Store.Progress.tier, "the other choice is kept");
            Same(w, p);
        }

        [Test]
        public async Task ManyChoicesGoInSeveralRequests()
        {
            var (w, p) = await StartStrong();
            var ids = p.Save.inventory.Take(20).Select(g => g.id).ToList();
            await Meanwhile(w, Held(w, p, "recruit", "1"), () =>
            {
                for (int i = 0; i < 101; i++) p.Choose("keep-safe", ids[i % ids.Count], i % 3 == 0 ? "1" : "0");
                for (int i = 0; i < 9; i++) p.Choose("dress-team");
            });
            Assert.AreEqual(10, ((List<RecruitResult>)await p.Do("recruit", "10")).Count);
            Same(w, p);
        }

        [Test]
        public async Task AChoiceMadeWhileOnlySomeAreSentIsNoDifference()
        {
            foreach (var (name, n) in new[] { ("best-gear", 4), ("tier", 41) })
            {
                var (w, p) = await StartStrong();
                w.Hold = new TaskCompletionSource<bool>();
                for (int i = 0; i < n; i++) p.Choose(name, name == "tier" ? (i % 3).ToString() : "kai");
                var going = p.Send();
                Assert.IsFalse(going.IsCompleted);
                p.Choose("move-gear", p.Save.inventory.First(g => g.equippedBy == "kai").id, p.Save.hunters[0].id, "0");
                var h = w.Hold; w.Hold = null; h.SetResult(true);
                await going;
                Assert.IsFalse(p.Unsent);
                Same(w, p);
            }
        }

        [Test]
        public async Task ChoicesTheServerWontHaveDontLoopForEver()
        {
            var (w, p) = await StartStrong();
            Assert.Throws<RulesException>(() => p.Choose("team", new string('x', GameRequest.MostText + 1)));
            p.Choose("tier", "1");
            w.RefuseAll = true;
            await p.Send();
            Assert.Less(w.Calls, 12);
            Assert.IsFalse(p.Unsent);
            w.RefuseAll = false;
            await p.Do("recruit", "1");
            Same(w, p);
        }

        [Test]
        public async Task AChoiceOnlyTheServerRefusesDoesNotStopTheRest()
        {
            var (w, p) = await StartStrong();
            var b = w.Phone();
            await b.Open();
            var piece = b.Save.inventory.First(g => !g.Equipped).id;
            await b.Do("sell", piece);
            p.Choose("equip", piece, "kai"); p.Choose("tier", "1");
            Assert.AreEqual(1, ((List<RecruitResult>)await p.Do("recruit", "1")).Count);
            Assert.AreEqual(1, w.Store.Progress.tier);
            Same(w, p);
        }

        /// <summary>Two phones doing anything at any time, with answers held back and lost. Whatever happens, both must end the same as the server.</summary>
        [Test]
        public void TwoPhonesInAnyOrderEndTheSame([Range(1, 40)] int seed) => OneThread.Run(async () =>
        {
            var r = new Rng(seed);
            var (w, a) = await StartStrong();
            var b = w.Phone();
            await b.Open();
            for (int i = 0; i < 400; i++) { if (r.Int(9) == 0) w.LoseAnswer.Add(i); if (r.Int(9) == 0) w.LoseRequest.Add(i); }
            var going = new List<Task>();
            async Task Try(Task<object> what) { try { await what; } catch (RulesException) { } }
            for (int i = 0; i < 60; i++)
            {
                var p = r.Int(2) == 0 ? a : b;
                if (w.Hold == null && r.Int(3) == 0) w.Hold = new TaskCompletionSource<bool>();
                else if (w.Hold != null && r.Int(3) == 0) { var h = w.Hold; w.Hold = null; h.SetResult(true); }
                var g = p.Save.inventory[r.Int(p.Save.inventory.Count)].id;
                var h1 = p.Save.hunters[r.Int(p.Save.hunters.Count)].id;
                try
                {
                    switch (r.Int(8))
                    {
                        case 0: going.Add(Try(p.Do("recruit", "1"))); break;
                        case 1: going.Add(Try(p.Do("sell", g))); break;
                        case 2: going.Add(Try(p.Do("enhance", g))); break;
                        case 3: going.Add(Try(p.Do("sell-undo"))); break;
                        case 4: p.Choose("equip", g, h1); break;
                        case 5: p.Choose("team", "kai", h1, "", ""); break;
                        case 6: p.Choose("best-gear", "kai"); break;
                        default: p.Choose("keep-safe", g, r.Int(2).ToString()); break;
                    }
                }
                catch (RulesException) { }
                w.Clock += r.Int(500);
                await Task.Yield(); // a frame passes
            }
            var last = w.Hold; w.Hold = null; last?.SetResult(true);
            await Task.WhenAll(going);
            w.LoseAnswer.Clear(); w.LoseRequest.Clear();
            foreach (var p in new[] { a, b }) { await p.Send(); await Try(p.Do("tier", "0")); }
            await Try(a.Do("tier", "1"));
            CollectionAssert.IsEmpty(w.Broken);
            Assert.AreEqual(0, a.Differences + b.Differences);
            Assert.AreEqual(w.Store.Record.account.Exact().Mark(), a.Account.Mark());
        });

        // ---------- refusals ----------

        [Test]
        public async Task ARefusedActionChangesNothingButKeepsTheChoicesBeforeIt()
        {
            var (w, p) = await StartStrong();
            w.Store.Change(a => a.progress.crystals = 10);
            await p.Open();
            p.Choose("tier", "2");
            Assert.AreEqual("Not enough crystals", await Refused(() => p.Do("recruit", "10")));
            Assert.AreEqual(10, w.Store.Progress.crystals);
            Assert.AreEqual(2, w.Store.Progress.tier);
            Same(w, p);
        }

        [Test]
        public async Task ARefusedChoiceIsNotSent()
        {
            var (w, p) = await StartStrong();
            var mark = p.Account.Mark();
            Assert.Throws<RulesException>(() => p.Choose("team", "kai", "nobody", "", ""));
            Assert.AreEqual(mark, p.Account.Mark());
            Assert.IsFalse(p.Unsent);
        }

        [Test]
        public async Task ADifferentPhoneCopyIsReplacedByTheServers()
        {
            var (w, p) = await StartStrong();
            p.Save.gold += 1_000_000; // someone edited the phone's memory
            await p.Do("recruit", "1");
            Assert.AreEqual(1, p.Differences);
            Assert.AreEqual(w.Store.Progress.gold, p.Save.gold);
        }

        [Test]
        public async Task AnotherVersionOfTheRulesIsSentAway()
        {
            var w = new Wire(new PretendStore());
            foreach (int off in new[] { -1, 1 })
                Assert.AreEqual(ReplyKind.Update, (await w.Server.Open(new GameRequest { rules = GameRequest.RulesNow + off, session = new string('a', 32) })).kind);
            Assert.IsNull(w.Store.Json);
        }

        // ---------- cheating ----------

        static async Task<string> Cheat(Action<Account> setup, string name, params string[] words)
        {
            var (w, p) = await StartStrong();
            if (setup != null) { w.Store.Change(setup); await p.Open(); }
            var before = w.Store.Record.account.Mark();
            var why = await Refused(() => p.Do(name, words));
            Assert.AreEqual(before, w.Store.Record.account.Mark(), "something changed");
            CollectionAssert.IsEmpty(w.Broken, "refused by accident, not by a rule");
            return why;
        }

        [Test]
        public async Task MadeUpWinsAreRefused()
        {
            await Cheat(null, "fight-end", "0a0a0a");
            var (w, p) = await StartStrong();
            var setup = (BattleSetup)await p.Do("fight-breach", "0", "0", "0");
            var moves = Auto(setup);
            await p.Do("fight-end", moves);
            int wins = p.Save.stats.wins;
            await Refused(() => p.Do("fight-end", moves)); // the same win again
            // In a fight that is running: another fight's moves, made-up ones, and too few.
            setup = (BattleSetup)await p.Do("fight-breach", "6", "3", "2");
            var real = Auto(setup);
            foreach (var bad in new[] { "2-2-2-2-", "0a0a0a", real + "0a", real.Substring(0, real.Length - 2), "" })
                await Refused(() => p.Do("fight-end", bad));
            Assert.AreEqual(wins, w.Store.Progress.stats.wins);
        }

        [Test]
        public async Task OutsideTheRulesIsRefused()
        {
            await Cheat(null, "recruit", "0");
            await Cheat(null, "recruit", "-10");
            await Cheat(null, "recruit", "1000000");
            await Cheat(null, "fight-breach", "0", "0", "0", "0", "0"); // the same oath twice
            await Cheat(null, "fight-breach", "0", "0", "7");
            await Cheat(null, "fight-breach", "-1", "0", "0");
            await Cheat(null, "fight-arena", "3");
            await Cheat(null, "skill", "kai", "9", "0");
            await Cheat(null, "stat", "str", "-5");
            await Cheat(null, "train", "kai", "99");
            await Cheat(null, "goal", "-1");
            await Cheat(null, "goal", "999");
            await Cheat(null, "guide-summon"); // the free ten, after the guide
            await Cheat(null, "sell-undo");
            await Cheat(null, "sell", "nothing");
            await Cheat(null, "worn", "nothing", "kai");
            await Cheat(null, "infuse", "nothing", "77");
            await Cheat(null, "infuse", "nothing", "1");
            await Cheat(null, "recruit");
            await Cheat(null, "not-an-action");
            await Cheat(a => a.progress.energy.amount = 0, "fight-breach", "0", "0", "0");
            await Cheat(a => a.progress.gold = 0, "advice", ((int)TeamFix.Kind.Train).ToString(), "sera", "", "0", "0", "1", "0");
        }

        [Test]
        public async Task TwoPiecesInOneSlotAreRefused()
        {
            var (w, p) = await StartStrong();
            var two = p.Save.inventory.Where(g => g.slot == GearSlot.Weapon).Take(2).ToList();
            Assert.Throws<RulesException>(() => Actions.Run(p.Account, "worn", new[] { two[0].id, "kai", two[1].id, "kai" }, 0, w.Clock, "2027-01-15"));
        }

        [Test]
        public async Task AFightCountsOnlyWithTheTeamThatStartedIt()
        {
            var (w, p) = await StartStrong();
            foreach (var start in new[] { new[] { "fight-arena", "2" }, new[] { "fight-breach", "0", "0", "0" } })
            {
                var setup = (BattleSetup)await p.Do(start[0], start.Skip(1).ToArray());
                var moves = Auto(setup);
                var worn = Actions.Worn(p.Save); var team = p.Save.team.ToArray();
                var weapon = p.Save.inventory.First(g => g.equippedBy == "kai");
                p.Choose("equip", weapon.id, "");
                StringAssert.Contains("team changed", await Refused(() => p.Do("fight-end", moves)));
                p.Choose("worn", worn);
                p.Choose("team", team[1], team[0], team[2], team[3]);
                StringAssert.Contains("team changed", await Refused(() => p.Do("fight-end", moves)));
                p.Choose("team", team);
                Assert.IsNotNull(await p.Do("fight-end", moves), "back as it was, it counts");
            }
            Same(w, p);
        }

        [Test]
        public async Task AnOldArenaFightLeavesTodaysTicketsAlone()
        {
            var (w, p) = await StartStrong();
            var moves = Auto((BattleSetup)await p.Do("fight-arena", "0"));
            w.Clock += 15 * 86400;
            await p.Do("arena-ticket");
            int tickets = w.Store.Progress.ladder.tickets;
            await p.Do("fight-end", moves);
            Assert.AreEqual(tickets, w.Store.Progress.ladder.tickets);
            Same(w, p);
        }

        [Test]
        public async Task TakingASaleBackCannotOverfillTheStash()
        {
            var (w, p) = await StartStrong();
            void Fill(Account a) { var r = new Rng(4); while (Progression.StashFree(a.progress) > 0) a.progress.inventory.Add(Gear.RollItem(r, 5)); }
            w.Store.Change(Fill); await p.Open();
            await p.Do("sell", p.Save.inventory.Where(g => !g.Equipped && !g.locked).Take(50).Select(g => g.id).ToArray());
            w.Store.Change(Fill); await p.Open();
            StringAssert.Contains("no room", await Refused(() => p.Do("sell-undo")));
            Assert.AreEqual(Progression.StashLimit, Progression.StashCount(w.Store.Progress));
        }

        [Test]
        public async Task TooMuchWorkInOneRequestIsNotDone()
        {
            var (w, p) = await StartStrong();
            var r = w.Store.Record;
            GameRequest Ask(string name, int n) => new GameRequest { session = r.sessions.Last().id, number = 1, version = r.version, actions = Enumerable.Range(0, n).Select(_ => new ActionCall { name = name, words = new[] { "1" } }).ToList() };
            Assert.AreEqual(ReplyKind.Reopen, (await w.Server.Play(Ask("dress-team", GameRequest.MostHeavy + 1))).kind);
            Assert.AreEqual(ReplyKind.Reopen, (await w.Server.Play(Ask("tier", GameRequest.MostActions + 1))).kind);
            Assert.AreEqual(ReplyKind.Ok, (await w.Server.Play(Ask("tier", GameRequest.MostActions))).kind);
        }

        [Test]
        public async Task ARefusalTellsNoDiceThatWereNotUsed()
        {
            var (w, p) = await StartStrong();
            var r = w.Store.Record;
            var q = new GameRequest { session = r.sessions.Last().id, number = 1, version = r.version, actions = { new ActionCall { name = "tier", words = new[] { "1" } }, new ActionCall { name = "goal", words = new[] { "-1" } }, new ActionCall { name = "tier", words = new[] { "2" } } } };
            var reply = await w.Server.Play(q);
            Assert.AreEqual(ReplyKind.Refused, reply.kind);
            Assert.AreEqual(1, reply.seeds.Count);
        }

        [Test]
        public async Task LeavingAnArenaFightCostsItsTicket()
        {
            var (w, p) = await StartStrong();
            for (int i = 0; i < Ladder.TicketsPerDay - 1; i++) await p.Do("fight-arena", "0");
            Assert.AreEqual(1, w.Store.Progress.ladder.tickets);
            Assert.IsNotNull((await Fight(p, "fight-arena", "0")).arena, "the last ticket's fight can be finished");
            StringAssert.Contains("tickets", await Refused(() => p.Do("fight-arena", "0")));
            Same(w, p);
        }

        [Test]
        public async Task ASaleCanOnlyBeTakenBackOnce()
        {
            var (w, p) = await StartStrong();
            var id = p.Save.inventory.First(g => !g.Equipped).id;
            int n = p.Save.inventory.Count, gold = p.Save.gold;
            await p.Do("sell", id);
            await p.Do("sell-undo");
            await Refused(() => p.Do("sell-undo"));
            Assert.AreEqual(n, w.Store.Progress.inventory.Count);
            Assert.AreEqual(gold, w.Store.Progress.gold);
        }

        [Test]
        public async Task ChangingTheTimeZonePaysADayOnlyOnce()
        {
            var (w, _) = await Start();
            int zone = 0;
            var p = new OnlineGame(w, () => zone, () => w.Clock);
            await p.Open();
            await p.Do("login");
            int paid = 1;
            for (int i = 0; i < 10; i++)
            {
                zone = i % 2 == 0 ? 100_000 : -100_000; // far more than there is
                try { await p.Do("login"); paid++; } catch (RulesException) { }
            }
            Assert.LessOrEqual(paid, 2, "the furthest zone can be one day ahead, once");
            Same(w, p);
        }

        [Test]
        public async Task ADayStartsAtThePlayersMidnight()
        {
            var (w, p) = await Start(-300); // New York in winter
            w.Clock = new DateTimeOffset(2027, 1, 20, 4, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(); // 11 pm there
            await p.Do("login");
            Assert.AreEqual("2027-01-19", p.Account.day);
            w.Clock += 3600;
            await p.Do("login");
            Assert.AreEqual("2027-01-20", p.Account.day);
            Same(w, p);
        }

        // ---------- the pieces ----------

        [Test]
        public void TheServerUsesTheGuideRewardsTheGameShows()
        {
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(Unity(), "Assets/Resources/TutorialPacing.asset"));
            foreach (var f in typeof(TutorialPacing).GetFields())
                StringAssert.IsMatch($@"\b{f.Name}: {Convert.ToInt32(f.GetValue(new TutorialPacing()))}\r?\n", text, "the server has the numbers in Tutorial.cs, not the asset's");
        }

        static string Unity()
        {
            var at = AppContext.BaseDirectory;
            while (!System.IO.Directory.Exists(System.IO.Path.Combine(at, "Assets"))) at = System.IO.Path.GetDirectoryName(at);
            return at;
        }

        [Test]
        public void RolledGearHasExactNumbers()
        {
            var a = new Account { progress = ServerTrial.Team(9, 0) };
            var rng = new Rng(3);
            for (int i = 0; i < 3000; i++) a.progress.inventory.Add(Gear.RollItem(rng, 1 + i % 60, i % 2 == 0));
            var mark = a.Mark();
            Assert.AreEqual(mark, a.Exact().Mark());
            Assert.AreEqual(mark, Json.Read<Account>(Json.Write(a)).Exact().Mark());
        }

        [Test]
        public void TheMarkSeesEveryKindOfField()
        {
            Account Fresh() => Json.Read<Account>(Json.Write(new Account { progress = ServerTrial.Team(9, 0) }));
            var mark = Fresh().Mark();
            foreach (var change in new Action<Account>[]
            {
                a => a.progress.gold++, a => a.progress.kai.statPoints.agi++, a => a.progress.hunters[3].skillLevels[2]++, a => a.progress.team[1] = "", a => a.progress.inventory[4].locked ^= true,
                a => a.progress.inventory[4].infusion = Affinity.Storm, a => a.progress.missions.achievementsClaimed |= 1L << 40, a => a.fight.seed++, a => a.sale.gold++, a => a.day = "x", a => a.progress.unseen.Clear(),
                a => { var g = a.progress.inventory.First(x => x.subs.Count > 0); var r = g.subs[0]; r.value += 0.01; g.subs[0] = r; },
            }) { var a = Fresh(); change(a); Assert.AreNotEqual(mark, a.Mark()); }
            var nulls = Fresh(); nulls.progress.pass = null; nulls.sale.items = null; nulls.day = null;
            Assert.AreEqual(mark, nulls.Mark(), "missing and empty are the same");
        }
    }
}
