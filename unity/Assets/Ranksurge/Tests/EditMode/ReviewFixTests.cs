using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The 2026-12-15 review fixes (plans/2026-12-15-review-fixes-core.md).</summary>
    public sealed class ReviewFixTests
    {
        static int Total => Difficulties.Total;
        static int LastBreach => GameData.BreachesPerDistrict - 1;

        static PlayerSave TierSave()
        {
            var s = Progression.NewSave();
            s.energy.amount = 1000; s.energy.lastTick = 1;
            return s;
        }

        [Test]
        public void BossFirstClearsOnMediumAndHardPayOneSigilEach()
        {
            // Normal boss first clear: no sigil.
            var n = TierSave();
            n.cleared = LastBreach;
            var no = Progression.FinishBreach(n, 0, LastBreach, Side.Ally, new Rng(11), null, 1, Difficulty.Normal);
            Assert.IsTrue(no.firstClear);
            Assert.AreEqual(0, no.sigils);
            Assert.AreEqual(0, n.sigils);

            // Medium boss first clear: +1.
            var m = TierSave();
            m.cleared = Total; m.clearedMedium = LastBreach;
            var mo = Progression.FinishBreach(m, 0, LastBreach, Side.Ally, new Rng(12), null, 1, Difficulty.Medium);
            Assert.IsTrue(mo.firstClear);
            Assert.AreEqual(1, mo.sigils);
            Assert.AreEqual(1, m.sigils);

            // A replay of the same boss pays nothing.
            var again = Progression.FinishBreach(m, 0, LastBreach, Side.Ally, new Rng(13), null, 1, Difficulty.Medium);
            Assert.IsFalse(again.firstClear);
            Assert.AreEqual(0, again.sigils);
            Assert.AreEqual(1, m.sigils);

            // Hard boss first clear: +1.
            var h = TierSave();
            h.cleared = Total; h.clearedMedium = Total; h.clearedHard = LastBreach;
            var ho = Progression.FinishBreach(h, 0, LastBreach, Side.Ally, new Rng(14), null, 1, Difficulty.Hard);
            Assert.IsTrue(ho.firstClear);
            Assert.AreEqual(1, ho.sigils);
            Assert.AreEqual(1, h.sigils);

            // A non-boss first clear on Medium pays nothing.
            var mid = TierSave();
            mid.cleared = Total; mid.clearedMedium = 1;
            var io = Progression.FinishBreach(mid, 0, 1, Side.Ally, new Rng(15), null, 1, Difficulty.Medium);
            Assert.IsTrue(io.firstClear);
            Assert.AreEqual(0, io.sigils);
        }

        [Test]
        public void SigilSourcesExactlyCoverTheLevelBoostCosts()
        {
            // Sigil costs of Kai's level boosts, from each boost level: 1+2+3+4+5.
            var s = Progression.NewSave();
            int total = 0;
            foreach (int lv in new[] { 1, 10, 20, 30, 40 })
            {
                s.kai.level = lv;
                total += Progression.KaiBoostCost(s).sigils;
            }
            Assert.AreEqual(15, total);
            // Sources: the tutorial's 1 plus one per district boss on Medium and on Hard.
            Assert.AreEqual(total, 1 + GameData.Districts.Length * 2);
        }

        [Test]
        public void LadderLossPointsRiseWithRivalLevel()
        {
            var s = Progression.NewSave();
            s.cleared = Ladder.UnlockCleared;
            var rivals = Ladder.Rivals(s, "2026-12-11");
            Assert.AreEqual(3, rivals.Count);
            foreach (var r in rivals)
            {
                int expectWin = r.level == RivalLevel.Easy ? 10 : r.level == RivalLevel.Even ? 20 : 32;
                int expectLoss = r.level == RivalLevel.Easy ? 4 : r.level == RivalLevel.Even ? 8 : 12;
                Assert.AreEqual(expectWin, r.winPoints, "win ladder unchanged");
                Assert.AreEqual(expectLoss, r.lossPoints, "losses must cost more against harder rivals");
                Assert.Greater(r.winPoints - r.lossPoints, 0, "a 50% win rate still climbs, slowly");
            }
        }

        [Test]
        public void TrainKeepsBankedXp()
        {
            var s = Progression.NewSave();
            s.gold = 100000;
            var h = s.hunters[0];
            h.xp = 40;
            int level = h.level;
            Progression.Train(s, h.id);
            Assert.AreEqual(level + 1, h.level);
            Assert.AreEqual(40, h.xp, "banked XP carries over the purchased level");
        }

        [Test]
        public void SalvageRefundsHalfOfTotalEnhanceSpend()
        {
            var it = new GearItem { enhance = 10, itemLevel = 20, rarity = 2 };
            int spent = 0;
            for (int i = 0; i < it.enhance; i++)
                spent += Gear.EnhanceCost(new GearItem { enhance = i, itemLevel = it.itemLevel, rarity = it.rarity });
            int baseOnly = Gear.SalvageValue(new GearItem { enhance = 0, itemLevel = it.itemLevel, rarity = it.rarity });
            Assert.AreEqual(baseOnly + (int)System.Math.Round(spent * 0.5), Gear.SalvageValue(it),
                "the enhance term is 50% of the total spend, not ~91% of it");
            Assert.Less(Gear.SalvageValue(it) - baseOnly, spent, "salvage never refunds more than was spent");
        }
    }
}
