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
        Arena _arena;
        RectTransform _labels;
        readonly List<(RectTransform rt, Vector3 world)> _placed = new List<(RectTransform, Vector3)>();
        readonly List<TeamMember> _team = new List<TeamMember>();
        float _t;

        // Camera: the player orbits (yaw, a full 360°), tilts (pitch) and zooms (distance);
        // after they let go it glides back to the front team shot.
        float _yaw, _pitch = HometownLayout.PitchAt(HometownLayout.StartDistance), _dist = HometownLayout.StartDistance, _idle = 99;
        bool _touching;
        RectTransform _card;

        // Tap-a-hunter focus: the camera glides to a close-up of one hunter and their card
        // opens once it arrives. _focusK blends the orbit pivot from the square to the hunter.
        TeamMember _focus;
        Vector3 _focusPivot = HometownLayout.Pivot;
        float _focusDist = HometownLayout.FocusDistance, _focusK;
        bool _focusCardShown;

        sealed class TeamMember
        {
            public string key;
            public Transform root;
            public Hunter3D model;
            public float phase;
            public Vector3 home;
            public bool billboard;
        }

        protected override void Build()
        {
            int districts = Mathf.Clamp(Save.cleared / GameData.BreachesPerDistrict, 0, GameData.Districts.Length);
            var (pos, rot) = HometownLayout.CameraPose(_yaw, _pitch, _dist);
            App.Camera3D(pos, pos + rot * Vector3.forward * 20, HometownLayout.HFov);
            _arena = Arena.Hometown(World, districts);
            Team();

            // Drag anywhere on the street to orbit and tilt the camera, pinch to zoom, tap a hunter to step closer.
            var pad = Ui.Image(FullRoot, Art.Pixel, new Color(0, 0, 0, 0), "camera-pad");
            pad.rectTransform.Fill();
            // Ui.Image defaults raycastTarget off; the pad IS the street's input surface, so turn it
            // back on — without this the EventSystem never sees it and no drag or tap ever lands.
            pad.raycastTarget = true;
            var cam = pad.gameObject.AddComponent<HomeCameraPad>();
            cam.Swing = dx => { TakeControl(); _yaw += dx * 0.12f; _idle = 0; };
            cam.Tilt = dy => { TakeControl(); _pitch = Mathf.Clamp(_pitch - dy * 0.05f, HometownLayout.MinPitch, HometownLayout.MaxPitch); _idle = 0; };
            cam.Zoom = k =>
            {
                if (_focus != null) _focusDist = Mathf.Clamp(_focusDist * k, HometownLayout.FocusMin, HometownLayout.FocusMax);
                else _dist = Mathf.Clamp(_dist * k, HometownLayout.CloseDistance, HometownLayout.WideDistance);
                _idle = 0;
            };
            cam.Hold = on => { _touching = on; if (on) _idle = 0; };
            cam.Tap = TapStreet;

            var top = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.55f), "shade-top");
            top.rectTransform.Strip(true, 0, 360);
            top.raycastTarget = false;
            var bottom = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.8f), "shade-bottom");
            var brt = bottom.rectTransform.Strip(false, 0, 720);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0, 360);
            brt.localScale = new Vector3(1, -1, 1);
            bottom.raycastTarget = false;

            _labels = Ui.Rect(Root, "spots");
            _labels.Fill();
            int claim = Missions.Claimable(Save, LoginCalendar.Today);
            Spot("gate", "Gatehouse", "Breach map", () => App.Show(new WorldMapScreen()), 0);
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
            Rail();
            NextBreach();
            WhatNext(claim);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
            Greet();
            CatchUp();
        }

        /// <summary>Things the player earned but missed: a first Echo bind when the game was closed on the result screen,
        /// and finished missions paid when the day changed.</summary>
        void CatchUp()
        {
            if (Tutorial.Active(Save)) return;
            var lines = Progression.BindMissed(Save, new Rng(DateTime.Now.Ticks & 0x7fffffff))
                .Select(d => $"{GameData.Districts[d].bossName}'s echo joined your hunters").ToList();
            var late = Missions.TakeLate(Save, LoginCalendar.Today);
            var pay = new List<string>();
            if (late.crystals > 0) pay.Add($"{late.crystals} crystals");
            if (late.gold > 0) pay.Add($"{late.gold:N0} gold");
            if (late.refills > 0) pay.Add(late.refills > 1 ? $"{late.refills} energy refills" : "an energy refill");
            if (pay.Count > 0) lines.Add("Yesterday's missions: " + string.Join(", ", pay));
            if (lines.Count == 0) return;
            App.Persist();
            Chrome.Toast(string.Join("\n", lines.Take(3)), Palette.Gold);
        }

        public override void Back() => App.Show(new TitleScreen());

        static string DistrictsLine(int cleared) => cleared <= 0 ? "Sera's guild"
            : cleared >= GameData.Districts.Length ? "Kaelport is safe"
            : cleared == 1 ? "1 district safe" : $"{cleared} districts safe";

        /// <summary>
        /// Hero Square: the team stands in an arc at the front of the square on soft glow rings, as 3D models
        /// where the hunter has one and as their painted card where not. Spacing comes from each model's own
        /// width (<see cref="HometownLayout.TeamSpots"/>), so new models drop in without moving anything here.
        /// </summary>
        void Team()
        {
            var keys = Save.team.Where(k => !string.IsNullOrEmpty(k)).Take(4).ToList();
            if (keys.Count == 0) keys.Add("kai");
            float height = HometownLayout.TeamHeight;
            var widths = new float[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                var m = new TeamMember { key = keys[i], phase = i * 1.7f };
                var go = new GameObject("hunter-" + keys[i]);
                go.transform.SetParent(World, false);
                m.root = go.transform;
                if (!keys[i].StartsWith("echo:") && Hunter3D.Has(keys[i]))
                {
                    m.model = new Hunter3D(m.root, keys[i], Chrome.KeyColor(keys[i]), height);
                    var skin = Skins.Get(Art.LookOf(keys[i]));
                    if (skin != null) m.model.Wear(skin);
                    widths[i] = WidthOf(m.model.Renderers);
                }
                else
                {
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = Chrome.KeyBody(keys[i]);
                    sr.color = Color.Lerp(Color.white, _arena.UnitTint, 0.35f);
                    float h = sr.sprite != null ? sr.sprite.bounds.size.y : 1;
                    go.transform.localScale = Vector3.one * (h > 0.01f ? height * 0.85f / h : 1);
                    m.billboard = true;
                    widths[i] = sr.sprite != null ? sr.sprite.bounds.size.x * go.transform.localScale.x * 0.7f : HometownLayout.FallbackWidth;
                }
                _team.Add(m);
            }
            var spots = HometownLayout.TeamSpots(widths);
            for (int i = 0; i < _team.Count; i++)
            {
                var m = _team[i];
                m.home = spots[i];
                m.root.position = spots[i];
                Ring(spots[i], Mathf.Max(widths[i], 1.2f) * 1.25f, Chrome.KeyColor(m.key));
            }
            FaceCamera();
        }

        static float WidthOf(List<Renderer> renderers)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in renderers)
            {
                if (!r || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return HometownLayout.FallbackWidth;
            // Models face forward with arms and weapons out, so the narrower side is closer to their footprint.
            return Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) + 0.4f, 1.0f, 3.2f);
        }

        /// <summary>A soft light ring on the ground under a hunter, in their colour mixed with moon gold.</summary>
        void Ring(Vector3 at, float size, Color tint)
        {
            var go = new GameObject("glow-ring");
            go.transform.SetParent(World, false);
            go.transform.position = at + Vector3.up * 0.03f;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Glow;
            sr.color = Color.Lerp(Palette.Gold, tint, 0.4f).WithA(0.55f);
            float w = sr.sprite != null ? sr.sprite.bounds.size.x : 1;
            go.transform.localScale = Vector3.one * (w > 0.01f ? size / w : 1);
        }

        void FaceCamera()
        {
            var cam = App.I.Cam;
            if (!cam) return;
            foreach (var m in _team)
            {
                if (!m.root) continue;
                var d = cam.transform.position - m.root.position; d.y = 0;
                if (d.sqrMagnitude < 0.01f) continue;
                // Cards face the camera straight on; models turn to it.
                m.root.rotation = m.billboard ? Quaternion.LookRotation(-d) : Quaternion.LookRotation(d);
            }
        }

        /// <summary>A drag on the street takes the camera back from a hunter close-up.</summary>
        void TakeControl()
        {
            _focus = null;
            _focusCardShown = false;
        }

        /// <summary>Glides the camera in on one hunter; their card opens once the camera arrives.</summary>
        void FocusOn(TeamMember m)
        {
            CloseCard();
            _focus = m;
            _focusPivot = m.home + Vector3.up * HometownLayout.FocusHeight;
            _focusDist = HometownLayout.FocusDistance;
            _focusCardShown = false;
            _idle = 0;
        }

        /// <summary>Leaves the close-up and starts the glide back to the team shot at once.</summary>
        void LeaveFocus()
        {
            TakeControl();
            _idle = HometownLayout.GlideDelay;
        }

        /// <summary>Closing the card also steps the camera back to the team shot.</summary>
        void DismissCard()
        {
            CloseCard();
            if (_focus != null) LeaveFocus();
        }

        /// <summary>A tap on the street: the nearest team hunter on screen gets the camera's focus.
        /// Tapping the focused hunter again, or empty street, steps back to the team shot.</summary>
        void TapStreet(Vector2 screen)
        {
            var cam = App.I.Cam;
            if (!cam) return;
            TeamMember best = null;
            float bestD = Screen.height * 0.09f;
            foreach (var m in _team)
            {
                var p = cam.WorldToScreenPoint(m.home + Vector3.up * HometownLayout.TeamHeight * 0.5f);
                if (p.z <= 0) continue;
                // Hunters are tall, so a tap anywhere up the body counts.
                float dx = Mathf.Abs(p.x - screen.x), dy = Mathf.Abs(p.y - screen.y);
                float d = Mathf.Max(dx, dy * 0.45f);
                if (d < bestD) { bestD = d; best = m; }
            }
            if (best != null)
            {
                Sfx.Play(Sfx.Click, 0.6f);
                if (best == _focus && _card == null) LeaveFocus();
                else FocusOn(best);
            }
            else if (_card != null) DismissCard();
            else if (_focus != null) LeaveFocus();
        }

        /// <summary>A glass card for one hunter: level, rank, type and power, with a way to their gear.</summary>
        void Card(string key)
        {
            CloseCard();
            var shade = Ui.Image(Root, Art.Pixel, new Color(0, 0, 0, 0), "card-shade");
            shade.rectTransform.Fill();
            shade.Tappable(DismissCard);
            _card = shade.rectTransform;
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "hunter-card");
            panel.rectTransform.AtC(0.5f, 0, 0, 640, 860, 330);
            panel.Tappable(() => { });
            var portrait = Ui.Image(panel.transform, Chrome.KeyRound(key), Color.white, "portrait");
            portrait.preserveAspect = true;
            portrait.rectTransform.AtC(0, 0.5f, 120, 30, 180, 180);
            var ring = Ui.Image(portrait.transform, Art.CircleRing, Palette.Gold.WithA(0.85f), "ring");
            ring.rectTransform.Fill(-6, -6, -6, -6);
            var tb = Icons.TypeBadgeFor(panel.transform, key);
            if (tb) tb.rectTransform.AtC(0, 0.5f, 184, -34, 56, 56);
            int level = Progression.LevelOf(Save, key);
            string type = GameData.TypeOf(key).ToString();
            Ui.Title(panel.transform, GameData.UnitName(key), 48, Palette.Gold, TextAnchor.MiddleLeft).rectTransform.AtC(0, 1, 500, -60, 560, 64);
            Ui.Text(panel.transform, $"Level {level} · Rank {GameData.RankOf(level)} · {type}", 28, Palette.TextMain, TextAnchor.MiddleLeft)
                .rectTransform.AtC(0, 1, 500, -116, 560, 40);
            Ui.Text(panel.transform, $"Power <color=#F2C86B>{Progression.Power(Save, key):N0}</color>", 28, Palette.TextDim, TextAnchor.MiddleLeft)
                .rectTransform.AtC(0, 1, 500, -160, 560, 40);
            var gear = Ui.Button(panel.transform, "Gear", () => App.Show(new HunterScreen(key, 2)), Ui.Style.Primary, 30);
            gear.GetComponent<RectTransform>().AtC(0, 0, 330, 60, 200, 76);
            var more = Ui.Button(panel.transform, "Details", () => App.Show(new HunterScreen(key, 0)), Ui.Style.Secondary, 30);
            more.GetComponent<RectTransform>().AtC(0, 0, 550, 60, 200, 76);
            var close = Ui.Button(panel.transform, "✕", DismissCard, Ui.Style.Ghost, 30);
            close.GetComponent<RectTransform>().AtC(1, 1, -50, -50, 72, 72);
        }

        void CloseCard()
        {
            if (_card) UnityEngine.Object.Destroy(_card.gameObject);
            _card = null;
        }

        /// <summary>A round glass pin that stays over its building as the camera moves. A count shows rewards or new hunters waiting.</summary>
        void Spot(string key, string title, string sub, Action open, int badge)
        {
            if (!_arena.Spots.TryGetValue(key, out var world)) return;
            var pin = Ui.Rect(_labels, "pin-" + key);
            pin.AtC(0.5f, 0.5f, 0, 0, 240, 170);
            var disc = Ui.Image(pin, Art.Circle, Palette.Glass.WithA(0.85f), "disc");
            disc.rectTransform.AtC(0.5f, 1, 0, -48, 96, 96);
            var edge = Ui.Image(disc.transform, Art.CircleRing, (open != null ? Palette.Gold : Palette.GlassEdge).WithA(open != null ? 0.85f : 0.4f), "edge");
            edge.rectTransform.Fill();
            var icon = Ui.Image(disc.transform, Icons.Get(HometownLayout.PinIcon(key)), open != null ? Palette.Gold : Palette.TextDim, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Fill(20, 20, 20, 20);
            var label = Ui.Panel(pin, Palette.NavyDeep.WithA(0.72f), "label");
            label.rectTransform.AtC(0.5f, 0, 0, 34, 240, 68);
            var t = Ui.Text(label.transform, title, 26, Palette.TextMain, TextAnchor.MiddleCenter, true);
            t.rectTransform.AtC(0.5f, 0.5f, 0, 12, 232, 34);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 26;
            var st = Ui.Text(label.transform, sub, 20, open != null ? Palette.GoldLight : Palette.TextDim, TextAnchor.MiddleCenter);
            st.rectTransform.AtC(0.5f, 0.5f, 0, -16, 232, 28);
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 14; st.resizeTextMaxSize = 20;
            if (badge > 0)
            {
                var dot = Ui.Image(disc.transform, Art.Circle, Palette.Bad, "badge");
                dot.rectTransform.AtC(1, 1, 0, 0, 40, 40);
                dot.gameObject.AddComponent<Pulse>();
                var n = Ui.Text(dot.transform, badge.ToString(), 22, Palette.TextMain, TextAnchor.MiddleCenter, true);
                n.rectTransform.Fill();
            }
            if (open != null)
            {
                Action go = () => { Sfx.Play(Sfx.Click, 0.6f); open(); };
                disc.Tappable(go);
                label.Tappable(go);
            }
            _placed.Add((pin, world));
        }

        /// <summary>The right rail: round glass buttons for Daily, Shard Shop, Handbook and Settings.</summary>
        void Rail()
        {
            bool ready = LoginCalendar.Ready;
            float y = RailBottom;
            RailButton("sys-daily", "Daily", () => LoginCalendar.Open(), ready, ref y);
            RailButton("sys-shard-shop", "Shop", () => App.Show(new ShardShopScreen()), false, ref y);
            RailButton("sys-handbook", "Handbook", () => App.Show(new HandbookScreen(() => new HomeScreen())), false, ref y);
            RailButton("sys-settings", "Settings", () => App.Show(new SettingsScreen(() => new HomeScreen())), false, ref y);
        }

        void RailButton(string icon, string label, Action open, bool dot, ref float y)
        {
            var b = Ui.Rect(Root, "rail-" + label.ToLowerInvariant());
            b.AtC(1, 0, -78, y, 130, 140);
            var disc = Ui.Image(b, Art.Circle, Palette.Glass.WithA(0.8f), "disc");
            disc.rectTransform.AtC(0.5f, 1, 0, -50, 100, 100);
            var edge = Ui.Image(disc.transform, Art.CircleRing, Palette.GlassEdge.WithA(0.45f), "edge");
            edge.rectTransform.Fill();
            var ic = Ui.Image(disc.transform, Icons.Get(icon), Palette.TextMain, "icon");
            ic.preserveAspect = true;
            ic.rectTransform.Fill(24, 24, 24, 24);
            var t = Ui.Text(b, label, 22, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.AtC(0.5f, 0, 0, 16, 130, 30);
            if (dot)
            {
                var d = Ui.Image(disc.transform, Art.Circle, Palette.Bad, "dot");
                d.rectTransform.AtC(1, 1, -8, -8, 24, 24);
                d.gameObject.AddComponent<Pulse>();
            }
            disc.Tappable(() => { Sfx.Play(Sfx.Click, 0.6f); open(); });
            _railTop = y + RailButtonH * 0.5f;
            y += RailStep;
        }

        /// <summary>The rail's first button centre (from the bottom of the safe area), its spacing and button height.</summary>
        public const float RailBottom = 760, RailStep = 142, RailButtonH = 140, RailX = 78, RailW = 130;
        /// <summary>Pins stay below the top bar and above the "Next" line over the big button.</summary>
        public const float PinTopClear = 140, PinBottomClear = 460, PinW = 240, PinH = 170;
        // Four rail buttons; Rail() sets the real top, but the first PlaceSpots() runs before it.
        float _railTop = RailBottom + 3 * RailStep + RailButtonH * 0.5f;

        RectTransform _next;

        /// <summary>The big button: straight into the next breach the guild hasn't cleared.</summary>
        void NextBreach()
        {
            int total = GameData.Districts.Length * GameData.BreachesPerDistrict;
            // Follows the Normal story until it is done, then the tier picked on the Kaelport map.
            var tier = Save.cleared < total ? Difficulty.Normal : Difficulties.Selected(Save);
            int done = Difficulties.Cleared(Save, tier);
            Button b;
            if (done >= total)
                b = Ui.Button(Root, "Breach map", () => App.Show(new WorldMapScreen()), Ui.Style.Primary, 44);
            else
            {
                int d = done / GameData.BreachesPerDistrict, br = done % GameData.BreachesPerDistrict;
                bool boss = br == GameData.BreachesPerDistrict - 1;
                // The button names the fight and what it costs: a first clear never takes energy.
                int cost = Energy.CostFor(Save, d, br, tier);
                string costLine = cost > 0 ? $"{cost} energy" : "First clear is free";
                string where = tier == Difficulty.Normal ? "" : $" · {Difficulties.Name(tier)}";
                var label = $"{(boss ? "Boss" : tier == Difficulty.Normal ? "Next breach" : "Next")} · {GameData.Districts[d].name} {d + 1}-{br + 1}{where}\n<size=26>{costLine}</size>";
                // The first breach of a district opens with its story scene, as it does from the map (Normal only).
                b = Ui.Button(Root, label, () =>
                {
                    if (br == 0 && tier == Difficulty.Normal) CutsceneScreen.PlayOnce(Story.OpeningId(d), () => new BattleScreen(d, br));
                    else App.Show(new BattleScreen(d, br, null, tier));
                }, boss ? Ui.Style.Danger : Ui.Style.Primary, 40);
            }
            _next = b.GetComponent<RectTransform>();
            _next.AtC(0.5f, 0, 0, 290, 860, 150);
        }

        /// <summary>One line over the big button naming the most useful thing to do next. Tapping it goes there.</summary>
        void WhatNext(int claim)
        {
            var next = Nudges.WhatNext(Save, claim, LoginCalendar.Ready);
            var pill = Ui.Image(Root, Art.Pill, Palette.Glass.WithA(0.8f), "what-next");
            pill.rectTransform.AtC(0.5f, 0, 0, 414, 860, 64);
            var pe = Ui.Image(pill.transform, Art.PillEdge, Palette.GlassEdge.WithA(0.3f), "edge");
            pe.rectTransform.Fill();
            pe.raycastTarget = false;
            var t = Ui.Text(pill.transform, $"<color=#F2C86B>Next</color>  {next.text}  ›", 28, Palette.TextMain, TextAnchor.MiddleCenter, true);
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
                "This is your guild's home. Drag to turn all the way around the square, drag up or down to tilt, and pinch to zoom right in on your team. Tap a pin to recruit, train your hunters or read the notice board, or tap a hunter to step closer and see their card. The big button takes you to the next breach.",
                _next, done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (Guide.NextTip(() => { if (LoginCalendar.Ready) LoginCalendar.Open(); })) return;
            if (LoginCalendar.Ready) LoginCalendar.Open();
        }

        /// <summary>Capture tests only: holds the orbit (yaw, pitch, distance) so each angle of the square
        /// can be photographed; null in the game, where the camera glides back to the team.</summary>
        public static (float yaw, float pitch, float dist)? HeldPose;

        public override void Tick(float dt)
        {
            _t += dt;
            if (HeldPose is { } held) { _yaw = held.yaw; _pitch = held.pitch; _dist = held.dist; _idle = 0; }
            bool focusing = _focus != null;
            if (!_touching)
            {
                _idle += dt;
                // A focus glide starts at once; the team shot waits out the glide delay after a drag.
                if (focusing || _idle > HometownLayout.GlideDelay)
                {
                    float k = 1 - Mathf.Exp(-dt * (focusing ? 2.6f : 1.6f));
                    _yaw = Mathf.Lerp(_yaw, _yaw + Mathf.DeltaAngle(_yaw, 0), k);
                    _pitch = Mathf.Lerp(_pitch, focusing ? HometownLayout.FocusPitch : HometownLayout.PitchAt(HometownLayout.StartDistance), k);
                    _dist = Mathf.Lerp(_dist, focusing ? _focusDist : HometownLayout.StartDistance, k);
                }
            }
            _focusK = Mathf.MoveTowards(_focusK, focusing ? 1f : 0f, dt * 2.2f);
            if (focusing && _focusK > 0.9f && !_focusCardShown && _card == null)
            {
                _focusCardShown = true;
                Card(_focus.key);
            }
            // A slow breath of movement when nobody is touching and no hunter is in focus, as before.
            float sway = focusing || _focusK > 0.01f ? 0f : Mathf.Clamp01((_idle - HometownLayout.GlideDelay) / 3f);
            float yawNow = _yaw + Mathf.Sin(_t * 0.16f) * 2.2f * sway;
            var rot = Quaternion.Euler(_pitch, yawNow, 0);
            float blend = _focusK * _focusK * (3f - 2f * _focusK);
            var pivot = Vector3.Lerp(HometownLayout.Pivot, _focusPivot, blend);
            // The orbit distance is fitted to the square until the close-up fully takes over.
            float d = _focusK > 0.99f ? _dist : Mathf.Min(_dist, HometownLayout.MaxDistanceAt(yawNow, _pitch));
            var pos = pivot - rot * Vector3.forward * d;
            pos += Vector3.up * (Mathf.Sin(_t * 0.1f) * 0.2f * sway);
            App.SetCameraPose(pos, rot);
            _arena?.Tick(dt, Array.Empty<UnitView>());
            FaceCamera();
            foreach (var m in _team)
            {
                if (!m.root) continue;
                if (m.model != null) m.model.Tick(_t + m.phase, 0);
                else m.root.position = m.home + Vector3.up * (0.03f * Mathf.Sin(_t * 1.6f + m.phase));
            }
            PlaceSpots();
        }

        readonly List<ScreenLayout.Box> _pinBoxes = new List<ScreenLayout.Box>();
        readonly List<RectTransform> _pinRects = new List<RectTransform>();
        readonly ScreenLayout.Box[] _railBox = new ScreenLayout.Box[1];

        /// <summary>
        /// Puts each pin over its building, then nudges the pins so none sits under the right rail
        /// and none covers another (Subarna, 2026-12-15: the side buttons covered the notice board).
        /// </summary>
        void PlaceSpots()
        {
            if (_labels == null) return;
            _pinBoxes.Clear(); _pinRects.Clear();
            var r = _labels.rect;
            float w = r.width, h = r.height;
            foreach (var (rt, world) in _placed)
            {
                if (!rt) continue;
                bool on = App.WorldToRect(world, _labels, out var p);
                if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
                if (!on) continue;
                // A pin whose building has swung off screen leaves with it rather than sticking to the edge.
                if (Mathf.Abs(p.x) > (w + PinW) * 0.5f || Mathf.Abs(p.y) > (h + PinH) * 0.5f) { rt.anchoredPosition = p; continue; }
                _pinBoxes.Add(new ScreenLayout.Box(p.x, p.y, PinW, PinH));
                _pinRects.Add(rt);
            }
            var bounds = new ScreenLayout.Box(0, (PinBottomClear - PinTopClear) * 0.5f, w + PinW, h - PinTopClear - PinBottomClear);
            float railLo = RailBottom - RailButtonH * 0.5f, railHi = Mathf.Max(_railTop, railLo + RailButtonH);
            var rail = new ScreenLayout.Box(w * 0.5f - RailX, -h * 0.5f + (railLo + railHi) * 0.5f, RailW, railHi - railLo);
            _railBox[0] = rail;
            var placed = ScreenLayout.Declutter(_pinBoxes, _railBox, bounds);
            for (int i = 0; i < placed.Length; i++) _pinRects[i].anchoredPosition = new Vector2(placed[i].x, placed[i].y);
        }
    }

    /// <summary>
    /// The invisible layer behind the home screen buttons: one finger drags to orbit and tilt the
    /// camera, two fingers (or the mouse wheel) zoom, and a tap that did not move is passed on as a tap.
    /// Unity only starts a drag past its drag threshold, so a small wobble still counts as a tap.
    /// </summary>
    public sealed class HomeCameraPad : MonoBehaviour,
        UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler,
        UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler,
        UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action<float> Swing;
        public Action<float> Tilt;
        public Action<float> Zoom;
        public Action<bool> Hold;
        public Action<Vector2> Tap;
        float _pinch = -1;
        int _down;

        /// <summary>Screen pixels to reference pixels, so a swipe swings the same on every phone.</summary>
        static float Scale => 1920f / Mathf.Max(1, Screen.height);

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { _down++; Hold?.Invoke(true); }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { _down = Mathf.Max(0, _down - 1); if (_down == 0) Hold?.Invoke(false); }
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) { }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (Input.touchCount >= 2) return;
            Swing?.Invoke(e.delta.x * Scale);
            Tilt?.Invoke(e.delta.y * Scale);
        }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e) { }
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.dragging || Input.touchCount >= 2) return;
            Tap?.Invoke(e.position);
        }

        void Update()
        {
            if (Input.touchCount == 2)
            {
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (_pinch > 0 && d > 1) Zoom?.Invoke(_pinch / d);
                _pinch = d;
            }
            else _pinch = -1;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) Zoom?.Invoke(1 - wheel * 0.08f);
        }

        void OnDisable() { if (_down > 0) { _down = 0; Hold?.Invoke(false); } }
    }
}
