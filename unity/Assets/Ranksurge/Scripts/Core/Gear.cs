using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>Gear slots. New slots go at the end so saved items keep theirs.</summary>
    public enum GearSlot { Weapon, Armor, Accessory, Helm, Boots, Ring, Relic }
    public enum SubStat { AtkPct, HpPct, DefPct, Spd, Crit }

    [Serializable]
    public struct SubRoll { public SubStat stat; public double value; }

    /// <summary>One piece of gear. Serializable so the save can store it with JsonUtility.</summary>
    [Serializable]
    public sealed class GearItem
    {
        public string id;
        public GearSlot slot;
        /// <summary>0 Common, 1 Rare, 2 Epic, 3 Legendary.</summary>
        public int rarity;
        public int itemLevel;
        public int enhance;
        public List<SubRoll> subs = new List<SubRoll>();
        public string name;
        /// <summary>The gear set it belongs to (see GearSets), or empty.</summary>
        public string set;
        /// <summary>Gear that grows: item XP earned while worn, and how many times it has evolved (see GearGrowth).</summary>
        public int growXp, stage;
        /// <summary>For an Echo-forged piece: the boss it was forged from (see EchoForge).</summary>
        public string forged;
        /// <summary>For a Relic: which Relic skill it carries (see Relics).</summary>
        public string relic;
        /// <summary>For a weapon: the type infused into it (see Infusion). Surge means none.</summary>
        public Affinity infusion;
        /// <summary>For a duo half: the pair it belongs to (see Resonance), and which half (0 or 1).</summary>
        public string duo;
        public int duoHalf;
        /// <summary>Unit key wearing it, or empty.</summary>
        public string equippedBy = "";
        /// <summary>Locked gear can't be salvaged, alone or in bulk.</summary>
        public bool locked;

        public bool Equipped => !string.IsNullOrEmpty(equippedBy);
    }

    /// <summary>Gear drops and stats, ported from packages/battle/src/gear.ts.</summary>
    public static class Gear
    {
        public static readonly string[] RarityNames = { "Common", "Rare", "Epic", "Legendary" };
        public static readonly string[] RarityColors = { "#B8C0CC", "#4FA3FF", "#B36BFF", "#FFB43D" };
        static readonly double[] RarityMult = { 1, 1.25, 1.55, 1.9 };
        public const int MaxEnhance = 10;
        /// <summary>Raised from 45% and 2 when the slots went from three to six, so each slot still fills at a fair pace.</summary>
        public const double DropChance = 0.6;
        public const int BossDrops = 3;

        static readonly Dictionary<GearSlot, string[]> Bases = new Dictionary<GearSlot, string[]>
        {
            [GearSlot.Weapon] = new[] { "Dagger", "Longsword", "Katana", "War Lance", "Rune Staff", "Gauntlets", "Storm Bow", "Chain Blade" },
            [GearSlot.Armor] = new[] { "Hunter Coat", "Breach Plate", "Shade Cloak", "Raid Vest" },
            [GearSlot.Accessory] = new[] { "Mana Ring", "Rift Amulet", "Echo Earring", "Guild Sigil" },
            [GearSlot.Helm] = new[] { "Hunter Hood", "Breach Helm", "Rift Visor", "Iron Mask" },
            [GearSlot.Boots] = new[] { "Trail Boots", "Rift Greaves", "Shade Steps", "Storm Treads" },
            [GearSlot.Ring] = new[] { "Signet Band", "Ember Band", "Frost Loop", "Storm Coil" },
        };
        static readonly string[] Prefix = { "Worn", "Tempered", "Rift-forged", "Sovereign" };
        /// <summary>Slots normal drops roll. Relics come only from bosses.</summary>
        static readonly GearSlot[] DropSlots = { GearSlot.Weapon, GearSlot.Armor, GearSlot.Accessory, GearSlot.Helm, GearSlot.Boots, GearSlot.Ring };
        /// <summary>Every slot a unit can wear, in the order the gear page shows them.</summary>
        public static readonly GearSlot[] Slots = { GearSlot.Weapon, GearSlot.Helm, GearSlot.Armor, GearSlot.Boots, GearSlot.Accessory, GearSlot.Ring, GearSlot.Relic };

        public static string SlotName(GearSlot s) => s == GearSlot.Armor ? "Armour" : s.ToString();
        static readonly SubStat[] SubPool = { SubStat.AtkPct, SubStat.HpPct, SubStat.DefPct, SubStat.Spd, SubStat.Crit };

        static double RollSub(Rng rng, SubStat k)
        {
            if (k == SubStat.Crit) return JsMath.Fixed(0.02 + rng.Next() * 0.03, 2);
            if (k == SubStat.Spd) return 1 + rng.Int(4);
            if (k == SubStat.DefPct) return 4 + rng.Int(7);
            return 3 + rng.Int(6);
        }

        /// <summary>Rolls one dropped item. Better rarity odds at higher levels and from bosses.</summary>
        public static GearItem RollItem(Rng rng, int itemLevel, bool boss = false, string bossName = null, int minRarity = 0, GearSlot? slot = null, int district = -1)
        {
            double x = rng.Next() * 100;
            double b = Math.Min(10, itemLevel * 0.4);
            int rarity = boss ? (x < 14 + b ? 3 : x < 60 + b ? 2 : 1) : x < 1 + b * 0.3 ? 3 : x < 9 + b ? 2 : x < 38 + b ? 1 : 0;
            rarity = Math.Max(rarity, minRarity);
            var sl = slot ?? DropSlots[rng.Int(DropSlots.Length)];
            string relicId = null, baseName;
            if (sl == GearSlot.Relic)
            {
                var r = Relics.All[rng.Int(Relics.All.Length)];
                relicId = r.id; baseName = r.name;
            }
            else
            {
                var bases = Bases[sl];
                baseName = bases[rng.Int(bases.Length)];
            }
            var pool = new List<SubStat>(SubPool);
            var subs = new List<SubRoll>();
            for (int i = 0; i < rarity; i++)
            {
                int idx = rng.Int(pool.Count);
                var k = pool[idx]; pool.RemoveAt(idx);
                subs.Add(new SubRoll { stat = k, value = RollSub(rng, k) });
            }
            string set = GearSets.Carries(sl, rarity) ? GearSets.Pick(rng, district) : null;
            string name = rarity == 3 && boss && bossName != null ? $"{bossName}'s {baseName}" : $"{Prefix[rarity]} {baseName}";
            var id = "g" + ToBase36((ulong)Math.Floor(rng.Next() * 4294967296.0));
            return new GearItem { id = id, slot = sl, rarity = rarity, itemLevel = itemLevel, enhance = 0, subs = subs, name = name, relic = relicId, set = set };
        }

        static string ToBase36(ulong v)
        {
            const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
            if (v == 0) return "0";
            var s = "";
            while (v > 0) { s = digits[(int)(v % 36)] + s; v /= 36; }
            return s;
        }

        /// <summary>Loot for a won battle: 60% per normal monster, 3 items per boss, and sometimes a Relic from a boss.</summary>
        public static List<GearItem> RollLoot(Rng rng, int itemLevel, IEnumerable<bool> enemyIsBoss, string bossName = null, int district = -1)
        {
            var outList = new List<GearItem>();
            foreach (var boss in enemyIsBoss)
            {
                int n = boss ? BossDrops : rng.Next() < DropChance ? 1 : 0;
                for (int k = 0; k < n; k++) outList.Add(RollItem(rng, itemLevel, boss, bossName, district: district));
                if (boss && rng.Next() < Relics.BossRelicChance) outList.Add(Relics.Roll(rng, itemLevel, true, bossName));
            }
            return outList;
        }

        /// <summary>Main stats at the item's enhance level.</summary>
        public static StatBlock ItemStats(GearItem it) => ItemStats(it, it.enhance);

        /// <summary>Main stats the item would have at the given enhance level.</summary>
        public static StatBlock ItemStats(GearItem it, int enhance)
        {
            double k = (1 + 0.1 * enhance) * RarityMult[it.rarity] * GearGrowth.MainMult(it);
            double L = it.itemLevel;
            if (it.slot == GearSlot.Weapon) return new StatBlock(0, JsMath.Round((8 + 2 * L) * k), 0, 0, 0);
            if (it.slot == GearSlot.Armor) return new StatBlock(JsMath.Round((60 + 20 * L) * k), 0, JsMath.Round((3 + L) * k), 0, 0);
            if (it.slot == GearSlot.Helm) return new StatBlock(JsMath.Round((45 + 15 * L) * k), 0, 0, 0, 0);
            if (it.slot == GearSlot.Boots) return new StatBlock(0, 0, 0, JsMath.Round((3 + 0.2 * L) * k), 0);
            if (it.slot == GearSlot.Ring) return new StatBlock(0, 0, 0, 0, JsMath.Fixed((0.03 + 0.0025 * L) * k, 3));
            if (it.slot == GearSlot.Relic) return new StatBlock(JsMath.Round((20 + 8 * L) * k), JsMath.Round((4 + L) * k), 0, 0, 0);
            return new StatBlock(0, 0, 0, JsMath.Round((2 + 0.15 * L) * k), JsMath.Fixed((0.025 + 0.002 * L) * k, 3));
        }

        /// <summary>Total bonus from worn gear and its 2-piece set bonuses; percent subs scale off base stats.</summary>
        public static StatBlock GearBonus(StatBlock b, IEnumerable<GearItem> items)
        {
            var o = new StatBlock();
            var list = items.ToList();
            var rolls = new List<SubRoll>();
            foreach (var it in list) { o += ItemStats(it); rolls.AddRange(it.subs); }
            rolls.AddRange(GearSets.TwoPieceBonuses(list));
            foreach (var s in rolls)
            {
                switch (s.stat)
                {
                    case SubStat.AtkPct: o.atk += b.atk * s.value / 100; break;
                    case SubStat.HpPct: o.hp += b.hp * s.value / 100; break;
                    case SubStat.DefPct: o.def += b.def * s.value / 100; break;
                    case SubStat.Spd: o.spd += s.value; break;
                    case SubStat.Crit: o.crit += s.value; break;
                }
            }
            return o;
        }

        /// <summary>Score value of a forged perk, an evolution stage, an infusion, and set bonuses, for auto-equip and compare.</summary>
        public const int ForgedScore = 300, StageScore = 150, InfusionScore = 200, DuoScore = 150, TwoPieceScore = 120, FourPieceScore = 600;

        public static int ItemScore(GearItem it)
        {
            var m = ItemStats(it);
            double s = m.atk * 3 + m.hp / 8 + m.def * 2 + m.crit * 1500 + m.spd * 10;
            foreach (var sub in it.subs)
            {
                var v = sub.value;
                s += sub.stat == SubStat.AtkPct ? v * 8 : sub.stat == SubStat.HpPct ? v * 6 : sub.stat == SubStat.DefPct ? v * 4 : sub.stat == SubStat.Spd ? v * 10 : v * 1500;
            }
            if (it.slot == GearSlot.Relic) s += 400 * Relics.Power(it);
            // A forged piece carries a perk (once its Echo is bound) and an evolved piece
            // represents stones and item XP already spent: value both so auto-equip and
            // compare don't swap them out for a marginally higher stat roll. Growth's
            // main-stat gain is already in ItemStats; this is the sunk-investment part.
            if (!string.IsNullOrEmpty(it.forged)) s += ForgedScore;
            s += StageScore * Math.Max(0, Math.Min(GearGrowth.MaxStage, it.stage));
            // An infused weapon carries an on-hit effect and a spent core.
            if (Infusion.IsInfused(it)) s += InfusionScore;
            // A duo half is worth keeping on for the partner it may link with.
            if (Resonance.Get(it.duo) != null) s += DuoScore;
            return JsMath.RoundInt(s);
        }

        public static int EnhanceCost(GearItem it) => EnhanceCost(it.enhance, it.itemLevel, it.rarity);
        static int EnhanceCost(int enhance, int itemLevel, int rarity) => JsMath.RoundInt(80 * (enhance + 1) * (1 + itemLevel / 8.0) * RarityMult[rarity]);

        public static int SalvageValue(GearItem it) =>
            JsMath.RoundInt(40 * Math.Pow(RarityMult[it.rarity], 2) * (1 + it.itemLevel / 6.0)) + JsMath.RoundInt(EnhanceCost(Math.Max(0, it.enhance - 1), it.itemLevel, it.rarity) * it.enhance * 0.5);

        /// <summary>
        /// The best worn set from the pool, valuing set completion as well as item scores: a 2-piece bonus and
        /// especially a 4-piece effect are worth points, so auto-equip completes sets instead of silently
        /// breaking one for a marginally better piece. Per slot it considers the top few items by score plus
        /// the best piece of each set and any forged or evolved piece, then picks the best combination.
        /// Ties prefer what is already worn, so auto-equip doesn't churn equal gear.
        /// </summary>
        public static List<GearItem> BestGear(IEnumerable<GearItem> items)
        {
            var list = items.ToList();
            var perSlot = new List<List<GearItem>>();
            foreach (var slot in Slots)
            {
                var inSlot = list.Where(i => i.slot == slot).ToList();
                var keep = new List<GearItem>();
                void Keep(GearItem it) { if (it != null && !keep.Contains(it)) keep.Add(it); }
                foreach (var it in inSlot.OrderByDescending(ItemScore).Take(3)) Keep(it);
                foreach (var grp in inSlot.Where(i => GearSets.Get(i.set) != null).GroupBy(i => i.set))
                    Keep(grp.OrderByDescending(ItemScore).First());
                foreach (var it in inSlot.Where(i => !string.IsNullOrEmpty(i.forged) || i.stage > 0 || i.Equipped)) Keep(it);
                perSlot.Add(keep);
            }

            double ComboScore(List<GearItem> worn)
            {
                double s = worn.Sum(i => (double)ItemScore(i)) + worn.Count(i => i.Equipped) * 0.5;
                foreach (var kv in GearSets.Count(worn))
                {
                    if (kv.Value >= GearSets.TwoPiece) s += TwoPieceScore;
                    if (kv.Value >= GearSets.FourPiece) s += FourPieceScore;
                }
                return s;
            }

            var best = new List<GearItem>();
            double bestScore = double.NegativeInfinity;
            var current = new List<GearItem>();
            void Search(int slotIndex)
            {
                if (slotIndex == perSlot.Count)
                {
                    double s = ComboScore(current);
                    if (s > bestScore) { bestScore = s; best = new List<GearItem>(current); }
                    return;
                }
                if (perSlot[slotIndex].Count == 0) { Search(slotIndex + 1); return; }
                foreach (var it in perSlot[slotIndex])
                {
                    current.Add(it);
                    Search(slotIndex + 1);
                    current.RemoveAt(current.Count - 1);
                }
            }
            Search(0);
            return Slots.Select(slot => best.FirstOrDefault(i => i.slot == slot)).Where(i => i != null).ToList();
        }

        /// <summary>The item's main stats in one short line.</summary>
        public static string MainLine(GearItem it)
        {
            var m = ItemStats(it);
            var parts = new List<string>();
            if (m.atk != 0) parts.Add($"ATK +{m.atk}");
            if (m.hp != 0) parts.Add($"HP +{m.hp}");
            if (m.def != 0) parts.Add($"DEF +{m.def}");
            if (m.spd != 0) parts.Add($"SPD +{m.spd}");
            if (m.crit != 0) parts.Add($"CRIT +{m.crit * 100:0.#}%");
            return string.Join(" · ", parts);
        }

        public static string SubLabel(SubRoll s) => s.stat switch
        {
            SubStat.AtkPct => $"ATK +{s.value}%",
            SubStat.HpPct => $"HP +{s.value}%",
            SubStat.DefPct => $"DEF +{s.value}%",
            SubStat.Spd => $"SPD +{s.value}",
            _ => $"CRIT +{Math.Round(s.value * 100)}%",
        };
    }
}
