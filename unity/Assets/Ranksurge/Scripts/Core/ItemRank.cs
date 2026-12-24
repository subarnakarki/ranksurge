using System;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>How well a piece rolled. None is for pieces with no extra stats. The numbers are saved: keep the order.</summary>
    public enum ItemGrade { None, D, C, B, A, S }

    /// <summary>
    /// Item ranks (plans/2026-12-24-team-and-gear-build.md): how high a piece's extra stats landed between the worst and best
    /// they could roll. It tells two pieces of the same rarity apart. Enhancing doesn't change it.
    /// </summary>
    public static class ItemRank
    {
        public static readonly ItemGrade[] All = { ItemGrade.S, ItemGrade.A, ItemGrade.B, ItemGrade.C, ItemGrade.D };
        const double SFrom = 0.85, AFrom = 0.68, BFrom = 0.5, CFrom = 0.32;

        /// <summary>The lowest and highest a drop's extra stat can roll (see Gear.RollSub).</summary>
        public static (double min, double max) Range(SubStat k) =>
            k == SubStat.Crit ? (0.02, 0.05) : k == SubStat.Spd ? (1, 4) : k == SubStat.DefPct ? (4, 10) : (3, 8);

        /// <summary>Where one extra stat landed, 0 worst to 1 best. An evolved piece can grow past its best roll; that counts as 1.</summary>
        public static double Quality(SubRoll r)
        {
            var (min, max) = Range(r.stat);
            return Math.Max(0, Math.Min(1, (r.value - min) / (max - min)));
        }

        /// <summary>True when the stat rolled as high as a drop can.</summary>
        public static bool IsBest(SubRoll r) => Quality(r) > 1 - 1e-6;

        public static double Quality(GearItem it) => it.subs == null || it.subs.Count == 0 ? 0 : it.subs.Average(Quality);

        public static ItemGrade Of(GearItem it)
        {
            if (it.subs == null || it.subs.Count == 0) return ItemGrade.None;
            double q = Quality(it) + 1e-9;
            return q >= SFrom ? ItemGrade.S : q >= AFrom ? ItemGrade.A : q >= BFrom ? ItemGrade.B : q >= CFrom ? ItemGrade.C : ItemGrade.D;
        }

        /// <summary>The rank selling goes by: a piece with no extra stats counts with the lowest.</summary>
        public static ItemGrade ForSelling(GearItem it) { var g = Of(it); return g == ItemGrade.None ? ItemGrade.D : g; }

        public static string Words(ItemGrade g) => g == ItemGrade.S ? "Nearly perfect" : g == ItemGrade.A ? "Rolled well"
            : g == ItemGrade.B ? "Rolled fairly well" : g == ItemGrade.C ? "Rolled low" : g == ItemGrade.D ? "Rolled very low" : "No extra stats";
    }
}
