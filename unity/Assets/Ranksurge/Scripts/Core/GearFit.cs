using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// How many points each stat is worth to one hunter. Percent stats grow with the hunter, so 1% attack is worth more at
    /// level 72 than at level 1; crit and speed multiply attack, so they grow with it too. A main stat is worth the same to
    /// everyone. Auto-equip, "Better" and "keep each hunter's best upgrade" all count in these points.
    /// </summary>
    public sealed class GearWorth
    {
        const double PerHp = 1 / 8.0, PerAtk = 3, PerDef = 2;
        /// <summary>Points for 100% crit and for doubling speed, as a share of the points in the hunter's own attack. Chosen by fights: agent-tools/gear-check.</summary>
        public const double CritShare = 0.5, SpdShare = 1.8;

        /// <summary>A middling hunter, for sorting gear that is for nobody yet.</summary>
        public static readonly GearWorth Anyone = new GearWorth();

        readonly double _hpPct = 6, _atkPct = 8, _defPct = 4, _spd = 10, _crit = 1500;

        GearWorth() { MostFromSets = Gear.FourPieceScore + 2 * Gear.TwoPieceScore; }

        /// <param name="own">The hunter's stats without gear.</param>
        public GearWorth(StatBlock own)
        {
            double atk = own.atk * PerAtk;
            _hpPct = own.hp * PerHp / 100; _atkPct = atk / 100; _defPct = own.def * PerDef / 100;
            _crit = atk * CritShare; _spd = atk * SpdShare / Math.Max(1, own.spd);
            // Seven pieces hold at most one set of four and another pair, or three pairs.
            double pair = GearSets.All.Max(x => Roll(x.two));
            MostFromSets = Gear.FourPieceScore + 3 * pair;
        }

        public static GearWorth For(PlayerSave s, string key) => new GearWorth(Progression.BaseStats(s, key));

        public double Main(StatBlock m) => m.atk * PerAtk + m.hp * PerHp + m.def * PerDef + m.crit * _crit + m.spd * _spd;

        public double Roll(SubRoll r) => r.value * (r.stat == SubStat.AtkPct ? _atkPct : r.stat == SubStat.HpPct ? _hpPct : r.stat == SubStat.DefPct ? _defPct : r.stat == SubStat.Spd ? _spd : _crit);

        /// <summary>What wearing this many pieces of a set adds beyond the pieces.</summary>
        public double Set(string id, int pieces) =>
            (pieces >= GearSets.TwoPiece ? this == Anyone ? Gear.TwoPieceScore : Roll(GearSets.Get(id).two) : 0) + (pieces >= GearSets.FourPiece ? Gear.FourPieceScore : 0);

        /// <summary>The most any seven pieces can get from sets.</summary>
        public readonly double MostFromSets;
    }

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

        readonly GearWorth _to;
        readonly Dictionary<GearSlot, double> _scores = new Dictionary<GearSlot, double>();

        public GearFit(PlayerSave s, string key) : this(Progression.GearOf(s, key), GearWorth.For(s, key)) { }

        /// <param name="to">Who it is for. Left out, a middling hunter.</param>
        public GearFit(IEnumerable<GearItem> worn, GearWorth to = null)
        {
            _to = to ?? GearWorth.Anyone;
            var list = worn.ToList();
            foreach (var g in list) { _worn[g.slot] = g; _scores[g.slot] = Gear.ItemScore(g, _to); }
            _sets = GearSets.Count(list);
        }

        public GearItem Worn(GearSlot slot) => _worn.TryGetValue(slot, out var g) ? g : null;

        /// <summary>Points gained by wearing this instead of what is in its slot.</summary>
        public double Gain(GearItem it)
        {
            var old = Worn(it.slot);
            if (old == it) return 0;
            double gain = Gear.ItemScore(it, _to) - (old != null ? _scores[it.slot] : 0);
            string leaves = old != null && GearSets.Get(old.set) != null ? old.set : null, joins = GearSets.Get(it.set) != null ? it.set : null;
            if (leaves == joins) return gain;
            if (leaves != null) gain += _to.Set(leaves, _sets[leaves] - 1) - _to.Set(leaves, _sets[leaves]);
            if (joins != null) { _sets.TryGetValue(joins, out int n); gain += _to.Set(joins, n + 1) - _to.Set(joins, n); }
            return gain;
        }

        /// <summary>
        /// The one thing that decides it, to follow "Better for Kai:" or "Weaker for Kai:": "speed matters most". What counts most is
        /// different for each hunter, so a piece with less attack can still be the better one. Null when nothing stands out.
        /// </summary>
        public string Why(GearItem it)
        {
            double gain = Gain(it);
            return Worn(it.slot) == it || Math.Abs(gain) <= Near ? null : Reason(new[] { it }, gain);
        }

        /// <summary>The same for several pieces put on together: what the whole change is good for, not one piece of it.</summary>
        public string Why(IEnumerable<GearItem> set)
        {
            var on = set.Where(g => g != null && Worn(g.slot) != g).ToList();
            double gain = Gain(on);
            return gain <= Near ? null : Reason(on, gain);
        }

        /// <summary>Points gained by putting several pieces on together.</summary>
        public double Gain(IEnumerable<GearItem> set)
        {
            var on = set.Where(g => g != null && Worn(g.slot) != g).ToList();
            // The whole new set against the whole old one: one at a time, each piece of a new set would look like it only breaks the old.
            var after = SetsWith(on);
            return on.Sum(g => Gear.ItemScore(g, _to) - (Worn(g.slot) != null ? _scores[g.slot] : 0)) + Bonus(after) - Bonus(_sets);
        }

        double Bonus(Dictionary<string, int> sets) => sets.Where(x => GearSets.Get(x.Key) != null).Sum(x => _to.Set(x.Key, x.Value));

        static double Evolved(GearItem it) => it == null ? 0 : Gear.StageScore * Math.Max(0, Math.Min(GearGrowth.MaxStage, it.stage));

        string Reason(IReadOnlyList<GearItem> on, double gain)
        {
            var points = new double[5];
            foreach (var it in on)
            {
                var now = Points(it); var was = Points(Worn(it.slot));
                for (int i = 0; i < 5; i++) points[i] += now[i] - was[i];
            }
            double sets = Bonus(SetsWith(on)) - Bonus(_sets), way = Math.Sign(gain);
            // What is left is neither stats nor sets: evolution, and powers (a relic's, a forged piece's, an infusion, a duo half).
            double evolved = on.Sum(g => Evolved(g) - Evolved(Worn(g.slot))), powers = gain - points.Sum() - sets - evolved;
            // Pairs give stats too. A stat the pieces raise but a lost pair takes back is not the reason: its number would be red.
            var total = points.ToArray();
            void Pairs(Dictionary<string, int> of, int sign)
            {
                foreach (var x in of) if (x.Value >= GearSets.TwoPiece && GearSets.Get(x.Key) is { } set) total[Index(set.two.stat)] += sign * _to.Roll(set.two);
            }
            Pairs(SetsWith(on), 1); Pairs(_sets, -1);
            int most = Enumerable.Range(0, 5).OrderByDescending(i => total[i] * way > 0).ThenByDescending(i => points[i] * way).First();
            double rest = Math.Max(evolved * way, powers * way);
            if (rest > points[most] * way && rest > sets * way)
                return evolved * way >= powers * way ? gain > 0 ? "it is further evolved" : "it is less evolved" : gain > 0 ? "it has the stronger power" : "it gives up a stronger power";
            if (sets * way > points[most] * way) return gain > 0 ? "it completes more of a set" : "it breaks up a set";
            if (total[most] * way <= 0) return null;
            string stat = StatWords.Names[most].ToLowerInvariant();
            return gain > 0 ? $"{stat} matters most" : $"it gives up too much {stat}";
        }

        /// <summary>Pieces per set with these on in place of what they swap out.</summary>
        Dictionary<string, int> SetsWith(IReadOnlyList<GearItem> on) => GearSets.Count(_worn.Values.Where(g => on.All(x => x.slot != g.slot)).Concat(on));

        static int Index(SubStat s) => s == SubStat.HpPct ? 0 : s == SubStat.AtkPct ? 1 : s == SubStat.DefPct ? 2 : s == SubStat.Spd ? 3 : 4;

        /// <summary>What a piece gives this hunter in points, by stat, in the order of <see cref="StatWords.Names"/>.</summary>
        double[] Points(GearItem it)
        {
            var p = new double[5];
            if (it == null) return p;
            var m = Gear.ItemStats(it);
            p[0] = _to.Main(new StatBlock { hp = m.hp }); p[1] = _to.Main(new StatBlock { atk = m.atk }); p[2] = _to.Main(new StatBlock { def = m.def });
            p[3] = _to.Main(new StatBlock { spd = m.spd }); p[4] = _to.Main(new StatBlock { crit = m.crit });
            foreach (var r in it.subs) p[Index(r.stat)] += _to.Roll(r);
            return p;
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

        /// <summary>The set lines on the gear screen: every set with a bonus on, the one closest to complete first.</summary>
        public List<(bool complete, string text)> SetLines()
        {
            var list = new List<(bool, string)>();
            foreach (var kv in _sets.Where(x => x.Value >= GearSets.TwoPiece).OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal))
            {
                var set = GearSets.Get(kv.Key);
                string effect = Lower(GearSets.EffectText(set.four)), two = StatWords.Sub(set.two);
                if (kv.Value >= GearSets.FourPiece) list.Add((true, $"{set.name} set complete: {effect}"));
                // Only the nearest set says what the rest of it would do: the others give their bonus now.
                else if (list.Count == 0) list.Add((false, $"{set.name} {kv.Value} of {GearSets.FourPiece}, {two}. {(kv.Value == 3 ? "One more" : "Two more")}: {effect}"));
                else list.Add((false, $"{set.name} {kv.Value} of {GearSets.FourPiece}, {two}"));
            }
            return list;
        }

        static string Lower(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>Stats in whole words, the way the new screens write them.</summary>
    public static class StatWords
    {
        /// <summary>In the order of <see cref="StatDetail.Values"/>.</summary>
        public static readonly string[] Names = { "Health", "Attack", "Defense", "Speed", "Crit" };

        public static string Name(SubStat k) => k == SubStat.AtkPct ? "Attack" : k == SubStat.HpPct ? "Health" : k == SubStat.DefPct ? "Defense" : k == SubStat.Spd ? "Speed" : "Crit";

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

        /// <summary>What wearing a piece adds: "+7 Speed", "+61 Attack, +120 Health".</summary>
        public static string Adds(GearItem it)
        {
            var v = StatDetail.Values(Gear.ItemStats(it, it.enhance));
            return string.Join(", ", Enumerable.Range(0, v.Length).Where(i => v[i] != 0).Select(i => $"+{StatDetail.Format(i, v[i])} {Names[i]}"));
        }

        /// <summary>Lower case, for the middle of a sentence.</summary>
        public static string Slot(GearSlot s) => Gear.SlotName(s).ToLowerInvariant();
    }
}
