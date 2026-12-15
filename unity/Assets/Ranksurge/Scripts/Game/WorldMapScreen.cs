using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// District select: the painted Kaelport world map with a pin on each district. Open districts
    /// show their rank and how many breaches are sealed and open their route map; locked ones are
    /// greyed and say what opens them. The district to play next pulses. A glass bar under the top bar
    /// picks the story tier (Normal, Medium, Hard; plans/2026-12-15-story-difficulty.md), and the pins
    /// follow the picked tier.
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
        /// <summary>The difficulty bar under the top bar, and the gap the map keeps below it.</summary>
        public const float TierBarH = 128f, TierStrip = TierBarH + 12f;
        /// <summary>Room the pins need from the safe area's bottom and top: bar, pin, label and a margin.</summary>
        public const float PadBottom = PaintedMap.NavBar + PinSize * 0.5f + LabelDrop + 10, PadTop = PaintedMap.TopBar + TierStrip + PinSize * 0.5f + 10;

        Difficulty Tier => Difficulties.Selected(Save);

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
            TierBar();
            Chrome.BottomNav(Root, Chrome.Tab.Map);
        }

        /// <summary>Normal teal, Medium gold, Hard red.</summary>
        public static Color TierColor(Difficulty t) => t == Difficulty.Hard ? Palette.HpEnemy : t == Difficulty.Medium ? Palette.SurgeGold : Palette.Hex("#2DD4BF");

        /// <summary>
        /// The story tier picker: the custom difficulty icon, then Normal, Medium and Hard. Each shows its
        /// sealed count; a locked tier shows a lock and says what opens it.
        /// </summary>
        void TierBar()
        {
            var panel = Ui.Panel(Root, Palette.NavyDeep.WithA(0.62f), "tiers");
            panel.rectTransform.At(0.5f, 1, 0, -PaintedMap.TopBar - 4, 1040, TierBarH);
            var edge = Ui.Image(panel.transform, Art.Pixel, Palette.GlassEdge.WithA(0.35f), "edge");
            edge.rectTransform.Strip(false, 0, 2, 24);
            edge.raycastTarget = false;

            var icon = Ui.Image(panel.transform, Icons.Get("sys-difficulty"), Color.white, "icon");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.At(0, 0.5f, 14, 0, 100, 100);

            const float left = 128, gap = 10;
            float w = (1040 - left - 14 - gap * 2) / 3f;
            var picked = Tier;
            for (int i = 0; i < Difficulties.All.Length; i++)
            {
                var t = Difficulties.All[i];
                bool open = Difficulties.Unlocked(Save, t), on = t == picked;
                var col = TierColor(t);
                var seg = Ui.Panel(panel.transform, on ? col.WithA(0.85f) : new Color(1, 1, 1, open ? 0.08f : 0.04f), "tier-" + Difficulties.Name(t).ToLowerInvariant());
                seg.rectTransform.At(0, 0.5f, left + i * (w + gap), 0, w, TierBarH - 24);
                seg.raycastTarget = true;
                var segEdge = Ui.Image(seg.transform, Art.Pixel, (on ? Color.white : col).WithA(on ? 0.5f : open ? 0.45f : 0.2f), "edge");
                segEdge.rectTransform.Strip(false, 0, 4, 18);
                segEdge.raycastTarget = false;

                int sealedCount = Mathf.Min(Difficulties.Cleared(Save, t), Difficulties.Total);
                string sub = !open ? "Locked" : sealedCount >= Difficulties.Total ? "Cleared" : $"{sealedCount}/{Difficulties.Total}";
                Color ink = on ? Palette.NavyDeep : open ? Palette.TextMain : Palette.TextDim;
                var name = Ui.Text(seg.transform, $"{Difficulties.Name(t)}\n<size=22>{sub}</size>", 32, ink, TextAnchor.MiddleCenter, true);
                name.lineSpacing = 0.85f;
                name.raycastTarget = false;
                name.rectTransform.Fill(open ? 8 : 44, 0, 8, 0);
                if (!open)
                {
                    var lk = Ui.Image(seg.transform, Icons.Get("line-lock"), Palette.TextDim, "lock");
                    lk.preserveAspect = true;
                    lk.raycastTarget = false;
                    lk.rectTransform.At(0, 0.5f, 16, 0, 40, 40);
                }
                var tt = t;
                seg.Tappable(() =>
                {
                    if (!Difficulties.Unlocked(Save, tt)) { Chrome.Toast(Difficulties.UnlockHint(tt)); return; }
                    if (tt == Tier) return;
                    Difficulties.Select(Save, tt);
                    App.Persist();
                    Sfx.Play(Sfx.Click, 0.6f);
                    App.Show(new WorldMapScreen());
                });
            }
        }

        public override void Back() => App.Show(new HomeScreen());

        /// <summary>A district opens once every breach before it is sealed on that tier (the rule the old district tabs used).</summary>
        public static bool Open(PlayerSave s, int d, Difficulty tier = Difficulty.Normal) =>
            Difficulties.Unlocked(s, tier) && Difficulties.Cleared(s, tier) >= d * GameData.BreachesPerDistrict;

        void Pin(RectTransform spot, int d, int current)
        {
            var def = GameData.Districts[d];
            var tier = Tier;
            bool open = Open(Save, d, tier);
            int sealedCount = 0;
            for (int b = 0; b < GameData.BreachesPerDistrict; b++)
                if (Progression.IsBreachCleared(Save, d, b, tier)) sealedCount++;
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
                if (Open(Save, dd, Tier)) App.Show(new MapScreen(dd));
                else Chrome.Toast($"Clear {GameData.Districts[dd - 1].name}{(Tier == Difficulty.Normal ? "" : " on " + Difficulties.Name(Tier))} to open this district");
            });
            ring.raycastTarget = true;
        }

        static string RankHex(string r) => "#" + ColorUtility.ToHtmlStringRGB(Palette.Rank(r));
    }
}
