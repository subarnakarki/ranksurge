using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    /// <summary>
    /// Echo ranks 1 to 5. A bound Echo starts at rank 1. Echo shards, earned by beating its boss again and from the
    /// Shard Shop, raise the rank; each rank adds stats and level room, and rank 5 (sworn) strengthens its strongest move.
    /// </summary>
    public static class EchoRank
    {
        public const int MaxTier = 5;
        /// <summary>Echo shards for each boss win after its Echo is bound.</summary>
        public const int ShardsPerBossWin = 5;
        /// <summary>Echo shards one Shard Shop purchase gives.</summary>
        public const int ShardsPerPurchase = 5;
        /// <summary>Echo shards to go from rank i+1 to i+2 (index 0 is rank 1 to 2).</summary>
        public static readonly int[] Cost = { 10, 20, 35, 50 };
        static readonly int[] Caps = { 40, 55, 70, 85, Breach.HunterLevelCap };
        public static readonly string[] Names = { "Bound", "Awakening", "Armoured", "Crowned", "Sworn" };
        /// <summary>The sworn Echo's strongest move is this much stronger (Battle.StrongestMove).</summary>
        public const double SwornMult = 1.2;

        public static int Clamp(int tier) => Math.Max(1, Math.Min(MaxTier, tier));
        public static double StatMult(int tier) => 1 + 0.07 * (Clamp(tier) - 1);
        public static int LevelCap(int tier) => Caps[Clamp(tier) - 1];
        public static int CostToNext(int tier) => Clamp(tier) >= MaxTier ? 0 : Cost[Clamp(tier) - 1];

        /// <summary>What each rank adds, for the Echo's page.</summary>
        public static List<(int tier, string text, bool unlocked)> Track(int tier)
        {
            var t = Clamp(tier);
            return new List<(int, string, bool)>
            {
                (1, "A ghost of the boss in your gold", true),
                (2, $"Its gear returns, faded. +7% stats, level cap {Caps[1]}", t >= 2),
                (3, $"Gear solid again, with an aura. +14% stats, level cap {Caps[2]}", t >= 3),
                (4, $"A rune circle and rising sparks. +21% stats, level cap {Caps[3]}", t >= 4),
                (5, $"Sworn: a halo, and its strongest move is 20% stronger. +28% stats, level cap {Caps[4]}", t >= 5),
            };
        }

        public static void RankUp(PlayerSave s, string echoId)
        {
            var e = s.EchoOf(echoId) ?? throw new RulesException("Not owned: echo:" + echoId);
            if (e.tier >= MaxTier) throw new RulesException("Already at the top rank");
            int cost = CostToNext(e.tier);
            if (e.shards < cost) throw new RulesException($"Needs {cost} Echo shards");
            e.shards -= cost;
            e.tier++;
        }

        /// <summary>Fixes ranks and shards in an older or edited save.</summary>
        public static void Migrate(EchoProgress e)
        {
            e.tier = Clamp(e.tier);
            e.shards = Math.Max(0, e.shards);
        }
    }
}
