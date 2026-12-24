using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Kaelport: the painted city with a pin on each district. What has not been reached lies in the dark, and the light
    /// climbs as districts are sealed. "Next fight" goes straight to the page before the next breach; the button at the top
    /// picks the story tier (plans/2026-12-24-dark-screens-build.md, step 3).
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
        /// <summary>The widest a district's name can be: seven share this painting, so less than on a route map.</summary>
        public const float NameWidth = 340;
        /// <summary>Room the pins need from the safe area's bottom and top: bar, button or headline, pin and a margin.</summary>
        public const float PadBottom = MapPins.Bar + MapPins.Ticket + PinSize * 0.5f + 10, PadTop = PaintedMap.TopBar + MapPins.HeadStrip + PinSize * 0.5f + 10;

        Difficulty Tier => Difficulties.Selected(Save);

        /// <summary>The first breach not sealed on this tier. False when all are; then it is the last one.</summary>
        public static bool NextFight(PlayerSave s, Difficulty tier, out int d, out int b)
        {
            int done = Difficulties.Cleared(s, tier), at = Mathf.Min(done, Difficulties.Total - 1);
            d = at / GameData.BreachesPerDistrict; b = at % GameData.BreachesPerDistrict;
            return done < Difficulties.Total;
        }

        /// <summary>"Hive Knight" for a boss, the place's name for the rest.</summary>
        public static string NameOf(int d, int b) => b == GameData.BreachesPerDistrict - 1 ? GameData.Districts[d].bossName : Arena.StageName(d, b);

        /// <summary>The names a tier's button and page use: "Normal, 11 of 28".</summary>
        static string Count(PlayerSave s, Difficulty t) => $"{Mathf.Min(Difficulties.Cleared(s, t), Difficulties.Total)} of {Difficulties.Total}";

        protected override void Build()
        {
            var tier = Tier;
            bool more = NextFight(Save, tier, out int nd, out int nb);
            var map = PaintedMap.Make(FullRoot, Root, Art.MapArt("kaelport"), Pins, PadBottom, PadTop);
            if (more) Night(map, nd);
            MapPins.Shades(FullRoot);

            MapPins.Build(map, Pins, GameData.Districts.Select((def, d) =>
            {
                bool open = Open(Save, d, tier);
                int done = Enumerable.Range(0, GameData.BreachesPerDistrict).Count(b => Progression.IsBreachCleared(Save, d, b, tier));
                bool all = done >= GameData.BreachesPerDistrict;
                return new MapPins.Pin
                {
                    id = def.id, name = def.name, size = PinSize,
                    state = !open ? MapPins.State.Locked : all ? MapPins.State.Sealed : MapPins.State.Next,
                    sub = !open ? null : all ? "Sealed" : $"{done} of {GameData.BreachesPerDistrict} sealed",
                    tap = () =>
                    {
                        if (open) App.Show(new MapScreen(d));
                        else Chrome.Toast($"Seal {GameData.Districts[d - 1].name}{(tier == Difficulty.Normal ? "" : " on " + Difficulties.Name(tier))} to open {def.name}");
                    },
                };
            }).ToList(), NameWidth);

            Rift.Title(Root, "Kaelport", null, 440);
            Rift.Button(Root, $"{Difficulties.Name(tier)}, {Count(Save, tier)}", PickTier, 40, Rift.Ink.WithA(0.85f)).Rt().At(1, 1, -32, -22, 440, 112);
            if (more) MapPins.Button(Rift.Main(Root, "Next fight", () => App.Show(new FightScreen(nd, nb, tier, null, () => App.Show(new WorldMapScreen()))), NameOf(nd, nb)));
            else
            {
                var next = Difficulties.All.FirstOrDefault(t => Difficulties.Unlocked(Save, t) && Difficulties.Cleared(Save, t) < Difficulties.Total);
                bool any = Difficulties.Cleared(Save, next) < Difficulties.Total;
                if (any) MapPins.Button(Rift.Main(Root, $"Start {Difficulties.Name(next)}", () => Select(next), "Every breach here is sealed"));
            }
            Chrome.BottomNav(Root, Chrome.Tab.Map);
        }

        public override void Back() => App.Show(new HomeScreen());

        /// <summary>What lies past the district being fought over is dark. The pins climb the painting in story order, so the dark is everything above.</summary>
        static void Night(PaintedMap map, int now)
        {
            if (now >= Pins.Length - 1) return;
            float edge = 1 - Mathf.Lerp(Pins[now].y, Pins[now + 1].y, 0.62f), soft = 0.09f;
            var dark = Rift.Ink.WithA(0.68f);
            var solid = Ui.Image(map.Rect, Art.Pixel, dark, "night").rectTransform;
            solid.anchorMin = new Vector2(0, edge + soft); solid.anchorMax = Vector2.one; solid.offsetMin = solid.offsetMax = Vector2.zero;
            var fade = Ui.Image(map.Rect, Art.GradientV, dark, "dusk").rectTransform;
            fade.anchorMin = new Vector2(0, edge - soft); fade.anchorMax = new Vector2(1, edge + soft); fade.offsetMin = fade.offsetMax = Vector2.zero;
        }

        // ---------- difficulty ----------

        void Select(Difficulty t)
        {
            if (!Chrome.Try(() => Difficulties.Select(Save, t))) return;
            App.Show(new WorldMapScreen());
        }

        void PickTier()
        {
            Image sheet = null;
            sheet = Rift.Sheet("difficulty", () => Rift.Close(sheet));
            Rift.Header(sheet.transform, "Difficulty", "Each one is its own run through the city", () => Rift.Close(sheet));
            float y = 230;
            foreach (var t in Difficulties.All)
            {
                bool open = Difficulties.Unlocked(Save, t), on = t == Tier;
                var row = Rift.Panel(sheet.transform, on ? Rift.Raised : Rift.Box, "tier-" + Difficulties.Name(t).ToLowerInvariant());
                row.rectTransform.Strip(true, -y, 230, Rift.Side);
                row.Tappable(() => { if (!open) Chrome.Toast(Difficulties.UnlockHint(t)); else if (on) Rift.Close(sheet); else Select(t); });
                Rift.Head(row.transform, Difficulties.Name(t), 76, open ? Rift.Text : Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 36, -20, 500, 90);
                string about = !open ? Difficulties.UnlockHint(t) : t == Difficulty.Normal ? "The story. First wins pay crystals"
                    : $"Enemies are {Difficulties.LevelOffset(t)} levels higher and pay more. {Difficulties.TierCompletionCrystals} crystals for sealing it all";
                Rift.Words(row.transform, about, 38, Rift.Dim).Fits(30).rectTransform.At(0, 1, 36, -114, Rift.Wide - 72, 104);
                Rift.Words(row.transform, !open ? "Locked" : on ? $"Picked, {Count(Save, t)}" : Count(Save, t), 40, on ? Rift.Good : Rift.Dim, TextAnchor.MiddleRight, true).rectTransform.At(1, 1, -36, -30, 400, 70);
                if (on) Rift.Outline(row.transform, Rift.Good, 6);
                y += 250;
            }
        }

        /// <summary>A district opens once every breach before it is sealed on that tier (the rule the old district tabs used).</summary>
        public static bool Open(PlayerSave s, int d, Difficulty tier = Difficulty.Normal) =>
            Difficulties.Unlocked(s, tier) && Difficulties.Cleared(s, tier) >= d * GameData.BreachesPerDistrict;
    }
}
