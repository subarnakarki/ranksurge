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

        public static readonly Color PanelDark = new Color(0.07f, 0.065f, 0.075f, 0.92f);
        public static readonly Color PanelMid = new Color(0.13f, 0.13f, 0.15f, 0.95f);
        public static readonly Color Ink = new Color(0.04f, 0.035f, 0.04f, 1f);
        public static readonly Color TextMain = Parchment;
        public static readonly Color TextDim = new Color(0.72f, 0.70f, 0.66f, 1f);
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
