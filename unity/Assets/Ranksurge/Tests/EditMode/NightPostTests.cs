using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The Night Post and training several levels at once (plans/2026-12-24-dark-screens-build.md, step 4).</summary>
    public class NightPostTests
    {
        const string Day = "2026-12-24";
        const long Now = 1_800_000_000;

        static PlayerSave Save(int cleared, params string[] bench)
        {
            var s = Progression.NewSave();
            s.cleared = cleared; s.tutorialStep = (int)TutorialStep.Done;
            foreach (var h in bench) if (s.Hunter(h) == null) s.hunters.Add(new HunterProgress { id = h, level = 10 });
            s.missions = new MissionState();
            s.login = new LoginState { lastDay = Day, claimed = 1 };
            return s;
        }

        [Test]
        public void APageComesOnlyAfterFourHoursAwayAndNotBeforeTheFirstWin()
        {
            var s = Save(5);
            Assert.IsFalse(NightPost.Due(s, 0, Now), "never seen before is not away");
            Assert.IsFalse(NightPost.Due(s, Now - 4 * 3600 + 1, Now));
            Assert.IsTrue(NightPost.Due(s, Now - 4 * 3600, Now));
            Assert.IsFalse(NightPost.Due(s, Now + 9 * 3600, Now), "a clock set back is not away");
            Assert.IsFalse(NightPost.Due(Save(0), Now - 9 * 3600, Now));
        }

        [Test]
        public void ABossThatFellIsTheHeadline()
        {
            var p = NightPost.Write(Save(12), new BossNews { district = 2, who = "noelle", turns = 48 }, Day, Now);
            Assert.AreEqual(2, p.district);
            StringAssert.StartsWith(GameData.Districts[2].bossName + " falls.", p.headline);
            StringAssert.Contains("struck the last blow, 48 turns in", p.caption);
            Assert.IsTrue(p.stories.Any(x => x.head.Contains(GameData.Districts[3].name)), "the breach it opened is a story");
        }

        [Test]
        public void NewsThisSaveNeverMadeIsNotPrinted()
        {
            var news = new BossNews { district = 2, who = "noelle", turns = 48 };
            StringAssert.Contains("still holds", NightPost.Write(Save(5), news, Day, Now).headline);
            news.tier = Difficulty.Medium;
            StringAssert.DoesNotContain("falls", NightPost.Write(Save(12), news, Day, Now).headline);
        }

        [Test]
        public void EveryDistrictAndDifficultyHasAHeadline()
        {
            for (int d = 0; d < GameData.Districts.Length; d++)
            {
                var s = Save((d + 1) * GameData.BreachesPerDistrict);
                var p = NightPost.Write(s, new BossNews { district = d, turns = 9 }, Day, Now);
                StringAssert.DoesNotContain("is free", p.headline, "a line of its own for " + GameData.Districts[d].id);
                Assert.AreEqual("It took 9 turns.", p.caption);
                Assert.AreEqual(NightPost.Stories, p.stories.Count);
            }
        }

        [Test]
        public void TheStoriesSayWhatTheButtonPays()
        {
            var s = Save(8, "yuna", "lio");
            Expeditions.Start(s, "yuna", 8, Now - 9 * 3600);
            Expeditions.Start(s, "lio", 4, Now - 3600);
            var p = NightPost.Write(s, null, Day, Now);
            var trip = Today.List(s, Day, Now).First(c => c.kind == ChoreKind.Trip && c.state == ChoreState.Ready);
            Assert.AreEqual(Today.Ready(s, Day, Now), p.ready);
            Assert.AreEqual($"Brought {trip.pays.Words}.", p.stories[0].body);
            Today.CollectAll(s, Day, Now);
            var after = NightPost.Write(s, null, Day, Now);
            Assert.AreEqual(0, after.ready);
            Assert.IsFalse(after.stories.Any(x => x.head.Contains("back")), "nobody is back twice");
        }

        [Test]
        public void TheLastBlowIsTheHitThatFelledTheBoss()
        {
            var units = new[]
            {
                new UnitState { id = "a", defId = "yuna", side = Side.Ally, kind = UnitKind.Hunter }, new UnitState { id = "b", defId = "lio", side = Side.Ally, kind = UnitKind.Hunter },
                new UnitState { id = "x", defId = "ant", side = Side.Enemy, boss = true }, new UnitState { id = "y", defId = "wolf", side = Side.Enemy },
            };
            BattleEvent Hit(string by, string on) => new BattleEvent { type = EventType.Damage, sourceId = by, targetId = on, amount = 5 };
            BattleEvent Falls(string who) => new BattleEvent { type = EventType.Death, unitId = who };
            var r = new FightReview(units);
            r.Note(new[] { Hit("a", "x"), Hit("b", "y"), Falls("y") }, 3);
            Assert.IsNull(r.LastBlow, "a wolf is no boss");
            r.Note(new[] { Hit("b", "x"), Falls("x") }, 4);
            Assert.AreEqual("lio", r.LastBlow);
            r = new FightReview(units);
            r.Note(new[] { Hit("a", "x"), new BattleEvent { type = EventType.StatusTick, unitId = "x", amount = 9 }, Falls("x") }, 2);
            Assert.IsNull(r.LastBlow, "a burn has no one's name on it");
        }

        [Test]
        public void SeveralLevelsCostTheSameAsOneAtATime()
        {
            var one = Save(12, "yuna"); var many = Save(12, "yuna");
            one.gold = many.gold = 100_000;
            int cost = Training.Cost(many, "yuna", 15);
            var gain = Training.StatsAt(many, "yuna", 15);
            for (int i = 0; i < 5; i++) Progression.Train(one, "yuna");
            Training.To(many, "yuna", 15);
            Assert.AreEqual(one.gold, many.gold);
            Assert.AreEqual(100_000 - cost, many.gold);
            Assert.AreEqual(15, many.Hunter("yuna").level);
            Assert.AreEqual(gain.atk, Progression.TotalStats(many, "yuna").atk, 1e-6, "the gain shown is the gain given");
        }

        [Test]
        public void TrainingStopsAtTheGoldAndTheCap()
        {
            var s = Save(12, "yuna");
            s.gold = Training.CostAt(10) + Training.CostAt(11) + 1;
            Assert.AreEqual(12, Training.Reach(s, "yuna"));
            Assert.AreEqual(11, Training.Suggest(s, "yuna"), "one level at a time unless the player asks for more");
            Assert.Throws<RulesException>(() => Training.To(s, "yuna", 13));
            Assert.AreEqual(10, s.Hunter("yuna").level, "all or none");
            s.gold = 0;
            Assert.AreEqual(11, Training.Suggest(s, "yuna"), "the next level is shown even when it can't be paid");
            s.gold = int.MaxValue;
            Assert.AreEqual(11, Training.Suggest(s, "yuna"), "a full purse is not spent by one tap");
            Assert.AreEqual(Progression.LevelCapOf(s, "yuna"), Training.Reach(s, "yuna"));
            Assert.Throws<RulesException>(() => Training.To(s, "yuna", Progression.LevelCapOf(s, "yuna") + 1));
        }
    }
}
