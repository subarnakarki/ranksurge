using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Today: the login gift, trips, missions, the chest, arena tickets and goals, each a lantern on one string. One tap
    /// collects everything ready and lights them; one more sends the same trips out again. Tapping a chore that is not done
    /// goes to where it is done (plans/2026-12-24-dark-screens-build.md, step 3).
    /// </summary>
    public sealed class TodayScreen : GameScreen
    {
        const float RowH = 196, LanternW = 124, LanternH = 164;
        static readonly float[] Sway = { 0, 56, 10, 72, 6, 60, 22 };
        static readonly Color LitBody = Palette.Hex("#FFC35C"), ReadyBody = Palette.Hex("#7E5420"), DarkBody = Palette.Hex("#27213B"), DarkRim = Palette.Hex("#6A5E8C"), Wood = Palette.Hex("#7A5433");

        /// <summary>Trips collected while the game is open, to send out again with one tap.</summary>
        static readonly List<(string who, int hours)> Again = new List<(string, int)>();

        RectTransform _ui;
        /// <summary>The order the lanterns had when the screen opened, so none moves when it lights up.</summary>
        readonly List<string> _order = new List<string>();
        /// <summary>What was collected on this visit, by lantern.</summary>
        readonly Dictionary<string, (Chore chore, Haul got)> _got = new Dictionary<string, (Chore, Haul)>();
        Haul _sum = new Haul();
        readonly List<(Text text, string who)> _clocks = new List<(Text, string)>();
        ScrollRect _list;
        string _said, _day;
        int _ready;
        float _next;

        static string Day => LoginCalendar.Today;

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.StageBackdrop("old-market", 0), 0.45f);
            MapPins.Shades(FullRoot);
            _ui = Ui.Rect(Root, "today-ui").Fill();
            Refresh(null);
        }

        public override void Back() => App.Show(new HomeScreen());

        public override void Tick(float dt)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1;
            foreach (var (text, who) in _clocks) if (text) text.text = Left(who);
            if (_day != Day || Today.Ready(Save, Day, Energy.Now()) != _ready) Refresh(null); // someone came back, or a new day began
        }

        // ---------- collecting ----------

        void Took(List<(Chore chore, Haul got)> all)
        {
            foreach (var (c, got) in all)
            {
                _got[c.Id] = (c, got); _sum.Add(got);
            }
            _said = $"You got {_sum.Words}";
            Haptics.Play(Buzz.Light);
            Sfx.Play(all.Any(x => x.got.sTickets > 0) ? Sfx.Reveal : Sfx.Coin, 0.7f);
            Refresh(all.Select(x => x.chore.Id).ToList());
        }

        /// <summary>Collects everything ready, here or from the Night Post, and remembers the trips to send out again.</summary>
        public static List<(Chore chore, Haul got)> TakeAll(PlayerSave s) => Remember(s, () => Today.CollectAll(s, Day, Energy.Now()));

        static List<(Chore chore, Haul got)> Remember(PlayerSave s, Func<List<(Chore chore, Haul got)>> take)
        {
            // How long each trip was is gone from the save once it is collected.
            var hours = Expeditions.State(s).trips.ToDictionary(t => t.hunterId, t => t.hours);
            var all = take();
            foreach (var (c, _) in all.Where(x => x.chore.kind == ChoreKind.Trip)) { Again.RemoveAll(a => a.who == c.who); Again.Add((c.who, hours[c.who])); }
            return all;
        }

        void CollectAll()
        {
            List<(Chore, Haul)> all = null;
            if (Chrome.Try(() => all = TakeAll(Save)) && all.Count > 0) Took(all);
        }

        void Collect(Chore c)
        {
            List<(Chore, Haul)> all = null;
            if (Chrome.Try(() => all = Remember(Save, () => new List<(Chore, Haul)> { (c, Today.Collect(Save, c, Day, Energy.Now())) }))) Took(all);
        }

        static List<(string who, int hours)> CanGo(PlayerSave s) => Again.Where(a => Expeditions.StartBlock(s, a.who, a.hours, Energy.Now()) == null).ToList();

        void SendAgain()
        {
            List<string> went = null;
            if (!Chrome.Try(() => went = Expeditions.SendAgain(Save, CanGo(Save), Energy.Now()))) return;
            Again.Clear();
            foreach (var who in went) _got.Remove(ChoreKind.Trip + who);
            _said = went.Count == 1 ? $"{Rift.First(went[0])} set out again" : $"{went.Count} hunters set out again";
            Sfx.Play(Sfx.Click, 0.6f);
            Refresh(null);
        }

        // ---------- drawing ----------

        void Refresh(List<string> lighting)
        {
            float at = _list ? _list.content.anchoredPosition.y : 0;
            Ui.Clear(_ui);
            _clocks.Clear();
            long now = Energy.Now();
            // Past midnight everything is new: yesterday's lit lanterns must not hide today's gift.
            if (_day != Day)
            {
                if (_day != null) { _got.Clear(); _order.Clear(); _sum = new Haul(); _said = null; }
                _day = Day;
            }
            var all = Today.List(Save, Day, now);
            _ready = all.Where(c => c.state == ChoreState.Ready).Sum(c => c.count);
            // A trip that was collected is no longer in the list, but its lantern stays lit until the screen closes.
            foreach (var kv in _got) if (all.All(c => c.Id != kv.Key)) all.Add(kv.Value.chore);
            foreach (var c in all.OrderBy(c => (int)c.state)) if (!_order.Contains(c.Id)) _order.Add(c.Id);
            all = all.OrderBy(c => _order.IndexOf(c.Id)).ToList();

            Rift.Title(_ui, _ready == 1 ? "1 reward ready" : _ready > 0 ? $"{_ready} rewards ready" : _got.Count > 0 ? "All collected" : "Nothing to collect yet", null);
            var line = Rift.Words(_ui, _said ?? Reset(), 40, _said != null ? Rift.Text : Rift.Dim).Shadowed(3, 0.7f).Fits();
            line.rectTransform.Strip(true, -138, 96, Rift.Side);
            _list = Scroll.Make(_ui, "list", 0, MapPins.Bar + MapPins.Ticket + 6, 0, 240);
            float y = 14;
            for (int i = 0; i < all.Count; i++)
            {
                Cord(_list.content, i, y);
                Row(_list.content, all[i], i, y, lighting != null ? lighting.IndexOf(all[i].Id) : -1);
                y += RowH;
            }
            _list.content.sizeDelta = new Vector2(0, y + 20);
            _list.content.anchoredPosition = new Vector2(0, at);

            var again = CanGo(Save);
            if (_ready > 0) MapPins.Button(Rift.Main(_ui, _ready == 1 ? "Collect" : $"Collect all {_ready}", CollectAll), Rift.Wide);
            else if (again.Count > 0)
                MapPins.Button(Rift.Main(_ui, again.Count == 1 ? $"Send {Rift.First(again[0].who)} out again" : $"Send {again.Count} out again", SendAgain,
                    again.Select(a => a.hours).Distinct().Count() == 1 ? $"{again[0].hours} hours, same {(again.Count == 1 ? "trip" : "trips")}" : "Same trips"), Rift.Wide);
            else if (HomeScreen.NextFight(Save, out int d, out int b, out var tier))
                MapPins.Button(Rift.Main(_ui, "Next fight", () => App.Show(new FightScreen(d, b, tier, null, () => App.Show(new TodayScreen()))), WorldMapScreen.NameOf(d, b)), Rift.Wide);
            Chrome.BottomNav(_ui, Chrome.Tab.Missions);
        }

        static string Reset()
        {
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            return $"New missions in {(left.TotalHours >= 1 ? $"{(int)left.TotalHours} h " : "")}{left.Minutes} min";
        }

        string Left(string who)
        {
            var t = Expeditions.TripOf(Save, who);
            long s = t == null ? 0 : Expeditions.SecondsLeft(t, Energy.Now());
            return s >= 3600 ? $"Back in {s / 3600} h {s / 60 % 60} min" : $"Back in {Math.Max(1, (s + 59) / 60)} min";
        }

        static float X(int i) => 54 + Sway[i % Sway.Length];

        /// <summary>The string between this lantern and the one before it.</summary>
        static void Cord(RectTransform list, int i, float y)
        {
            float from = i == 0 ? -40 : X(i - 1) + LanternW / 2, to = X(i) + LanternW / 2, up = i == 0 ? 60 : RowH - LanternH + 16;
            var c = Ui.Image(list, Art.Cord, Palette.Hex("#B89A5E"), "cord").rectTransform;
            float w = Mathf.Max(12, Mathf.Abs(to - from));
            c.AtC(0, 1, (from + to) / 2, -y + up / 2 - 8, w, up);
            if (to < from) c.localScale = new Vector3(-1, 1, 1);
        }

        void Row(RectTransform list, Chore c, int i, float y, int nth)
        {
            bool got = _got.TryGetValue(c.Id, out var paid) && (c.state != ChoreState.Open || c.kind == ChoreKind.Goals), ready = c.state == ChoreState.Ready && !got, done = c.state == ChoreState.Done || got;
            var row = Ui.Image(list, Art.Pixel, Color.clear, "chore-" + c.Id);
            row.rectTransform.Strip(true, -y, RowH);
            var go = done && c.kind != ChoreKind.Login ? null : ready ? () => Collect(c) : Where(c);
            // The goals have a list of their own, whatever their state.
            if (c.kind == ChoreKind.Goals && !ready) go = () => App.Show(new GoalsScreen());
            if (go != null) row.Tappable(go);

            var body = Ui.Rect(row.transform, "lantern").At(0, 1, X(i), 0, LanternW, LanternH);
            Image glow = null;
            if (done) { glow = Ui.Image(body, Art.Glow, LitBody.WithA(0.6f), "glow"); glow.rectTransform.Fill(-64, -56, -64, -56); }
            foreach (float end in new[] { 0f, 1f }) Ui.Image(body, Art.Pixel, Wood, "cap").rectTransform.At(0.5f, end, 0, 0, 72, 16);
            var paper = Ui.Image(body, Art.Lantern, done ? LitBody : ready ? ReadyBody : DarkBody, "paper");
            paper.rectTransform.Fill(0, 12, 0, 12);
            Ui.Image(paper.transform, Art.LanternRibs, Rift.Ink.WithA(done ? 0.22f : 0.4f), "ribs").rectTransform.Fill();
            if (done) Ui.Image(paper.transform, Art.Glow, new Color(1, 0.97f, 0.85f, 0.75f), "flame").rectTransform.Fill(4, 4, 4, 4);
            else Ui.Image(paper.transform, Art.LanternRim, ready ? Rift.Ask : DarkRim, "rim").rectTransform.Fill();
            var disc = Ui.Image(body, Art.Circle, Rift.Ink.WithA(0.92f), "disc");
            disc.rectTransform.AtC(0.5f, 0.5f, 0, 0, 74, 74);
            var icon = Ui.Image(disc.transform, Picture(c), Color.white, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Fill(9, 9, 9, 9);
            if (nth >= 0) App.StartCoroutine(LightUp(body, glow, nth * 0.09f));

            const float textX = 270; float room = 1080 - textX - 110;
            var (title, sub) = Say(c);
            if (got) sub = paid.got.Words.Length == 0 ? "Collected" : "Collected " + paid.got.Words;
            else if (done) sub = c.kind == ChoreKind.Quest ? c.pays.Words + " added" : c.kind == ChoreKind.Arena ? "All used. New ones at midnight" : c.kind == ChoreKind.Goals ? "All collected" : "Collected";
            Rift.Words(row.transform, title, 46, ready || done ? Rift.Ask : Rift.Text, TextAnchor.LowerLeft, true).Shadowed(3, 0.8f).Fits().rectTransform.At(0, 1, textX, -22, room, 60);
            var s = Rift.Words(row.transform, sub, 38, ready ? Rift.Text : Rift.Dim).Shadowed(3, 0.8f).Fits();
            s.rectTransform.At(0, 1, textX, -84, room, 98); // a trip's rewards can take two lines
            if (c.kind == ChoreKind.Trip && c.state == ChoreState.Open) _clocks.Add((s, c.who));
            if (go != null && !ready) Rift.Head(row.transform, "›", 84, Rift.Dim, TextAnchor.MiddleCenter, "go").rectTransform.At(1, 1, -30, -14, 70, 124);
        }

        static System.Collections.IEnumerator LightUp(RectTransform body, Image glow, float wait)
        {
            float full = glow ? glow.color.a : 0;
            if (glow) glow.color = glow.color.WithA(0);
            yield return new WaitForSecondsRealtime(wait);
            yield return Tween.Value(0.3f, k =>
            {
                if (!body) return;
                body.localScale = Vector3.one * (1 + 0.14f * Mathf.Sin(k * Mathf.PI));
                if (glow) glow.color = glow.color.WithA(full * k);
            }, Ease.OutCubic, true);
        }

        static Sprite Picture(Chore c) => c.kind == ChoreKind.Arena ? Icons.Currency("arena-ticket") : c.kind == ChoreKind.Chest ? Icons.Currency("chest") : c.kind == ChoreKind.Send ? Icons.System("expeditions")
            : c.pays.sTickets > 0 ? Icons.Currency("s-ticket") : c.pays.crystals > 0 || c.kind == ChoreKind.Goals ? Icons.Currency("crystals") : Icons.Currency("gold");

        (string title, string sub) Say(Chore c)
        {
            string pays = c.pays.Words;
            if (pays.Length > 0) pays = char.ToUpperInvariant(pays[0]) + pays.Substring(1);
            switch (c.kind)
            {
                case ChoreKind.Login: return ($"Daily reward, day {c.index + 1}", pays);
                case ChoreKind.Trip: return c.state == ChoreState.Open ? ($"{Rift.First(c.who)} is away", Left(c.who)) : ($"{Rift.First(c.who)} is back", pays);
                case ChoreKind.Send: return (c.want == 1 ? "Room for one more trip" : $"Room for {c.want} more trips", "Hunters off the team can go");
                case ChoreKind.Quest: return ($"Win {c.want} breaches: {c.have} of {c.want}", pays + " with the last win");
                case ChoreKind.Daily:
                    string t = Missions.Dailies[c.index].title;
                    // Said here, so nobody spends 100 for 50 thinking it pays.
                    if (Missions.Dailies[c.index].kind == MissionKind.Recruit) return (t, $"{pays} back. A recruit costs {Recruit.CostSingle}");
                    return (c.want > 1 && c.state == ChoreState.Open ? $"{t}: {c.have} of {c.want}" : t, pays);
                case ChoreKind.Chest: return (c.state == ChoreState.Open ? $"Daily chest: {c.have} of {c.want} missions" : "Daily chest", pays);
                case ChoreKind.Arena: return (c.have == 1 ? "Arena: 1 ticket" : $"Arena: {c.have} tickets", "Back to 5 at midnight");
                default: return c.state == ChoreState.Ready ? (c.count == 1 ? "1 goal reached" : $"{c.count} goals reached", pays) : ($"Goals: {c.have} of {c.want}", "Bigger rewards, once each");
            }
        }

        /// <summary>Where a chore that is not done gets done.</summary>
        Action Where(Chore c)
        {
            switch (c.kind)
            {
                case ChoreKind.Trip: case ChoreKind.Send: return () => App.Show(new ExpeditionsScreen());
                case ChoreKind.Arena: return () => App.Show(new ArenaScreen());
                case ChoreKind.Quest: return () => App.Show(new WorldMapScreen());
                case ChoreKind.Daily:
                    switch (Missions.Dailies[c.index].kind)
                    {
                        case MissionKind.Recruit: return () => App.Show(new RecruitScreen());
                        case MissionKind.Enhance: return () => App.Show(new GearScreen("kai", () => App.Show(new TodayScreen())));
                        case MissionKind.Train: return () => App.Show(new RosterScreen());
                        default: return () => App.Show(new WorldMapScreen());
                    }
                case ChoreKind.Login: return () => LoginCalendar.Open();
                default: return null;
            }
        }
    }

    /// <summary>The one-time goals, opened from Today: reached ones first, then the nearest.</summary>
    public sealed class GoalsScreen : GameScreen
    {
        RectTransform _ui;

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.StageBackdrop("old-market", 0), 0.72f);
            _ui = Ui.Rect(Root, "goals-ui").Fill();
            Refresh(null);
        }

        public override void Back() => App.Show(new TodayScreen());

        void Take(Action act)
        {
            int c = Save.crystals, g = Save.gold;
            if (!Chrome.Try(act)) return;
            Sfx.Play(Sfx.Coin, 0.7f);
            Haptics.Play(Buzz.Light);
            Refresh("You got " + new Haul { crystals = Save.crystals - c, gold = Save.gold - g }.Words);
        }

        void Refresh(string said)
        {
            Ui.Clear(_ui);
            var ids = Enumerable.Range(0, Missions.Achievements.Length).ToList();
            bool Has(int i) => Missions.AchievementClaimed(Save, i);
            bool Won(int i) => Missions.AchievementDone(Save, i) && !Has(i);
            int ready = ids.Count(Won);
            Rift.Header(_ui, "Goals", said ?? $"{ids.Count(Has)} of {ids.Count} collected", Back);
            var list = Scroll.Make(_ui, "list", 0, MapPins.Bar + (ready > 1 ? MapPins.Ticket : 10), 0, 210).content;
            float y = 10;
            foreach (int i in ids.OrderBy(i => Has(i) ? 2 : Won(i) ? 0 : 1).ThenByDescending(i => Missions.AchievementProgress(Save, i) / (float)Missions.Achievements[i].target))
            {
                var a = Missions.Achievements[i];
                bool won = Won(i), has = Has(i);
                int have = Missions.AchievementProgress(Save, i);
                var row = Rift.Panel(list, Rift.Box.WithA(has ? 0.6f : 0.95f), "goal" + i);
                row.rectTransform.Strip(true, -y, 178, Rift.Side);
                Rift.Words(row.transform, a.title, 44, has ? Rift.Dim : Rift.Text, TextAnchor.LowerLeft, true).Fits().rectTransform.At(0, 1, 32, -16, Rift.Wide - 320, 60);
                string pays = new Haul { crystals = a.crystals, gold = a.gold }.Words;
                Rift.Words(row.transform, pays, 38, won ? Rift.Ask : Rift.Dim).Fits().rectTransform.At(0, 1, 32, -78, Rift.Wide - 320, 50);
                if (won) Rift.Button(row.transform, "Collect", () => Take(() => Missions.ClaimAchievement(Save, i)), 40, Rift.Ask, Rift.Ink).Rt().At(1, 0.5f, -28, 0, 240, 116);
                else
                {
                    Rift.Words(row.transform, has ? "Collected" : $"{have:N0} of {a.target:N0}", 40, has ? Rift.Better : Rift.Text, TextAnchor.MiddleRight, true).Fits().rectTransform.At(1, 0.5f, -32, 0, 250, 70);
                    if (!has)
                    {
                        Ui.Image(row.transform, Art.Pixel, Rift.Raised, "track").rectTransform.Strip(false, 0, 10);
                        var bar = Ui.Image(row.transform, Art.Pixel, Rift.Good, "bar").rectTransform;
                        bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(Mathf.Clamp01(have / (float)a.target), 0); bar.pivot = Vector2.zero;
                        bar.offsetMin = Vector2.zero; bar.offsetMax = new Vector2(0, 10);
                    }
                }
                y += 194;
            }
            list.sizeDelta = new Vector2(0, y + 20);
            if (ready > 1) MapPins.Button(Rift.Main(_ui, $"Collect all {ready}", () => Take(() => Missions.ClaimAllAchievements(Save))), Rift.Wide);
            Chrome.BottomNav(_ui, Chrome.Tab.Missions);
        }
    }
}
