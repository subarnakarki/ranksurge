using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// District select: the painted Kaelport world map with a pin on each district. Open districts
    /// show their rank and how many breaches are sealed and open their route map; locked ones are
    /// greyed and say what opens them. The district to play next pulses.
    /// </summary>
    public sealed class WorldMapScreen : GameScreen
    {
        /// <summary>
        /// Where each district sits on the Kaelport painting (x from the left, y from the top, as
        /// fractions of the painting), in GameData.Districts order. Measured from the 2026-12-14 map.
        /// </summary>
        public static readonly Vector2[] Pins =
        {
            new Vector2(0.731f, 0.895f), // old-market
            new Vector2(0.422f, 0.755f), // harbor-7
            new Vector2(0.714f, 0.633f), // subway-9
            new Vector2(0.394f, 0.500f), // skyline
            new Vector2(0.700f, 0.378f), // red-spire
            new Vector2(0.292f, 0.250f), // rift-core
            new Vector2(0.583f, 0.159f), // hollow-sun
        };

        public const float PinSize = 112f;
        /// <summary>How wide a spot's name label is.</summary>
        public const float LabelWidth = 360f;
        /// <summary>How far a pin's two-line label reaches below the pin.</summary>
        public const float LabelDrop = 80f;
        /// <summary>Room the pins need from the safe area's bottom and top: bar, pin, label and a margin.</summary>
        public const float PadBottom = PaintedMap.NavBar + PinSize * 0.5f + LabelDrop + 10, PadTop = PaintedMap.TopBar + PinSize * 0.5f + 10;

        protected override void Build()
        {
            var map = PaintedMap.Make(FullRoot, Root, Art.MapArt("kaelport"), Pins, PadBottom, PadTop);

            var top = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.5f), "shade-top");
            top.rectTransform.Strip(true, 0, 300);
            top.raycastTarget = false;

            int current = MapScreen.CurrentDistrict(Save);
            for (int d = 0; d < GameData.Districts.Length && d < Pins.Length; d++)
                Pin(map.Spot(Pins[d], "spot" + d), d, current);

            Chrome.TopBar(Root, Save, "Kaelport", () => App.Show(new HomeScreen()), energy: true);
            Chrome.BottomNav(Root, Chrome.Tab.Map);
        }

        public override void Back() => App.Show(new HomeScreen());

        /// <summary>A district opens once every breach before it is sealed (the rule the old district tabs used).</summary>
        public static bool Open(PlayerSave s, int d) => s.cleared >= d * GameData.BreachesPerDistrict;

        void Pin(RectTransform spot, int d, int current)
        {
            var def = GameData.Districts[d];
            bool open = Open(Save, d);
            int sealedCount = 0;
            for (int b = 0; b < GameData.BreachesPerDistrict; b++)
                if (Progression.IsBreachCleared(Save, d, b)) sealedCount++;
            var root = Ui.Rect(spot, "district" + d);
            root.AtC(0.5f, 0.5f, 0, 0, PinSize, PinSize);

            if (open && d == current)
            {
                var halo = Ui.Image(root, Art.Glow, Palette.Gold.WithA(0.75f), "halo");
                halo.rectTransform.Fill(-70, -70, -70, -70);
                halo.gameObject.AddComponent<Pulse>();
            }
            var ring = Ui.Image(root, Art.Circle, open ? Palette.Rank(def.rank) : Palette.TextMuted.WithA(0.7f), "ring");
            ring.rectTransform.Fill();
            var face = Ui.Image(root, Art.Circle, Palette.NavyDeep, "face");
            face.rectTransform.Fill(6, 6, 6, 6);
            var icon = Ui.Image(root, Icons.District(def.id), open ? Color.white : new Color(1, 1, 1, 0.35f), "district-icon");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.Fill(22, 22, 22, 22);
            if (!open)
            {
                var lockIcon = Ui.Image(root, Icons.Get("line-lock"), Palette.TextDim, "lock");
                lockIcon.preserveAspect = true;
                lockIcon.raycastTarget = false;
                lockIcon.rectTransform.At(1, 0, 8, -8, 44, 44);
            }

            string sub = !open ? "Locked" : sealedCount >= GameData.BreachesPerDistrict ? "Sealed" : $"{sealedCount}/{GameData.BreachesPerDistrict}";
            var label = Ui.Text(root, $"{def.name}  <color={(open ? RankHex(def.rank) : "#9AA0AE")}>{def.rank}</color>\n<size=22>{sub}</size>",
                28, open ? Palette.TextMain : Palette.TextDim, TextAnchor.UpperCenter, true).Outlined(new Color(0, 0, 0, 0.9f), 2);
            label.lineSpacing = 0.85f;
            label.rectTransform.AtC(0.5f, 0, 0, -(LabelDrop - 36), LabelWidth, 72);

            int dd = d;
            ring.Tappable(() =>
            {
                if (Open(Save, dd)) App.Show(new MapScreen(dd));
                else Chrome.Toast($"Clear {GameData.Districts[dd - 1].name} to open this district");
            });
            ring.raycastTarget = true;
        }

        static string RankHex(string r) => "#" + ColorUtility.ToHtmlStringRGB(Palette.Rank(r));
    }
}
