using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>One titled block of plain lines on the item details screen.</summary>
    public sealed class ItemSection
    {
        public string title;
        public List<string> lines = new List<string>();
        public ItemSection(string title) { this.title = title; }
    }

    /// <summary>
    /// Everything worth knowing about one gear item, as plain sections the details screen draws:
    /// main stats, substats, set bonus, special traits (relic, duo, infusion, echo-forged, growth),
    /// upgrades and where the item is. Kept out of Unity so it can be tested.
    /// </summary>
    public static class ItemSheet
    {
        /// <summary>Name line under the title: slot, rarity, item level, enhance and evolve stage.</summary>
        public static string Subtitle(GearItem it)
        {
            var parts = new List<string> { Gear.SlotName(it.slot), Gear.RarityNames[Math.Max(0, Math.Min(3, it.rarity))], $"iLv {it.itemLevel}" };
            if (it.enhance > 0) parts.Add($"+{it.enhance}");
            if (it.stage > 0 && it.stage < GearGrowth.StageNames.Length) parts.Add(GearGrowth.StageNames[it.stage]);
            return string.Join(" · ", parts);
        }

        public static List<ItemSection> Build(PlayerSave s, GearItem it)
        {
            var list = new List<ItemSection>();
            if (it == null) return list;

            var main = new ItemSection("Main stats");
            var m = Gear.ItemStats(it);
            if (m.atk != 0) main.lines.Add($"ATK +{m.atk:0}");
            if (m.hp != 0) main.lines.Add($"HP +{m.hp:0}");
            if (m.def != 0) main.lines.Add($"DEF +{m.def:0}");
            if (m.spd != 0) main.lines.Add($"SPD +{m.spd:0}");
            if (m.crit != 0) main.lines.Add($"CRIT +{m.crit * 100:0.#}%");
            if (main.lines.Count == 0) main.lines.Add("No main stats");
            list.Add(main);

            var subs = new ItemSection("Substats");
            foreach (var sub in it.subs) subs.lines.Add(Gear.SubLabel(sub));
            if (subs.lines.Count == 0) subs.lines.Add("None");
            list.Add(subs);

            var set = GearSets.Get(it.set);
            if (set != null)
            {
                var sec = new ItemSection("Set: " + set.name);
                if (it.Equipped && s != null)
                {
                    int worn = s.inventory.Count(g => g.equippedBy == it.equippedBy && g.set == set.id);
                    sec.lines.Add($"{worn} of {GearSets.FourPiece} worn by {GameData.UnitName(it.equippedBy)}");
                }
                sec.lines.Add($"{GearSets.TwoPiece} pieces: {Gear.SubLabel(set.two)}");
                sec.lines.Add($"{GearSets.FourPiece} pieces: {GearSets.EffectText(set.four)}");
                list.Add(sec);
            }

            var special = Special(s, it);
            if (special.lines.Count > 0) list.Add(special);

            var up = new ItemSection("Upgrade");
            up.lines.Add($"Enhance +{it.enhance} of {Gear.MaxEnhance}");
            up.lines.Add(it.enhance >= Gear.MaxEnhance ? "Fully enhanced" : $"Next enhance costs {Gear.EnhanceCost(it):N0} gold");
            up.lines.Add($"Salvages for {Gear.SalvageValue(it):N0} gold");
            list.Add(up);

            var where = new ItemSection("Where it is");
            where.lines.Add(it.Equipped ? $"Worn by {GameData.UnitName(it.equippedBy)}" : "In your stash");
            if (it.locked) where.lines.Add("Locked, so it won't be salvaged");
            list.Add(where);
            return list;
        }

        static ItemSection Special(PlayerSave s, GearItem it)
        {
            var sec = new ItemSection("Special");
            var relic = Relics.SkillFor(it);
            if (relic != null)
            {
                sec.lines.Add($"Relic skill: {relic.name} (cooldown {relic.cooldown} turns)");
                if (!string.IsNullOrEmpty(relic.description)) sec.lines.Add(relic.description);
            }
            var duo = Resonance.Get(it.duo);
            if (duo != null)
            {
                sec.lines.Add($"Duo half {it.duoHalf + 1} of 2: {duo.name}");
                sec.lines.Add("With both halves on two teammates, " + Resonance.EffectText(duo.effect) + ".");
                var partner = s != null ? Resonance.PartnerOf(s, it) : null;
                if (!string.IsNullOrEmpty(partner)) sec.lines.Add($"Paired with {GameData.UnitName(partner)}");
            }
            if (Infusion.IsInfused(it))
                sec.lines.Add($"Infused with {it.infusion}: {Infusion.EffectText(it.infusion)}");
            var forged = EchoForge.Of(it.forged);
            if (forged != null)
            {
                string boss = GameData.Monsters.TryGetValue(forged.bossId, out var md) ? md.name : forged.bossId;
                sec.lines.Add($"Echo-forged ({forged.perkName}): {EchoForge.PerkText(forged.perk)}");
                sec.lines.Add($"Works while the {boss} Echo is bound");
            }
            if (GearGrowth.Grows(it))
            {
                if (it.stage >= GearGrowth.MaxStage) sec.lines.Add("Grows with battles: fully evolved");
                else sec.lines.Add($"Grows with battles: {it.growXp} of {GearGrowth.Thresholds[it.stage]} item XP to evolve");
            }
            return sec;
        }
    }
}
