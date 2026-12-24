using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Painted icons for gear, one per base item type, in Resources/Art/Items.</summary>
    public static class ItemArt
    {
        static readonly string[] Bases =
        {
            "Dagger", "Longsword", "Katana", "War Lance", "Rune Staff", "Gauntlets", "Storm Bow", "Chain Blade",
            "Hunter Coat", "Breach Plate", "Shade Cloak", "Raid Vest",
            "Mana Ring", "Rift Amulet", "Echo Earring", "Guild Sigil",
        };

        /// <summary>Item names end with their base type ("Tempered Katana", "Moonfang's Katana").</summary>
        public static string BaseOf(GearItem it)
        {
            if (it?.name == null) return null;
            foreach (var b in Bases) if (it.name.EndsWith(b, StringComparison.Ordinal)) return b;
            return null;
        }

        public static Sprite Icon(GearItem it)
        {
            // Echo-forged signature pieces get a literal icon of the named item
            // (Hive Knight's Crest = crested helm, Eclipse Fang = fang, ...).
            var forged = Icons.Get("forged-" + Icons.Slug(it?.name ?? ""));
            if (forged != null) return forged;
            var b = BaseOf(it);
            return b == null ? null : Art.Painted("Items/" + b.ToLowerInvariant().Replace(' ', '-'));
        }

        public static Color Rarity(int r) => Palette.Hex(Gear.RarityColors[Mathf.Clamp(r, 0, 3)]);

        /// <summary>Rarity first (Legendary on top), then the stronger item.</summary>
        public static IEnumerable<GearItem> ByRarity(IEnumerable<GearItem> items) =>
            items.OrderByDescending(g => g.rarity).ThenByDescending(g => g.itemLevel).ThenByDescending(g => g.enhance).ThenByDescending(Gear.ItemScore);
    }
}
