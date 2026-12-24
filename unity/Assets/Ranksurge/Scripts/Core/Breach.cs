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
        /// Hard, 28 each, a district in each row. Printed by "balance-sim calibrate", which sets every district to what a
        /// free player's team can just about beat on the day the story plan wants them there, and its boss a little
        /// below that. Run it again after any change to stats, gear, skills or rewards. Don't edit by hand.
        /// </summary>
        public static readonly double[] Strength =
        {
            1.00, 1.00, 1.00, 1.00, // Normal 1
            1.95, 1.95, 1.95, 1.69, // Normal 2
            3.82, 3.82, 3.82, 2.86, // Normal 3
            7.26, 7.37, 7.37, 4.82, // Normal 4
            8.22, 8.75, 9.30, 4.98, // Normal 5
            5.05, 5.68, 5.68, 3.23, // Normal 6
            4.79, 4.86, 4.86, 3.87, // Normal 7
            9.96, 10.45, 10.45, 6.89, // Medium 1
            8.56, 9.60, 9.99, 6.27, // Medium 2
            7.69, 8.27, 8.27, 4.81, // Medium 3
            5.76, 6.27, 6.59, 4.92, // Medium 4
            5.28, 6.12, 6.32, 3.63, // Medium 5
            3.52, 4.00, 4.11, 2.60, // Medium 6
            2.90, 3.06, 3.06, 2.55, // Medium 7
            6.97, 7.68, 7.68, 4.92, // Hard 1
            5.75, 6.83, 7.07, 4.33, // Hard 2
            5.95, 6.38, 6.38, 3.67, // Hard 3
            4.57, 5.15, 5.83, 3.88, // Hard 4
            4.48, 5.24, 5.97, 2.93, // Hard 5
            2.95, 3.54, 3.68, 2.17, // Hard 6
            2.53, 2.79, 2.89, 2.27, // Hard 7
        };

        /// <summary>Team Power a free player has when each district is set to be beaten, from the same tool. 0: no suggestion.</summary>
        static readonly int[] Power = { 0, 0, 0, 8500, 11100, 12400, 15500, 16900, 18600, 19400, 20100, 20900, 21900, 22700, 24300, 25500, 26500, 28200, 29600, 31100, 32300 };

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
