using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>A Relic's active skill, used from the battle skill bar like a fourth skill.</summary>
    public sealed class RelicDef
    {
        public string id;
        /// <summary>The item's base name, which ends every Relic's name.</summary>
        public string name;
        public SkillDef skill;
    }

    /// <summary>
    /// Relics: the seventh gear slot. Each Relic carries an active skill with its own cooldown. They drop only from
    /// bosses (and later the Gate Tower). Rarity and enhance make the skill stronger.
    /// </summary>
    public static class Relics
    {
        /// <summary>Chance that a boss also drops a Relic.</summary>
        public const double BossRelicChance = 0.3;

        public static readonly RelicDef[] All =
        {
            new RelicDef { id = "lantern", name = "Rift Lantern", skill = new SkillDef
            {
                slot = SkillSlot.Relic, name = "Lantern Light", kind = SkillKind.Heal, value = 0.14, cooldown = 4, fx = "heal",
                description = "Heals every ally for 14% of their health.",
            } },
            new RelicDef { id = "idol", name = "Storm Idol", skill = new SkillDef
            {
                slot = SkillSlot.Relic, name = "Idol Storm", kind = SkillKind.All, mult = 0.7, cooldown = 4, fx = "thunder-rain",
                description = "Lightning hits every enemy.",
            } },
            new RelicDef { id = "seal", name = "Warden Seal", skill = new SkillDef
            {
                slot = SkillSlot.Relic, name = "Warden's Ward", kind = SkillKind.Shield, value = 0.18, cooldown = 5, fx = "shield",
                description = "Shields every ally for 18% of their health.",
            } },
            new RelicDef { id = "mark", name = "Hunter's Mark", skill = new SkillDef
            {
                slot = SkillSlot.Relic, name = "Marked Shot", kind = SkillKind.Single, mult = 2.0, push = 25, cooldown = 4, fx = "arrow", ranged = true,
                description = "A heavy shot that also pushes the target's turn back.",
            } },
        };

        public static RelicDef Get(string id) => All.FirstOrDefault(r => r.id == id);

        /// <summary>The skill an equipped Relic gives, scaled by its rarity and enhance level.</summary>
        public static SkillDef SkillFor(GearItem it)
        {
            if (it == null || it.slot != GearSlot.Relic) return null;
            var r = Get(it.relic);
            if (r == null) return null;
            var s = r.skill.Clone();
            double k = Power(it);
            s.mult = s.mult != 0 ? s.mult * k : 0;
            s.value = s.value != 0 ? s.value * k : 0;
            // The description names the base percentage; show the scaled one this item really gives.
            if (r.skill.value != 0 && !string.IsNullOrEmpty(s.description))
                s.description = s.description.Replace(Pct(r.skill.value, "0"), Pct(s.value, "0.#"));
            return s;
        }

        static string Pct(double v, string fmt) => (v * 100).ToString(fmt, CultureInfo.InvariantCulture) + "%";

        /// <summary>How much stronger the Relic's skill is than its base: +8% per rarity step and +3% per enhance.</summary>
        public static double Power(GearItem it) => 1 + 0.08 * it.rarity + 0.03 * it.enhance;

        public static GearItem Roll(Rng rng, int itemLevel, bool boss, string bossName)
        {
            var it = Gear.RollItem(rng, itemLevel, boss, bossName, slot: GearSlot.Relic);
            return it;
        }
    }
}
