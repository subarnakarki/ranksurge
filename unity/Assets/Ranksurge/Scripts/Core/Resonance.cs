using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    public enum DuoEffect { None, CritSurge, BloodOath, GuardLink, RallyCall }

    public sealed class Duo
    {
        public string id, name;
        /// <summary>The two halves: half 0 is an Accessory, half 1 a Ring.</summary>
        public string[] halves;
        public DuoEffect effect;
    }

    /// <summary>
    /// Duo resonance. Some items come in matched pairs: half 0 is an Accessory and half 1 a Ring. When two different
    /// hunters on the same team each wear one half, both get the pair's shared bonus for the battle. One hunter wearing
    /// both halves gets nothing, so the pair rewards building a team that works together.
    /// </summary>
    public static class Resonance
    {
        public static readonly GearSlot[] HalfSlots = { GearSlot.Accessory, GearSlot.Ring };

        public static readonly Duo[] All =
        {
            new Duo { id = "lanterns", name = "Twin Lanterns", halves = new[] { "Dusk Lantern Charm", "Dawn Lantern Band" }, effect = DuoEffect.CritSurge },
            new Duo { id = "oath", name = "Blood Oath", halves = new[] { "Oathkeeper Locket", "Oathbreaker Ring" }, effect = DuoEffect.BloodOath },
            new Duo { id = "aegis", name = "Mirror Aegis", halves = new[] { "Mirror Pendant", "Aegis Signet" }, effect = DuoEffect.GuardLink },
            new Duo { id = "horns", name = "Warhorns", halves = new[] { "Hunter's Horn", "Answering Ring" }, effect = DuoEffect.RallyCall },
        };

        /// <summary>Turn meter both partners gain when either crits (once per action).</summary>
        public const double CritSurgeMeter = 10;
        /// <summary>Share of max health both partners heal when either lands a killing blow.</summary>
        public const double BloodOathHeal = 0.1;
        /// <summary>Damage each partner takes while the other is still standing.</summary>
        public const double GuardLinkTaken = 0.9;
        /// <summary>Turn meter the partner gains when either uses an ultimate.</summary>
        public const double RallyCallMeter = 25;
        /// <summary>Chance a boss win drops a duo half.</summary>
        public const double DropChance = 0.25;

        public static Duo Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(d => d.id == id);

        public static string EffectText(DuoEffect e) => e switch
        {
            DuoEffect.CritSurge => $"when either partner crits, both gain {CritSurgeMeter:0}% turn meter",
            DuoEffect.BloodOath => $"when either partner lands a kill, both heal {BloodOathHeal * 100:0}%",
            DuoEffect.GuardLink => $"both take {(1 - GuardLinkTaken) * 100:0}% less damage while the other stands",
            DuoEffect.RallyCall => $"when either partner uses an ultimate, the other gains {RallyCallMeter:0}% turn meter",
            _ => "",
        };

        /// <summary>The duo halves a unit wears, as "id:half" tags for its battle definition.</summary>
        public static List<string> Tags(IEnumerable<GearItem> worn) =>
            worn.Where(g => Get(g.duo) != null).Select(g => g.duo + ":" + g.duoHalf).Distinct().ToList();

        /// <summary>
        /// Pairs units on one team by the halves they wear. Takes each unit's tags and returns, per duo, the two unit
        /// indexes it links (always two different units).
        /// </summary>
        public static List<(Duo duo, int a, int b)> Pair(IList<List<string>> tags)
        {
            var links = new List<(Duo, int, int)>();
            foreach (var d in All)
            {
                bool Wears(int i, int half) => tags[i] != null && tags[i].Contains(d.id + ":" + half);
                var pair = (from x in Enumerable.Range(0, tags.Count)
                            from y in Enumerable.Range(0, tags.Count)
                            where x != y && Wears(x, 0) && Wears(y, 1)
                            select (x, y)).Take(1).ToList();
                if (pair.Count > 0) links.Add((d, pair[0].x, pair[0].y));
            }
            return links;
        }

        /// <summary>Which teammate (team slot key) a worn half resonates with, or null.</summary>
        public static string PartnerOf(PlayerSave s, GearItem it)
        {
            var d = Get(it?.duo);
            if (d == null || !it.Equipped || !s.team.Contains(it.equippedBy)) return null;
            return s.inventory.Where(g => g.duo == d.id && g.duoHalf != it.duoHalf && g.Equipped && g.equippedBy != it.equippedBy && s.team.Contains(g.equippedBy))
                .Select(g => g.equippedBy).FirstOrDefault();
        }

        /// <summary>Rolls one duo half, favouring the half of a pair the player owns only one side of.</summary>
        public static GearItem Roll(Rng rng, PlayerSave s, int itemLevel, int district)
        {
            var d = All[rng.Int(All.Length)];
            int half = rng.Int(2);
            var lonely = All.Select(x => (x, has0: s.inventory.Any(g => g.duo == x.id && g.duoHalf == 0), has1: s.inventory.Any(g => g.duo == x.id && g.duoHalf == 1)))
                .Where(x => x.has0 != x.has1).ToList();
            if (lonely.Count > 0)
            {
                var l = lonely[rng.Int(lonely.Count)];
                d = l.x; half = l.has0 ? 1 : 0;
            }
            var it = Gear.RollItem(rng, itemLevel, boss: true, minRarity: 2, slot: HalfSlots[half], district: district);
            it.name = d.halves[half];
            it.duo = d.id;
            it.duoHalf = half;
            return it;
        }
    }
}
