using System;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What an Echo-forged piece unlocks while its boss's Echo is bound.</summary>
    public enum ForgePerk
    {
        None,
        /// <summary>Basic attacks have a 50% chance to set the target burning for 2 turns.</summary>
        Cleave,
        /// <summary>The wearer's skill pushes its targets' turn meters back 20% more.</summary>
        Howl,
        /// <summary>The wearer takes 15% less damage.</summary>
        Chitin,
        /// <summary>Enemies aim at the wearer more often, like a guard.</summary>
        Taunt,
        /// <summary>The wearer's ultimate gives every ally Attack Up for 2 turns.</summary>
        Rally,
        /// <summary>The wearer starts each battle with 40% more turn meter.</summary>
        RiftStep,
        /// <summary>Defeating an enemy heals the wearer for 20% of their health.</summary>
        Hunger,
    }

    public sealed class ForgedPiece
    {
        public string bossId, name, perkName;
        public GearSlot slot;
        public ForgePerk perk;
    }

    /// <summary>
    /// Echo-forged gear: each district boss drops one signature piece built from its Echo. Worn while that boss's
    /// Echo is bound, it unlocks a move or passive tied to the boss. The first win over a boss always drops it;
    /// later wins have a smaller chance.
    /// </summary>
    public static class EchoForge
    {
        public const double ReplayChance = 0.15;
        public const double BurnChance = 0.5, HowlPushMult = 1.2, HowlPush = 8, ChitinTaken = 0.85, RiftStepMeter = 40, HungerHeal = 0.2;
        public const int BurnTurns = 2, RallyTurns = 2;

        public static readonly ForgedPiece[] All =
        {
            new ForgedPiece { bossId = "goblin", name = "Warlord's Cleaver", slot = GearSlot.Weapon, perk = ForgePerk.Cleave, perkName = "Cleave" },
            new ForgedPiece { bossId = "wolf", name = "Moonfang Charm", slot = GearSlot.Accessory, perk = ForgePerk.Howl, perkName = "Howl" },
            new ForgedPiece { bossId = "ant", name = "Hive Knight's Crest", slot = GearSlot.Helm, perk = ForgePerk.Chitin, perkName = "Chitin" },
            new ForgedPiece { bossId = "golem", name = "Colossus Plate", slot = GearSlot.Armor, perk = ForgePerk.Taunt, perkName = "Taunt" },
            new ForgedPiece { bossId = "orc", name = "Crimson Banner Ring", slot = GearSlot.Ring, perk = ForgePerk.Rally, perkName = "Rally" },
            new ForgedPiece { bossId = "demon", name = "Sovereign Rift Treads", slot = GearSlot.Boots, perk = ForgePerk.RiftStep, perkName = "Rift Step" },
            new ForgedPiece { bossId = "drake", name = "Eclipse Fang", slot = GearSlot.Weapon, perk = ForgePerk.Hunger, perkName = "Hunger" },
        };

        public static ForgedPiece Of(string bossId) => string.IsNullOrEmpty(bossId) ? null : All.FirstOrDefault(p => p.bossId == bossId);

        public static string PerkText(ForgePerk p) => p switch
        {
            ForgePerk.Cleave => "Basic attacks have a 50% chance to burn for 2 turns.",
            ForgePerk.Howl => "Your skill pushes targets' turn meters back 20% more, or by 8% if it had no push.",
            ForgePerk.Chitin => "You take 15% less damage.",
            ForgePerk.Taunt => "Enemies aim at you more often.",
            ForgePerk.Rally => "Your ultimate gives every ally Attack Up for 2 turns.",
            ForgePerk.RiftStep => "Start each battle with 40% more turn meter.",
            ForgePerk.Hunger => "Defeating an enemy heals you for 20% of your health.",
            _ => "",
        };

        /// <summary>The boss's signature piece: always Legendary, at the breach's item level.</summary>
        public static GearItem Roll(Rng rng, string bossId, int itemLevel, int district)
        {
            var p = Of(bossId) ?? throw new RulesException("No forged piece for " + bossId);
            var it = Gear.RollItem(rng, itemLevel, boss: true, minRarity: 3, slot: p.slot, district: district);
            it.name = p.name;
            it.forged = bossId;
            return it;
        }

        /// <summary>The perk the piece unlocks for its wearer, or None while its Echo isn't bound.</summary>
        public static ForgePerk ActivePerk(PlayerSave s, GearItem it) =>
            it != null && Of(it.forged) is ForgedPiece p && s.EchoOf(p.bossId) != null ? p.perk : ForgePerk.None;
    }
}
