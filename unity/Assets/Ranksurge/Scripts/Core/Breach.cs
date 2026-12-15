using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    public struct BreachRewards { public int crystals, gold, xp; }

    /// <summary>Breach contents, rewards and experience, ported from packages/battle/src/breach.ts.</summary>
    public static class Breach
    {
        /// <summary>Breaches 0-2 hold 2-3 monsters; breach 3 is the boss with 2 guards. Fixed per breach.</summary>
        /// <remarks>Medium and Hard keep the same line-up and add Difficulties.LevelOffset to every monster's level.</remarks>
        public static List<UnitDef> Enemies(int district, int breach, Difficulty tier = Difficulty.Normal)
        {
            if (district < 0 || district >= GameData.Districts.Length) throw new RulesException("Unknown district index: " + district);
            if (breach < 0 || breach >= GameData.BreachesPerDistrict) throw new RulesException($"Breach must be 0 to {GameData.BreachesPerDistrict - 1}");
            var d = GameData.Districts[district];
            int L = GameData.BreachLevel(district, breach);
            var r = new Rng(L * 7919 + 3);
            int fight = L + Difficulties.LevelOffset(tier);
            int n = breach == 0 ? 2 : 3;
            var outList = new List<UnitDef>();
            for (int i = 0; i < n; i++) outList.Add(UnitDef.Monster(d.pool[r.Int(d.pool.Length)], fight));
            if (breach == GameData.BreachesPerDistrict - 1)
            {
                outList.RemoveRange(2, outList.Count - 2);
                outList.Insert(1, UnitDef.Monster(d.bossMonsterId, fight, true, d.bossName));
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
