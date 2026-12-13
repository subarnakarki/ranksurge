using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Lantern House: the guild hall Kai's team works from, on a night street in Kaelport.
    /// Every building is a way in: the Gatehouse to the breach map, the Summoning Gate, the Barracks,
    /// the notice board and the arena. The street fills with lanterns, banners and reopened stalls as districts are cleared.
    /// </summary>
    public sealed class HomeScreen : GameScreen
    {
        static readonly Vector3 CamPos = new Vector3(0, 5.2f, -10.5f), CamLook = new Vector3(0, 3.4f, 12);
        const float CamHFov = 58f;

        Arena _arena;
        RectTransform _labels;
        readonly List<(RectTransform rt, Vector3 world)> _placed = new List<(RectTransform, Vector3)>();
        readonly List<(Transform t, Vector3 home, float phase)> _team = new List<(Transform, Vector3, float)>();
        float _t;

        protected override void Build()
        {
            int districts = Mathf.Clamp(Save.cleared / GameData.BreachesPerDistrict, 0, GameData.Districts.Length);
            App.Camera3D(CamPos, CamLook, CamHFov);
            _arena = Arena.Hometown(World, districts);
            Team();

            var top = Ui.Image(FullRoot, Art.GradientV, new Color(0, 0, 0, 0.5f), "shade-top");
            top.rectTransform.Strip(true, 0, 360);
            top.raycastTarget = false;
            var bottom = Ui.Image(FullRoot, Art.GradientV, new Color(0, 0, 0, 0.75f), "shade-bottom");
            var brt = bottom.rectTransform.Strip(false, 0, 720);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0, 360);
            brt.localScale = new Vector3(1, -1, 1);
            bottom.raycastTarget = false;

            _labels = Ui.Rect(Root, "spots");
            _labels.Fill();
            int claim = Missions.Claimable(Save, LoginCalendar.Today);
            Spot("gate", "Gatehouse", "Breach map", () => App.Show(new MapScreen()), 0);
            Spot("summon", "Summoning Gate", "Recruit", () => App.Show(new RecruitScreen()), 0);
            Spot("barracks", "Barracks", "Hunters", () => App.Show(new RosterScreen()), Nudges.Barracks(Save));
            Spot("board", "Notice board", "Missions", () => App.Show(new MissionsScreen()), claim);
            if (Ladder.Unlocked(Save))
            {
                int tickets = Ladder.State(Save, LoginCalendar.Today).tickets;
                Spot("arena", "Arena hall", tickets > 0 ? $"{tickets} tickets" : "Rival guilds", () => App.Show(new ArenaScreen()), 0);
            }
            if (Expeditions.Unlocked(Save))
            {
                int back = Expeditions.ReadyCount(Save, Energy.Now()), away = Expeditions.State(Save).trips.Count;
                string sub = back > 0 ? $"{back} back from trips" : away > 0 ? $"Expeditions · {away} out" : "Expeditions";
                Spot("house", "Lantern House", sub, () => App.Show(new ExpeditionsScreen()), back);
            }
            else Spot("house", "Lantern House", DistrictsLine(districts), null, 0);
            PlaceSpots();

            Chrome.TopBar(Root, Save, "Lantern House", null, energy: true);
            Side();
            NextBreach();
            WhatNext(claim);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
            Greet();
        }

        public override void Back() => App.Show(new TitleScreen());

        static string DistrictsLine(int cleared) => cleared <= 0 ? "Kai's guild"
            : cleared >= GameData.Districts.Length ? "Kaelport is safe"
            : cleared == 1 ? "1 district safe" : $"{cleared} districts safe";

        /// <summary>Kai and the team stand in the street in front of the hall.</summary>
        void Team()
        {
            var keys = Save.team.Where(k => !string.IsNullOrEmpty(k)).Take(4).ToList();
            if (keys.Count == 0) keys.Add("kai");
            float[] xs = { -1.6f, 1.6f, -4.4f, 4.4f };
            float[] zs = { 6.6f, 6.6f, 7.8f, 7.8f };
            for (int i = 0; i < keys.Count; i++)
            {
                var go = new GameObject("hunter-" + keys[i]);
                go.transform.SetParent(World, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Chrome.KeyBody(keys[i]);
                sr.color = Color.Lerp(Color.white, _arena.UnitTint, 0.35f);
                float h = sr.sprite != null ? sr.sprite.bounds.size.y : 1;
                float s = h > 0.01f ? 2.6f / h : 1;
                go.transform.localScale = Vector3.one * s;
                var at = new Vector3(xs[i], 0, zs[i]);
                go.transform.position = at;
                _team.Add((go.transform, at, i * 1.7f));
            }
        }

        /// <summary>A label button that stays over its building as the camera drifts. A count shows rewards or new hunters waiting.</summary>
        void Spot(string key, string title, string sub, Action open, int badge)
        {
            if (!_arena.Spots.TryGetValue(key, out var world)) return;
            var panel = Ui.Panel(_labels, new Color(0.05f, 0.04f, 0.05f, 0.82f), "spot-" + key);
            var rt = panel.rectTransform;
            rt.AtC(0.5f, 0.5f, 0, 0, 300, 104);
            var edge = Ui.Image(panel.transform, Art.Pixel, (open != null ? Palette.SurgeGold : Palette.Amber).WithA(0.7f), "edge");
            edge.rectTransform.Strip(false, 0, 4);
            var t = Ui.Text(panel.transform, title, 32, Palette.Parchment, TextAnchor.MiddleCenter, true);
            t.rectTransform.AtC(0.5f, 0.5f, 0, 18, 290, 44);
            var st = Ui.Text(panel.transform, sub, 24, open != null ? Palette.SurgeCore : Palette.TextDim, TextAnchor.MiddleCenter);
            st.rectTransform.AtC(0.5f, 0.5f, 0, -22, 290, 36);
            if (badge > 0)
            {
                var dot = Ui.Image(panel.transform, Art.Circle, Palette.Hex("#F87171"), "badge");
                dot.rectTransform.AtC(1, 1, -6, -6, 46, 46);
                dot.gameObject.AddComponent<Pulse>();
                var n = Ui.Text(dot.transform, badge.ToString(), 26, Palette.Parchment, TextAnchor.MiddleCenter, true);
                n.rectTransform.Fill();
            }
            if (open != null) panel.Tappable(() => { Sfx.Play(Sfx.Click, 0.6f); open(); });
            _placed.Add((rt, world));
        }

        void Side()
        {
            bool ready = LoginCalendar.Ready;
            var daily = Ui.Button(Root, ready ? "Daily ●" : "Daily", () => LoginCalendar.Open(), ready ? Ui.Style.Primary : Ui.Style.Secondary, 30);
            daily.GetComponent<RectTransform>().At(1, 0, -24, 520, 200, 84);
            var set = Ui.Button(Root, "Settings", () => App.Show(new SettingsScreen(() => new HomeScreen())), Ui.Style.Ghost, 28);
            set.GetComponent<RectTransform>().At(1, 0, -24, 616, 200, 76);
            var shop = Ui.Button(Root, "Shard Shop", () => App.Show(new ShardShopScreen()), Ui.Style.Secondary, 28);
            shop.GetComponent<RectTransform>().At(0, 0, 24, 520, 220, 84);
            var help = Ui.Button(Root, "Handbook", () => App.Show(new HandbookScreen(() => new HomeScreen())), Ui.Style.Ghost, 28);
            help.GetComponent<RectTransform>().At(0, 0, 24, 616, 220, 76);
        }

        RectTransform _next;

        /// <summary>The big button: straight into the next breach the guild hasn't cleared.</summary>
        void NextBreach()
        {
            int total = GameData.Districts.Length * GameData.BreachesPerDistrict;
            Button b;
            if (Save.cleared >= total)
                b = Ui.Button(Root, "Breach map", () => App.Show(new MapScreen()), Ui.Style.Primary, 44);
            else
            {
                int d = Save.cleared / GameData.BreachesPerDistrict, br = Save.cleared % GameData.BreachesPerDistrict;
                bool boss = br == GameData.BreachesPerDistrict - 1;
                var label = $"{(boss ? "Boss" : "Next breach")} · {GameData.Districts[d].name} {d + 1}-{br + 1}";
                // The first breach of a district opens with its story scene, as it does from the map.
                b = Ui.Button(Root, label, () =>
                {
                    if (br == 0) CutsceneScreen.PlayOnce(Story.OpeningId(d), () => new BattleScreen(d, br));
                    else App.Show(new BattleScreen(d, br));
                }, boss ? Ui.Style.Danger : Ui.Style.Primary, 40);
            }
            _next = b.GetComponent<RectTransform>();
            _next.AtC(0.5f, 0, 0, 290, 900, 130);
        }

        /// <summary>One line over the big button naming the most useful thing to do next. Tapping it goes there.</summary>
        void WhatNext(int claim)
        {
            var next = Nudges.WhatNext(Save, claim, LoginCalendar.Ready);
            var pill = Ui.Panel(Root, new Color(0.05f, 0.04f, 0.05f, 0.82f), "what-next");
            pill.rectTransform.AtC(0.5f, 0, 0, 402, 900, 64);
            var t = Ui.Text(pill.transform, $"<color=#F5B83D>NEXT</color>  {next.text}  ›", 28, Palette.Parchment, TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill(16, 0, 16, 0);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 28;
            pill.Tappable(() =>
            {
                Sfx.Play(Sfx.Click, 0.6f);
                switch (next.where)
                {
                    case Nudges.Where.Daily: LoginCalendar.Open(); break;
                    case Nudges.Where.Missions: App.Show(new MissionsScreen()); break;
                    case Nudges.Where.Barracks: App.Show(new RosterScreen()); break;
                    default: App.Show(new MapScreen()); break;
                }
            });
        }

        /// <summary>First visit: the guide. Every day after: the login calendar, until today's reward is claimed.</summary>
        void Greet()
        {
            if (Guide.Once(Guide.HomeIntro, "Welcome to the Lantern House",
                "This is your guild's home. Tap a building to recruit, train your hunters or read the notice board. The big button takes you to the next breach.",
                _next, done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (Guide.NextTip(() => { if (LoginCalendar.Ready) LoginCalendar.Open(); })) return;
            if (LoginCalendar.Ready) LoginCalendar.Open();
        }

        public override void Tick(float dt)
        {
            _t += dt;
            var pos = CamPos + new Vector3(Mathf.Sin(_t * 0.16f) * 0.9f, Mathf.Sin(_t * 0.1f) * 0.25f, 0);
            var look = CamLook + new Vector3(Mathf.Sin(_t * 0.16f) * 0.4f, 0, 0);
            App.SetCameraPose(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            _arena?.Tick(dt, Array.Empty<UnitView>());
            var cam = App.I.Cam;
            foreach (var (t, home, phase) in _team)
            {
                if (!t) continue;
                // Billboards face the camera and breathe.
                if (cam) t.rotation = Quaternion.LookRotation(t.position - cam.transform.position, Vector3.up);
                float s = Mathf.Sin(_t * 1.6f + phase);
                t.position = home + Vector3.up * (0.03f * s);
            }
            PlaceSpots();
        }

        void PlaceSpots()
        {
            if (_labels == null) return;
            foreach (var (rt, world) in _placed)
                if (rt && App.WorldToRect(world, _labels, out var p)) rt.anchoredPosition = p;
        }
    }
}
