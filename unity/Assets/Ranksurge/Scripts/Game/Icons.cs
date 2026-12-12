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
        public static Sprite Set(string setId) => Get("set-" + setId);
        public static Sprite SetEffectIcon(SetEffect e) => Get("seteff-" + e.ToString().ToLowerInvariant());
        public static Sprite Rarity(int r) => Get("rarity-" + Gear.RarityNames[Mathf.Clamp(r, 0, 3)].ToLowerInvariant());
        public static Sprite System(string kind) => Get("sys-" + kind);
        public static Sprite District(string districtId) => Get("district-" + districtId);
        public static Sprite Rank(string rank) => Get("rank-" + rank.ToLowerInvariant());
        public static Sprite AffinityIcon(Affinity a) => Get("aff-" + a.ToString().ToLowerInvariant());
        public static Sprite Perk(ForgePerk p) => Get("perk-" + p.ToString().ToLowerInvariant());
    }
}
