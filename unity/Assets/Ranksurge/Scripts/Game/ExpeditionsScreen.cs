using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Expeditions from the Lantern House: hunters off the team go on 2, 4 or 8 hour trips and come back with gold,
    /// Evolve stones, cores, skill books and XP. Trips out are listed first with a live timer, then the bench.
    /// </summary>
    public sealed class ExpeditionsScreen : GameScreen
    {
        readonly List<(ExpeditionTrip trip, Text line)> _timers = new List<(ExpeditionTrip, Text)>();
        float _next;
        int _ready;

        protected override void Build()
        {
            long now = Energy.Now();
            _ready = Expeditions.ReadyCount(Save, now);
            Chrome.TopBar(Root, Save, "Expeditions", Back);

            var head = Ui.Panel(Root, Palette.PanelDark, "head");
            head.rectTransform.Strip(true, -150, 170, 30);
            var icon = Ui.Image(head.transform, Icons.System("expeditions"), Color.white, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.At(0, 0.5f, 20, 0, 120, 120);
            int out_ = Expeditions.State(Save).trips.Count, slots = Expeditions.Slots(Save, now);
            var t = Ui.Text(head.transform, $"{out_} of {slots} trips out", 38, Palette.TextMain, TextAnchor.MiddleLeft, true);
            t.rectTransform.Fill(160, 90, 20, 14);
            var how = Ui.Text(head.transform, "Hunters off the team can go on trips. They can't join the team until they're back.", 26, Palette.TextDim, TextAnchor.UpperLeft);
            how.rectTransform.Fill(160, 10, 20, 82);

            float top = 340;
            if (_ready > 1)
            {
                var all = Ui.Button(Root, $"Collect all ({_ready})", CollectAll, Ui.Style.Primary, 36);
                all.GetComponent<RectTransform>().Strip(true, -340, 96, 30);
                top = 456;
            }

            var view = Scroll.Make(Root, "list", 30, 200, 30, top);
            float y = 0;
            foreach (var trip in Expeditions.State(Save).trips.ToList()) y = TripRow(view.content, trip, now, y);
            var bench = Expeditions.Bench(Save);
            var label = Ui.Text(view.content, bench.Count == 0 ? "Every hunter is on the team or away. Recruit more to send them out." : "Ready to go",
                30, Palette.SurgeCore, TextAnchor.MiddleLeft, true, "bench-label");
            label.rectTransform.anchorMin = new Vector2(0, 1); label.rectTransform.anchorMax = new Vector2(1, 1);
            label.rectTransform.pivot = new Vector2(0.5f, 1);
            label.rectTransform.anchoredPosition = new Vector2(0, -y - 10);
            label.rectTransform.sizeDelta = new Vector2(-20, 70);
            y += 90;
            bool full = out_ >= slots;
            foreach (var id in bench) y = BenchRow(view.content, id, full, y);
            view.content.sizeDelta = new Vector2(0, y);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
        }

        public override void Back() => App.Show(new HomeScreen());

        public override void Tick(float dt)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1;
            long now = Energy.Now();
            foreach (var (trip, line) in _timers) if (line != null) line.text = TimeLine(trip, now);
            // Not under an open popup: the card saying what came back must stay until it is read.
            if (Expeditions.ReadyCount(Save, now) != _ready && !Root.GetComponentInChildren<OverlayBack>()) App.Show(new ExpeditionsScreen());
        }

        static RectTransform Row(RectTransform content, string name, float y, float h, Color color)
        {
            var row = Ui.Panel(content, color, name);
            row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
            row.rectTransform.pivot = new Vector2(0.5f, 1);
            row.rectTransform.anchoredPosition = new Vector2(0, -y);
            row.rectTransform.sizeDelta = new Vector2(0, h);
            return row.rectTransform;
        }

        static void Portrait(RectTransform row, string id)
        {
            var body = Ui.Image(row, Chrome.KeyBody(id), Color.white, "body");
            body.preserveAspect = true;
            body.rectTransform.At(0, 0.5f, 20, 0, 130, 160);
            var tb = Icons.TypeBadgeFor(row, id);
            if (tb) tb.rectTransform.AtC(0, 0.5f, 135, -65, 44, 44);
        }

        float TripRow(RectTransform content, ExpeditionTrip trip, long now, float y)
        {
            var row = Row(content, "trip-" + trip.hunterId, y, 230, Palette.PanelMid);
            Portrait(row, trip.hunterId);
            var name = Ui.Text(row, $"{GameData.UnitName(trip.hunterId)} · {trip.hours} h trip", 34, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            name.rectTransform.At(0, 1, 170, -20, 520, 56);
            var time = Ui.Text(row, TimeLine(trip, now), 28, Palette.TextMain, TextAnchor.MiddleLeft);
            time.rectTransform.At(0, 1, 170, -76, 520, 44);
            _timers.Add((trip, time));
            var rw = Ui.Text(row, RewardLine(Expeditions.Preview(trip.hunterId, trip.hours, trip.level)), 25, Palette.TextDim, TextAnchor.UpperLeft);
            rw.rectTransform.At(0, 1, 170, -124, 520, 96);
            string id = trip.hunterId;
            if (Expeditions.Done(trip, now))
            {
                var b = Ui.Button(row, "Collect", () => Collect(id), Ui.Style.Primary, 34);
                b.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 230, 140);
            }
            else
            {
                int cost = Expeditions.ReturnNowCost(trip, now);
                var b = Ui.Button(row, $"Return now\n<size=28>◆ {cost}</size>", () => AskReturn(id), Ui.Style.Secondary, 30);
                b.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 230, 140);
            }
            return y + 250;
        }

        float BenchRow(RectTransform content, string id, bool full, float y)
        {
            var row = Row(content, "bench-" + id, y, 200, Palette.PanelDark);
            Portrait(row, id);
            var h = Save.Hunter(id);
            var name = Ui.Text(row, $"{GameData.UnitName(id)}  <size=26><color=#9CA3AF>Lv {h.level}</color></size>", 34, Palette.TextMain, TextAnchor.MiddleLeft, true);
            name.rectTransform.At(0, 1, 170, -20, 520, 56);
            var core = Expeditions.CoreType(id);
            var sub = Ui.Text(row, $"Brings back <color={Affinities.Hex(core)}>{core}</color> cores", 26, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.At(0, 1, 170, -76, 520, 40);
            float x = 170;
            foreach (int hours in Expeditions.Hours)
            {
                int hrs = hours;
                var b = Ui.Button(row, $"{hrs} h", () => AskSend(id, hrs), Ui.Style.Primary, 32);
                b.GetComponent<RectTransform>().At(0, 0, x, 18, 150, 76);
                b.SetEnabled(!full, "Every trip slot is in use. Collect one first.");
                x += 170;
            }
            return y + 220;
        }

        static string TimeLine(ExpeditionTrip t, long now)
        {
            long left = Expeditions.SecondsLeft(t, now);
            if (left == 0) return "<color=#4ADE80>Back and ready to collect</color>";
            return $"Back in {left / 3600}:{left / 60 % 60:00}:{left % 60:00}";
        }

        static string RewardLine(ExpeditionReward r)
        {
            var parts = new List<string> { $"{r.gold:N0} gold", $"{r.xp:N0} XP" };
            if (r.stones > 0) parts.Add(r.stones == 1 ? "1 Evolve stone" : $"{r.stones} Evolve stones");
            if (r.coreCount > 0) parts.Add($"{r.coreCount} {r.coreType} {(r.coreCount == 1 ? "core" : "cores")}");
            if (r.books > 0) parts.Add(r.books == 1 ? "1 skill book" : $"{r.books} skill books");
            return string.Join(" · ", parts);
        }

        void AskSend(string id, int hours)
        {
            var r = Expeditions.Preview(id, hours, Expeditions.Level(Save));
            Chrome.Dialog($"Send {GameData.UnitName(id)}?",
                $"A {hours} hour trip. They'll bring back {RewardLine(r)}.\n\nThey can't join the team until they're back.", "Send", () =>
                {
                    if (!Chrome.Try(() => Expeditions.Start(Save, id, hours, Energy.Now()))) return;
                    Sfx.Play(Sfx.Click, 0.6f);
                    App.Persist();
                    Chrome.Toast($"{GameData.UnitName(id)} set out for {hours} hours", Palette.Gold);
                    App.Show(new ExpeditionsScreen());
                });
        }

        void AskReturn(string id)
        {
            var trip = Expeditions.TripOf(Save, id);
            if (trip == null) return;
            int cost = Expeditions.ReturnNowCost(trip, Energy.Now());
            Chrome.Dialog("Return now?", $"Bring {GameData.UnitName(id)} back now for {cost} crystals? You have {Save.crystals:N0}. They still bring back the full rewards.", "Return", () =>
            {
                ExpeditionReward r = null;
                if (!Chrome.Try(() => r = Expeditions.ReturnNow(Save, id, Energy.Now()))) return;
                Done(new List<ExpeditionReward> { r });
            });
        }

        void Collect(string id)
        {
            ExpeditionReward r = null;
            if (!Chrome.Try(() => r = Expeditions.Collect(Save, id, Energy.Now()))) return;
            Done(new List<ExpeditionReward> { r });
        }

        void CollectAll()
        {
            List<ExpeditionReward> got = null;
            if (!Chrome.Try(() => got = Expeditions.CollectAll(Save, Energy.Now()))) return;
            Done(got);
        }

        void Done(List<ExpeditionReward> got)
        {
            if (got == null || got.Count == 0) return;
            Sfx.Play(Sfx.Ult, 0.5f, 1.3f);
            App.Persist();
            var sum = new ExpeditionReward
            {
                gold = got.Sum(r => r.gold), xp = got.Sum(r => r.xp), stones = got.Sum(r => r.stones), books = got.Sum(r => r.books),
                coreCount = got.Count == 1 ? got[0].coreCount : 0, coreType = got[0].coreType,
            };
            int cores = got.Sum(r => r.coreCount);
            App.Show(new ExpeditionsScreen());
            // They waited hours for this: a card that stays until it is read, not a passing message.
            var rows = new List<string>();
            foreach (var r in got) rows.Add($"<color=#F2C86B>{GameData.UnitName(r.hunterId)}</color>{(r.leveledUp ? "  <color=#4ADE80>Level up</color>" : "")}\n<size=30>{RewardLine(r)}</size>");
            if (got.Count > 1) rows.Add($"<color=#F2C86B>In all</color>\n<size=30>{RewardLine(sum)}{(cores > 0 ? $" · {cores} cores" : "")}</size>");
            Chrome.Dialog(got.Count == 1 ? "Back from the trip" : $"{got.Count} hunters are back", string.Join("\n\n", rows), "Great", null, null);
        }
    }
}
