using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Home: the team, as live 3D models, in a part of Kaelport they have freed, with the next breach torn open in the sky.
    /// Tap a hunter to step close, then drag to turn them, pinch to come nearer, or tap a face to swap them
    /// (plans/2026-12-24-dark-screens-build.md).
    /// </summary>
    public sealed class HomeScreen : GameScreen
    {
        const float HFov = 26f, Height = 1.9f, Pitch = 4f, Across = 3.35f, DockH = 610, FeetUp = 400, Bench = 5;
        const string PlaceKey = "ranksurge.home-place";

        Arena _arena;
        Transform _stage;
        readonly HunterStage[] _team = new HunterStage[Progression.TeamSize];
        RectTransform _ui, _next, _arenaDoor;
        /// <summary>The team slot being looked at, or -1 for the whole team.</summary>
        int _close = -1;
        float _t, _in, _near = 1;
        (Vector3 pos, Quaternion rot) _wide, _tight;

        // ---------- places ----------

        /// <summary>Old Market is home from the start; every district freed adds one.</summary>
        static int Places(PlayerSave s) => Mathf.Clamp(s.cleared / GameData.BreachesPerDistrict, 1, GameData.Districts.Length);
        /// <summary>The place picked, or the newest one.</summary>
        public static int PlaceOf(PlayerSave s) { int p = PlayerPrefs.GetInt(PlaceKey, -1), n = Places(s); return p >= 0 && p < n ? p : n - 1; }

        public static bool Freed(PlayerSave s, int d) => d < Places(s);
        public static void MakeHome(int d) { PlayerPrefs.SetInt(PlaceKey, d); PlayerPrefs.Save(); }

        void Move()
        {
            PlayerPrefs.SetInt(PlaceKey, (PlaceOf(Save) + 1) % Places(Save));
            App.Show(new HomeScreen());
        }

        // ---------- the scene ----------

        protected override void Build()
        {
            _stage = new GameObject("home").transform;
            _stage.SetParent(World, false);
            int place = PlaceOf(Save);
            Stand();
            Aim();
            App.Camera3D(_wide.pos, _wide.pos + _wide.rot * Vector3.forward, HFov);
            _arena = new Arena(_stage, place, stage: 0, backdrop: Art.StageBackdrop(GameData.Districts[place].id, 0));
            var pad = Ui.Image(FullRoot, Art.Pixel, Color.clear, "turn-pad");
            pad.rectTransform.Fill();
            pad.raycastTarget = true;
            var cam = pad.gameObject.AddComponent<HomeCameraPad>();
            cam.Swing = dx => { if (_close >= 0) _team[_close].Turned -= dx * 0.35f; };
            cam.Zoom = k => { if (_close >= 0) ZoomTo(_near * k); };
            cam.Tap = TapScreen;
            var top = Ui.Image(FullRoot, Art.GradientV, Rift.Ink.WithA(0.75f), "shade-top");
            top.rectTransform.Strip(true, 0, 520);
            _ui = Ui.Rect(Root, "home-ui").Fill();
            CatchUp(); // before drawing: what it hands over can finish a goal, and Home counts those
            Refresh();
            if (!NightPost()) Greet();
            CloudSync.Visit();
        }

        public override void Close() => CameraBackdrop.Live = null;

        /// <summary>Two in front, two a step behind, close together like a team. Fewer hunters move to the middle.</summary>
        static Vector3 Spot(int nth, int of) =>
            of == 1 ? Vector3.zero : of == 3 ? (nth == 0 ? Vector3.zero : new Vector3(nth == 1 ? -0.98f : 0.98f, 0, 0.8f))
            : nth < 2 ? new Vector3(nth == 0 ? -0.46f : 0.46f, 0, 0) : new Vector3(nth == 2 ? -1.24f : 1.24f, 0, 0.9f);

        void Stand()
        {
            var full = Enumerable.Range(0, Progression.TeamSize).Where(i => !string.IsNullOrEmpty(Save.team[i])).ToList();
            var feet = new List<Vector3>();
            for (int i = 0; i < _team.Length; i++)
            {
                int nth = full.IndexOf(i);
                var key = nth < 0 ? null : Save.team[i];
                if (_team[i]?.Key != key) { _team[i]?.Remove(); _team[i] = key == null ? null : new HunterStage(_stage, key, Height, Vector3.zero, i * 1.7f, 1.5f); }
                if (_team[i] == null) continue;
                _team[i].Root.position = Spot(nth, full.Count);
                feet.Add(_team[i].Root.position);
            }
            if (feet.Count == 0) feet.Add(Vector3.zero);
            // The painting is hung so its open floor lies under these feet.
            CameraBackdrop.Live = feet;
        }

        /// <summary>The whole team above the main button, and one hunter above the panel, on any phone shape.</summary>
        void Aim()
        {
            float tall = FullRoot.rect.height, low = Root.anchorMin.y * tall + Root.offsetMin.y;
            float tan = Mathf.Tan(HFov * 0.5f * Mathf.Deg2Rad), away = Across / 2 / tan;
            var rot = Quaternion.Euler(Pitch, 0, 0);
            _wide = (new Vector3(0, (tall / 2 - low - FeetUp) * Across / 1080, 0) - rot * Vector3.forward * away, rot);
            _tight = HunterStage.Look(Height, tall, low + DockH + 30, 330, _near, HFov);
            if (_close >= 0 && _team[_close] != null) _tight.pos += _team[_close].Root.position;
        }

        void ZoomTo(float near) { _near = Mathf.Clamp(near, 0.45f, 1.1f); Aim(); }

        public override void Tick(float dt)
        {
            _t += dt;
            _arena?.Tick(dt, Array.Empty<UnitView>());
            _in = Mathf.MoveTowards(_in, _close >= 0 ? 1 : 0, dt * 3.2f);
            float k = _in * _in * (3 - 2 * _in);
            App.SetCameraPose(Vector3.Lerp(_wide.pos, _tight.pos, k), _wide.rot);
            foreach (var h in _team) h?.Tick(_t);
        }

        // ---------- stepping close ----------

        void TapScreen(Vector2 at)
        {
            if (_close >= 0 || !App.Cam) return;
            int best = -1;
            float near = Screen.width * 0.13f;
            for (int i = 0; i < _team.Length; i++)
            {
                if (_team[i] == null) continue;
                var p = App.Cam.WorldToScreenPoint(_team[i].Root.position + Vector3.up * Height * 0.5f);
                // Hunters are tall, so a tap anywhere up the body counts.
                float d = Mathf.Max(Mathf.Abs(p.x - at.x), Mathf.Abs(p.y - at.y) * 0.3f);
                if (d < near) { near = d; best = i; }
            }
            if (best >= 0) { Sfx.Play(Sfx.Click, 0.6f); StepClose(best); }
        }

        public void StepClose(int slot)
        {
            if (_team[slot] == null) return;
            _close = slot; _near = 1;
            _team[slot].Turned = 0;
            for (int i = 0; i < _team.Length; i++) _team[i]?.Root.gameObject.SetActive(i == slot);
            Aim(); Refresh();
        }

        void StepBack()
        {
            if (_close >= 0 && _team[_close] != null) _team[_close].Turned = 0;
            _close = -1;
            foreach (var h in _team) h?.Root.gameObject.SetActive(true);
            Aim(); Refresh();
        }

        public override void Back() { if (_close >= 0) StepBack(); else Chrome.LeaveGame(); }

        void Swap(string key)
        {
            var t = Save.team.ToList(); t[_close] = key;
            string was = Save.team[_close];
            if (!Chrome.Try(() => Progression.SetTeam(Save, t))) return;
            Stand();
            StepClose(_close);
            _team[_close].Cheer();
            Chrome.Toast($"{Rift.First(key)} is in for {Rift.First(was)}");
        }

        // ---------- what is drawn over it ----------

        void Refresh()
        {
            Ui.Clear(_ui);
            if (_close >= 0) { CloseUp(); return; }
            Kai();
            Rift.Purse(_ui, Save);
            float roof = 1190; // above the back row's heads and raised weapons
            float room = _ui.rect.height - 160 - roof - 132;
            Tear(-160, Mathf.Clamp(room, 380, 700));
            Doors(roof);
            Next();
            Chrome.BottomNav(_ui, Chrome.Tab.Home);
        }

        void Kai()
        {
            var chip = Rift.Panel(_ui, Rift.Ink.WithA(0.78f), "kai");
            chip.rectTransform.At(0, 1, 32, -22, 330, 112);
            var pic = Ui.Rect(chip.transform, "face").At(0, 1, 0, 0, 112, 112);
            Rift.Portrait(pic, "kai", 112, 112);
            Rift.Words(chip.transform, $"Kai, {Save.kai.level}", 44, Rift.Text, TextAnchor.MiddleLeft, true).Fits(28).rectTransform.Fill(130, 0, 16, 0);
            chip.Tappable(() => App.Show(new HunterScreen("kai", 0)));
        }

        /// <summary>The next breach nobody has sealed: Normal first, then the story tier picked on the map. False when all is done.</summary>
        public static bool NextFight(PlayerSave s, out int d, out int b, out Difficulty tier)
        {
            tier = s.cleared < Difficulties.Total ? Difficulty.Normal : Difficulties.Selected(s);
            return WorldMapScreen.NextFight(s, tier, out d, out b);
        }

        void Fight()
        {
            if (NextFight(Save, out int d, out int b, out var tier)) App.Show(new FightScreen(d, b, tier, null, () => App.Show(new HomeScreen())));
            else App.Show(new WorldMapScreen());
        }

        /// <summary>The rip in the sky, with who waits behind it.</summary>
        void Tear(float y, float h)
        {
            bool more = NextFight(Save, out int d, out int b, out var tier);
            var rip = Ui.Rect(_ui, "tear").At(0.5f, 1, 0, y, 1140, h);
            var glow = Ui.Image(rip, Art.Glow, Rift.Go.WithA(0.75f), "glow");
            glow.rectTransform.Fill(-160, -110, -160, -110);
            var cut = Ui.Image(rip, Art.Tear, Color.white, "cut");
            cut.rectTransform.Fill();
            cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var back = Ui.Image(cut.transform, Art.Painted(Art.StageBackdrop(GameData.Districts[d].id, b)), new Color(0.85f, 0.85f, 0.85f), "beyond");
            float wide = back.sprite != null ? back.sprite.rect.height / back.sprite.rect.width : 1.78f;
            back.rectTransform.AtC(0.5f, 0.5f, 0, 0, 1140, 1140 * wide);
            if (more)
            {
                var foe = Breach.Enemies(d, b, tier).OrderByDescending(e => e.boss).First();
                var pic = Ui.Image(cut.transform, Art.MonsterBody(foe.id, foe.boss), Color.white, "foe");
                pic.preserveAspect = true;
                pic.rectTransform.AtC(0.5f, 0.5f, 260, -h * 0.02f, 560, h * 0.96f);
                // A soft dark patch on the left, so the name reads over any painting.
                Ui.Image(cut.transform, Art.Glow, Rift.Ink, "dark").rectTransform.AtC(0.5f, 0.5f, -260, 0, 1100, h * 1.3f);
            }
            var rim = Ui.Image(rip, Art.TearRim, Color.Lerp(Rift.Go, Color.white, 0.35f), "rim");
            rim.rectTransform.Fill();
            var place = GameData.Districts[d];
            bool boss = b == GameData.BreachesPerDistrict - 1;
            string title = !more ? "Kaelport is safe" : boss ? place.bossName : Arena.StageName(d, b);
            string sub = !more ? "Fight any breach again from the map" : $"{place.name}, {(boss ? "last breach" : $"breach {b + 1} of {GameData.BreachesPerDistrict}")}{(tier == Difficulty.Normal ? "" : ", " + Difficulties.Name(tier))}";
            Rift.Head(rip, title, 104, Rift.Text, TextAnchor.LowerLeft).Shadowed(4, 0.8f).Fits(56).rectTransform.At(0, 0.5f, 170, 26, 600, 130);
            Rift.Words(rip, sub, 40, Rift.Text, TextAnchor.UpperLeft, true).Shadowed(3, 0.8f).Fits(30).rectTransform.At(0, 0.5f, 174, -68, 560, 56);
            var tap = Ui.Image(rip, Art.Pixel, Color.clear, "look-through");
            tap.rectTransform.Fill(60, h * 0.12f, 60, h * 0.12f);
            tap.Tappable(Fight);
        }

        /// <summary>Everything else Home leads to, in one row over the team.</summary>
        void Doors(float up)
        {
            var doors = new List<(string label, Color ink, float share, Action open)>();
            if (Places(Save) > 1) doors.Add((GameData.Districts[PlaceOf(Save)].name, Rift.Text, 1.25f, Move));
            int n = Today.Ready(Save, LoginCalendar.Today, Energy.Now());
            if (n > 0) doors.Add((n == 1 ? "1 reward ready" : n + " rewards ready", Rift.Ask, 1.45f, () => App.Show(new TodayScreen())));
            if (Ladder.Unlocked(Save)) doors.Add(("Arena", Rift.Text, 0.8f, () => App.Show(new ArenaScreen())));
            doors.Add(("More", CloudSync.Status == CloudSync.State.Waiting ? Rift.Ask : Rift.Text, 0.75f, More));
            const float gap = 12, side = 32;
            float x = side, all = doors.Sum(q => q.share), wide = 1080 - 2 * side - gap * (doors.Count - 1);
            foreach (var q in doors)
            {
                float w = Mathf.Min(wide * q.share / all, 420 * q.share);
                var b = Rift.Button(_ui, q.label, q.open, 38, Rift.Ink.WithA(0.85f), q.ink).Rt().At(0, 0, x, up, w, 116);
                if (q.label == "Arena") _arenaDoor = b;
                x += w + gap;
            }
        }

        void Next()
        {
            bool more = NextFight(Save, out int d, out int b, out _);
            string sub = !more ? null : b == GameData.BreachesPerDistrict - 1 ? GameData.Districts[d].bossName : Arena.StageName(d, b);
            var go = Rift.Main(_ui, more ? "Next fight" : "Open the map", Fight, sub);
            _next = go.Rt().At(0.5f, 0, 0, 196, 760, 164);
        }

        /// <summary>The places that aren't needed every day.</summary>
        void More()
        {
            Image sheet = null;
            sheet = Rift.Sheet("more", () => Rift.Close(sheet));
            Rift.Header(sheet.transform, "More", null, () => Rift.Close(sheet));
            float y = 210;
            void Row(string icon, string title, string about, Action open, bool lit = false)
            {
                var row = Rift.Panel(sheet.transform, Rift.Box, "row:" + title);
                row.rectTransform.Strip(true, -y, 190, Rift.Side);
                row.Tappable(() => { Rift.Close(sheet); open(); });
                var pic = Ui.Image(row.transform, Icons.Get(icon), Rift.Text, "icon");
                pic.preserveAspect = true;
                pic.rectTransform.At(0, 0.5f, 36, 0, 92, 92);
                Rift.Words(row.transform, title, 48, Rift.Text, TextAnchor.LowerLeft, true).rectTransform.At(0, 1, 168, -26, 760, 64);
                Rift.Words(row.transform, about, 38, lit ? Rift.Ask : Rift.Dim).Fits(30).rectTransform.At(0, 1, 168, -96, 760, 56);
                y += 206;
            }
            Row("sys-shard-shop", "Shop", "Spend shards", () => App.Show(new ShardShopScreen()));
            if (Expeditions.Unlocked(Save))
            {
                int back = Expeditions.ReadyCount(Save, Energy.Now()), away = Expeditions.State(Save).trips.Count;
                Row("sys-expeditions", "Trips", back > 0 ? $"{back} back with rewards" : away > 0 ? $"{away} away" : "Send hunters out for gold", () => App.Show(new ExpeditionsScreen()), back > 0);
            }
            Row("sys-daily", "Daily rewards", LoginCalendar.Ready ? "Today's reward is ready" : "Taken for today", () => LoginCalendar.Open(() => App.Show(new HomeScreen())), LoginCalendar.Ready);
            Row("sys-handbook", "Handbook", "Types, statuses and how things work", () => App.Show(new HandbookScreen(() => new HomeScreen())));
            bool wait = CloudSync.Status == CloudSync.State.Waiting;
            Row("sys-settings", "Settings", wait ? "Cloud save needs an answer" : "Sound, saving and more", () => App.Show(new SettingsScreen(() => new HomeScreen())), wait);
        }

        void CloseUp()
        {
            string key = Save.team[_close];
            Rift.Header(_ui, Rift.First(key), $"{GameData.TypeOf(key)}, level {Progression.LevelOf(Save, key)}, {TeamHelp.Role(key).ToLowerInvariant()}", StepBack);
            TurnButtons(_ui, DockH + 40, () => _team[_close], () => ZoomTo(_near < 0.5f ? 1 : _near - 0.25f));
            var dock = Rift.Dock(_ui, DockH);
            float w = (Rift.Wide - 40) / 3;
            Rift.Button(dock, "Hunter page", () => App.Show(new HunterScreen(key, 0))).Rt().At(0, 1, Rift.Side, -76, w, 132);
            Rift.Button(dock, "Gear", () => App.Show(new GearScreen(key, () => App.Show(new HomeScreen())))).Rt().At(0.5f, 1, 0, -76, w, 132);
            Rift.Button(dock, "Step back", StepBack).Rt().At(1, 1, -Rift.Side, -76, w, 132);
            Rift.Words(dock, "Tap who stands here instead", 40, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -226, 60, Rift.Side);
            var bench = Progression.RosterKeys(Save).Where(k => !Save.team.Contains(k) && !Expeditions.Away(Save, k)).OrderByDescending(k => Progression.Power(Save, k)).ToList();
            int slot = _close;
            const float gap = 14; float face = (Rift.Wide - gap * Bench) / (Bench + 1);
            for (int i = 0; i < Bench && i < bench.Count; i++)
            {
                var who = bench[i];
                var cell = Rift.Panel(dock, Rift.Box, "swap:" + who);
                cell.rectTransform.At(0, 1, Rift.Side + i * (face + gap), -300, face, 232);
                cell.Tappable(() => Swap(who));
                Rift.Portrait(cell.transform, who, face, 176);
                Rift.Words(cell.transform, Rift.First(who), Rift.Small, Rift.Text, TextAnchor.MiddleCenter, true).Fits(24).rectTransform.Strip(false, 4, 48, 4);
            }
            Rift.Button(dock, bench.Count > Bench ? $"All {bench.Count}" : "Team", () => App.Show(new TeamScreen(null, () => App.Show(new HomeScreen()), slot))).Rt().At(1, 1, -Rift.Side, -300, face, 232);
        }

        /// <summary>Turn left, turn right and closer, for whoever would rather tap than drag and pinch.</summary>
        public static void TurnButtons(Transform parent, float up, Func<HunterStage> who, Action closer)
        {
            void One(string sign, string name, float side, float x, float y, Action act)
            {
                var b = Rift.Panel(parent, Rift.Ink.WithA(0.7f), name);
                b.Tappable(act);
                b.rectTransform.At(side, 0, x, y, 124, 124);
                Rift.Head(b.transform, sign, 84, Rift.Text, TextAnchor.MiddleCenter).rectTransform.Fill(0, 8, 0, 0);
            }
            One("‹", "turn-left", 0, 32, up, () => { var h = who(); if (h != null) h.Turned += 45; });
            One("›", "turn-right", 1, -32, up, () => { var h = who(); if (h != null) h.Turned -= 45; });
            One("+", "closer", 1, -32, up + 140, closer);
        }

        // ---------- coming back ----------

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

        /// <summary>The front page, when the player has been away for hours. Also called when the game comes back to the front on this screen.</summary>
        public bool NightPost() => NightPostPage.Show(Save, () => App.Show(new HomeScreen()));

        /// <summary>First visit: the guide, then one tip at a time. The login gift waits on Today.</summary>
        void Greet()
        {
            if (Guide.Once(Guide.HomeIntro, "Welcome home", "Your team stands here. Tap a hunter to step close and turn them. The next breach is open in the sky.", _next)) return;
            if (_arenaDoor != null && Guide.Once(Guide.ArenaIntro, "The arena is open",
                "Rival guilds are waiting. You get 5 arena tickets a day: win to climb from Bronze to Surge and earn crystals.", _arenaDoor)) return;
            Guide.NextTip();
        }
    }
}
