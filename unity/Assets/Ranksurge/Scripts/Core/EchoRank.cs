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
        public static readonly string[] Names = { "Bound", "Awakening", "Armored", "Crowned", "Sworn" };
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
                (1, "Fights on your side, as a gold ghost of the boss", true),
                (2, $"+7% to every stat, and levels up to {Caps[1]}. Its gear starts to show", t >= 2),
                (3, $"+14% to every stat, and levels up to {Caps[2]}. Its gear is whole and it glows", t >= 3),
                (4, $"+21% to every stat, and levels up to {Caps[3]}. Sparks rise around it", t >= 4),
                (5, $"+28% to every stat, and levels up to {Caps[4]}. Its strongest move hits 20% harder", t >= 5),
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
