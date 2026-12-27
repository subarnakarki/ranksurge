using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Story difficulty tiers (plans/2026-12-15-story-difficulty.md).</summary>
    public sealed class DifficultyTests
    {
        static int Total => Difficulties.Total;
        static int LastDistrict => GameData.Districts.Length - 1;
        static int LastBreach => GameData.BreachesPerDistrict - 1;

        [Test]
        public void ANewSaveHasOnlyNormalOpen()
        {
            var s = Progression.NewSave();
            Assert.AreEqual(28, Total);
            Assert.IsTrue(Difficulties.Unlocked(s, Difficulty.Normal));
            Assert.IsFalse(Difficulties.Unlocked(s, Difficulty.Medium));
            Assert.IsFalse(Difficulties.Unlocked(s, Difficulty.Hard));
            Assert.AreEqual(Difficulty.Normal, Difficulties.Selected(s));
            Assert.AreEqual(Difficulty.Normal, Difficulties.Highest(s));
            Assert.IsFalse(Progression.IsBreachOpen(s, 0, 0, Difficulty.Medium));
        }

        [Test]
        public void MediumOpensAfterNormalAndHardAfterMedium()
        {
            var s = Progression.NewSave();
            s.cleared = Total - 1;
            Assert.IsFalse(Difficulties.Unlocked(s, Difficulty.Medium), "one breach short of the end");
            s.cleared = Total;
            Assert.IsTrue(Difficulties.Unlocked(s, Difficulty.Medium));
            Assert.IsFalse(Difficulties.Unlocked(s, Difficulty.Hard), "Hard needs Medium, not just Normal");
            s.clearedMedium = Total;
            Assert.IsTrue(Difficulties.Unlocked(s, Difficulty.Hard));
            Assert.AreEqual(Difficulty.Hard, Difficulties.Highest(s));
        }

        [Test]
        public void LockedTiersAreRefused()
        {
            var s = Progression.NewSave();
            Assert.Throws<RulesException>(() => Difficulties.Select(s, Difficulty.Medium));
            Assert.Throws<RulesException>(() => Progression.TeamSetup(s, 0, 0, 1, null, Difficulty.Medium));
            Assert.Throws<RulesException>(() => Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(1), null, 1, Difficulty.Hard));
            Assert.AreEqual(0, s.tier);
            s.cleared = Total;
            Difficulties.Select(s, Difficulty.Medium);
            Assert.AreEqual(Difficulty.Medium, Difficulties.Selected(s));
        }

        [Test]
        public void ASavedTierThatIsLockedFallsBackToNormal()
        {
            var s = Progression.NewSave();
            s.tier = (int)Difficulty.Hard;
            Assert.AreEqual(Difficulty.Normal, Difficulties.Selected(s));
            s.tier = 9;
            Assert.AreEqual(Difficulty.Normal, Difficulties.Selected(s));
        }

        [Test]
        public void EachTierKeepsItsOwnProgress()
        {
            var s = Progression.NewSave();
            s.cleared = Total;
            Assert.IsTrue(Progression.IsBreachOpen(s, 0, 0, Difficulty.Medium));
            Assert.IsFalse(Progression.IsBreachOpen(s, 0, 1, Difficulty.Medium), "Medium starts again at 1-1");
            Assert.IsFalse(Progression.IsBreachCleared(s, 0, 0, Difficulty.Medium));
            s.energy.amount = 1000; s.energy.lastTick = 1;
            var o = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(2), null, 1, Difficulty.Medium);
            Assert.IsTrue(o.firstClear);
            Assert.AreEqual(Difficulty.Medium, o.tier);
            Assert.AreEqual(1, s.clearedMedium);
            Assert.AreEqual(Total, s.cleared, "Normal progress is untouched");
            Assert.AreEqual(0, s.clearedHard);
            Assert.IsTrue(Progression.IsBreachCleared(s, 0, 0, Difficulty.Medium));
            Assert.IsFalse(Progression.IsBreachCleared(s, 0, 0, Difficulty.Hard));
        }

        [Test]
        public void EachTierStartsWhereTheOneBeforeEnded()
        {
            for (int d = 0; d < GameData.Districts.Length; d++)
                for (int b = 0; b < GameData.BreachesPerDistrict; b++)
                {
                    var n = Breach.Enemies(d, b);
                    var m = Breach.Enemies(d, b, Difficulty.Medium);
                    var h = Breach.Enemies(d, b, Difficulty.Hard);
                    Assert.AreEqual(n.Count, m.Count); Assert.AreEqual(n.Count, h.Count);
                    for (int i = 0; i < n.Count; i++)
                    {
                        Assert.AreEqual(n[i].id, m[i].id, "same line-up on Medium");
                        Assert.AreEqual(n[i].id, h[i].id, "same line-up on Hard");
                        Assert.AreEqual(n[i].boss, h[i].boss);
                        Assert.AreEqual(n[i].level + Total, m[i].level);
                        Assert.AreEqual(n[i].level + 2 * Total, h[i].level);
                    }
                }
        }

        [Test]
        public void EachTierHitsHarderThanTheLast()
        {
            var n = Breach.Enemies(LastDistrict, LastBreach);
            var m = Breach.Enemies(LastDistrict, LastBreach, Difficulty.Medium);
            var h = Breach.Enemies(LastDistrict, LastBreach, Difficulty.Hard);
            for (int i = 0; i < n.Count; i++)
            {
                var sn = GameData.MonsterStats(n[i].id, n[i].level, n[i].boss) + n[i].bonus;
                var sm = GameData.MonsterStats(m[i].id, m[i].level, m[i].boss) + m[i].bonus;
                var sh = GameData.MonsterStats(h[i].id, h[i].level, h[i].boss) + h[i].bonus;
                Assert.Greater(sm.hp, sn.hp); Assert.Greater(sh.hp, sm.hp);
                Assert.Greater(sm.atk, sn.atk); Assert.Greater(sh.atk, sm.atk);
            }
        }

        [Test]
        public void FirstClearCrystalsPayOnNormalOnlyWhileGoldAndXpUseTheTierLevel()
        {
            var s = Progression.NewSave();
            s.cleared = Total; s.clearedMedium = Total; s.energy.amount = 1000; s.energy.lastTick = 1;
            int normalL = GameData.BreachLevel(0, 0), hardL = Difficulties.RewardLevel(0, 0, Difficulty.Hard);
            Assert.AreEqual(normalL + 20, hardL);
            int crystals = s.crystals;
            var o = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(4), null, 1, Difficulty.Hard);
            var normal = Breach.Rewards(normalL, true);
            var hard = Breach.Rewards(hardL, true, false);
            Assert.AreEqual(0, o.crystals, "first clears above Normal pay no crystals");
            Assert.AreEqual(hard.gold, o.gold);
            Assert.AreEqual(hard.xp, o.xp);
            Assert.Greater(o.gold, normal.gold);
            Assert.AreEqual(crystals, s.crystals, "the crystal faucet stays at the Normal campaign total");

            var again = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(5), null, 1, Difficulty.Hard);
            Assert.IsFalse(again.firstClear);
            Assert.AreEqual(0, again.crystals, "replays pay no crystals on any tier");
            Assert.AreEqual(hard.gold, again.gold);
        }

        [Test]
        public void SealingAMediumOrHardTierPaysAOneTimeCrystalBonus()
        {
            var s = Progression.NewSave();
            s.cleared = Total; s.clearedMedium = Total - 1; s.energy.amount = 1000; s.energy.lastTick = 1;
            int crystals = s.crystals;
            var o = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(6), null, 1, Difficulty.Medium);
            Assert.IsTrue(o.firstClear);
            Assert.IsTrue(o.tierUnlocked); Assert.AreEqual(Difficulty.Hard, o.tierOpened);
            Assert.AreEqual(Difficulties.TierCompletionCrystals, o.crystals, "the boss stage itself pays no crystals on Medium; the tier bonus does");
            Assert.AreEqual(crystals + Difficulties.TierCompletionCrystals, s.crystals);

            s.clearedHard = Total - 1;
            var h = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(7), null, 1, Difficulty.Hard);
            Assert.IsTrue(h.firstClear);
            Assert.IsFalse(h.tierUnlocked, "nothing opens after Hard");
            Assert.AreEqual(Difficulties.TierCompletionCrystals, h.crystals);

            var n = Progression.NewSave();
            n.cleared = Total - 1; n.energy.amount = 1000; n.energy.lastTick = 1;
            var no = Progression.FinishBreach(n, LastDistrict, LastBreach, Side.Ally, new Rng(8), null, 1, Difficulty.Normal);
            Assert.IsTrue(no.tierUnlocked);
            Assert.AreEqual(Breach.Rewards(Difficulties.Level(LastDistrict, LastBreach, Difficulty.Normal), true).crystals, no.crystals,
                "sealing Normal pays the stage's crystals and no tier bonus");
        }

        [Test]
        public void EnergyCostIsTheSameOnEveryTier()
        {
            var s = Progression.NewSave();
            s.cleared = Total; s.clearedMedium = 5;
            Assert.AreEqual(Energy.CostFor(s, 0, 2), Energy.CostFor(s, 0, 2, Difficulty.Medium));
            Assert.AreEqual(0, Energy.CostFor(s, 1, 2, Difficulty.Medium), "first clears are free on Medium too");
        }

        [Test]
        public void SealingTheLastBreachOpensTheNextTierOnce()
        {
            var s = Progression.NewSave();
            s.cleared = Total - 1; s.energy.amount = 1000; s.energy.lastTick = 1;
            var o = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(6), null, 1);
            Assert.IsTrue(o.tierUnlocked);
            Assert.AreEqual(Difficulty.Medium, o.tierOpened);
            Assert.IsTrue(Difficulties.Unlocked(s, Difficulty.Medium));
            var again = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(7), null, 1);
            Assert.IsFalse(again.tierUnlocked, "a replay doesn't announce it again");

            s.clearedMedium = Total - 1;
            o = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(8), null, 1, Difficulty.Medium);
            Assert.IsTrue(o.tierUnlocked);
            Assert.AreEqual(Difficulty.Hard, o.tierOpened);
            Assert.AreEqual(-1, o.districtCleared, "the district ending scene is Normal only");

            s.clearedHard = Total - 1;
            o = Progression.FinishBreach(s, LastDistrict, LastBreach, Side.Ally, new Rng(9), null, 1, Difficulty.Hard);
            Assert.IsFalse(o.tierUnlocked, "nothing above Hard");
            Assert.AreEqual(Total, s.clearedHard);
        }

        [Test]
        public void RepeatRunsStayOnTheirTier()
        {
            var s = Progression.NewSave();
            s.cleared = Total; s.energy.amount = 1000; s.energy.lastTick = 1;
            Assert.Throws<RulesException>(() => Progression.RepeatBreach(s, 0, 0, 3, 1, null, null, 1, Difficulty.Medium));
            s.clearedMedium = 1;
            var r = Progression.RepeatBreach(s, 0, 0, 3, 1, null, null, 1, Difficulty.Medium);
            // Repeats stop at the first loss. Since the Old Market got its own monsters (PR #199) the starter team
            // can lose a Medium run, so this checks the tier bookkeeping, not the win streak.
            Assert.That(r.runs, Is.InRange(1, 3));
            Assert.That(r.wins, Is.EqualTo(r.runs).Or.EqualTo(r.runs - 1));
            Assert.AreEqual(1, s.clearedMedium, "repeats don't move Medium progress");
        }

        [Test]
        public void CloudSyncAsksWhenOnlyTheCloudHasTierProgress()
        {
            var local = Progression.NewSave(); local.cleared = Total; local.kai.level = 30;
            var cloud = Progression.NewSave(); cloud.cleared = Total; cloud.kai.level = 30; cloud.clearedMedium = 1;
            Assert.AreEqual(SyncChoice.Ask, SaveSync.Choose(local, cloud, "p1", x => x.clearedMedium.ToString()), "a never-synced phone save must not drop Medium progress");
            StringAssert.Contains("Medium 1", SaveSync.Describe(cloud));
            StringAssert.DoesNotContain("Medium", SaveSync.Describe(local));
        }

        [Test]
        public void MigrateKeepsTierCountersInRange()
        {
            var s = Progression.NewSave();
            s.clearedMedium = 99; s.clearedHard = -4; s.tier = 7;
            Progression.Migrate(s);
            Assert.AreEqual(Total, s.clearedMedium);
            Assert.AreEqual(0, s.clearedHard);
            Assert.AreEqual(0, s.tier);
        }
    }
}
