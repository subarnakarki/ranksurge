using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// Kai's inherited moves (plans/2026-12-19-kai-boss-inherited-ranks.md, built by plans/2026-12-21-story-fixes.md pick 4).
    /// Each Season 1 boss Kai beats on Normal teaches him something, so by the end of the story he has more abilities
    /// than any hunter: four extra skills, two passives, and Tether Storm grown into Hollow Sunfall.
    /// Every other hunter keeps exactly basic, skill and ultimate.
    /// </summary>
    public static class KaiKit
    {
        public const string Hunger = "warlords-hunger", Riftwalk = "riftwalk", Sunfall = "hollow-sunfall";

        /// <summary>Warlord's Hunger: Kai's hits deal this much more to an enemy under HungerBelow of its health.</summary>
        public const double HungerBelow = 0.3, HungerMult = 1.3;
        /// <summary>Riftwalk: Kai's hits ignore this share of the target's defense, and his own targeting ignores guards.</summary>
        public const double RiftwalkPierce = 0.25;

        static SkillDef Move(SkillSlot slot, string name, SkillKind kind, string fx, double mult = 0, double value = 0, int cd = 0,
            string desc = "", int hits = 0, double selfMeter = 0, params StatusApply[] st)
            => new SkillDef { slot = slot, name = name, kind = kind, fx = fx, mult = mult, value = value, cooldown = cd, description = desc,
                hits = hits, selfMeter = selfMeter, statuses = st ?? new StatusApply[0] };

        /// <summary>One thing a boss teaches Kai: a skill, or a passive (skill null).</summary>
        public sealed class Inheritance
        {
            public int district;
            public string boss, passive, passiveName, passiveDesc;
            public SkillDef skill;
            public string Name => skill != null ? skill.name : passiveName;
            public string Description => skill != null ? skill.description : passiveDesc;
        }

        public static readonly Inheritance[] All =
        {
            new Inheritance { district = 0, boss = "Goblin Warlord", skill = Move(SkillSlot.Inherit1, "Warlord's Sweep", SkillKind.All, "crimson-arc", mult: 1.05, cd: 3,
                desc: "A cleaver arc of goblin iron across every enemy that shreds their defense for 2 turns.", st: new StatusApply(StatusId.DefDown, 2)) },
            new Inheritance { district = 1, boss = "Moonfang Alpha", skill = Move(SkillSlot.Inherit2, "Moonfang Rush", SkillKind.Single, "slash", mult: 0.85, cd: 3, hits: 3, selfMeter: 25,
                desc: "A lunar dash that rakes one enemy three times and fills Kai's turn meter by 25%.") },
            new Inheritance { district = 2, boss = "Hive Knight", skill = Move(SkillSlot.Inherit3, "Hiveguard Swarm", SkillKind.Shield, "titan-wall", mult: 0.6, value: 0.16, cd: 4,
                desc: "Chitin plates lift off as a shield on every ally, then burst into every enemy and poison them.", st: new StatusApply(StatusId.Poison, 2)) },
            new Inheritance { district = 3, boss = "Iron Colossus", skill = Move(SkillSlot.Inherit4, "Colossus Slam", SkillKind.Single, "meteor-fist", mult: 3.0, cd: 4,
                desc: "The riveted steel gauntlet comes down on one enemy and stuns it (bosses: 50% chance).", st: new StatusApply(StatusId.Stun, 1) { bossChance = 0.5 }) },
            new Inheritance { district = 4, boss = "Crimson Warlord", passive = Hunger, passiveName = "Warlord's Hunger",
                passiveDesc = "Passive. Kai deals 30% more damage to enemies under 30% health." },
            new Inheritance { district = 5, boss = "Rift Sovereign", passive = Riftwalk, passiveName = "Riftwalk",
                passiveDesc = "Passive. Kai's chain strikes through rifts: his hits ignore 25% of defense and guards can't draw his aim." },
            new Inheritance { district = 6, boss = "Eclipse Wyrm", passive = Sunfall, passiveName = "Hollow Sunfall",
                passiveDesc = "Tether Storm becomes Hollow Sunfall: every enemy bound in gold chain under the black sun." },
        };

        /// <summary>Kai's ultimate for this definition: Hollow Sunfall once he has it, else null (keep Tether Storm).</summary>
        public static SkillDef UltimateFor(UnitDef def) => def?.passives != null && def.passives.Contains(Sunfall) ? HollowSunfall : null;

        /// <summary>Hollow Sunfall: Tether Storm ascended by the Eclipse Wyrm's Echo. Replaces Kai's ultimate.</summary>
        public static readonly SkillDef HollowSunfall = Move(SkillSlot.Ultimate, "Hollow Sunfall", SkillKind.All, "tether-storm", mult: 2.4,
            desc: "Every enemy bound in molten-gold chain under a black sun: heavy damage with a 60% chance to bind (stun) each.",
            st: new StatusApply(StatusId.Stun, 1, 0.6));

        /// <summary>Season 1 bosses beaten on Normal (the story's own order).</summary>
        public static int BossesBeaten(PlayerSave s) => System.Math.Min(GameData.Districts.Length, s.cleared / GameData.BreachesPerDistrict);

        /// <summary>What Kai has inherited after beating this many bosses.</summary>
        public static IEnumerable<Inheritance> Learned(int bossesBeaten) => All.Where(x => x.district < bossesBeaten);

        /// <summary>Puts the inherited skills and passives on Kai's battle definition.</summary>
        public static void Apply(UnitDef def, int bossesBeaten)
        {
            var learned = Learned(bossesBeaten).ToList();
            def.extraSkills = learned.Where(x => x.skill != null).Select(x => x.skill.Clone()).ToList();
            def.passives = learned.Where(x => x.passive != null).Select(x => x.passive).ToList();
        }
    }
}
