using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// What a piece is worth to one hunter, on top of what they wear now, in the points auto-equip uses: item scores
    /// plus set bonuses. What they wear is read once, so comparing a whole stash is quick.
    /// </summary>
    public sealed class GearFit
    {
        /// <summary>Gains and losses up to this many points read as "about the same".</summary>
        public const double Near = 5;

        readonly Dictionary<GearSlot, GearItem> _worn = new Dictionary<GearSlot, GearItem>();
        readonly Dictionary<string, int> _sets;

        public GearFit(PlayerSave s, string key) : this(Progression.GearOf(s, key)) { }

        public GearFit(IEnumerable<GearItem> worn)
        {
            var list = worn.ToList();
            foreach (var g in list) _worn[g.slot] = g;
            _sets = GearSets.Count(list);
        }

        public GearItem Worn(GearSlot slot) => _worn.TryGetValue(slot, out var g) ? g : null;

        static double Bonus(int pieces) =>
            (pieces >= GearSets.TwoPiece ? Gear.TwoPieceScore : 0) + (pieces >= GearSets.FourPiece ? Gear.FourPieceScore : 0);

        /// <summary>Points gained by wearing this instead of what is in its slot.</summary>
        public double Gain(GearItem it) => Gain(it, Gear.ItemScore(it));

        /// <summary>The same, with the item's score already known.</summary>
        public double Gain(GearItem it, double score)
        {
            var old = Worn(it.slot);
            if (old == it) return 0;
            double gain = score - (old != null ? Gear.ItemScore(old) : 0);
            string leaves = old != null && GearSets.Get(old.set) != null ? old.set : null, joins = GearSets.Get(it.set) != null ? it.set : null;
            if (leaves == joins) return gain;
            if (leaves != null) gain += Bonus(_sets[leaves] - 1) - Bonus(_sets[leaves]);
            if (joins != null) { _sets.TryGetValue(joins, out int n); gain += Bonus(n + 1) - Bonus(n); }
            return gain;
        }

        public static string Words(double gain) => gain > Near ? "Better" : gain < -Near ? "Weaker" : "About the same";

        /// <summary>Set changes from wearing a piece (or taking the slot's off, with null), as the player reads them. Good ones first.</summary>
        public List<(bool good, string text)> SetChanges(GearItem it, GearSlot slot)
        {
            var before = _sets;
            var after = GearSets.Count(_worn.Values.Where(g => g.slot != slot).Concat(it != null ? new[] { it } : new GearItem[0]));
            var list = new List<(bool, string)>();
            foreach (var set in GearSets.All)
            {
                before.TryGetValue(set.id, out int b); after.TryGetValue(set.id, out int a);
                if (a == b) continue;
                if (a >= GearSets.FourPiece && b < GearSets.FourPiece) list.Add((true, $"{set.name} set complete: {Lower(GearSets.EffectText(set.four))}"));
                else if (a >= GearSets.TwoPiece && b < GearSets.TwoPiece) list.Add((true, $"{set.name}, 2 pieces: {StatWords.Sub(set.two)}"));
                if (b >= GearSets.FourPiece && a < GearSets.FourPiece) list.Add((false, $"Breaks {set.name}: no longer \"{Lower(GearSets.EffectText(set.four)).TrimEnd('.')}\""));
                else if (b >= GearSets.TwoPiece && a < GearSets.TwoPiece) list.Add((false, $"Loses {set.name} {StatWords.Sub(set.two)}"));
            }
            return list.OrderByDescending(x => x.Item1).ToList();
        }

        /// <summary>The set line on the gear screen: the set closest to complete, or null when nothing is started.</summary>
        public (bool complete, string text)? SetLine()
        {
            var top = _sets.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).FirstOrDefault();
            var set = GearSets.Get(top.Key);
            if (set == null || top.Value < GearSets.TwoPiece) return null;
            string effect = Lower(GearSets.EffectText(set.four));
            if (top.Value >= GearSets.FourPiece) return (true, $"{set.name} set complete: {effect}");
            return (false, $"{set.name} {top.Value} of {GearSets.FourPiece}. {(top.Value == 3 ? "One more" : "Two more")}: {effect}");
        }

        static string Lower(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>Stats in whole words, the way the new screens write them.</summary>
    public static class StatWords
    {
        /// <summary>In the order of <see cref="StatDetail.Values"/>.</summary>
        public static readonly string[] Names = { "Health", "Attack", "Defence", "Speed", "Crit" };

        public static string Name(SubStat k) => k == SubStat.AtkPct ? "Attack" : k == SubStat.HpPct ? "Health" : k == SubStat.DefPct ? "Defence" : k == SubStat.Spd ? "Speed" : "Crit";

        public static string Value(SubStat k, double v) => k == SubStat.Crit ? $"{Math.Round(v * 100)}%" : k == SubStat.Spd ? $"{v:0}" : $"{v:0}%";

        static readonly string[] Prefixes = { "Worn ", "Tempered ", "Rift-forged ", "Sovereign " };

        /// <summary>What a piece is, without the word that only repeats its rarity or the boss it came from. Special pieces keep their whole name.</summary>
        public static string ShortName(GearItem it)
        {
            string n = it.name ?? "";
            if (!string.IsNullOrEmpty(it.relic) || !string.IsNullOrEmpty(it.forged) || !string.IsNullOrEmpty(it.duo)) return n;
            foreach (var p in Prefixes) if (n.StartsWith(p, StringComparison.Ordinal)) return n.Substring(p.Length);
            int s = n.LastIndexOf("'s ", StringComparison.Ordinal);
            return s > 0 ? n.Substring(s + 3) : n;
        }

        /// <summary>What makes this piece special, a sentence each: relic skill, duo, infusion, echo-forged.</summary>
        public static List<string> Special(PlayerSave s, GearItem it)
        {
            var list = new List<string>();
            var relic = Relics.SkillFor(it);
            if (relic != null) list.Add($"{relic.name}, every {relic.cooldown} turns: {relic.description}");
            var duo = Resonance.Get(it.duo);
            if (duo != null)
            {
                string partner = s != null ? Resonance.PartnerOf(s, it) : null;
                list.Add($"{duo.name}: {Resonance.EffectText(duo.effect)}. " + (string.IsNullOrEmpty(partner) ? $"Works when a teammate wears {duo.halves[1 - it.duoHalf]}." : $"Linked with {GameData.UnitName(partner)}."));
            }
            if (Infusion.IsInfused(it)) list.Add($"{it.infusion}: {Infusion.EffectText(it.infusion)}");
            var forged = EchoForge.Of(it.forged);
            if (forged != null)
            {
                bool live = s != null && s.EchoOf(forged.bossId) != null;
                string boss = GameData.Monsters.TryGetValue(forged.bossId, out var m) ? m.name : forged.bossId;
                list.Add($"{forged.perkName}: {EchoForge.PerkText(forged.perk)}" + (live ? "" : $" Works once you have the {boss} Echo."));
            }
            return list;
        }

        public static string Sub(SubRoll r) => $"{Name(r.stat)}\u00A0+{Value(r.stat, r.value)}"; // kept on one line

        public static string Subs(GearItem it) => it.subs.Count == 0 ? "No extra stats" : string.Join(", ", it.subs.Select(Sub));

        /// <summary>Main stats in words: "Attack 61, Health 120".</summary>
        public static string Main(GearItem it, int enhance)
        {
            var v = StatDetail.Values(Gear.ItemStats(it, enhance));
            return string.Join(", ", Enumerable.Range(0, v.Length).Where(i => v[i] != 0).Select(i => $"{Names[i]} {StatDetail.Format(i, v[i])}"));
        }

        /// <summary>Lower case, for the middle of a sentence.</summary>
        public static string Slot(GearSlot s) => s == GearSlot.Armor ? "armour" : Gear.SlotName(s).ToLowerInvariant();
    }
}
