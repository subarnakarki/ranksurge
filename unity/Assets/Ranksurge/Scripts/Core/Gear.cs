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

        /// <summary>What a piece is worth to nobody in particular, for sorting lists. To choose gear for a hunter, pass who it is for.</summary>
        public static int ItemScore(GearItem it) => JsMath.RoundInt(ItemScore(it, GearWorth.Anyone));

        /// <summary>What a piece is worth to one hunter: its percent stats count for what they add to that hunter.</summary>
        public static double ItemScore(GearItem it, GearWorth to)
        {
            double s = to.Main(ItemStats(it));
            foreach (var sub in it.subs) s += to.Roll(sub);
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
            return s;
        }

        public static int EnhanceCost(GearItem it) => EnhanceCost(it.enhance, it.itemLevel, it.rarity);
        static int EnhanceCost(int enhance, int itemLevel, int rarity) => JsMath.RoundInt(80 * (enhance + 1) * (1 + itemLevel / 8.0) * RarityMult[rarity]);

        /// <summary>Salvage pays the base value plus half of everything ever spent enhancing the item.
        /// The old formula used the last step's cost times the enhance level, which refunds ~91% of the
        /// total spend at +10 and more beyond it (2026-12-15 review).</summary>
        public static int SalvageValue(GearItem it)
        {
            int spent = 0;
            for (int i = 0; i < it.enhance; i++) spent += EnhanceCost(i, it.itemLevel, it.rarity);
            return JsMath.RoundInt(40 * Math.Pow(RarityMult[it.rarity], 2) * (1 + it.itemLevel / 6.0)) + JsMath.RoundInt(spent * 0.5);
        }

        /// <summary>Most candidates auto-equip compares in one slot, and most combinations it scores in one search.</summary>
        public const int MaxCandidatesPerSlot = 6;
        public const long MaxCombos = 200_000;
        /// <summary>
        /// The best worn set from the pool, valuing set completion as well as item scores: a 2-piece bonus and
        /// especially a 4-piece effect are worth points, so auto-equip completes sets instead of silently
        /// breaking one for a marginally better piece. Per slot it considers at most <see cref="MaxCandidatesPerSlot"/>
        /// items: what is worn, the top 3 by score, then the best piece of each set and forged or evolved pieces,
        /// highest score first. The search skips any branch that can't beat the best found and stops after
        /// <see cref="MaxCombos"/> combinations, so a stash of thousands stays fast. Each item is scored once.
        /// Ties prefer what is already worn, so auto-equip doesn't churn equal gear.
        /// </summary>
        public static List<GearItem> BestGear(IEnumerable<GearItem> items, GearWorth to = null)
        {
            to = to ?? GearWorth.Anyone;
            double maxSetBonus = to.MostFromSets;
            var list = items.ToList();
            var score = new Dictionary<GearItem, double>(list.Count);
            foreach (var it in list) if (!score.ContainsKey(it)) score[it] = (to == GearWorth.Anyone ? ItemScore(it) : ItemScore(it, to)) + (it.Equipped ? 0.5 : 0);

            var perSlot = new List<List<GearItem>>();
            foreach (var slot in Slots)
            {
                var inSlot = list.Where(i => i.slot == slot).Distinct().OrderByDescending(i => score[i]).ToList();
                var keep = new List<GearItem>();
                void Keep(GearItem it) { if (it != null && keep.Count < MaxCandidatesPerSlot && !keep.Contains(it)) keep.Add(it); }
                foreach (var it in inSlot.Where(i => i.Equipped)) Keep(it);
                foreach (var it in inSlot.Take(3)) Keep(it);
                // Sorted by score already, so the first of each set is its best piece.
                foreach (var it in inSlot.Where(i => GearSets.Get(i.set) != null).GroupBy(i => i.set).Select(g => g.First()).OrderByDescending(i => score[i])) Keep(it);
                foreach (var it in inSlot.Where(i => !string.IsNullOrEmpty(i.forged) || i.stage > 0)) Keep(it);
                if (keep.Count > 0) perSlot.Add(keep.OrderByDescending(i => score[i]).ToList());
            }

            // The most item points the slots from i onwards can still add, for pruning.
            var rest = new double[perSlot.Count + 1];
            for (int i = perSlot.Count - 1; i >= 0; i--) rest[i] = rest[i + 1] + score[perSlot[i][0]];

            // Sets are counted in place as pieces go on and off, and each set's points are looked up once: this runs up to
            // MaxCombos times, so it must not allocate.
            var sets = perSlot.SelectMany(x => x).Select(i => i.set).Where(x => GearSets.Get(x) != null).Distinct().ToList();
            var index = perSlot.Select(x => x.Select(i => sets.IndexOf(i.set)).ToArray()).ToArray();
            var points = perSlot.Select(x => x.Select(i => score[i]).ToArray()).ToArray();
            var worth = sets.Select(x => Enumerable.Range(0, Slots.Length + 1).Select(n => to.Set(x, n)).ToArray()).ToArray();
            var worn = new int[sets.Count];
            double Bonus()
            {
                double b = 0;
                for (int k = 0; k < worn.Length; k++) b += worth[k][worn[k]];
                return b;
            }

            int[] best = null;
            double bestScore = double.NegativeInfinity;
            var current = new int[perSlot.Count];
            long combos = 0;
            void Search(int i, double sum)
            {
                if (combos >= MaxCombos) return;
                if (i == perSlot.Count)
                {
                    combos++;
                    double total = sum + Bonus();
                    if (total > bestScore) { bestScore = total; best = best ?? new int[current.Length]; System.Array.Copy(current, best, best.Length); }
                    return;
                }
                for (int n = 0; n < points[i].Length; n++)
                {
                    double next = sum + points[i][n];
                    int set = index[i][n];
                    // Candidates are sorted, so once one can't win, none after it can.
                    if (next + rest[i + 1] + maxSetBonus <= bestScore) break;
                    current[i] = n;
                    if (set >= 0) worn[set]++;
                    Search(i + 1, next);
                    if (set >= 0) worn[set]--;
                    if (combos >= MaxCombos) return;
                }
            }
            Search(0, 0);
            return best == null ? new List<GearItem>() : best.Select((n, i) => perSlot[i][n]).ToList(); // already in slot order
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
