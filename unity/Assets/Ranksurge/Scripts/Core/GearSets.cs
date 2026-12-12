using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What a full (4-piece) set changes about how its wearer's skills work.</summary>
    public enum SetEffect
    {
        None,
        /// <summary>Heals also clear one harmful status from each ally healed.</summary>
        Cleanse,
        /// <summary>Single-target basic and skill hits chain to a second enemy for half damage. Ultimates and Relic shots don't chain.</summary>
        Chain,
        /// <summary>Shields the wearer casts send 30% of the damage they absorb back at the attacker.</summary>
        Reflect,
        /// <summary>Critical hits set the target burning for 2 turns.</summary>
        Ignite,
        /// <summary>Hits heal the wearer for 15% of the damage dealt.</summary>
        Leech,
        /// <summary>After an ultimate, the wearer gains 30% turn meter.</summary>
        Momentum,
        /// <summary>Hits deal 40% more to enemies below 35% health.</summary>
        Execute,
    }

    public sealed class GearSet
    {
        public string id, name;
        public int district;
        /// <summary>The 2-piece bonus, as a substat roll (percent stats in percent, crit as a fraction).</summary>
        public SubRoll two;
        public SetEffect four;
    }

    /// <summary>
    /// Gear sets. Every Rare or better item (Relics aside) belongs to one. Two pieces add a stat; four pieces change
    /// how the wearer's skills work. Each district drops its own two sets.
    /// </summary>
    public static class GearSets
    {
        public const int TwoPiece = 2, FourPiece = 4;
        public const double ChainShare = 0.5, ReflectShare = 0.3, LeechShare = 0.15, MomentumMeter = 30, ExecuteBelow = 0.35, ExecuteMult = 1.4;
        public const int IgniteTurns = 2;

        static SubRoll S(SubStat k, double v) => new SubRoll { stat = k, value = v };

        public static readonly GearSet[] All =
        {
            new GearSet { id = "brawler", name = "Market Brawler", district = 0, two = S(SubStat.AtkPct, 15), four = SetEffect.Execute },
            new GearSet { id = "lantern", name = "Lantern Keeper", district = 0, two = S(SubStat.HpPct, 15), four = SetEffect.Cleanse },
            new GearSet { id = "tide", name = "Tidebreaker", district = 1, two = S(SubStat.DefPct, 20), four = SetEffect.Reflect },
            new GearSet { id = "flare", name = "Harbor Flare", district = 1, two = S(SubStat.Crit, 0.08), four = SetEffect.Ignite },
            new GearSet { id = "rail", name = "Rail Runner", district = 2, two = S(SubStat.Spd, 8), four = SetEffect.Momentum },
            new GearSet { id = "tunnel", name = "Tunnel Leech", district = 2, two = S(SubStat.HpPct, 15), four = SetEffect.Leech },
            new GearSet { id = "storm", name = "Stormglass", district = 3, two = S(SubStat.Crit, 0.08), four = SetEffect.Chain },
            new GearSet { id = "warden", name = "Sky Warden", district = 3, two = S(SubStat.DefPct, 20), four = SetEffect.Reflect },
            new GearSet { id = "oath", name = "Red Oath", district = 4, two = S(SubStat.AtkPct, 15), four = SetEffect.Ignite },
            new GearSet { id = "blood", name = "Bloodwake", district = 4, two = S(SubStat.AtkPct, 15), four = SetEffect.Leech },
            new GearSet { id = "rift", name = "Riftwalker", district = 5, two = S(SubStat.Spd, 8), four = SetEffect.Chain },
            new GearSet { id = "mender", name = "Core Mender", district = 5, two = S(SubStat.HpPct, 15), four = SetEffect.Cleanse },
            new GearSet { id = "eclipse", name = "Eclipse", district = 6, two = S(SubStat.Crit, 0.08), four = SetEffect.Execute },
            new GearSet { id = "sunless", name = "Sunless Tide", district = 6, two = S(SubStat.Spd, 8), four = SetEffect.Momentum },
        };

        public static GearSet Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(x => x.id == id);

        /// <summary>Whether an item of this slot and rarity carries a set.</summary>
        public static bool Carries(GearSlot slot, int rarity) => rarity >= 1 && slot != GearSlot.Relic;

        /// <summary>A set for a new drop: one of the district's two, or any set when the item didn't come from a district.</summary>
        public static string Pick(Rng rng, int district)
        {
            var pool = district >= 0 ? All.Where(x => x.district == district).ToArray() : Array.Empty<GearSet>();
            if (pool.Length == 0) pool = All;
            return pool[rng.Int(pool.Length)].id;
        }

        /// <summary>A set for an item made before sets existed, fixed by its id so it never changes.</summary>
        public static string ForOldItem(GearItem it)
        {
            int h = 17;
            foreach (char c in it.id ?? "") h = unchecked(h * 31 + c);
            return All[(h & 0x7fffffff) % All.Length].id;
        }

        /// <summary>How many pieces of each set the items include.</summary>
        public static Dictionary<string, int> Count(IEnumerable<GearItem> items)
        {
            var d = new Dictionary<string, int>();
            foreach (var it in items)
                if (Get(it.set) != null) d[it.set] = d.TryGetValue(it.set, out var n) ? n + 1 : 1;
            return d;
        }

        /// <summary>The 2-piece stat bonuses the worn items unlock, as substat rolls.</summary>
        public static IEnumerable<SubRoll> TwoPieceBonuses(IEnumerable<GearItem> items) =>
            Count(items).Where(kv => kv.Value >= TwoPiece).Select(kv => Get(kv.Key).two);

        /// <summary>The 4-piece effects the worn items unlock.</summary>
        public static List<SetEffect> Effects(IEnumerable<GearItem> items) =>
            Count(items).Where(kv => kv.Value >= FourPiece).Select(kv => Get(kv.Key).four).Distinct().ToList();

        public static string EffectText(SetEffect e) => e switch
        {
            SetEffect.Cleanse => "Heals also clear one harmful status from each ally.",
            SetEffect.Chain => "Single-target basic and skill hits chain to a second enemy for half damage.",
            SetEffect.Reflect => "Your shields send 30% of the damage they absorb back at the attacker.",
            SetEffect.Ignite => "Critical hits set the target burning for 2 turns.",
            SetEffect.Leech => "Hits heal you for 15% of the damage dealt.",
            SetEffect.Momentum => "After an ultimate, gain 30% turn meter.",
            SetEffect.Execute => "Hits deal 40% more to enemies below 35% health.",
            _ => "",
        };
    }
}
