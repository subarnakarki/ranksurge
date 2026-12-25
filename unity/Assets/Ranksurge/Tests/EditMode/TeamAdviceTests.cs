using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>What the pages before and after a fight say (plans/2026-12-24-dark-screens-build.md).</summary>
    public class TeamAdviceTests
    {
        static PlayerSave Save(string[] team, params string[] bench)
        {
            var s = Progression.NewSave();
            s.inventory.Clear(); s.hunters.Clear();
            s.kai.level = 20; s.cleared = 28;
            foreach (var k in team.Concat(bench).Where(k => k != "kai" && k != "")) s.hunters.Add(new HunterProgress { id = k, level = 20 });
            s.team = team.ToList();
            return s;
        }

        static IEnumerable<string> Everyone => GameData.Hunters.Keys.Where(k => k != "kai").OrderBy(k => k);

        [Test]
        public void TheReviewMatchesTheFight()
        {
            var s = Save(new[] { "kai", "haru", "toma", "noelle" });
            foreach (var h in s.hunters) h.level = 1;
            s.kai.level = 1;
            var b = new Battle(Progression.TeamSetup(s, 5, 3, 11));
            var review = new FightReview(b.Units);
            var start = new List<BattleEvent>();
            string id; int guard = 0;
            while (b.Outcome == null && (id = b.NextActor(start)) != null && guard++ < 5000)
            {
                review.Note(start, b.Turn); start.Clear();
                review.Note(b.Act(b.AutoAction(id)), b.Turn);
            }
            review.Note(start, b.Turn);
            Assert.AreEqual(Side.Enemy, b.Outcome);
            CollectionAssert.AreEquivalent(new[] { "kai", "haru", "toma", "noelle" }, review.Fell.Select(f => f.key), "each of the four fell once");
            Assert.That(review.Fell.Select(f => f.turn), Is.Ordered);
            Assert.That(review.Fell[0].turn, Is.InRange(1, b.Turn));
            Assert.Greater(review.Taken(review.MostHurt), 0);
        }

        [Test]
        public void EverySwapIsLegalAndKeepsTheOnlyShieldAndHealer()
        {
            var all = Everyone.ToArray();
            var rng = new Rng(5);
            int swaps = 0;
            for (int n = 0; n < 150; n++)
            {
                var own = all.OrderBy(_ => rng.Next()).Take(10).ToArray();
                var s = Save(new[] { "kai", own[0], own[1], n % 5 == 0 ? "" : own[2] }, own.Skip(2).ToArray());
                s.hunters = s.hunters.GroupBy(h => h.id).Select(g => g.First()).ToList();
                foreach (var f in TeamAdvice.For(s, Breach.Enemies(n % 7, n % 4)).Where(f => f.Swap))
                {
                    var was = s.team.ToList(); var now = s.team.ToList();
                    Assert.AreEqual(f.instead, was[f.slot]);
                    now[f.slot] = f.who;
                    Assert.DoesNotThrow(() => Progression.SetTeam(s, now));
                    foreach (var can in new System.Func<PlayerSave, string, bool>[] { TeamHelp.Shields, TeamHelp.Heals })
                        if (was.Any(k => k != "" && can(s, k))) Assert.IsTrue(now.Any(k => k != "" && can(s, k)), $"{f.who} for {f.instead} loses the only one");
                    s.team = was; swaps++;
                }
            }
            Assert.Greater(swaps, 50);
        }

        [Test]
        public void NoHealerIsAskedForUnderTheOathOfIron()
        {
            // Narae: a Frost healer, right for the Storm boss of Subway Line 9, so only the oath can hold the advice back.
            const string healer = "mina";
            var s = Save(new[] { "kai", "haru", "toma", "noelle" }, healer);
            var foes = Breach.Enemies(2, 3);
            Assert.IsTrue(TeamAdvice.For(s, foes).Any(f => f.kind == TeamFix.Kind.Heal));
            Assert.IsFalse(TeamAdvice.For(s, foes, null, new[] { OathId.NoHealing }).Any(f => f.kind == TeamFix.Kind.Heal));
        }

        /// <summary>
        /// A new hunter must show up on these pages with only what every hunter already ships with: they may ask for a hunter's
        /// picture through the shared helpers (Rift.Portrait, HunterStage, Chrome.Key...), never by a file name of their own.
        /// </summary>
        [Test]
        public void TheNewPagesNeedNoPicturesOfTheirOwnForAHunter()
        {
            var dir = Directory.GetCurrentDirectory();
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets/Ranksurge/Scripts/Game"))) dir = Path.GetDirectoryName(dir);
            Assert.IsNotNull(dir, "the game's scripts were not found");
            foreach (var page in new[] { "HomeScreen", "HunterStage", "FightScreen", "ResultPanel", "TeamScreen", "GearScreen", "MapPins", "MapScreen", "WorldMapScreen", "TodayScreen", "RosterScreen", "HunterScreen", "HunterSheets", "NightPostPage" })
            {
                var code = File.ReadAllText(Path.Combine(dir, "Assets/Ranksurge/Scripts/Game", page + ".cs"));
                var bad = Regex.Match(code, @"(Art\.Painted|Art\.Tex|Icons\.Get|Resources\.Load[^(]*)\([^;\n]*\b(key|_key|who|hunterId)\b");
                Assert.IsFalse(bad.Success, $"{page} asks for a hunter's picture by name: {bad.Value}");
            }
        }

        [Test]
        public void TheFirstFreeFixIsTheSameWithoutTheRest()
        {
            var s = Progression.NewSave();
            for (int n = 0; n < 12; n++)
            {
                var foes = Breach.Enemies(n % 7, n % 4);
                var all = TeamAdvice.For(s, foes).FirstOrDefault(f => f.kind != TeamFix.Kind.Train);
                var one = TeamAdvice.For(s, foes, firstFree: true);
                Assert.LessOrEqual(one.Count, 1);
                Assert.AreEqual(all?.kind, one.FirstOrDefault()?.kind);
                Assert.AreEqual(all?.who, one.FirstOrDefault()?.who);
            }
        }
    }
}
