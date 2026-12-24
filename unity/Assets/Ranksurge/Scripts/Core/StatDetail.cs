using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>Where a unit's stats come from, part by part. The parts add up to the total.</summary>
    public struct StatParts
    {
        /// <summary>The unit at level 1 with 1 star and no points or gear.</summary>
        public StatBlock start;
        /// <summary>Added by levels.</summary>
        public StatBlock levels;
        /// <summary>Added by stars, the 3-star Hardened bonus and awakening (hunters only).</summary>
        public StatBlock stars;
        /// <summary>Added by Kai's stat points (Kai only).</summary>
        public StatBlock points;
        /// <summary>Added by Surge Sigils.</summary>
        public StatBlock sigils;
        /// <summary>Added by worn gear, main stats and extra stats.</summary>
        public StatBlock gear;
        public StatBlock withoutGear => start + levels + stars + points + sigils;
        public StatBlock total => withoutGear + gear;
    }

    /// <summary>Full stat numbers for the hunter screens: the breakdown, and totals with an item swapped in.</summary>
    public static class StatDetail
    {
        static StatBlock Minus(StatBlock a, StatBlock b) => new StatBlock(a.hp - b.hp, a.atk - b.atk, a.def - b.def, a.spd - b.spd, a.crit - b.crit);

        public static StatParts Breakdown(PlayerSave s, string key)
        {
            var p = new StatParts();
            var full = Progression.BaseStats(s, key);
            var b = Progression.OwnStats(s, key, Progression.LevelOf(s, key));
            p.sigils = full - b;
            if (key == "kai")
            {
                p.start = GameData.HunterStats("kai", 1);
                var lv = GameData.HunterStats("kai", s.kai.level);
                p.levels = Minus(lv, p.start);
                p.points = Minus(b, lv);
            }
            else if (key.StartsWith("echo:"))
            {
                var id = key.Substring(5);
                p.start = GameData.MonsterStats(id, 1, echo: true);
                p.levels = Minus(b, p.start);
            }
            else
            {
                var h = s.Hunter(key);
                p.start = GameData.HunterStats(key, 1, 1);
                var lv = GameData.HunterStats(key, h.level, 1);
                p.levels = Minus(lv, p.start);
                p.stars = Minus(b, lv);
            }
            p.gear = Gear.GearBonus(full, Progression.GearOf(s, key));
            return p;
        }

        /// <summary>The unit's total stats if this item were worn in its slot, replacing what's there now.</summary>
        public static StatBlock WithItem(PlayerSave s, string key, GearItem item)
        {
            var b = Progression.BaseStats(s, key);
            var worn = Progression.GearOf(s, key).Where(g => g.slot != item.slot && g.id != item.id).ToList();
            worn.Add(item);
            return b + Gear.GearBonus(b, worn);
        }

        /// <summary>The unit's total stats with the item in this slot taken off.</summary>
        public static StatBlock WithoutSlot(PlayerSave s, string key, GearSlot slot)
        {
            var b = Progression.BaseStats(s, key);
            return b + Gear.GearBonus(b, Progression.GearOf(s, key).Where(g => g.slot != slot));
        }

        /// <summary>The unit's total stats if the auto-equip picked the best gear (without changing anything).</summary>
        public static StatBlock WithBestGear(PlayerSave s, string key) =>
            WithGear(s, key, Gear.BestGear(Progression.AutoEquipPool(s, key)));

        /// <summary>A unit's stats wearing exactly these items.</summary>
        public static StatBlock WithGear(PlayerSave s, string key, List<GearItem> worn)
        {
            var b = Progression.BaseStats(s, key);
            return b + Gear.GearBonus(b, worn);
        }

        /// <summary>Power from total stats, the same formula as Progression.Power (team power).</summary>
        public static int Power(StatBlock t) => JsMath.RoundInt(JsMath.Round(t.hp) / 10 + JsMath.Round(t.atk) * 2 + JsMath.Round(t.def));

        public static readonly string[] Names = { "Health", "Attack", "Defense", "Speed", "Crit chance" };
        public static double[] Values(StatBlock b) => new[] { b.hp, b.atk, b.def, b.spd, b.crit };
        /// <summary>A stat as the player reads it: whole numbers, crit as a percent.</summary>
        public static string Format(int i, double v) => i == 4 ? (v * 100).ToString("0.#") + "%" : System.Math.Round(v).ToString("N0");
        public static string FormatDelta(int i, double d) => i == 4 ? (d * 100).ToString("+0.#;-0.#") + "%" : System.Math.Round(d).ToString("+#,0;-#,0");
    }
}
