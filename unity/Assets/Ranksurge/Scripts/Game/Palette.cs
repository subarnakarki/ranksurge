using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>Kai's approved palette plus UI tones. One place so screens stay consistent.</summary>
    public static class Palette
    {
        public static readonly Color SurgeGold = Hex("#F5B83D");
        public static readonly Color SurgeCore = Hex("#FFF1C2");
        public static readonly Color Amber = Hex("#E39B2E");
        public static readonly Color VoidCarbon = Hex("#1E1A17");
        public static readonly Color Slate = Hex("#2B2D31");
        public static readonly Color OliveGrey = Hex("#59606B");
        public static readonly Color Parchment = Hex("#E8E1D4");
        public static readonly Color Ember = Hex("#A8432F");

        // Moonlit Glass (home screen redesign plan 1.8): navy night, see-through glass, warm gold.
        public static readonly Color Navy = Hex("#0D0F1C");
        public static readonly Color NavyDeep = Hex("#07080F");
        /// <summary>Glass panel fill: navy, mostly see-through.</summary>
        public static readonly Color Glass = new Color(22 / 255f, 26 / 255f, 44 / 255f, 0.60f);
        /// <summary>Thin white edge on glass panels and pills.</summary>
        public static readonly Color GlassEdge = new Color(1, 1, 1, 0.26f);
        public static readonly Color Gold = Hex("#F2C86B");
        public static readonly Color GoldLight = Hex("#FFE7AA");
        public static readonly Color GoldDeep = Hex("#D69634");
        /// <summary>Text on a gold button.</summary>
        public static readonly Color GoldInk = Hex("#2A1A05");
        public static readonly Color Good = Hex("#7EE0B5");
        public static readonly Color Bad = Hex("#FF7F8E");
        public static readonly Color Warn = Hex("#FFD96B");
        public static readonly Color Info = Hex("#A9DCFF");
        public static readonly Color TextMuted = Hex("#7D839C");

        public static readonly Color PanelDark = new Color(14 / 255f, 17 / 255f, 30 / 255f, 0.86f);
        public static readonly Color PanelMid = new Color(22 / 255f, 26 / 255f, 44 / 255f, 0.92f);
        public static readonly Color Ink = new Color(0.04f, 0.035f, 0.04f, 1f);
        public static readonly Color TextMain = Hex("#EEF0F8");
        public static readonly Color TextDim = Hex("#A7ADC4");
        public static readonly Color Hp = Hex("#4ADE80");
        public static readonly Color HpEnemy = Hex("#EF4444");
        public static readonly Color Shield = Hex("#93C5FD");
        public static readonly Color Ult = SurgeGold;
        public static readonly Color Heal = Hex("#34D399");
        public static readonly Color Crit = Hex("#FFD166");

        public static Color Rank(string r)
        {
            switch (r)
            {
                case "SS": return Hex("#FDE68A");
                case "S": return Hex("#FF4D6D");
                case "A": return Hex("#FFB43D");
                case "B": return Hex("#B36BFF");
                case "C": return Hex("#4FA3FF");
                case "D": return Hex("#6EE7B7");
                default: return Hex("#B8C0CC");
            }
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        public static Color WithA(this Color c, float a) { c.a = a; return c; }

        /// <summary>HDR colour for additive effects: values above 1 feed bloom.</summary>
        public static Color Hdr(this Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);
    }
}
