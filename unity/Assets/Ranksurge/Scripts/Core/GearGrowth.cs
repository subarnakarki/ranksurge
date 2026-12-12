using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// Gear that grows. A worn weapon earns item XP from every won breach (the breach's level). At each milestone it can
    /// evolve, using Evolve stones from boss breaches: a stronger main stat, one more extra stat and a brighter look,
    /// so a favourite weapon is kept rather than replaced. Weapons grow first; other slots can join later.
    /// </summary>
    public static class GearGrowth
    {
        public const int MaxStage = 3;
        /// <summary>Item XP needed to evolve into stage 1, 2 and 3.</summary>
        public static readonly int[] Thresholds = { 100, 300, 700 };
        /// <summary>Evolve stones each evolution costs.</summary>
        public static readonly int[] StoneCost = { 1, 2, 3 };
        /// <summary>Main stats per stage: +15% each.</summary>
        public const double StageMult = 0.15;
        /// <summary>Stones for each boss win, plus one more on the first clear.</summary>
        public const int StonesPerBossWin = 1;

        public static readonly string[] StageNames = { "", "Awakened", "Ascendant", "Mythic" };

        public static bool Grows(GearItem it) => it != null && it.slot == GearSlot.Weapon;

        public static int NextThreshold(GearItem it) => it.stage >= MaxStage ? 0 : Thresholds[it.stage];

        public static bool Ready(GearItem it) => Grows(it) && it.stage < MaxStage && it.growXp >= Thresholds[it.stage];

        public static double MainMult(GearItem it) => 1 + StageMult * Math.Max(0, Math.Min(MaxStage, it.stage));

        /// <summary>Adds item XP to the weapons a team wears. Returns the items that just became ready to evolve.</summary>
        public static List<GearItem> AddXp(PlayerSave s, IEnumerable<string> team, int xp)
        {
            var ready = new List<GearItem>();
            foreach (var key in team)
            {
                if (string.IsNullOrEmpty(key)) continue;
                foreach (var it in s.inventory.Where(g => g.equippedBy == key && Grows(g) && g.stage < MaxStage))
                {
                    bool was = Ready(it);
                    it.growXp = Math.Min(Thresholds[MaxStage - 1], it.growXp + xp);
                    if (!was && Ready(it)) ready.Add(it);
                }
            }
            return ready;
        }

        /// <summary>Why the item can't evolve now, or null if it can.</summary>
        public static string Block(PlayerSave s, GearItem it)
        {
            if (!Grows(it)) return "Only weapons grow for now";
            if (it.stage >= MaxStage) return "Fully evolved";
            if (it.growXp < Thresholds[it.stage]) return $"Needs {Thresholds[it.stage] - it.growXp} more item XP";
            if (s.evolveStones < StoneCost[it.stage]) return $"Needs {StoneCost[it.stage]} Evolve stones";
            return null;
        }

        /// <summary>Evolves the item: next stage, stronger main stat and one new extra stat it doesn't have yet.</summary>
        public static void Evolve(PlayerSave s, string itemId, Rng rng)
        {
            var it = s.inventory.FirstOrDefault(g => g.id == itemId) ?? throw new RulesException("No such item");
            var why = Block(s, it);
            if (why != null) throw new RulesException(why);
            s.evolveStones -= StoneCost[it.stage];
            it.stage++;
            var pool = new List<SubStat> { SubStat.AtkPct, SubStat.HpPct, SubStat.DefPct, SubStat.Spd, SubStat.Crit };
            pool.RemoveAll(k => it.subs.Any(x => x.stat == k));
            if (pool.Count > 0)
            {
                var k = pool[rng.Int(pool.Count)];
                it.subs.Add(new SubRoll { stat = k, value = k == SubStat.Crit ? 0.04 : k == SubStat.Spd ? 4 : k == SubStat.DefPct ? 8 : 6 });
            }
            else
            {
                // Every extra stat already there: the weakest one grows instead.
                int i = rng.Int(it.subs.Count);
                var r = it.subs[i];
                r.value = r.stat == SubStat.Crit ? JsMath.Fixed(r.value + 0.02, 2) : r.value + (r.stat == SubStat.Spd ? 2 : 3);
                it.subs[i] = r;
            }
        }
    }
}
