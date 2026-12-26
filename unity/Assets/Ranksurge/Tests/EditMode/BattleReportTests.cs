using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The battle report's numbers (plans/2026-12-26-battle-report.md).</summary>
    public class BattleReportTests
    {
        static PlayerSave Save(int level, params string[] team)
        {
            var s = Progression.NewSave();
            s.hunters.Clear(); s.kai.level = level; s.cleared = 28;
            foreach (var k in team.Where(k => k != "kai")) s.hunters.Add(new HunterProgress { id = k, level = level });
            s.team = team.ToList();
            return s;
        }

        static double Sum(FightTotals f, Side s, System.Func<FighterTotals, double> of) => f.fighters.Where(x => x.side == s).Sum(of);

        [Test]
        public void BothSidesAddUpInEveryDistrictAndEveryTeam()
        {
            var ids = GameData.Hunters.Keys.Where(k => k != "kai").OrderBy(k => k).ToList();
            for (int n = 0; n < 60; n++)
            {
                var s = Save(12 + n, "kai", ids[n * 3 % ids.Count], ids[(n * 3 + 1) % ids.Count], ids[(n * 3 + 2) % ids.Count]);
                var r = Battle.Run(Progression.TeamSetup(s, n % 7, n % 4, 100 + n));
                var f = FightTotals.Of(r);
                Assert.AreEqual(r.turns, f.turns);
                Assert.AreEqual(r.winner == Side.Ally, f.won);
                foreach (var side in new[] { Side.Ally, Side.Enemy })
                {
                    var other = side == Side.Ally ? Side.Enemy : Side.Ally;
                    Assert.AreEqual(Sum(f, side, x => x.dealt), Sum(f, other, x => x.taken), 0.01, "dealt is what the others took");
                    Assert.AreEqual(Sum(f, side, x => x.healed), Sum(f, side, x => x.healGot), 0.01);
                    Assert.AreEqual(Sum(f, side, x => x.shield), Sum(f, side, x => x.shieldGot), 0.01);
                    Assert.AreEqual(Sum(f, side, x => x.kills), Sum(f, other, x => x.falls), "every fall is someone's");
                }
                foreach (var u in f.fighters)
                {
                    Assert.AreEqual(u.dealt, u.moves.Values.Sum(m => m.damage) + u.ticks.Values.Sum() + u.reflected, 0.01, u.name + ": the parts make the whole");
                    Assert.AreEqual(u.taken, u.from.Values.Sum() + u.fromStatus.Values.Sum(), 0.01);
                    Assert.AreEqual(u.falls == 1, r.events.Any(e => e.type == EventType.Death && e.unitId == u.id));
                    Assert.That(u.blocked, Is.LessThanOrEqualTo(u.taken + 0.01));
                }
            }
        }

        [Test]
        public void HealthLostIsTheHealthThatIsGone()
        {
            var s = Save(30, "kai", "haru", "doha", "mina");
            var b = new Battle(Progression.TeamSetup(s, 2, 3, 7));
            var start = b.Units.ToDictionary(u => u.id, u => u.hp);
            var f = new FightTotals(b.Units); var ev = new List<BattleEvent>(); string id;
            while ((id = b.NextActor(ev)) != null) { f.Note(ev); ev.Clear(); f.Note(b.Act(b.AutoAction(id))); }
            f.Note(ev);
            foreach (var u in f.fighters) Assert.AreEqual(b.GetUnit(u.id).hp, start[u.id] - (u.taken - u.blocked) + u.healGot, 0.01, u.name);
        }

        /// <summary>One NextActor call can pass several turns, so "the turn now" is too late for someone Burn killed.</summary>
        [Test]
        public void AFallToBurnOrPoisonNamesItsOwnTurn()
        {
            int ticked = 0, late = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var b = new Battle(Progression.TeamSetup(Save(34, "kai", "haru", "doha", "mina"), 2, 3, seed));
                var f = new FightTotals(b.Units); string id;
                while (true)
                {
                    int before = b.Turn; var ev = new List<BattleEvent>();
                    id = b.NextActor(ev); f.Note(ev);
                    var falls = ev.Where(e => e.type == EventType.Death).ToList();
                    if (falls.Count > 0)
                    {
                        // The first actor of this call was turn before + 1, and each that fell or lost its turn passed one on.
                        int turn = before + 1;
                        foreach (var e in ev)
                        {
                            if (e.type == EventType.Death) { Assert.AreEqual(turn, f.fighters.First(x => x.id == e.unitId).fell); ticked++; if (b.Turn != turn) late++; }
                            if (e.type == EventType.Death || e.type == EventType.Stunned) turn++;
                        }
                    }
                    if (id == null) break;
                    f.Note(b.Act(b.AutoAction(id)));
                }
            }
            Assert.Greater(ticked, 10); Assert.Greater(late, 5, "the case this is about really happens");
        }

        [Test]
        public void TheLossPageAndTheReportShowTheSameNumbers()
        {
            var b = new Battle(Progression.TeamSetup(Save(10, "kai", "haru", "noelle", "toma"), 3, 3, 5));
            var review = new FightReview(b.Units); var ev = new List<BattleEvent>(); string id;
            while ((id = b.NextActor(ev)) != null) { review.Note(ev, b.Turn); ev.Clear(); review.Note(b.Act(b.AutoAction(id)), b.Turn); }
            review.Note(ev, b.Turn);
            Assert.AreEqual(Side.Enemy, b.Outcome);
            var team = review.Totals.fighters.Where(x => x.side == Side.Ally).ToList();
            Assert.AreEqual(team.OrderByDescending(x => x.taken).First().key, review.MostHurt);
            foreach (var u in team)
            {
                Assert.AreEqual(u.taken, review.Taken(u.key), 0.51);
                Assert.AreEqual(u.fell, review.Fell.First(x => x.key == u.key).turn);
            }
        }

        [Test]
        public void StatusesAreCreditedToWhoeverPutThemOn()
        {
            var units = new[]
            {
                new UnitState { id = "a", name = "Ines Real", defId = "a", side = Side.Ally, kind = UnitKind.Hunter, hp = 100 }, new UnitState { id = "b", name = "Bo", defId = "b", side = Side.Ally, kind = UnitKind.Hunter, hp = 100 },
                new UnitState { id = "x", name = "Hive Knight", defId = "x", side = Side.Enemy, kind = UnitKind.Monster, hp = 100 },
            };
            BattleEvent On(StatusId s, string by, string who) => new BattleEvent { type = EventType.StatusAdded, sourceId = by, unitId = who, status = s };
            var f = new FightTotals(units);
            f.Note(new[]
            {
                On(StatusId.Burn, "a", "x"), On(StatusId.Poison, "a", "x"),
                new BattleEvent { type = EventType.StatusTick, turn = 3, unitId = "x", status = StatusId.Burn, amount = 10, hp = 90 },
                On(StatusId.Burn, "b", "x"),
                new BattleEvent { type = EventType.StatusTick, turn = 5, unitId = "x", status = StatusId.Burn, amount = 10, hp = 80 },
                new BattleEvent { type = EventType.StatusTick, turn = 5, unitId = "x", status = StatusId.Poison, amount = 200, hp = 0 },
                new BattleEvent { type = EventType.Death, turn = 5, unitId = "x" },
            });
            var a = f.fighters[0]; var x = f.fighters[2];
            Assert.AreEqual(90, a.dealt, "10 burn and the 80 health that was left, not the 200 of the tick");
            Assert.AreEqual(10, f.fighters[1].dealt, "the second burn is Bo's");
            Assert.AreEqual(1, a.kills); Assert.AreEqual(5, x.fell);
            Assert.AreEqual("Burn did 10 damage. Poison did 80 damage.", ReportWords.Did(a));
            Assert.AreEqual("Lost 20 health to Burn. Lost 80 health to Poison.", ReportWords.Felt(x));
            Assert.AreEqual("Ines", a.First); Assert.AreEqual("Hive Knight", x.First);
        }

        [Test]
        public void AShieldThatHitsBackIsItsOwnPart()
        {
            var units = new[] { new UnitState { id = "a", name = "A", defId = "a", side = Side.Ally, hp = 100, shield = 50 }, new UnitState { id = "x", name = "X", defId = "x", side = Side.Enemy, hp = 10 } };
            var f = new FightTotals(units);
            f.Note(new[]
            {
                new BattleEvent { type = EventType.Skill, unitId = "x", skillName = "Bite" },
                new BattleEvent { type = EventType.Damage, sourceId = "x", targetId = "a", amount = 40, absorbed = 40, hp = 100, shield = 10 },
                new BattleEvent { type = EventType.Damage, sourceId = "a", targetId = "x", amount = 12, hp = 0, fx = "shield" },
                new BattleEvent { type = EventType.Death, turn = 1, unitId = "x" },
            });
            var a = f.fighters[0];
            Assert.AreEqual(10, a.reflected); Assert.AreEqual(10, a.dealt); Assert.AreEqual(1, a.kills); Assert.AreEqual(0, a.hits); Assert.AreEqual(40, a.blocked);
        }

        [Test]
        public void ABoostPastAFullBarIsNoGainAndACleanseHasAName()
        {
            double given = 0, gained = 0; int cleansed = 0, wasted = 0;
            foreach (var team in new[] { new[] { "kai", "liv", "nikolai", "brix" }, new[] { "kai", "liv", "mina", "doha" } })
                for (int seed = 1; seed <= 60; seed++)
                {
                    var r = Battle.Run(Progression.TeamSetup(Save(40, team), 3, 3, seed));
                    var boosts = r.events.Where(e => e.type == EventType.TurnMeterPush && e.amountF < 0).ToList();
                    foreach (var e in boosts) { Assert.That(e.gained, Is.InRange(0, -e.amountF + 1e-9)); if (e.gained < -e.amountF - 1e-9) wasted++; }
                    var f = FightTotals.Of(r);
                    Assert.AreEqual(boosts.Sum(e => e.gained), f.fighters.Sum(x => x.gained), 1e-6);
                    given += boosts.Sum(e => -e.amountF); gained += boosts.Sum(e => e.gained);
                    cleansed += f.fighters.Sum(x => x.cleansed);
                    Assert.AreEqual(0, f.fighters.Where(x => x.affinity != Affinity.Radiant).Sum(x => x.cleansed), "nobody here wears the Cleanse set");
                }
            Assert.Greater(wasted, 0); Assert.Less(gained, given); Assert.Greater(cleansed, 0);
        }

        [Test]
        public void RepeatsKeepEveryRunAndAddUp()
        {
            var s = Save(60, "kai", "haru", "doha", "mina");
            s.energy = null; Energy.Tick(s, 1_000_000); s.energy.amount = 200;
            var r = Progression.RepeatBreach(s, 2, 3, 5, 42, null, null, 1_000_000);
            Assert.AreEqual(r.runs, r.fights.Count);
            Assert.AreEqual(r.wins, r.fights.Count(f => f.won));
            var all = FightTotals.Together(r.fights);
            Assert.AreEqual(r.fights[0].fighters.Count, all.fighters.Count, "the same foes every run");
            Assert.AreEqual(r.fights.Sum(f => f.fighters.Sum(x => x.dealt)), all.fighters.Sum(x => x.dealt), 0.01);
            foreach (var u in all.fighters)
            {
                Assert.AreEqual(r.runs, u.fights);
                Assert.AreEqual(u.taken, u.from.Values.Sum() + u.fromStatus.Values.Sum(), 0.01);
                Assert.IsTrue(u.from.Keys.All(k => all.fighters.Any(x => x.id == k)), "whoever hit them is a row here");
            }
        }

        [Test]
        public void TwoOfAKindInOneFightStayTwo()
        {
            FightTotals Fight() => new FightTotals(new[] { new UnitState { id = "a0", name = "A", defId = "a", side = Side.Ally }, new UnitState { id = "e0", name = "Wolf", defId = "wolf", side = Side.Enemy, kind = UnitKind.Monster }, new UnitState { id = "e1", name = "Wolf", defId = "wolf", side = Side.Enemy, kind = UnitKind.Monster } });
            var all = FightTotals.Together(new[] { Fight(), Fight(), Fight() });
            Assert.AreEqual(3, all.fighters.Count);
            Assert.IsTrue(all.fighters.All(x => x.fights == 3));
            CollectionAssert.AreEqual(new[] { "A", "Wolf 1", "Wolf 2" }, all.fighters.Select(x => x.name));
        }

        [Test]
        public void AFoeMetInOneFightOfAChainStillFell()
        {
            FightTotals Floor(string foe, int turn)
            {
                var f = new FightTotals(new[] { new UnitState { id = "a0", name = "A", defId = "a", side = Side.Ally, kind = UnitKind.Hunter }, new UnitState { id = "e0", name = foe, defId = foe, side = Side.Enemy, kind = UnitKind.Monster } });
                f.Note(new[] { new BattleEvent { type = EventType.Death, turn = turn, unitId = "e0" } });
                return f;
            }
            var all = FightTotals.Together(new[] { Floor("wolf", 4), Floor("ant", 9) });
            Assert.AreEqual("Fell turn 4", ReportWords.Fell(all.fighters.First(x => x.defId == "wolf")));
            Assert.AreEqual("Fell at turn 9, never acted", ReportWords.Fate(all.fighters.First(x => x.defId == "ant"), "Floor"));
            var twice = FightTotals.Together(new[] { Floor("wolf", 4), Floor("wolf", 9) });
            Assert.AreEqual("Fell twice", ReportWords.Fell(twice.fighters.First(x => x.defId == "wolf")));
        }

        [Test]
        public void TheWordsReadRight()
        {
            Assert.AreEqual("999,999", ReportWords.Short(999_999.4)); Assert.AreEqual("1.00M", ReportWords.Short(999_999.6)); Assert.AreEqual("1.02M", ReportWords.Short(1_027_000));
            var f = new FighterTotals { hits = 1, crits = 1, acted = 2, fell = 6, falls = 1 };
            Assert.AreEqual("1 crit in 1 hit", ReportWords.Crits(f)); Assert.AreEqual("Fell turn 6", ReportWords.Fell(f)); Assert.AreEqual("Fell at turn 6, acted twice", ReportWords.Fate(f, "Fight"));
            var many = new FighterTotals { fights = 5, falls = 2, acted = 9 };
            Assert.AreEqual("Fell twice", ReportWords.Fell(many)); Assert.AreEqual("Fell in 2 of 5 floors, acted 9 times", ReportWords.Fate(many, "Floor"));
            Assert.AreEqual("Won 3, then lost", BattleReport.RepeatLine(new RepeatOutcome { wins = 3, runs = 4, stoppedByLoss = true }));
            var time = new FightTotals(new UnitState[0]); time.Note(new[] { new BattleEvent { type = EventType.End, turn = 500, winner = Side.Enemy } });
            var quick = new FightTotals(new UnitState[0]); quick.Note(new[] { new BattleEvent { type = EventType.End, turn = 1, winner = Side.Ally } });
            Assert.AreEqual("Won in 1 turn", new BattleReport(quick).ResultLine(0));
            Assert.AreEqual("Out of time after 500 turns", new BattleReport(time).ResultLine(0));
        }
    }
}
