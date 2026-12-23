using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>One number an upgrade changes, as the player reads it: "ATK 46 → 52".</summary>
    public struct StatChange
    {
        public string label, from, to;
        public StatChange(string label, string from, string to) { this.label = label; this.from = from; this.to = to; }
        public override string ToString() => $"{label} {from} → {to}";
    }

    /// <summary>
    /// What an upgrade will change, worked out before the player pays for it. Display only: the numbers come
    /// from the same formulas the rules use, so the preview always matches what the upgrade does.
    /// </summary>
    public static class UpgradePreview
    {
        static string N(double v) => Math.Round(v).ToString("N0");
        static string Pct(double fraction) => (fraction * 100).ToString("0.#") + "%";

        /// <summary>Main stats before and after one more enhance. Empty at max enhance.</summary>
        public static List<StatChange> Enhance(GearItem it)
        {
            var list = new List<StatChange>();
            if (it == null || it.enhance >= Gear.MaxEnhance) return list;
            var a = Gear.ItemStats(it, it.enhance);
            var b = Gear.ItemStats(it, it.enhance + 1);
            if (a.atk != 0 || b.atk != 0) list.Add(new StatChange("ATK", N(a.atk), N(b.atk)));
            if (a.hp != 0 || b.hp != 0) list.Add(new StatChange("HP", N(a.hp), N(b.hp)));
            if (a.def != 0 || b.def != 0) list.Add(new StatChange("DEF", N(a.def), N(b.def)));
            if (a.spd != 0 || b.spd != 0) list.Add(new StatChange("SPD", N(a.spd), N(b.spd)));
            if (a.crit != 0 || b.crit != 0) list.Add(new StatChange("CRIT", Pct(a.crit), Pct(b.crit)));
            return list;
        }

        /// <summary>
        /// The skill's numbers at its current level and the next one: its power as a share of attack, the hit that
        /// comes out of it with the unit's current attack, and any heal or shield. Empty at max level.
        /// </summary>
        public static List<StatChange> Skill(PlayerSave s, string key, SkillSlot slot)
        {
            var list = new List<StatChange>();
            int lv = Progression.SkillLevelsOf(s, key)[(int)slot];
            if (lv >= Progression.MaxSkillLevel) return list;
            var def = Progression.UnitDefOf(s, key);
            var sk = (slot == SkillSlot.Ultimate ? KaiKit.UltimateFor(def) : null) ?? Battle.SkillsFor(def).FirstOrDefault(x => x.slot == slot);
            if (sk == null) return list;
            double k0 = 1 + Battle.Rules.SkillLevelBonus * (lv - 1), k1 = 1 + Battle.Rules.SkillLevelBonus * lv;
            var t = Progression.TotalStats(s, key);
            if (sk.mult != 0)
            {
                list.Add(new StatChange("Power", Pct(sk.mult * k0) + " ATK", Pct(sk.mult * k1) + " ATK"));
                list.Add(new StatChange(sk.kind == SkillKind.All ? "Hit on each enemy" : "Hit", "≈" + N(t.atk * sk.mult * k0), "≈" + N(t.atk * sk.mult * k1)));
            }
            if (sk.value != 0)
            {
                string what = sk.kind == SkillKind.Shield ? "Shield" : "Heal";
                list.Add(new StatChange(what, Pct(sk.value * k0) + " max HP", Pct(sk.value * k1) + " max HP"));
            }
            if (sk.shieldValue != 0) list.Add(new StatChange("Shield", Pct(sk.shieldValue * k0) + " max HP", Pct(sk.shieldValue * k1) + " max HP"));
            if (Battle.IsPureBuff(sk)) list.Add(new StatChange("Attack up", Pct(Battle.Rules.AtkUp * k0), Pct(Battle.Rules.AtkUp * k1)));
            return list;
        }

        /// <summary>Total stats (gear included) at the unit's level and one level up. Empty for Kai and at the cap.</summary>
        public static List<StatChange> Train(PlayerSave s, string key)
        {
            var list = new List<StatChange>();
            if (key == "kai") return list;
            int lv = Progression.LevelOf(s, key);
            if (lv >= Progression.LevelCapOf(s, key)) return list;
            var now = Progression.TotalStats(s, key);
            var nextBase = Progression.BaseStats(s, key, lv + 1);
            var next = nextBase + Gear.GearBonus(nextBase, Progression.GearOf(s, key));
            list.Add(new StatChange("HP", N(now.hp), N(next.hp)));
            list.Add(new StatChange("ATK", N(now.atk), N(next.atk)));
            list.Add(new StatChange("DEF", N(now.def), N(next.def)));
            if (Math.Round(now.spd) != Math.Round(next.spd)) list.Add(new StatChange("SPD", N(now.spd), N(next.spd)));
            if (Math.Abs(now.crit - next.crit) > 0.0005) list.Add(new StatChange("CRIT", Pct(now.crit), Pct(next.crit)));
            return list;
        }
    }
}
