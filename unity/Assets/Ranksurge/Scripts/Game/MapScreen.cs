using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// District map: the district itself in 3D, seen from above, with four breaches along a glowing route
    /// (the fourth is the boss), district tabs and the daily quest.
    /// </summary>
    public sealed class MapScreen : GameScreen
    {
        int _district;
        // Breaches stand on the district's ground, nearest first; the boss is furthest away.
        static readonly Vector3[] Nodes = { new Vector3(-2.4f, 0, 3f), new Vector3(2.6f, 0, 7.5f), new Vector3(-2.0f, 0, 12f), new Vector3(1.0f, 0, 17.5f) };
        static readonly Vector3 CamPos = new Vector3(0, 14, -8), CamLook = new Vector3(0, 0, 8);
        const float CamHFov = 36f;
        Arena _arena;
        RectTransform _nodeLayer;
        readonly List<(RectTransform rt, Vector3 world)> _placed = new List<(RectTransform, Vector3)>();
        float _t;

        public MapScreen(int district = -1) { _district = district; }

        protected override void Build()
        {
            if (_district < 0) _district = Mathf.Clamp(Save.cleared / GameData.BreachesPerDistrict, 0, GameData.Districts.Length - 1);
            App.Camera3D(CamPos, CamLook, CamHFov);
            _arena = new Arena(World, _district, map: true);

            // Darken the top and bottom so the bars and the info panel read over the scene.
            var top = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.55f), "shade-top");
            top.rectTransform.Strip(true, 0, 420);
            top.raycastTarget = false;
            var bottom = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.7f), "shade-bottom");
            var brt = bottom.rectTransform.Strip(false, 0, 640);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0, 320);
            brt.localScale = new Vector3(1, -1, 1);
            bottom.raycastTarget = false;

            _nodeLayer = Ui.Rect(Root, "nodes");
            _nodeLayer.Fill();
            DrawPath();
            for (int b = 0; b < GameData.BreachesPerDistrict; b++) Node(_nodeLayer, b);
            PlaceNodes();

            Chrome.TopBar(Root, Save, "Kaelport", () => App.Show(new HomeScreen()), energy: true);
            Tabs();
            Info();
            DailyButton();
            Chrome.BottomNav(Root, Chrome.Tab.Map);
            Greet();
        }

        public override void Back() => App.Show(new HomeScreen());

        /// <summary>First visit: the guide. Every day after: the login calendar, until today's reward is claimed.</summary>
        void Greet()
        {
            var first = _nodeLayer.Find("breach0") as RectTransform;
            if (Guide.Once(Guide.MapIntro, "Welcome to Kaelport, Hunter",
                "Breaches are tearing open all over the city. Tap the glowing breach to choose your team and start your first fight.",
                first, done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (Save.cleared >= 1 && Guide.Once(Guide.AfterFirstWin, "First breach sealed",
                "Breaches pay out crystals and gold. Spend crystals in Summon to recruit new hunters, then set your team of four in Hunters.",
                done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (_arenaButton != null && Guide.Once(Guide.ArenaIntro, "The arena is open",
                "Rival guilds are waiting. You get 5 arena tickets a day: win to climb from Bronze to Surge and earn crystals.",
                _arenaButton.GetComponent<RectTransform>(), done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (Guide.NextTip(() => { if (LoginCalendar.Ready) LoginCalendar.Open(); })) return;
            if (LoginCalendar.Ready) LoginCalendar.Open();
        }

        Button _arenaButton;

        void DailyButton()
        {
            bool ready = LoginCalendar.Ready;
            var b = Ui.Button(Root, ready ? "Daily ●" : "Daily", () => LoginCalendar.Open(), ready ? Ui.Style.Primary : Ui.Style.Secondary, 30);
            b.GetComponent<RectTransform>().At(1, 0, -24, 420, 200, 84);
            var set = Ui.Button(Root, "Settings", () => App.Show(new SettingsScreen(() => new MapScreen())), Ui.Style.Ghost, 28);
            set.GetComponent<RectTransform>().At(1, 0, -24, 516, 200, 76);
            if (Ladder.Unlocked(Save))
            {
                int tickets = Ladder.State(Save, LoginCalendar.Today).tickets;
                var arena = _arenaButton = Ui.Button(Root, tickets > 0 ? $"Arena {tickets}" : "Arena", () => App.Show(new ArenaScreen()), tickets > 0 ? Ui.Style.Primary : Ui.Style.Secondary, 30);
                arena.GetComponent<RectTransform>().At(1, 0, -24, 612, 200, 84);
            }
        }

        public override void Tick(float dt)
        {
            _t += dt;
            // A slow drift over the district keeps the scene alive.
            var pos = CamPos + new Vector3(Mathf.Sin(_t * 0.18f) * 1.1f, Mathf.Sin(_t * 0.11f) * 0.3f, 0);
            var look = CamLook + new Vector3(Mathf.Sin(_t * 0.18f) * 0.5f, 0, 0);
            App.SetCameraPose(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            _arena?.Tick(dt, System.Array.Empty<UnitView>());
            PlaceNodes();
        }

        /// <summary>Keeps each breach marker on its spot in the 3D district as the camera drifts.</summary>
        void PlaceNodes()
        {
            if (_nodeLayer == null) return;
            foreach (var (rt, world) in _placed)
                if (rt && App.WorldToRect(world, _nodeLayer, out var p)) rt.anchoredPosition = p;
        }

        void Tabs()
        {
            var bar = Ui.Rect(Root, "districts").Strip(true, -136, 96, 12);
            int n = GameData.Districts.Length;
            for (int i = 0; i < n; i++)
            {
                int d = i;
                bool open = Save.cleared >= d * GameData.BreachesPerDistrict;
                bool on = d == _district;
                // Moonlit: the open district is a gold pill, the others glass pills with a thin edge.
                var tab = Ui.Image(bar, Art.Pill, on ? Palette.Gold : open ? Palette.Glass.WithA(0.8f) : Palette.Glass.WithA(0.45f), "tab" + d);
                if (!on) { var te = Ui.Image(tab.transform, Art.PillEdge, Palette.GlassEdge.WithA(open ? 0.3f : 0.15f), "edge"); te.rectTransform.Fill(); }
                tab.rectTransform.anchorMin = new Vector2(d / (float)n, 0); tab.rectTransform.anchorMax = new Vector2((d + 1) / (float)n, 1);
                tab.rectTransform.offsetMin = new Vector2(4, 0); tab.rectTransform.offsetMax = new Vector2(-4, 0);
                var rank = GameData.Districts[d].rank;
                var t = Ui.Text(tab.transform, open ? $"{rank}\n<size=20>{GameData.Districts[d].name}</size>" : "—\n<size=20>Locked</size>", 30,
                    on ? Palette.GoldInk : open ? Palette.Rank(rank) : Palette.TextDim, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill(4, 2, 4, 2);
                if (open) { var di = Ui.Image(tab.transform, Icons.District(GameData.Districts[d].id), Color.white, "district-icon"); di.preserveAspect = true; di.rectTransform.At(0, 1, 2, -2, 34, 34); }
                t.lineSpacing = 0.8f;
                if (open && !on) tab.Tappable(() => App.Show(new MapScreen(d)));
                else if (!open) tab.Tappable(() => Chrome.Toast($"Clear {GameData.Districts[d - 1].name} to open this district"));
            }
        }

        void Info()
        {
            var d = GameData.Districts[_district];
            var panel = Ui.Panel(Root, Palette.NavyDeep.WithA(0.62f), "info");
            panel.rectTransform.At(0.5f, 0, 0, 190, 1020, 210);
            var name = Ui.Text(panel.transform, $"{d.name}  <color={RankHex(d.rank)}>Rank {d.rank}</color>", 44, Palette.GoldLight, TextAnchor.UpperLeft, true).Shadowed();
            name.rectTransform.Fill(30, 100, 30, 20);
            var blurb = Ui.Text(panel.transform, d.blurb ?? $"Boss: {d.bossName}", 26, Palette.TextMain, TextAnchor.UpperLeft);
            blurb.rectTransform.Fill(30, 60, 30, 80);
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            int clears = Save.daily.day == today ? Save.daily.clears : 0;
            bool claimed = Save.daily.day == today && Save.daily.claimed;
            var q = Ui.Text(panel.transform, claimed ? "Daily quest done" : $"Daily quest: clear {Breach.DailyQuestBreaches} breaches  {Math.Min(clears, Breach.DailyQuestBreaches)}/{Breach.DailyQuestBreaches}  <color=#7DD3FC>+{Breach.DailyQuestCrystals} ◆</color>",
                26, claimed ? Palette.Heal : Palette.TextDim, TextAnchor.LowerLeft, true);
            q.rectTransform.Fill(30, 18, 30, 140);
            var power = Ui.Text(panel.transform, $"Team power\n<size=44><color=#F2C86B>{Progression.TeamPower(Save):N0}</color></size>", 24, Palette.TextDim, TextAnchor.UpperRight, true);
            power.rectTransform.Fill(600, 60, 30, 20);
        }

        static string RankHex(string r) => "#" + ColorUtility.ToHtmlStringRGB(Palette.Rank(r));

        void DrawPath()
        {
            for (int b = 0; b + 1 < Nodes.Length; b++)
            {
                var a = Nodes[b]; var c = Nodes[b + 1];
                bool lit = Progression.IsBreachCleared(Save, _district, b);
                int dots = 8;
                for (int i = 1; i < dots; i++)
                {
                    var p = Vector3.Lerp(a, c, i / (float)dots);
                    _arena.PathDot(p, lit ? Palette.SurgeGold : Palette.Hex("#3A3A40"), lit ? 1.6f : 0f);
                }
            }
            for (int b = 0; b < Nodes.Length; b++)
            {
                bool boss = b == Nodes.Length - 1;
                bool open = Progression.IsBreachOpen(Save, _district, b);
                bool cleared = Progression.IsBreachCleared(Save, _district, b);
                var color = !open ? Palette.Hex("#4B4B55") : cleared ? Palette.Heal : boss ? Palette.HpEnemy : Palette.SurgeGold;
                bool next = open && !cleared;
                _arena.Beacon(Nodes[b], color, next ? 3f : open ? 1.6f : 0.3f, next, boss ? 4.5f : next ? 3.5f : 1.6f);
            }
        }

        void Node(RectTransform nodes, int b)
        {
            bool boss = b == GameData.BreachesPerDistrict - 1;
            bool open = Progression.IsBreachOpen(Save, _district, b);
            bool cleared = Progression.IsBreachCleared(Save, _district, b);
            bool next = open && !cleared;
            float size = boss ? 200 : 150;
            var root = Ui.Rect(nodes, "breach" + b);
            root.AtC(0.5f, 0.5f, 0, 0, size, size);
            // The marker floats just above its beacon's base.
            _placed.Add((root, Nodes[b] + Vector3.up * (boss ? 1.6f : 1.1f)));

            if (next)
            {
                var halo = Ui.Image(root, Art.Glow, (boss ? Palette.HpEnemy : Palette.Gold).WithA(0.75f), "halo");
                halo.rectTransform.Fill(-90, -90, -90, -90);
                halo.gameObject.AddComponent<Pulse>();
            }
            var ring = Ui.Image(root, Art.Circle, !open ? Palette.TextMuted.WithA(0.7f) : boss ? Palette.HpEnemy : Palette.Gold, "ring");
            ring.rectTransform.Fill();
            var face = Ui.Image(root, boss ? Art.MonsterRound(GameData.Districts[_district].bossMonsterId, true) : Art.Circle, boss ? Color.white : Palette.Navy, "face");
            face.rectTransform.Fill(8, 8, 8, 8);
            face.preserveAspect = true;
            if (!open && boss) face.color = new Color(0.3f, 0.3f, 0.3f, 1);
            if (!boss)
            {
                var num = Ui.Text(root, $"{_district + 1}-{b + 1}", 46, open ? Palette.GoldLight : Palette.TextDim, TextAnchor.MiddleCenter, true).Shadowed();
                num.rectTransform.Fill();
            }
            if (cleared)
            {
                var tick = Ui.Image(root, Art.Circle, Palette.Heal, "cleared");
                tick.rectTransform.At(1, 0, 6, -6, 54, 54);
                var mark = Ui.Text(tick.transform, "✓", 36, Palette.GoldInk, TextAnchor.MiddleCenter, true);
                mark.rectTransform.Fill();
            }
            var label = Ui.Text(root, boss ? GameData.Districts[_district].bossName : $"Lv {GameData.BreachLevel(_district, b)}", 30, Palette.TextMain, TextAnchor.MiddleCenter, true)
                .Outlined(new Color(0, 0, 0, 0.9f), 2);
            label.rectTransform.AtC(0.5f, 0, 0, -30, 400, 46);
            int bb = b;
            ring.Tappable(() =>
            {
                if (!open) { Chrome.Toast("Clear the breach before this one first"); return; }
                new BreachSheet(Root, Save, _district, bb).Open();
            });
            ring.raycastTarget = true;
        }
    }

    /// <summary>Gently pulses a UI element's scale and alpha.</summary>
    public sealed class Pulse : MonoBehaviour
    {
        Graphic _g; float _a;
        void Awake() { _g = GetComponent<Graphic>(); _a = _g != null ? _g.color.a : 1; }
        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
            transform.localScale = Vector3.one * (0.92f + 0.12f * k);
            if (_g != null) { var c = _g.color; c.a = _a * (0.55f + 0.45f * k); _g.color = c; }
        }
    }

    /// <summary>The panel before a fight: enemies, rewards, the team, oaths and Fight.</summary>
    public sealed class BreachSheet
    {
        readonly RectTransform _root;
        readonly PlayerSave _s;
        readonly int _d, _b;
        readonly HashSet<OathId> _oaths = new HashSet<OathId>();

        public BreachSheet(RectTransform root, PlayerSave s, int d, int b) { _root = root; _s = s; _d = d; _b = b; }

        public void Open()
        {
            var shade = Ui.Image(_root, Art.Pixel, Palette.NavyDeep.WithA(0.7f), "sheet");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            shade.Tappable(Close);

            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.At(0.5f, 0, 0, 0, 1080, 1320);
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<Button>(); // swallow taps so they don't close the sheet
            var edge = Ui.Image(panel.transform, Art.Pixel, Palette.Gold.WithA(0.5f), "edge");
            edge.rectTransform.Strip(true, 0, 3, 40);

            bool boss = _b == GameData.BreachesPerDistrict - 1;
            var d = GameData.Districts[_d];
            int level = GameData.BreachLevel(_d, _b);
            var title = Ui.Text(panel.transform, boss ? $"Boss  {d.bossName}" : $"Breach {_d + 1}-{_b + 1}", 56, boss ? Palette.HpEnemy : Palette.GoldLight, TextAnchor.MiddleLeft, true).Shadowed();
            title.rectTransform.Strip(true, -30, 80, 50);
            var sub = Ui.Text(panel.transform, $"{d.name} · {Arena.StageName(_d, _b)} · Enemy level {level}", 32, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.Strip(true, -110, 50, 50);

            // Enemies
            var enemies = Breach.Enemies(_d, _b);
            var row = Ui.Rect(panel.transform, "enemies").Strip(true, -180, 180, 50);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                var f = Ui.Image(row, Art.Circle, e.boss ? Palette.HpEnemy : Palette.Hex("#7F1D1D"), "e" + i);
                f.rectTransform.At(0, 0.5f, i * 190, 0, 160, 160);
                var pic = Ui.Image(f.transform, Art.MonsterRound(e.id, e.boss), Color.white, "pic");
                pic.rectTransform.Fill(6, 6, 6, 6); pic.preserveAspect = true;
                var lv = Ui.Text(f.transform, $"<color={Affinities.Hex(GameData.TypeOf(e.id))}>●</color> Lv {e.level}", 24, Palette.TextMain, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
                lv.rectTransform.AtC(0.5f, 0, 0, 8, 160, 34);
            }
            // Which types hit these enemies hard: helps pick the team.
            var foeTypes = enemies.Select(x => GameData.TypeOf(x.id)).Where(a => !Affinities.IsNeutral(a)).Distinct().ToList();
            if (foeTypes.Count > 0)
            {
                var tip = Ui.Text(panel.transform, "Strong here: " + string.Join("  ", foeTypes.Select(a => $"<color={Affinities.Hex(Affinities.WeakTo(a))}>● {Affinities.WeakTo(a)}</color>")), 26, Palette.TextDim, TextAnchor.MiddleRight, true);
                tip.rectTransform.Strip(true, -110, 50, 50);
            }

            // Rewards
            var rw = Breach.Rewards(level, !Progression.IsBreachCleared(_s, _d, _b));
            string crystalsPart = rw.crystals > 0 ? $"<color=#7DD3FC>◆ {rw.crystals}</color>   " : "";
            var rewards = Ui.Text(panel.transform, $"Rewards  {crystalsPart}<color=#F2C86B>● {rw.gold:N0}</color>   {rw.xp} XP   + gear drops", 32, Palette.TextMain, TextAnchor.MiddleLeft, true);
            rewards.rectTransform.Strip(true, -380, 60, 50);
            // Replays cost energy; a first clear is free.
            int cost = Energy.CostFor(_s, _d, _b);
            var energyLine = Ui.Text(panel.transform, cost > 0 ? $"<color=#FACC15>{cost} energy</color> per run" : "First clear: no energy", 30, Palette.TextDim, TextAnchor.MiddleRight, true);
            energyLine.rectTransform.Strip(true, -320, 50, 50);

            // Team
            var teamLabel = Ui.Text(panel.transform, $"Your team · power {Progression.TeamPower(_s):N0}", 32, Palette.TextDim, TextAnchor.MiddleLeft, true);
            teamLabel.rectTransform.Strip(true, -460, 50, 50);
            var team = Ui.Rect(panel.transform, "team").Strip(true, -520, 170, 50);
            for (int i = 0; i < _s.team.Count; i++)
            {
                var key = _s.team[i];
                var f = Ui.Image(team, Art.Circle, string.IsNullOrEmpty(key) ? new Color(1, 1, 1, 0.1f) : Chrome.KeyColor(key), "m" + i);
                f.rectTransform.At(0, 0.5f, i * 190, 0, 160, 160);
                if (string.IsNullOrEmpty(key)) { var plus = Ui.Text(f.transform, "+", 70, Palette.TextDim); plus.rectTransform.Fill(); continue; }
                var pic = Ui.Image(f.transform, Chrome.KeyRound(key), Color.white, "pic");
                pic.rectTransform.Fill(6, 6, 6, 6); pic.preserveAspect = true;
                var lv = Ui.Text(f.transform, $"Lv {Progression.LevelOf(_s, key)}", 24, Palette.TextMain, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
                lv.rectTransform.AtC(0.5f, 0, 0, 8, 160, 34);
            }
            var edit = Ui.Button(team, "Edit team", () => App.I.Show(new RosterScreen()), Ui.Style.Secondary, 30);
            edit.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 190, 90);

            // Oaths
            var oathLabel = Ui.Text(panel.transform, "Oaths: take a restriction for more attack", 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
            oathLabel.rectTransform.Strip(true, -710, 50, 50);
            int k = 0;
            foreach (var o in Oaths.All.Values)
            {
                var oath = o;
                var chip = Ui.Panel(panel.transform, new Color(1, 1, 1, 0.07f), "oath");
                chip.rectTransform.Strip(true, -770 - k * 100, 88, 50);
                var t = Ui.Text(chip.transform, $"<b>{o.name}</b>  <color=#FCA5A5>+{o.attackBonus:P0} attack</color>\n<size=24>{o.description}</size>", 30, Palette.TextMain, TextAnchor.MiddleLeft);
                t.rectTransform.Fill(24, 0, 24, 0);
                chip.Tappable(() =>
                {
                    if (!_oaths.Remove(oath.id)) _oaths.Add(oath.id);
                    chip.color = _oaths.Contains(oath.id) ? Palette.Bad.WithA(0.75f) : new Color(1, 1, 1, 0.07f);
                });
                k++;
            }

            var fight = Ui.Button(panel.transform, boss ? "Face the boss" : "Fight", () => Fight(), boss ? Ui.Style.Danger : Ui.Style.Primary, 52);
            if (Progression.IsBreachCleared(_s, _d, _b))
            {
                // Cleared before: fight it again several times on Auto, with one loot screen at the end.
                fight.GetComponent<RectTransform>().AtC(0.5f, 0, -250, 110, 460, 140);
                var rep = Ui.Text(panel.transform, "Repeat on Auto", 26, Palette.TextDim, TextAnchor.MiddleCenter, true);
                rep.rectTransform.AtC(0.5f, 0, 261, 216, 480, 40);
                var choices = Progression.RepeatChoices(_s);
                float step = 500f / choices.Length;
                for (int i = 0; i < choices.Length; i++)
                {
                    int n = choices[i];
                    var b = Ui.Button(panel.transform, "×" + n, () => { Close(); Repeat(_root, _s, _d, _b, n, _oaths.ToList()); }, Ui.Style.Secondary, 40);
                    b.GetComponent<RectTransform>().AtC(0.5f, 0, 20 + step * (i + 0.5f), 110, step - 16, 140);
                }
            }
            else fight.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 110, 640, 140);
            App.I.StartCoroutine(Tween.Value(0.25f, x => { if (panel) panel.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-600, 0, x)); }, Ease.OutCubic));
        }
        /// <summary>
        /// Checks the stash has room for what the chain could drop, then runs it. When it might not, the player
        /// can bulk salvage first or go ahead with the extras turned into gold.
        /// </summary>
        public static void Repeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths)
        {
            long now = Energy.Now();
            int need = Energy.Cost(d, b) * times;
            if (Energy.Amount(s, now) < need)
            {
                EnergySheet.Short(s, need, times, Progression.RunsAffordable(s, d, b, now), n => Repeat(root, s, d, b, n, oaths));
                return;
            }
            int free = Progression.StashFree(s), could = Progression.MaxDropsPerRun(d, b) * times;
            if (free >= could) { RunRepeat(root, s, d, b, times, oaths); return; }
            string body = free == 0
                ? "Your stash is full, so new drops will turn into gold. Echo-forged, Relic and duo pieces are always kept."
                : $"Your stash has {free} free space{(free > 1 ? "s" : "")}, and this run could drop up to {could}. Drops past the limit turn into gold. Echo-forged, Relic and duo pieces are always kept.";
            Chrome.Dialog("Stash nearly full", body, "Go ahead", () => RunRepeat(root, s, d, b, times, oaths),
                "Bulk salvage", () => BulkSalvageSheet.Open(s));
        }

        static void RunRepeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths)
        {
            RepeatOutcome r;
            try { r = Progression.RepeatBreach(s, d, b, times, System.DateTime.Now.Ticks & 0x7fffffff, oaths, System.DateTime.Now.ToString("yyyy-MM-dd")); }
            catch (RulesException e) { Chrome.Toast(e.Message); return; }
            App.I.Persist();
            Sfx.Play(r.wins > 0 ? Sfx.Victory : Sfx.Defeat, 0.8f);
            RepeatResult.Open(root, s, d, b, times, oaths, r);
        }

        /// <summary>True when the player can afford this fight; otherwise shows the energy dialog. First clears are free.</summary>
        public static bool EnoughForReplay(PlayerSave s, int d, int b)
        {
            int cost = Energy.CostFor(s, d, b);
            if (cost <= 0 || Energy.Amount(s, Energy.Now()) >= cost) return true;
            EnergySheet.Short(s, cost, 1, 0, _ => { });
            return false;
        }

        /// <summary>A district's first breach plays its opening scene the first time.</summary>
        void Fight()
        {
            int d = _d, b = _b; var oaths = _oaths;
            if (!EnoughForReplay(_s, d, b)) return;
            if (b == 0) CutsceneScreen.PlayOnce(Story.OpeningId(d), () => new BattleScreen(d, b, oaths));
            else App.I.Show(new BattleScreen(d, b, oaths));
        }
    }

}
