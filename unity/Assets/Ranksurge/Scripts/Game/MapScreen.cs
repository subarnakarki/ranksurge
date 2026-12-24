using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// District map: the district's painted route map with its four breaches on the painted rings
    /// (the fourth is the boss), a small card with the rank, daily quest and team power, and the
    /// daily, settings and arena buttons. Back goes to the Kaelport world map.
    /// </summary>
    public sealed class MapScreen : GameScreen
    {
        int _district;
        readonly Dictionary<int, RectTransform> _nodes = new Dictionary<int, RectTransform>();

        /// <summary>
        /// Where each breach ring is painted on the district's route map (x from the left, y from the
        /// top, as fractions of the painting), in breach order; the last is the boss. Measured from the
        /// 2026-12-14 paintings. Subway-9's route runs down from the station to the cavern mouth, so its
        /// boss is at the bottom; rift-core's lowest ring is the entry, not a breach.
        /// </summary>
        public static readonly Dictionary<string, Vector2[]> Rings = new Dictionary<string, Vector2[]>
        {
            ["old-market"] = new[] { new Vector2(0.44f, 0.885f), new Vector2(0.583f, 0.638f), new Vector2(0.353f, 0.422f), new Vector2(0.506f, 0.203f) },
            ["harbor-7"] = new[] { new Vector2(0.403f, 0.836f), new Vector2(0.606f, 0.630f), new Vector2(0.439f, 0.409f), new Vector2(0.708f, 0.245f) },
            ["subway-9"] = new[] { new Vector2(0.492f, 0.194f), new Vector2(0.744f, 0.427f), new Vector2(0.50f, 0.544f), new Vector2(0.611f, 0.895f) },
            ["skyline"] = new[] { new Vector2(0.625f, 0.870f), new Vector2(0.315f, 0.668f), new Vector2(0.34f, 0.456f), new Vector2(0.588f, 0.387f) },
            ["red-spire"] = new[] { new Vector2(0.486f, 0.875f), new Vector2(0.494f, 0.683f), new Vector2(0.472f, 0.50f), new Vector2(0.436f, 0.320f) },
            ["rift-core"] = new[] { new Vector2(0.686f, 0.711f), new Vector2(0.325f, 0.570f), new Vector2(0.686f, 0.445f), new Vector2(0.50f, 0.320f) },
            ["hollow-sun"] = new[] { new Vector2(0.369f, 0.864f), new Vector2(0.611f, 0.664f), new Vector2(0.29f, 0.487f), new Vector2(0.58f, 0.376f) },
        };

        /// <summary>Breach marker sizes on the painted map: about the size of the painted rings.</summary>
        public const float NodeSize = 130f, BossSize = 170f;
        /// <summary>How wide a spot's name label is.</summary>
        public const float LabelWidth = 400f;
        /// <summary>How far a node's label reaches below the node.</summary>
        public const float LabelDrop = 51f;
        /// <summary>Room the route needs from the safe area's bottom and top: bar, the biggest node, its label and a margin.</summary>
        public const float PadBottom = PaintedMap.NavBar + BossSize * 0.5f + LabelDrop + 10, PadTop = PaintedMap.TopBar + StripH + BossSize * 0.5f + 10;
        /// <summary>
        /// The glass strip under the top bar that holds the rank, daily quest, team power and the Arena,
        /// Daily and Settings buttons, so none of them floats over the painted route (UI fixes plan 1.0, fix 5).
        /// StripH includes a small gap below it.
        /// </summary>
        public const float StripH = 150, StripPanelH = 140;

        public MapScreen(int district = -1) { _district = district; }

        /// <summary>The district to play next on the selected story tier.</summary>
        public static int CurrentDistrict(PlayerSave s) =>
            Mathf.Clamp(Difficulties.Cleared(s, Difficulties.Selected(s)) / GameData.BreachesPerDistrict, 0, GameData.Districts.Length - 1);

        Difficulty Tier => Difficulties.Selected(Save);

        protected override void Build()
        {
            if (_district < 0) _district = CurrentDistrict(Save);
            var d = GameData.Districts[_district];
            var rings = Rings.TryGetValue(d.id, out var r) ? r : Rings["old-market"];

            // A spot needs room for its marker and the label under it above the nav, and the boss marker under the top bar.
            var map = PaintedMap.Make(FullRoot, Root, Art.MapArt(d.id), rings, PadBottom, PadTop);

            // Darken the top and bottom so the bars read over the painting.
            var top = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.5f), "shade-top");
            top.rectTransform.Strip(true, 0, 300);
            top.raycastTarget = false;
            var bottom = Ui.Image(FullRoot, Art.GradientV, Palette.NavyDeep.WithA(0.55f), "shade-bottom");
            var brt = bottom.rectTransform.Strip(false, 0, 300);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0, 150);
            brt.localScale = new Vector3(1, -1, 1);
            bottom.raycastTarget = false;

            for (int b = 0; b < GameData.BreachesPerDistrict && b < rings.Length; b++)
                Node(map.Spot(rings[b], "spot" + b), b);

            Chrome.TopBar(Root, Save, Tier == Difficulty.Normal ? d.name : $"{d.name} · {Difficulties.Name(Tier)}", () => App.Show(new WorldMapScreen()), energy: true);
            Strip();
            Chrome.BottomNav(Root, Chrome.Tab.Map);
            Greet();
        }

        public override void Back() => App.Show(new WorldMapScreen());

        /// <summary>First visit: the guide. Every day after: the login calendar, until today's reward is claimed.</summary>
        void Greet()
        {
            if (Tutorial.Step(Save) == TutorialStep.Hook) { Hook(); return; }
            _nodes.TryGetValue(0, out var first);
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
                _arenaButton, done: () => { if (LoginCalendar.Ready) LoginCalendar.Open(); }))
                return;
            if (Guide.NextTip(() => { if (LoginCalendar.Ready) LoginCalendar.Open(); })) return;
            if (LoginCalendar.Ready) LoginCalendar.Open();
        }

        RectTransform _arenaButton;

        /// <summary>
        /// The tutorial's last step: the boss silhouette at stage 4, then the login calendar with Day 7's S-rank ticket.
        /// Closing or claiming the calendar ends the guide and free play begins.
        /// </summary>
        void Hook()
        {
            _nodes.TryGetValue(GameData.BreachesPerDistrict - 1, out var boss);
            var d = GameData.Districts[_district];
            var stages = _nodes.Values.ToList();
            TutorialPrompt.Show("kai", $"That shadow at stage 4 is the {d.bossName}. Clear the breaches before it and he's ours.", boss, () =>
            {
                LoginCalendar.Open(() =>
                {
                    Tutorial.FinishHook(Save, TutorialFlow.Pacing, TutorialFlow.Now);
                    TutorialFlow.MarkCoveredGuides(Save);
                    App.Persist();
                });
                var day7 = Root.Find("login/panel/day" + (LoginRewards.Days - 1)) as RectTransform;
                TutorialPrompt.Show("sera", "Log in each day. Day 7 gives an S-rank ticket: one S-rank hunter, guaranteed.", day7, AutoClaim, top: true);
            }, avoid: stages);
        }

        /// <summary>AutoPlay: claims today's login reward once the calendar's prompt closes.</summary>
        void AutoClaim()
        {
            if (!TutorialFlow.AutoPlay) return;
            var claim = Root.Find("login/panel/button:Claim day " + (LoginRewards.NextDay(Save) + 1));
            var close = Root.Find("login/panel/button:Close");
            var b = (claim ? claim : close)?.GetComponent<Button>();
            if (b) App.StartCoroutine(TutorialFlow.After(1.5f, () => { if (b) b.onClick.Invoke(); }));
        }

        /// <summary>
        /// One glass strip under the top bar: the district's rank, today's quest and team power on the
        /// left, round Arena, Daily and Settings buttons on the right. Replaces the side buttons and the
        /// left card that sat over the painted route (Subarna, 2026-12-15).
        /// </summary>
        void Strip()
        {
            var d = GameData.Districts[_district];
            var panel = Ui.Panel(Root, Palette.NavyDeep.WithA(0.62f), "info");
            panel.rectTransform.At(0.5f, 1, 0, -PaintedMap.TopBar - 4, 1040, StripPanelH);
            var edge = Ui.Image(panel.transform, Art.Pixel, Palette.GlassEdge.WithA(0.35f), "edge");
            edge.rectTransform.Strip(false, 0, 2, 24);
            edge.raycastTarget = false;

            var rank = Ui.Text(panel.transform, $"<size=22>Rank</size>\n<color={RankHex(d.rank)}>{d.rank}</color>", 46, Palette.TextDim, TextAnchor.MiddleCenter, true).Shadowed();
            rank.rectTransform.At(0, 0.5f, 14, 0, 100, StripPanelH - 16);
            rank.lineSpacing = 0.8f;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            int clears = !CalendarDay.IsNew(Save.daily.day, today) ? Save.daily.clears : 0;
            bool claimed = !CalendarDay.IsNew(Save.daily.day, today) && Save.daily.claimed;
            var q = Ui.Text(panel.transform, claimed ? "Daily quest done" : $"Daily quest {Math.Min(clears, Breach.DailyQuestBreaches)}/{Breach.DailyQuestBreaches}  <color=#7DD3FC>+{Breach.DailyQuestCrystals} ◆</color>",
                24, claimed ? Palette.Heal : Palette.TextDim, TextAnchor.LowerLeft, true);
            q.rectTransform.At(0, 0.5f, 124, 24, 380, 40); // above the centre line
            q.horizontalOverflow = HorizontalWrapMode.Overflow;
            var power = Ui.Text(panel.transform, $"Team power  <size=32><color=#F2C86B>{Progression.TeamPower(Save):N0}</color></size>", 24, Palette.TextDim, TextAnchor.UpperLeft, true);
            power.rectTransform.At(0, 0.5f, 124, -24, 380, 44); // below it
            power.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Round buttons, right to left: Settings, Daily, then Arena once it unlocks.
            float x = -16;
            int dd = _district;
            StripButton(panel.transform, "sys-settings", "Settings", () => App.Show(new SettingsScreen(() => new MapScreen(dd))), false, ref x);
            StripButton(panel.transform, "sys-daily", "Daily", () => LoginCalendar.Open(), LoginCalendar.Ready, ref x);
            if (Ladder.Unlocked(Save))
            {
                int tickets = Ladder.State(Save, LoginCalendar.Today).tickets;
                _arenaButton = StripButton(panel.transform, "sys-arena", tickets > 0 ? $"Arena {tickets}" : "Arena", () => App.Show(new ArenaScreen()), tickets > 0, ref x);
            }
        }

        RectTransform StripButton(Transform parent, string icon, string label, Action open, bool dot, ref float x)
        {
            var b = Ui.Rect(parent, "strip-" + Icons.Slug(label.Split(' ')[0]));
            b.At(1, 0.5f, x, 0, 130, StripPanelH - 8);
            var disc = Ui.Image(b, Art.Circle, Palette.Glass.WithA(0.85f), "disc");
            disc.rectTransform.AtC(0.5f, 1, 0, -42, 84, 84);
            var ring = Ui.Image(disc.transform, Art.CircleRing, (dot ? Palette.Gold : Palette.GlassEdge).WithA(dot ? 0.85f : 0.45f), "edge");
            ring.rectTransform.Fill();
            var ic = Ui.Image(disc.transform, Icons.Get(icon), Palette.TextMain, "icon");
            ic.preserveAspect = true;
            ic.rectTransform.Fill(20, 20, 20, 20);
            var t = Ui.Text(b, label, 22, dot ? Palette.GoldLight : Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.AtC(0.5f, 0, 0, 16, 130, 30);
            if (dot)
            {
                var dt = Ui.Image(disc.transform, Art.Circle, Palette.Bad, "dot");
                dt.rectTransform.AtC(1, 1, -6, -6, 22, 22);
                dt.gameObject.AddComponent<Pulse>();
            }
            disc.Tappable(open);
            x -= 136;
            return b;
        }

        static string RankHex(string r) => "#" + ColorUtility.ToHtmlStringRGB(Palette.Rank(r));

        void Node(RectTransform spot, int b)
        {
            bool boss = b == GameData.BreachesPerDistrict - 1;
            bool open = Progression.IsBreachOpen(Save, _district, b, Tier);
            bool cleared = Progression.IsBreachCleared(Save, _district, b, Tier);
            bool next = open && !cleared;
            float size = boss ? BossSize : NodeSize;
            var root = Ui.Rect(spot, "breach" + b);
            root.AtC(0.5f, 0.5f, 0, 0, size, size);
            _nodes[b] = root;

            if (next)
            {
                var halo = Ui.Image(root, Art.Glow, (boss ? Palette.HpEnemy : Palette.Gold).WithA(0.75f), "halo");
                halo.rectTransform.Fill(-80, -80, -80, -80);
                halo.gameObject.AddComponent<Pulse>();
            }
            var ring = Ui.Image(root, Art.Circle, !open ? Palette.TextMuted.WithA(0.7f) : boss ? Palette.HpEnemy : Palette.Gold, "ring");
            ring.rectTransform.Fill();
            var face = Ui.Image(root, boss ? Art.MonsterRound(GameData.Districts[_district].bossMonsterId, true) : Art.Circle, boss ? Color.white : Palette.Navy, "face");
            face.rectTransform.Fill(7, 7, 7, 7);
            face.preserveAspect = true;
            // A locked boss shows dimmed and grey with a lock: its shape still reads, a reason to come back.
            // (Tinted near-black it was a plain black circle; UI fixes plan 1.0, fix 6.)
            if (!open && boss)
            {
                face.color = new Color(0.34f, 0.33f, 0.38f, 1);
                var veil = Ui.Image(face.transform, Art.Circle, Palette.NavyDeep.WithA(0.35f), "veil");
                veil.rectTransform.Fill();
                veil.raycastTarget = false;
                var lockDisc = Ui.Image(root, Art.Circle, Palette.NavyDeep.WithA(0.92f), "locked");
                lockDisc.rectTransform.At(1, 0, 4, -4, 58, 58);
                lockDisc.raycastTarget = false;
                var lk = Ui.Image(lockDisc.transform, Icons.Get("line-lock"), Palette.TextMain, "icon");
                lk.preserveAspect = true;
                lk.rectTransform.Fill(12, 12, 12, 12);
                lk.raycastTarget = false;
            }
            if (!boss)
            {
                var num = Ui.Text(root, $"{_district + 1}-{b + 1}", 42, open ? Palette.GoldLight : Palette.TextDim, TextAnchor.MiddleCenter, true).Shadowed();
                num.rectTransform.Fill();
            }
            if (cleared)
            {
                var tick = Ui.Image(root, Art.Circle, Palette.Heal, "cleared");
                tick.rectTransform.At(1, 0, 6, -6, 48, 48);
                var mark = Ui.Text(tick.transform, "✓", 32, Palette.GoldInk, TextAnchor.MiddleCenter, true);
                mark.rectTransform.Fill();
            }
            var label = Ui.Text(root, boss ? GameData.Districts[_district].bossName : $"Lv {Difficulties.Level(_district, b, Tier)}", 30, Palette.TextMain, TextAnchor.MiddleCenter, true)
                .Outlined(new Color(0, 0, 0, 0.9f), 2);
            label.rectTransform.AtC(0.5f, 0, 0, -(LabelDrop - 23), LabelWidth, 46);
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
        readonly Difficulty _t;
        readonly HashSet<OathId> _oaths = new HashSet<OathId>();

        public BreachSheet(RectTransform root, PlayerSave s, int d, int b, IEnumerable<OathId> oaths = null)
        {
            _root = root; _s = s; _d = d; _b = b; _t = Difficulties.Selected(s);
            if (oaths != null) _oaths.UnionWith(oaths);
        }

        /// <summary>To the team screen for this fight, and back to this same sheet with the oaths still taken.</summary>
        void EditTeam() => App.I.Show(new TeamScreen(TeamScreen.Fight.At(_d, _b, _t), () =>
        {
            App.I.Show(new MapScreen(_d));
            new BreachSheet(App.I.UiRoot, _s, _d, _b, _oaths).Open();
        }));

        public void Open()
        {
            var shade = Popup.Shade(_root, Palette.NavyDeep.WithA(0.7f), "sheet");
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
            int level = Difficulties.Level(_d, _b, _t);
            var title = Ui.Text(panel.transform, boss ? $"Boss  {d.bossName}" : $"Breach {_d + 1}-{_b + 1}", 56, boss ? Palette.HpEnemy : Palette.GoldLight, TextAnchor.MiddleLeft, true).Shadowed();
            title.rectTransform.Strip(true, -30, 80, 50);
            var sub = Ui.Text(panel.transform, $"{d.name} · {Arena.StageName(_d, _b)} · {(_t == Difficulty.Normal ? "" : Difficulties.Name(_t) + " · ")}Enemy level {level}", 32, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.Strip(true, -110, 50, 50);

            // Enemies
            var enemies = Breach.Enemies(_d, _b, _t);
            var row = Ui.Rect(panel.transform, "enemies").Strip(true, -180, 180, 50);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                var f = Ui.Image(row, Art.Circle, e.boss ? Palette.HpEnemy : Palette.Hex("#7F1D1D"), "e" + i);
                f.rectTransform.At(0, 0.5f, i * 190, 0, 160, 160);
                var pic = Ui.Image(f.transform, Art.MonsterRound(e.id, e.boss), Color.white, "pic");
                pic.rectTransform.Fill(6, 6, 6, 6); pic.preserveAspect = true;
                var tb = Icons.TypeBadgeFor(f.transform, e.id);
                if (tb) tb.rectTransform.AtC(0.5f, 0.5f, 57, -57, 48, 48);
                var lv = Ui.Text(f.transform, $"Lv {e.level}", 24, Palette.TextMain, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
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
            var rw = Breach.Rewards(Difficulties.RewardLevel(_d, _b, _t), !Progression.IsBreachCleared(_s, _d, _b, _t), _t == Difficulty.Normal);
            string crystalsPart = rw.crystals > 0 ? $"<color=#7DD3FC>◆ {rw.crystals}</color>   " : "";
            // Sealing a tier pays a one-time crystal bonus; say so on the sheet that starts the fight.
            bool sealsTier = _t != Difficulty.Normal && _d == GameData.Districts.Length - 1 && _b == GameData.BreachesPerDistrict - 1
                && !Progression.IsBreachCleared(_s, _d, _b, _t);
            string sealPart = sealsTier ? $"   <color=#7DD3FC>◆ {Difficulties.TierCompletionCrystals} for sealing {Difficulties.Name(_t)}</color>" : "";
            var rewards = Ui.Text(panel.transform, $"Rewards  {crystalsPart}<color=#F2C86B>● {rw.gold:N0}</color>   {rw.xp} XP   + gear drops{sealPart}", 32, Palette.TextMain, TextAnchor.MiddleLeft, true);
            rewards.rectTransform.Strip(true, -380, 60, 50);
            // Replays cost energy; a first clear is free.
            int cost = Energy.CostFor(_s, _d, _b, _t);
            var energyLine = Ui.Text(panel.transform, cost > 0 ? $"<color=#FACC15>{cost} energy</color> per run" : "First clear: no energy", 30, Palette.TextDim, TextAnchor.MiddleRight, true);
            energyLine.rectTransform.Strip(true, -320, 50, 50);

            // Team
            var teamLabel = Ui.Text(panel.transform, TeamLine(), 32, Palette.TextDim, TextAnchor.MiddleLeft, true);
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
                var tb = Icons.TypeBadgeFor(f.transform, key);
                if (tb) tb.rectTransform.AtC(0.5f, 0.5f, 57, -57, 48, 48);
                var lv = Ui.Text(f.transform, $"Lv {Progression.LevelOf(_s, key)}", 24, Palette.TextMain, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
                lv.rectTransform.AtC(0.5f, 0, 0, 8, 160, 34);
            }
            var edit = Ui.Button(team, "Edit team", EditTeam, Ui.Style.Secondary, 30);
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
                chip.color = _oaths.Contains(oath.id) ? Palette.Bad.WithA(0.75f) : new Color(1, 1, 1, 0.07f);
                var sign = Ui.Image(chip.transform, Icons.Oath(oath.id), Color.white, "icon");
                sign.preserveAspect = true;
                sign.rectTransform.At(0, 0.5f, 14, 0, 72, 72);
                var t = Ui.Text(chip.transform, $"<b>{o.name}</b>  <color=#FCA5A5>+{o.attackBonus:P0} attack</color>\n<size=24>{o.description}</size>", 30, Palette.TextMain, TextAnchor.MiddleLeft);
                t.rectTransform.Fill(102, 0, 24, 0);
                chip.Tappable(() =>
                {
                    if (!_oaths.Remove(oath.id)) _oaths.Add(oath.id);
                    chip.color = _oaths.Contains(oath.id) ? Palette.Bad.WithA(0.75f) : new Color(1, 1, 1, 0.07f);
                });
                k++;
            }

            var fight = Ui.Button(panel.transform, boss ? "Face the boss" : "Fight", () => Fight(), boss ? Ui.Style.Danger : Ui.Style.Primary, 52);
            if (Progression.IsBreachCleared(_s, _d, _b, _t))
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
                    var b = Ui.Button(panel.transform, "×" + n, () => { Close(); Repeat(_root, _s, _d, _b, n, _oaths.ToList(), _t); }, Ui.Style.Secondary, 40);
                    b.GetComponent<RectTransform>().AtC(0.5f, 0, 20 + step * (i + 0.5f), 110, step - 16, 140);
                }
            }
            else fight.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 110, 640, 140);
            App.I.StartCoroutine(Tween.Value(0.25f, x => { if (panel) panel.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-600, 0, x)); }, Ease.OutCubic));
        }
        /// <summary>The team's Power beside what this district asks for: red when well short, amber when a little short.</summary>
        string TeamLine()
        {
            int have = Progression.TeamPower(_s), need = Breach.PowerFor(_d, _t);
            string color = have >= need ? "#4ADE80" : have >= need * 0.85f ? "#FACC15" : "#F87171";
            return need == 0 ? $"Your team · power {have:N0}" : $"Your team · power <color={color}>{have:N0}</color> · suggested {need:N0}";
        }

        /// <summary>
        /// Checks the stash has room for what the chain could drop, then runs it. When it might not, the player
        /// can sell spare gear first or go ahead with the extras turned into gold.
        /// </summary>
        public static void Repeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, Difficulty tier = Difficulty.Normal)
        {
            long now = Energy.Now();
            int need = Energy.Cost(d, b) * times;
            if (Energy.Amount(s, now) < need)
            {
                EnergySheet.Short(s, need, times, Progression.RunsAffordable(s, d, b, now, tier), n => Repeat(root, s, d, b, n, oaths, tier));
                return;
            }
            int free = Progression.StashFree(s), could = Progression.MaxDropsPerRun(d, b) * times;
            if (free >= could) { RunRepeat(root, s, d, b, times, oaths, tier); return; }
            string body = free == 0
                ? "Your stash is full, so new drops will turn into gold. Echo-forged, Relic and duo pieces are always kept."
                : $"Your stash has {free} free space{(free > 1 ? "s" : "")}, and this run could drop up to {could}. Drops past the limit turn into gold. Echo-forged, Relic and duo pieces are always kept.";
            Chrome.Dialog("Stash nearly full", body, "Go ahead", () => RunRepeat(root, s, d, b, times, oaths, tier),
                "Sell spare gear", () => new SellSheet(s, null, sale => Chrome.Toast($"Sold {sale.items.Count} pieces for {sale.gold:N0} gold", Palette.Gold)).Open());
        }

        static void RunRepeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, Difficulty tier)
        {
            RepeatOutcome r;
            try { r = Progression.RepeatBreach(s, d, b, times, System.DateTime.Now.Ticks & 0x7fffffff, oaths, System.DateTime.Now.ToString("yyyy-MM-dd"), 0, tier); }
            catch (RulesException e) { Chrome.Toast(e.Message); return; }
            App.I.Persist();
            Sfx.Play(r.wins > 0 ? Sfx.Victory : Sfx.Defeat, 0.8f);
            RepeatResult.Open(root, s, d, b, times, oaths, r, tier);
        }

        /// <summary>True when the player can afford this fight; otherwise shows the energy dialog. First clears are free.</summary>
        public static bool EnoughForReplay(PlayerSave s, int d, int b, Difficulty tier = Difficulty.Normal)
        {
            int cost = Energy.CostFor(s, d, b, tier);
            if (cost <= 0 || Energy.Amount(s, Energy.Now()) >= cost) return true;
            EnergySheet.Short(s, cost, 1, 0, _ => { });
            return false;
        }

        /// <summary>A district's first breach plays its opening scene the first time (Normal only; Medium and Hard go straight in).</summary>
        void Fight()
        {
            int d = _d, b = _b; var oaths = _oaths; var t = _t;
            if (!EnoughForReplay(_s, d, b, t)) return;
            if (b == 0 && t == Difficulty.Normal) CutsceneScreen.PlayOnce(Story.OpeningId(d), () => new BattleScreen(d, b, oaths));
            else App.I.Show(new BattleScreen(d, b, oaths, t));
        }
    }

}
