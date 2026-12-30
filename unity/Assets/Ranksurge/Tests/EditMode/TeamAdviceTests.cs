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
                var all = TeamAdvice.For(s, foes).FirstOrDefault(f => !f.Paid);
                var one = TeamAdvice.For(s, foes, firstFree: true);
                Assert.LessOrEqual(one.Count, 1);
                Assert.AreEqual(all?.kind, one.FirstOrDefault()?.kind);
                Assert.AreEqual(all?.who, one.FirstOrDefault()?.who);
            }
        }

        // ---------- upgrades after a loss

        static List<TeamFix> Paid(PlayerSave s) => TeamAdvice.For(s, Breach.Enemies(3, 0)).Where(f => f.Paid).ToList();

        static PlayerSave Rich(int gold, int books = 0)
        {
            var s = Save(new[] { "kai", "haru", "toma", "mina" });
            s.gold = gold; s.skillBooks = books;
            s.inventory.Add(new GearItem { id = "w", slot = GearSlot.Weapon, rarity = 2, itemLevel = 15, name = "Blade", equippedBy = "haru" });
            return s;
        }

        [Test]
        public void UpgradesAreOfferedOnlyWhenTheyCanBeBought()
        {
            CollectionAssert.AreEquivalent(new[] { TeamFix.Kind.Train, TeamFix.Kind.Enhance, TeamFix.Kind.Skill }, Paid(Rich(50000)).Select(f => f.kind));
            Assert.IsEmpty(Paid(Rich(0)));
            var book = Paid(Rich(0, 1)).Single();
            Assert.AreEqual(TeamFix.Kind.Skill, book.kind); Assert.IsTrue(book.book); Assert.AreEqual(0, book.cost);
        }

        [Test]
        public void NothingAtItsLimitIsOffered()
        {
            var s = Rich(1000000);
            foreach (var h in s.hunters) { h.level = Breach.HunterLevelCap; h.skillLevels = new[] { 5, 5, 5 }; }
            s.kai.skillLevels = new[] { 5, 5, 5 };
            foreach (var g in s.inventory) g.enhance = Gear.MaxEnhance;
            Assert.IsEmpty(Paid(s));
        }

        [Test]
        public void BuyingDoesWhatTheRowSaysAndCostsWhatItSays()
        {
            foreach (int gold in new[] { 700, 5000, 50000, 2000000 })
                foreach (var kind in Paid(Rich(gold, 1)).Select(f => f.kind))
                {
                    var s = Rich(gold, 1);
                    var f = Paid(s).First(x => x.kind == kind);
                    int Level() => kind == TeamFix.Kind.Train ? Progression.LevelOf(s, f.who) : kind == TeamFix.Kind.Enhance ? s.inventory.First(g => g.id == f.gear).enhance : Progression.SkillLevelsOf(s, f.who)[(int)f.skill];
                    int was = Level();
                    TeamAdvice.Buy(s, f);
                    Assert.AreEqual(was + f.steps, Level(), $"{kind} at {gold}");
                    Assert.AreEqual(gold - f.cost, s.gold, $"{kind} at {gold}");
                    Assert.AreEqual(f.book ? 0 : 1, s.skillBooks);
                    Assert.IsTrue(f.steps == 1 || f.cost <= gold * TeamAdvice.Share, $"{kind} spends {f.cost} of {gold}");
                }
        }

        [Test]
        public void LookingForAdviceChangesNothing()
        {
            var s = Rich(50000, 2);
            Paid(s);
            Assert.AreEqual(50000, s.gold); Assert.AreEqual(2, s.skillBooks); Assert.AreEqual(0, s.inventory.Single().enhance);
        }

        [Test]
        public void AnUpgradeThatCanNoLongerBePaidChangesNothing()
        {
            var s = Rich(50000);
            var f = Paid(s).First(x => x.kind == TeamFix.Kind.Enhance);
            s.gold = f.cost - 1;
            Assert.Throws<RulesException>(() => TeamAdvice.Buy(s, f));
            Assert.AreEqual(0, s.inventory.Single().enhance); Assert.AreEqual(f.cost - 1, s.gold);
        }

        [Test]
        public void ManyLevelsAreBoughtTogetherOrNotAtAll()
        {
            var s = Rich(2000000);
            var f = Paid(s).First(x => x.kind == TeamFix.Kind.Enhance);
            Assert.Greater(f.steps, 1);
            foreach (int now in new[] { 1, Gear.MaxEnhance - 1 })
            {
                s.inventory.Single().enhance = now;
                Assert.Throws<RulesException>(() => TeamAdvice.Buy(s, f));
                Assert.AreEqual(now, s.inventory.Single().enhance); Assert.AreEqual(2000000, s.gold);
            }
        }

        [Test]
        public void NoSkillTheOathForbidsIsOffered()
        {
            foreach (var oath in new[] { OathId.NoUltimate, OathId.NoHealing })
            {
                int without = 0;
                foreach (var who in new[] { "haru", "mina" })
                    foreach (var slot in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                    {
                        // Everything is maxed but this one move, so it is the only skill there is to offer.
                        var s = Rich(50000);
                        s.kai.skillLevels = new[] { 5, 5, 5 };
                        foreach (var h in s.hunters) h.skillLevels = new[] { 5, 5, 5 };
                        s.Hunter(who).skillLevels[(int)slot] = 1;
                        var move = Battle.SkillsFor(Progression.UnitDefOf(s, who)).First(x => x.slot == slot);
                        bool forbidden = oath == OathId.NoUltimate ? slot == SkillSlot.Ultimate : move.kind == SkillKind.Heal;
                        Assert.IsTrue(Paid(s).Any(f => f.kind == TeamFix.Kind.Skill));
                        Assert.AreEqual(!forbidden, TeamAdvice.For(s, Breach.Enemies(3, 0), null, new[] { oath }).Any(f => f.kind == TeamFix.Kind.Skill), $"{who} {slot} under {oath}");
                        if (forbidden) without++;
                    }
                Assert.Greater(without, 0, "the oath forbids one of them");
            }
        }

        [Test]
        public void SpeedAndCritGearCanBeSuggestedToo()
        {
            foreach (var slot in new[] { GearSlot.Boots, GearSlot.Ring, GearSlot.Accessory })
            {
                var s = Rich(50000);
                s.inventory.Single().slot = slot;
                Assert.IsTrue(Paid(s).Any(f => f.kind == TeamFix.Kind.Enhance), slot.ToString());
            }
        }
    }
}
