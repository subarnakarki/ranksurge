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

        /// <summary>Main stat change if this item replaced the current one (green up, red down).</summary>
        public static string Diff(GearItem item, GearItem current)
        {
            var a = Gear.ItemStats(item);
            var b = current != null ? Gear.ItemStats(current) : new StatBlock();
            var parts = new List<string>();
            void P(string n, double d, bool pct = false)
            {
                if (Math.Abs(d) < 1e-6) return;
                string v = pct ? (d * 100).ToString("+0.#;-0.#") + "%" : d.ToString("+0;-0");
                parts.Add($"<color={(d > 0 ? "#4ADE80" : "#F87171")}>{v} {n}</color>");
            }
            P("HP", a.hp - b.hp); P("ATK", a.atk - b.atk); P("DEF", a.def - b.def); P("SPD", a.spd - b.spd); P("CRIT", a.crit - b.crit, true);
            return parts.Count == 0 ? "<color=#B9B2A6>same main stats</color>" : string.Join("  ", parts);
        }
    }

    /// <summary>A square gear tile: rarity frame and glow, the item's icon, +enhance and item level, and who wears it.</summary>
    public static class ItemTile
    {
        public static Image Make(Transform parent, GearItem it, float size, string viewer = null, bool focused = false)
        {
            var rc = ItemArt.Rarity(it.rarity);
            var bg = Ui.Panel(parent, Color.Lerp(new Color(0.06f, 0.065f, 0.09f, 0.97f), rc, 0.16f), "item-" + it.id);
            var glow = Ui.Image(bg.transform, Art.Glow, rc.WithA(it.rarity >= 2 ? 0.55f : 0.3f), "glow");
            glow.rectTransform.Fill(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.04f);
            if (it.rarity == 3) glow.gameObject.AddComponent<Pulse>();
            if (it.stage > 0)
            {
                // Evolved gear burns brighter with each stage: a gold ring that grows and pulses.
                var evo = Ui.Image(bg.transform, Art.RingTex != null ? Art.S(Art.RingTex) : Art.CircleRing, Palette.Gold.WithA(0.25f + 0.2f * it.stage), "evolved");
                evo.material = Art.Additive;
                evo.rectTransform.Fill(-size * 0.05f * it.stage, -size * 0.05f * it.stage, -size * 0.05f * it.stage, -size * 0.05f * it.stage);
                evo.gameObject.AddComponent<Pulse>();
            }
            var icon = Ui.Image(bg.transform, ItemArt.Icon(it), Color.white, "icon");
            if (icon.sprite != null) { icon.preserveAspect = true; icon.rectTransform.Fill(size * 0.09f, size * 0.09f, size * 0.09f, size * 0.09f); }
            else
            {
                // No painted base art (helm/boots/ring/relic pieces): the slot's custom icon.
                icon.sprite = Icons.Slot(it.slot); icon.color = Color.white; icon.preserveAspect = true;
                icon.rectTransform.Fill(size * 0.12f, size * 0.12f, size * 0.12f, size * 0.12f);
            }
            // Set + rarity badges, bottom-left, so a tile reads at a glance.
            var set = GearSets.Get(it.set);
            if (set != null && size >= 100)
            {
                var sb = Ui.Image(bg.transform, Icons.Set(set.id), Color.white, "set-badge");
                sb.preserveAspect = true;
                sb.rectTransform.At(0, 0, 4, 4, size * 0.3f, size * 0.3f);
            }
            if (size >= 100)
            {
                var rb = Ui.Image(bg.transform, Icons.Rarity(it.rarity), Color.white, "rarity-badge");
                rb.preserveAspect = true;
                rb.rectTransform.At(1, 1, -4, -4, size * 0.26f, size * 0.26f);
            }
            if (Infusion.IsInfused(it))
            {
                // An infused weapon carries a glowing gem of its type on its left edge.
                var tc = Palette.Hex(Affinities.Hex(it.infusion));
                var gem = Ui.Image(bg.transform, Art.Glow, tc.WithA(0.9f), "infusion-glow");
                gem.material = Art.Additive;
                gem.rectTransform.AtC(0, 0.5f, size * 0.1f, 0, size * 0.34f, size * 0.34f);
                var core = Ui.Image(bg.transform, Art.Diamond, tc, "infusion");
                core.rectTransform.AtC(0, 0.5f, size * 0.1f, 0, size * 0.14f, size * 0.14f);
            }
            if (Resonance.Get(it.duo) != null)
            {
                // A duo half shows a linked pair of rings on its right edge.
                var pink = Palette.Hex("#F9A8D4");
                for (int k = 0; k < 2; k++)
                {
                    var link = Ui.Image(bg.transform, Art.CircleRing, k == it.duoHalf ? pink : pink.WithA(0.45f), "duo-link");
                    link.rectTransform.AtC(1, 0.5f, -size * 0.1f, (k == 0 ? 1 : -1) * size * 0.06f, size * 0.15f, size * 0.15f);
                }
            }
            if (it.locked && size >= 100)
            {
                // Kept safe: a shield. A padlock only means "not open yet".
                var safe = Ui.Image(bg.transform, Art.Circle, Palette.NavyDeep.WithA(0.9f), "safe");
                safe.rectTransform.At(0, 1, size * 0.03f, -size * 0.03f, size * 0.26f, size * 0.26f);
                var shield = Ui.Image(safe.transform, Icons.Get("line-guard"), Palette.Gold, "shield");
                shield.preserveAspect = true;
                shield.rectTransform.Fill(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.04f);
            }
            bool mine = viewer != null && it.equippedBy == viewer;
            var frame = Ui.Image(bg.transform, Art.GlassEdge, mine ? Palette.Gold : rc, "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            if (mine || focused)
            {
                var frame2 = Ui.Image(bg.transform, Art.GlassEdge, mine ? Palette.Gold : Color.white.WithA(0.85f), "frame2");
                frame2.rectTransform.Fill(-6, -6, -6, -6);
            }
            bool small = size < 100;
            if (it.enhance > 0 && !small)
            {
                var e = Ui.Text(bg.transform, "+" + it.enhance, (int)(size * 0.17f), Palette.TextMain, TextAnchor.UpperLeft, true).Outlined(Color.black, 2);
                e.rectTransform.Fill(size * 0.07f, 0, 0, size * 0.04f);
            }
            if (!small)
            {
                var lv = Ui.Text(bg.transform, "iLv " + it.itemLevel, (int)(size * 0.12f), Palette.TextDim, TextAnchor.LowerRight, true).Outlined(Color.black, 2);
                lv.rectTransform.Fill(0, size * 0.04f, size * 0.08f, 0);
            }
            if (mine)
            {
                var tag = Ui.Image(bg.transform, Art.Pill, Palette.Gold, "worn");
                tag.rectTransform.At(1, 1, 4, 6, size * 0.5f, size * 0.2f);
                var t = Ui.Text(tag.transform, "ON", (int)(size * 0.12f), Palette.GoldInk, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
            }
            else if (it.Equipped)
            {
                var ring = Ui.Image(bg.transform, Art.Circle, Chrome.KeyColor(it.equippedBy), "wearer");
                ring.rectTransform.At(0, 0, -4, -4, size * 0.34f, size * 0.34f);
                var pic = Ui.Image(ring.transform, Chrome.KeyRound(it.equippedBy), Color.white, "pic");
                pic.preserveAspect = true; pic.rectTransform.Fill(3, 3, 3, 3);
            }
            return bg;
        }

        /// <summary>
        /// Makes a tile open the item details screen for items[index], stepping through the rest. Tiles of 100 px
        /// and up get a small details badge on their bottom edge so they read as tappable.
        /// </summary>
        public static void Tappable(Image tile, IList<GearItem> items, int index, bool badge = true)
        {
            tile.Tappable(() => ItemDetail.Open(items, index));
            float size = tile.rectTransform.rect.width > 0 ? tile.rectTransform.rect.width : tile.rectTransform.sizeDelta.x;
            if (!badge || size < 100) return;
            var disc = Ui.Image(tile.transform, Art.Circle, Palette.NavyDeep.WithA(0.92f), "details-badge");
            disc.rectTransform.AtC(0.5f, 0, 0, 0, size * 0.24f, size * 0.24f);
            disc.raycastTarget = false;
            var ring = Ui.Image(disc.transform, Art.CircleRing, Palette.Gold.WithA(0.8f), "ring");
            ring.rectTransform.Fill();
            ring.raycastTarget = false;
            var icon = Ui.Image(disc.transform, Icons.Get("line-item-details"), Palette.GoldLight, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Fill(size * 0.035f, size * 0.035f, size * 0.035f, size * 0.035f);
            icon.raycastTarget = false;
        }

        /// <summary>A letter or two for the slot, on items that have no painted icon yet.</summary>
        public static string Short(GearSlot s) => s switch
        {
            GearSlot.Accessory => "Ac", GearSlot.Ring => "Ri", GearSlot.Relic => "Re", _ => s.ToString().Substring(0, 1),
        };

        /// <summary>An empty gear slot.</summary>
        public static Image Empty(Transform parent, GearSlot slot, float size)
        {
            var bg = Ui.Panel(parent, new Color(1, 1, 1, 0.05f), "empty-" + slot);
            var frame = Ui.Image(bg.transform, Art.GlassEdge, new Color(1, 1, 1, 0.22f), "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var si = Ui.Image(bg.transform, Icons.Slot(slot), new Color(1, 1, 1, 0.5f), "slot-icon");
            si.preserveAspect = true;
            si.rectTransform.AtC(0.5f, 0.5f, 0, size * 0.14f, size * 0.52f, size * 0.52f);
            var t = Ui.Text(bg.transform, "<size=" + (int)(size * 0.13f) + ">" + Gear.SlotName(slot) + "</size>", (int)(size * 0.3f), Palette.TextDim, TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill();
            return bg;
        }
    }
}
