using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    public struct BreachRewards { public int crystals, gold, xp; }

    /// <summary>Breach contents, rewards and experience, ported from packages/battle/src/breach.ts.</summary>
    public static class Breach
    {
        /// <summary>
        /// Health and attack of each breach's monsters, as a multiple of what their level gives: Normal, then Medium, then
        /// Hard, 28 each, a district in each row. Printed by "balance-sim calibrate". The first districts climb evenly; from
        /// the fourth on, it aims for how often a free player wins each stage the first time they reach it, less often each
        /// stage, with the boss hardest. Run it again after any change to stats, gear, skills or rewards. Don't edit by hand.
        /// </summary>
        public static readonly double[] Strength =
        {
            1.00, 1.00, 1.00, 1.00, // Normal 1
            1.18, 1.40, 1.66, 1.40, // Normal 2
            2.33, 2.76, 3.27, 2.76, // Normal 3
            4.58, 4.74, 5.20, 5.21, // Normal 4
            5.09, 5.46, 6.00, 4.22, // Normal 5
            3.29, 3.63, 3.76, 2.72, // Normal 6
            2.87, 2.87, 2.87, 3.02, // Normal 7
            9.18, 6.58, 5.81, 5.16, // Medium 1
            5.08, 5.55, 6.17, 4.62, // Medium 2
            4.80, 4.88, 4.89, 3.56, // Medium 3
            3.57, 3.82, 4.20, 3.82, // Medium 4
            3.38, 3.47, 3.87, 2.76, // Medium 5
            2.21, 2.49, 2.60, 1.90, // Medium 6
            1.90, 1.95, 1.94, 2.11, // Medium 7
            6.35, 4.39, 3.92, 3.56, // Hard 1
            3.46, 3.85, 4.22, 3.15, // Hard 2
            3.35, 3.46, 3.41, 2.55, // Hard 3
            2.54, 2.73, 3.02, 2.78, // Hard 4
            2.46, 2.67, 3.04, 2.07, // Hard 5
            1.63, 1.83, 1.95, 1.44, // Hard 6
            1.41, 1.47, 1.48, 1.63, // Hard 7
        };

        /// <summary>Team Power a free player has when they beat each district's first stage, from the same tool. 0: no suggestion.</summary>
        static readonly int[] Power = { 0, 0, 0, 6990, 8759, 10382, 12064, 13503, 14658, 15842, 16678, 17627, 19296, 19862, 20643, 21398, 22009, 22802, 23293, 24250, 25005 };

        public static int PowerFor(int district, Difficulty tier) => Power[(int)tier * GameData.Districts.Length + district];

        /// <summary>Breaches 0-2 hold 3 monsters (the first fight of the game 2); breach 3 is the boss with 2 guards. Fixed per breach.</summary>
        /// <remarks>Medium and Hard keep the same line-up and add Difficulties.LevelOffset to every monster's level.</remarks>
        public static List<UnitDef> Enemies(int district, int breach, Difficulty tier = Difficulty.Normal)
        {
            if (district < 0 || district >= GameData.Districts.Length) throw new RulesException("Unknown district index: " + district);
            if (breach < 0 || breach >= GameData.BreachesPerDistrict) throw new RulesException($"Breach must be 0 to {GameData.BreachesPerDistrict - 1}");
            var d = GameData.Districts[district];
            int L = GameData.BreachLevel(district, breach);
            var r = new Rng(L * 7919 + 3);
            int fight = L + Difficulties.LevelOffset(tier);
            int n = district == 0 && breach == 0 ? 2 : 3; // the very first fight is smaller
            var outList = new List<UnitDef>();
            for (int i = 0; i < n; i++) outList.Add(UnitDef.Monster(d.pool[r.Int(d.pool.Length)], fight));
            if (breach == GameData.BreachesPerDistrict - 1)
            {
                outList.RemoveRange(2, outList.Count - 2);
                outList.Insert(1, UnitDef.Monster(d.bossMonsterId, fight, true, d.bossName));
            }
            // How strong the line-up is, on top of its level.
            double k = Strength[(int)tier * Difficulties.Total + L - 1] - 1;
            foreach (var u in outList)
            {
                var b = GameData.MonsterStats(u.id, u.level, u.boss);
                u.bonus = new StatBlock(b.hp * k, b.atk * k, 0, 0, 0);
            }
            return outList;
        }

        /// <summary>First clears pay 3x crystals — on Normal only. Medium and Hard first clears pass
        /// payCrystals: false: the premium faucet stays at the approved Normal campaign total (18,816), and
        /// the higher tiers pay in gold, XP, higher-level gear and Evolve stones instead, plus a one-time
        /// bonus for sealing the whole tier (Difficulties.TierCompletionCrystals).</summary>
        public static BreachRewards Rewards(int level, bool firstClear, bool payCrystals = true) => new BreachRewards
        {
            // Replays pay no crystals (energy limits farming; see the balance plan). First clears pay three times the base.
            crystals = firstClear && payCrystals ? JsMath.RoundInt((50 + 12 * level) * 3) : 0,
            gold = 60 + 25 * level,
            xp = 30 + 14 * level,
        };

        public const int DailyQuestBreaches = 3, DailyQuestCrystals = 300;
        public const int HunterLevelCap = 99;
        public const double EchoBindChance = 0.7;

        /// <summary>Adds xp; returns levels gained. Hunters cap at 99; Kai does not.</summary>
        public static int GainXp(ref int level, ref int xp, int add, int cap = int.MaxValue)
        {
            xp += add;
            int gained = 0;
            while (xp >= GameData.XpToNext(level) && level < cap) { xp -= GameData.XpToNext(level); level++; gained++; }
            return gained;
        }
    }
}
