using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What a sale should take. Starts at rank C and below, keeping each hunter's best upgrade.</summary>
    public sealed class SellRule
    {
        /// <summary>One bit per rarity it may take: 1 Common, 2 Rare, 4 Epic, 8 Legendary.</summary>
        public int rarities = 15;
        /// <summary>Takes this rank and everything below it.</summary>
        public ItemGrade upTo = ItemGrade.C;
        /// <summary>Leaves the best spare piece for each hunter's slot, when it beats what they wear.</summary>
        public bool keepUpgrades = true;
        /// <summary>One bit per extra stat (SubStat order): a piece whose roll of it is the best possible stays.</summary>
        public int keepStats;
        /// <summary>Only this slot, or every slot.</summary>
        public GearSlot? slot;
    }

    /// <summary>One sale, held so it can be undone.</summary>
    public sealed class Sale
    {
        public readonly List<(int at, GearItem item)> items = new List<(int, GearItem)>();
        public int gold;
    }

    /// <summary>Selling spare gear by rank and stats. Worn, kept safe and special pieces are never taken.</summary>
    public static class Selling
    {
        /// <summary>Gear a sale may look at: in the stash, not kept safe, not special (see Progression.IsSpecial).</summary>
        public static bool Spare(GearItem g) => !g.Equipped && !g.locked && !Progression.IsSpecial(g);

        public static bool KeepsRoll(int keepStats, GearItem g) => keepStats != 0 && g.subs.Any(r => (keepStats & (1 << (int)r.stat)) != 0 && ItemRank.IsBest(r));

        /// <summary>
        /// The best free piece for each hunter's slot, where it beats what they wear, and who it is for. With
        /// <paramref name="plainOnly"/> it chooses only among pieces a sale could take.
        /// </summary>
        public static Dictionary<GearItem, List<string>> BestUpgrades(PlayerSave s, bool plainOnly = false)
        {
            var free = s.inventory.Where(g => plainOnly ? !g.Equipped && !Progression.IsSpecial(g) : !g.Equipped)
                .Select(g => (item: g, score: (double)Gear.ItemScore(g))).ToLookup(x => x.item.slot);
            var worn = s.inventory.Where(g => g.Equipped).ToLookup(g => g.equippedBy);
            var best = new Dictionary<GearItem, List<string>>();
            foreach (var key in Progression.RosterKeys(s))
            {
                var fit = new GearFit(worn[key]);
                foreach (var slot in free)
                {
                    GearItem top = null; double most = GearFit.Near;
                    foreach (var (item, score) in slot) { double gain = fit.Gain(item, score); if (gain > most) { most = gain; top = item; } }
                    if (top == null) continue;
                    if (!best.TryGetValue(top, out var who)) best[top] = who = new List<string>();
                    who.Add(key);
                }
            }
            return best;
        }

        /// <summary>Whether the rule takes this spare piece, leaving aside best upgrades.</summary>
        static bool Matches(SellRule r, GearItem g) =>
            (r.rarities & (1 << g.rarity)) != 0 && ItemRank.ForSelling(g) <= r.upTo && (r.slot == null || g.slot == r.slot) && !KeepsRoll(r.keepStats, g);

        /// <summary>What the rule would sell now, best rolls first.</summary>
        public static List<GearItem> List(PlayerSave s, SellRule rule, Dictionary<GearItem, List<string>> upgrades = null)
        {
            if (rule.keepUpgrades && upgrades == null) upgrades = BestUpgrades(s, true);
            return s.inventory.Where(g => Spare(g) && Matches(rule, g) && !(rule.keepUpgrades && upgrades.ContainsKey(g)))
                .OrderByDescending(ItemRank.ForSelling).ThenByDescending(ItemRank.Quality).ThenByDescending(Gear.ItemScore).ToList();
        }

        /// <summary>Sells these pieces. Any that is worn or kept safe stops the whole sale.</summary>
        public static Sale Sell(PlayerSave s, IEnumerable<GearItem> items)
        {
            var going = new HashSet<GearItem>(items);
            foreach (var g in going)
            {
                if (g.Equipped) throw new RulesException("Take it off first");
                if (g.locked) throw new RulesException("It is kept safe. Turn that off first");
            }
            var sale = new Sale();
            for (int i = 0; i < s.inventory.Count; i++)
                if (going.Contains(s.inventory[i])) { sale.items.Add((i, s.inventory[i])); sale.gold += Gear.SalvageValue(s.inventory[i]); }
            s.inventory.RemoveAll(going.Contains);
            s.gold += sale.gold;
            return sale;
        }

        /// <summary>Takes a sale back: every piece returns to its place and the gold goes.</summary>
        public static void Undo(PlayerSave s, Sale sale)
        {
            if (s.gold < sale.gold) throw new RulesException("You have spent some of that gold");
            if (sale.items.Any(x => s.inventory.Any(g => g.id == x.item.id))) throw new RulesException("That is already back");
            s.gold -= sale.gold;
            foreach (var (at, item) in sale.items) s.inventory.Insert(Math.Min(at, s.inventory.Count), item);
        }

        // ---------- new drops ----------

        /// <summary>The rule new drops follow now, or null when it is off.</summary>
        public static SellRule DropRule(PlayerSave s)
        {
            var a = s.autoSalvage;
            if (a == null || !a.Any) return null;
            var slots = Gear.Slots.Where(a.SlotOn).ToList();
            return new SellRule { rarities = a.rarities, upTo = a.UpTo, keepStats = a.keepStats, keepUpgrades = !a.salvageUpgrades, slot = slots.Count == 1 ? slots[0] : (GearSlot?)null };
        }

        /// <summary>Makes new drops follow this rule, or stops selling them with null.</summary>
        public static void SetDropRule(PlayerSave s, SellRule rule)
        {
            var a = s.autoSalvage = new AutoSalvage();
            // No rank at all means sell nothing; saved as 0 it would read as any rank.
            if (rule == null || rule.upTo == ItemGrade.None) return;
            a.rarities = rule.rarities; a.upToRank = (int)rule.upTo; a.keepStats = rule.keepStats; a.salvageUpgrades = !rule.keepUpgrades;
            if (rule.slot != null) foreach (var sl in Gear.Slots) a.SetSlot(sl, sl == rule.slot);
        }

        public static bool Same(SellRule a, SellRule b) => a != null && b != null && a.rarities == b.rarities && a.upTo == b.upTo
            && a.keepStats == b.keepStats && a.keepUpgrades == b.keepUpgrades && a.slot == b.slot;

        /// <summary>The rule in words: "Rare and Epic, rank C and below".</summary>
        public static string Describe(SellRule r)
        {
            var on = Enumerable.Range(0, 4).Where(i => (r.rarities & (1 << i)) != 0).Select(i => Gear.RarityNames[i]).ToList();
            string which = on.Count == 4 ? "Any rarity" : on.Count == 0 ? "Nothing" : on.Count == 1 ? on[0] : string.Join(", ", on.Take(on.Count - 1)) + " and " + on.Last();
            string rank = r.upTo == ItemGrade.S ? "any rank" : r.upTo == ItemGrade.D ? "rank D" : $"rank {r.upTo} and below";
            return $"{which}, {rank}" + (r.slot != null ? $", {StatWords.Slot(r.slot.Value)} only" : "");
        }
    }

    /// <summary>Who wore what, to undo a change that moved gear.</summary>
    public sealed class WornGear
    {
        readonly Dictionary<string, string> _by;
        public WornGear(PlayerSave s) { _by = s.inventory.Where(g => g.Equipped).GroupBy(g => g.id).ToDictionary(g => g.Key, g => g.First().equippedBy); }

        /// <summary>Puts every piece back on who wore it. Pieces got since then come off.</summary>
        public void Restore(PlayerSave s)
        {
            foreach (var g in s.inventory) g.equippedBy = _by.TryGetValue(g.id, out var key) && Progression.Owns(s, key) ? key : "";
        }
    }
}
