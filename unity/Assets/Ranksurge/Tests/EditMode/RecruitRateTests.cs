using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The Summoning Rift odds and S-rank pity (plans/2026-12-14-summon-rates.md).</summary>
    public sealed class RecruitRateTests
    {
        static readonly HunterRank[] Ranks = { HunterRank.S, HunterRank.A, HunterRank.B, HunterRank.C, HunterRank.D };

        [Test]
        public void TheOddsMatchThePublishedTableAndSumTo100()
        {
            var expected = new Dictionary<HunterRank, double>
            { { HunterRank.S, 1.0 }, { HunterRank.A, 5.0 }, { HunterRank.B, 20.0 }, { HunterRank.C, 40.0 }, { HunterRank.D, 34.0 } };
            foreach (var r in Ranks) Assert.AreEqual(expected[r], Recruit.Odds[r], 1e-12, r.ToString());
            Assert.AreEqual(5, Recruit.Odds.Count);
            Assert.AreEqual(100.0, Recruit.Odds.Values.Sum(), 1e-9);
            Assert.AreEqual(80, Recruit.SRankGuarantee);
        }

        /// <summary>Calls one at a time from a fresh counter until the first S; returns how many calls it took.</summary>
        static int CallsToFirstS(long seed, int startPity = 0)
        {
            var rng = new Rng(seed);
            int pity = startPity;
            for (int call = 1; call <= 1000; call++)
            {
                var r = Recruit.Roll(rng, ref pity, 1)[0];
                if (r.rank == HunterRank.S)
                {
                    Assert.AreEqual(0, pity, "the counter resets after an S");
                    return call;
                }
                Assert.AreEqual(startPity + call, pity);
            }
            return -1;
        }

        [Test]
        public void PityGivesAnSOnThe80thCallWithoutOneAndNeverLater()
        {
            int forced = 0;
            for (long seed = 1; seed <= 3000; seed++)
            {
                int n = CallsToFirstS(seed);
                Assert.That(n, Is.InRange(1, 80), "seed " + seed);
                if (n == 80) forced++;
            }
            // (0.99^79) ≈ 45% of fresh runs see no natural S in 79 calls, so many seeds reach the 80th call.
            Assert.Greater(forced, 1000, "the 80th-call guarantee was exercised");

            // Straight from 79 calls without an S, the next call is S and marked as the guarantee unless it was natural.
            for (long seed = 1; seed <= 200; seed++)
            {
                int pity = 79;
                var r = Recruit.Roll(new Rng(seed), ref pity, 1)[0];
                Assert.AreEqual(HunterRank.S, r.rank);
                Assert.AreEqual(0, pity);
            }
            // At 78 the guarantee hasn't arrived yet: the next call is S only when the roll says so.
            int natural = 0;
            for (long seed = 1; seed <= 200; seed++)
            {
                int pity = 78;
                var r = Recruit.Roll(new Rng(seed), ref pity, 1)[0];
                Assert.IsFalse(r.guaranteed);
                if (r.rank == HunterRank.S) natural++; else Assert.AreEqual(79, pity);
            }
            Assert.Less(natural, 20);
        }

        [Test]
        public void AMidProgressCounterCarriesOverUnchanged()
        {
            // A player 30 calls in under the old 50-call pity: 20 to go before, 50 to go now.
            var s = Progression.NewSave(crystals: 1000);
            s.pity = 30;
            Progression.Migrate(s);
            Progression.Validate(s);
            Assert.AreEqual(30, s.pity);
            Assert.AreEqual(50, Recruit.UntilGuarantee(s.pity));

            // The highest counter the old rules could leave (49) is still short of the new pity: no free S.
            int pity = 49;
            var rng = new Rng(4);
            var r = Recruit.Roll(rng, ref pity, 1)[0];
            Assert.IsFalse(r.guaranteed);

            // A call from 30 moves to 31 (or resets on a natural S); nothing else in the save changes the counter.
            var t = Progression.NewSave(crystals: 1000);
            t.pity = 30;
            var res = Progression.Recruit(t, 1, new Rng(2));
            Assert.AreEqual(res[0].rank == HunterRank.S ? 0 : 31, t.pity);
        }

        /// <summary>
        /// 10,000 pulls, twice: the base draw (RollRank, no pity) is what the published odds describe and is held to
        /// them; the pulls with pity (Roll) are reported and held to the expected effective S rate.
        /// </summary>
        [Test]
        public void TenThousandPullsMatchTheOdds()
        {
            const int N = 10000;
            var rng = new Rng(20261214);
            var baseCount = Ranks.ToDictionary(r => r, r => 0);
            for (int i = 0; i < N; i++) baseCount[Recruit.RollRank(rng)]++;

            var rng2 = new Rng(20261214);
            int pity = 0;
            var pityCount = Ranks.ToDictionary(r => r, r => 0);
            int guaranteed = 0;
            foreach (var r in Recruit.Roll(rng2, ref pity, N))
            {
                pityCount[r.rank]++;
                if (r.guaranteed) guaranteed++;
            }

            double Pct(int c) => 100.0 * c / N;
            // Expected calls per S with a hard pity at 80: (1 - 0.99^80) / 0.01, so about 1.81% S with pity.
            double effectiveS = 100.0 / ((1 - System.Math.Pow(0.99, 80)) / 0.01);
            TestContext.WriteLine($"10,000-pull simulation (seed 20261214)");
            TestContext.WriteLine("Rank | Published | Base draw (no pity) | With pity at 80");
            foreach (var r in Ranks)
                TestContext.WriteLine($"{r} | {Recruit.Odds[r]:0.0}% | {Pct(baseCount[r]):0.00}% ({baseCount[r]}) | {Pct(pityCount[r]):0.00}% ({pityCount[r]})");
            TestContext.WriteLine($"S pulls forced by pity: {guaranteed}; expected S rate with pity: {effectiveS:0.00}%");

            Assert.AreEqual(1.0, Pct(baseCount[HunterRank.S]), 0.3, "base S rate");
            Assert.AreEqual(5.0, Pct(baseCount[HunterRank.A]), 0.65, "base A rate");
            Assert.AreEqual(20.0, Pct(baseCount[HunterRank.B]), 1.2, "base B rate");
            Assert.AreEqual(40.0, Pct(baseCount[HunterRank.C]), 1.5, "base C rate");
            Assert.AreEqual(34.0, Pct(baseCount[HunterRank.D]), 1.5, "base D rate");
            Assert.AreEqual(effectiveS, Pct(pityCount[HunterRank.S]), 0.4, "S rate with pity");
            Assert.AreEqual(5.0, Pct(pityCount[HunterRank.A]), 0.65, "A rate with pity");
        }
    }
}
