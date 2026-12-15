using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    public enum SkinTier { Palette, Outfit, Signature }

    /// <summary>
    /// One skin: a look for one hunter, bought directly with crystals. Skins never change stats.
    /// A Palette skin recolours the existing model (<see cref="tint"/> multiplies its texture) and changes its
    /// glow; Outfit and Signature skins add socketed pieces and effects later (plans/2026-12-12-skins-and-shop.md).
    /// </summary>
    public sealed class SkinDef
    {
        public string id, hunter, name, blurb;
        public SkinTier tier;
        public int price;
        /// <summary>Hex colours: the model's tint and the skin's glow (weapon runes, rim light).</summary>
        public string tint = "#FFFFFF", glow = "";
    }

    /// <summary>The skin catalog, buying a skin with crystals and choosing the look a hunter wears.</summary>
    public static class Skins
    {
        /// <summary>Suggested crystal price for each tier (Palette, Outfit, Signature).</summary>
        public static readonly int[] TierPrice = { 300, 800, 1600 };
        public static readonly string[] TierNames = { "Palette", "Outfit", "Signature" };

        public static readonly List<SkinDef> All = new List<SkinDef>
        {
            new SkinDef
            {
                id = "kai.lantern", hunter = "kai", name = "Lantern Festival", tier = SkinTier.Palette, price = TierPrice[0],
                tint = "#FFC7A8", glow = "#FF5A2E",
                blurb = "A warm festival red over Kai's coat, and a chain blade that burns lantern orange.",
            },
        };

        public static SkinDef Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(k => k.id == id);

        /// <summary>True when skins are switched on (<see cref="Features.Skins"/>; off for the MVP).</summary>
        public static bool Enabled => Features.Skins;

        /// <summary>The message shown when something asks for a skin while skins are switched off.</summary>
        public const string OffMessage = "Skins aren't available yet";

        /// <summary>Skins on sale for a hunter; none while skins are switched off.</summary>
        public static IEnumerable<SkinDef> For(string hunterId) => Enabled ? All.Where(k => k.hunter == hunterId) : Enumerable.Empty<SkinDef>();

        public static bool Owns(PlayerSave s, string skinId) => s.skins != null && s.skins.Contains(skinId);

        /// <summary>Kai is always on the roster; other hunters must be recruited first.</summary>
        public static bool HasHunter(PlayerSave s, string hunterId) => hunterId == "kai" || s.Hunter(hunterId) != null;

        /// <summary>
        /// The look a hunter wears: "", "awakened" or a skin id. While skins are switched off a worn skin reads as
        /// the base look; the save keeps it for when skins come back.
        /// </summary>
        public static string LookOf(PlayerSave s, string hunterId)
        {
            if (s == null) return "";
            string look = hunterId == "kai" ? s.kai?.look ?? "" : s.Hunter(hunterId)?.look ?? "";
            return !Enabled && Get(look) != null ? "" : look;
        }

        /// <summary>Buys a skin with crystals. It is kept forever and can be worn at once.</summary>
        public static void Buy(PlayerSave s, string skinId)
        {
            if (!Enabled) throw new RulesException(OffMessage);
            var k = Get(skinId) ?? throw new RulesException("Unknown skin: " + skinId);
            if (Owns(s, skinId)) throw new RulesException("You already own " + k.name);
            if (!HasHunter(s, k.hunter)) throw new RulesException($"Recruit {GameData.Hunters[k.hunter].name} first");
            if (s.crystals < k.price) throw new RulesException($"Not enough crystals: {k.name} costs {k.price}");
            s.crystals -= k.price;
            s.skins.Add(skinId);
        }

        /// <summary>Puts a look on a hunter: "" (base), "awakened" (6 stars) or a skin the player owns for that hunter.</summary>
        public static void Wear(PlayerSave s, string hunterId, string look)
        {
            look = look ?? "";
            if (!CanWear(s, hunterId, look, out string why)) throw new RulesException(why);
            if (hunterId == "kai") s.kai.look = look;
            else s.Hunter(hunterId).look = look;
        }

        public static bool CanWear(PlayerSave s, string hunterId, string look, out string why)
        {
            why = null;
            if (!HasHunter(s, hunterId)) { why = "Not owned: " + hunterId; return false; }
            if (look == "") return true;
            if (look == Ascension.AwakenedLook)
            {
                var h = s.Hunter(hunterId);
                if (h == null || !Ascension.Awakened(h.stars)) { why = "Awaken this hunter first"; return false; }
                return true;
            }
            var k = Get(look);
            if (k == null || k.hunter != hunterId) { why = "Unknown look: " + look; return false; }
            if (!Enabled) { why = OffMessage; return false; }
            if (!Owns(s, look)) { why = $"Buy {k.name} first"; return false; }
            return true;
        }

        /// <summary>
        /// Drops unknown skins and any look the save can no longer wear. While skins are switched off, an owned
        /// skin a hunter was wearing stays on the save (it reads as the base look) so it comes back with skins.
        /// </summary>
        public static void Migrate(PlayerSave s)
        {
            s.skins = (s.skins ?? new List<string>()).Where(id => Get(id) != null).Distinct().ToList();
            if (s.kai != null)
            {
                s.kai.look = s.kai.look ?? "";
                if (!Keeps(s, "kai", s.kai.look)) s.kai.look = "";
            }
            foreach (var h in s.hunters)
            {
                h.look = h.look ?? "";
                if (!Keeps(s, h.id, h.look)) h.look = "";
            }
        }

        static bool Keeps(PlayerSave s, string hunterId, string look)
        {
            if (CanWear(s, hunterId, look, out _)) return true;
            if (Enabled) return false;
            var k = Get(look);
            return k != null && k.hunter == hunterId && HasHunter(s, hunterId) && Owns(s, look);
        }
    }
}
