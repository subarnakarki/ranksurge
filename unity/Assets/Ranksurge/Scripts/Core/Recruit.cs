using System.Collections.Generic;

namespace Ranksurge.Core
{
    public struct RecruitResult
    {
        public string hunterId;
        public HunterRank rank;
        /// <summary>True when the guarantee forced this pull to S.</summary>
        public bool guaranteed;
        /// <summary>Filled by Progression.Recruit: new hunter, star-up, or shards for a hunter already at max stars.</summary>
        public bool isNew;
        public int starsAfter;
        public int shards;
        /// <summary>True when this pull took the hunter to max stars and awakened them.</summary>
        public bool awakened;
    }

    /// <summary>
    /// Recruitment portal rules, first ported from packages/battle/src/recruit.ts. The single source of truth for the
    /// odds and the S-rank pity: the roll, the Summoning Rift screen and its coach card all read them from here
    /// (plans/2026-12-14-summon-rates.md).
    /// </summary>
    public static class Recruit
    {
        /// <summary>Published odds per rank, in percent. They sum to exactly 100.</summary>
        public static readonly Dictionary<HunterRank, double> Odds = new Dictionary<HunterRank, double>
        { { HunterRank.S, 1.0 }, { HunterRank.A, 5.0 }, { HunterRank.B, 20.0 }, { HunterRank.C, 40.0 }, { HunterRank.D, 34.0 } };
        /// <summary>S-rank pity: the 80th call without an S is always S. The save keeps calls since the last S
        /// (PlayerSave.pity), so a counter carries over unchanged when this number changes.</summary>
        public const int SRankGuarantee = 80;
        public const int CostSingle = 100, CostTen = 900;
        public const int MaxStars = Ascension.MaxStars;

        public static readonly Dictionary<HunterRank, string[]> Pool = new Dictionary<HunterRank, string[]>
        {
            { HunterRank.S, new[] { "sera", "haru", "eira", "ezra", "mirelle", "odette", "liv", "isolde" } },
            { HunterRank.A, new[] { "aya", "yuna", "rin", "teo", "diego", "silas", "hollis", "coralie", "calla", "estelle", "anton", "brix", "noelle" } },
            { HunterRank.B, new[] { "mina", "doha", "ines", "suki", "lucien", "anselm", "amara", "nadia", "juno", "wren", "nikolai", "jola", "kiri" } },
            { HunterRank.C, new[] { "lio", "jax", "dex", "tavita", "kofi", "corvin", "brigid", "oren", "malik" } },
            { HunterRank.D, new[] { "toma", "pip", "bao", "mags", "tamsin", "rowan" } },
        };

        static readonly HunterRank[] Order = { HunterRank.S, HunterRank.A, HunterRank.B, HunterRank.C, HunterRank.D };

        public static HunterRank RollRank(Rng rng)
        {
            double x = rng.Next() * 100, acc = 0;
            foreach (var r in Order) { acc += Odds[r]; if (x < acc) return r; }
            return HunterRank.D;
        }

        /// <summary>Performs count recruits from pity (recruits since the last S). The SRankGuarantee-th without an S is always S.
        /// <paramref name="floor"/> is for the tutorial's free pull only (Tutorial.FreeSummon, behind
        /// TutorialPacing.tutorialSummonGuaranteed): when no card in the batch reaches it, the last card is raised to it.
        /// Every other caller leaves it null, so normal rates are unchanged.</summary>
        public static List<RecruitResult> Roll(Rng rng, ref int pity, int count, HunterRank? floor = null)
        {
            var results = new List<RecruitResult>();
            for (int i = 0; i < count; i++)
            {
                pity++;
                var rolled = RollRank(rng);
                bool guaranteed = pity >= SRankGuarantee && rolled != HunterRank.S;
                var rank = guaranteed ? HunterRank.S : rolled;
                if (rank == HunterRank.S) pity = 0;
                var pool = Pool[rank];
                results.Add(new RecruitResult { hunterId = pool[rng.Int(pool.Length)], rank = rank, guaranteed = guaranteed });
            }
            if (floor.HasValue && count > 0 && !results.Exists(r => r.rank >= floor.Value))
            {
                var raised = floor.Value;
                if (raised == HunterRank.S) pity = 0;
                var pool = Pool[raised];
                results[results.Count - 1] = new RecruitResult { hunterId = pool[rng.Int(pool.Length)], rank = raised, guaranteed = true };
            }
            return results;
        }

        public static int UntilGuarantee(int pity) => SRankGuarantee - pity;
    }
}
