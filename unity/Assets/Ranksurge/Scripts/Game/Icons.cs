using System.Text;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Custom icons for every ability and system (tools/icons/make_icons.py generates
    /// Resources/Art/Icons/*.png). Standing rule: anything new that shows in UI ships
    /// with its own icon in the same PR - see plans/2026-12-12-custom-icons.md.
    /// </summary>
    public static class Icons
    {
        public static Sprite Get(string key) => Art.Painted("Icons/" + key);

        public static string Slug(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            return sb.ToString().Trim('-');
        }

        /// <summary>One distinct icon per skill name (hunters, monsters, relics, Rampage).</summary>
        public static Sprite Skill(string skillName) => Get("skill-" + Slug(skillName));

        public static Sprite Nav(Chrome.Tab tab) => Get("nav-" + tab.ToString().ToLowerInvariant().Replace("heroes", "hunters"));
        public static Sprite Slot(GearSlot slot) => Get("slot-" + slot.ToString().ToLowerInvariant());
        public static Sprite Currency(string kind) => Get("cur-" + kind);
        public static Sprite Status(StatusId id) => Get("status-" + id.ToString().ToLowerInvariant());
        /// <summary>What an oath takes away: a crossed-out heal, a crossed-out ultimate, half a heart.</summary>
        public static Sprite Oath(OathId id) => Get("oath-" + id.ToString().ToLowerInvariant());
        public static Sprite Set(string setId) => Get("set-" + setId);
        public static Sprite SetEffectIcon(SetEffect e) => Get("seteff-" + e.ToString().ToLowerInvariant());
        public static Sprite Rarity(int r) => Get("rarity-" + Gear.RarityNames[Mathf.Clamp(r, 0, 3)].ToLowerInvariant());
        public static Sprite System(string kind) => Get("sys-" + kind);
        public static Sprite District(string districtId) => Get("district-" + districtId);
        public static Sprite Rank(string rank) => Get("rank-" + rank.ToLowerInvariant());
        public static Sprite AffinityIcon(Affinity a) => Get("aff-" + a.ToString().ToLowerInvariant());

        /// <summary>The type's colour as a Color (Core speaks hex strings).</summary>
        public static Color AffinityColor(Affinity a) => Palette.Hex(Affinities.Hex(a));

        /// <summary>
        /// The standard type badge (owner's mocks, plans/2026-12-21-type-ui.md): the painted type icon
        /// on a dark disc with a ring in the type's colour. Returns the disc; the caller positions it
        /// with At/AtC so it overlaps a portrait's bottom-right. Children: "icon" and "ring".
        /// </summary>
        public static UnityEngine.UI.Image TypeBadge(Transform parent, Affinity a, string name = "type")
        {
            var disc = Ui.Image(parent, Art.Circle, new Color(0.04f, 0.04f, 0.07f, 0.95f), name);
            var icon = Ui.Image(disc.transform, AffinityIcon(a), Color.white, "icon");
            // Proportional inset (~9% of the disc) so the painted glyph keeps a dark
            // margin at every badge size, from 30px nameplates to 104px headers.
            var irt = icon.rectTransform;
            irt.anchorMin = new Vector2(0.09f, 0.09f);
            irt.anchorMax = new Vector2(0.91f, 0.91f);
            irt.offsetMin = irt.offsetMax = Vector2.zero;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var ring = Ui.Image(disc.transform, Art.CircleRing, AffinityColor(a), "ring");
            ring.rectTransform.Fill(-1, -1, -1, -1);
            ring.raycastTarget = false;
            // The glowing rim (plans/2026-12-21-universal-battle-layout.md): two soft rings in the
            // type's colour just outside the disc, so the badge reads as obsidian with a lit edge at
            // every size. Proportional, so a 30px nameplate badge glows as much as a 104px header one.
            foreach (var (name2, pad, alpha) in new[] { ("halo", 0.08f, 0.55f), ("halo-outer", 0.2f, 0.22f) })
            {
                var halo = Ui.Image(disc.transform, Art.CircleRing, AffinityColor(a).WithA(alpha), name2);
                var hrt = halo.rectTransform;
                hrt.anchorMin = new Vector2(-pad, -pad);
                hrt.anchorMax = new Vector2(1 + pad, 1 + pad);
                hrt.offsetMin = hrt.offsetMax = Vector2.zero;
                halo.raycastTarget = false;
            }
            disc.raycastTarget = false;
            return disc;
        }

        /// <summary>Re-points a badge built by <see cref="TypeBadge"/> at another type (the battle skill panel's portrait changes with the acting unit).</summary>
        public static void SetTypeBadge(UnityEngine.UI.Image badge, Affinity a)
        {
            if (!badge) return;
            var icon = badge.transform.Find("icon")?.GetComponent<UnityEngine.UI.Image>();
            if (icon) icon.sprite = AffinityIcon(a);
            var ring = badge.transform.Find("ring")?.GetComponent<UnityEngine.UI.Image>();
            if (ring) ring.color = AffinityColor(a);
            var halo = badge.transform.Find("halo")?.GetComponent<UnityEngine.UI.Image>();
            if (halo) halo.color = AffinityColor(a).WithA(0.55f);
            var outer = badge.transform.Find("halo-outer")?.GetComponent<UnityEngine.UI.Image>();
            if (outer) outer.color = AffinityColor(a).WithA(0.22f);
        }

        /// <summary>
        /// A type badge for a roster key ("kai", "echo:goblin"). Null when the id has no entry in
        /// <see cref="GameData.AffinityOf"/>: an undefined type gets no badge rather than a guessed one.
        /// </summary>
        public static UnityEngine.UI.Image TypeBadgeFor(Transform parent, string key, string name = "type")
        {
            if (key != null && key.StartsWith("echo:")) key = key.Substring(5);
            return key != null && GameData.AffinityOf.TryGetValue(key, out var a) ? TypeBadge(parent, a, name) : null;
        }
        public static Sprite Perk(ForgePerk p) => Get("perk-" + p.ToString().ToLowerInvariant());
    }
}
