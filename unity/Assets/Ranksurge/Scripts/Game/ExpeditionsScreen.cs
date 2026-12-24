using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Trips: hunters off the team go on 2, 4 or 8 hour trips and come back with gold,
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
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.88f);
            int gone = Expeditions.State(Save).trips.Count, slots = Expeditions.Slots(Save, now);
            var bench = Expeditions.Bench(Save);
            bool full = gone >= slots;

            var view = Scroll.Make(Root, "list", 0, 170, 0, 190);
            float y = 0;
            Rift.Words(view.content, $"{gone} of {slots} hunters are out. They bring back gold, cores and stones, and can't join the team until they return.", 38, Rift.Text)
                .rectTransform.Strip(true, -y, 150, Rift.Side);
            y += 166;
            if (_ready > 1)
            {
                Rift.Main(view.content, $"Collect all {_ready}", CollectAll).Rt().Strip(true, -y, 150, Rift.Side);
                y += 174;
            }
            foreach (var trip in Expeditions.State(Save).trips.ToList()) y = TripRow(view.content, trip, now, y);
            if (bench.Count == 0)
            {
                var none = Rift.Row(view.content, y, 440, "none");
                Rift.Head(none, "Nobody is free to go", 72, Rift.Text, TextAnchor.MiddleLeft).Fits(48).rectTransform.Strip(true, -28, 88, 36);
                Rift.Words(none, "Everyone you have is on the team or already out. Recruit more hunters and send the spare ones.", 40, Rift.Text).rectTransform.Strip(true, -124, 120, 36);
                Rift.Main(none, "Go to Recruit", () => App.Show(new RecruitScreen())).Rt().AtC(0.5f, 0, 0, 100, 740, 144);
                y += 460;
            }
            else
            {
                Rift.Head(view.content, full ? "Next in line" : "Who goes?", 64, Rift.Text, TextAnchor.LowerLeft, "bench-label").rectTransform.Strip(true, -y, 90, Rift.Side);
                y += 104;
                foreach (var id in bench) y = BenchRow(view.content, id, full, y);
            }
            view.content.sizeDelta = new Vector2(0, y + 40);
            Chrome.TopBar(Root, Save, "Trips", Back);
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

        /// <summary>A hunter's box in the list: their picture, name and level.</summary>
        RectTransform Row(RectTransform content, string id, string name, float y, float h)
        {
            var row = Rift.Row(content, y, h, name);
            Rift.Portrait(Ui.Rect(row, "face").At(0, 1, 0, 0, 190, h), id, 190, h);
            Rift.Head(row, GameData.UnitName(id), 60, Rift.Text, TextAnchor.MiddleLeft).Fits(42).rectTransform.At(0, 1, 214, -14, 430, 74);
            return row;
        }

        float TripRow(RectTransform content, ExpeditionTrip trip, long now, float y)
        {
            const float h = 272;
            string id = trip.hunterId;
            var row = Row(content, id, "trip-" + id, y, h);
            var time = Rift.Words(row, TimeLine(trip, now), 40, Rift.Text, TextAnchor.MiddleLeft, true).Fits();
            time.rectTransform.At(0, 1, 214, -86, 430, 54);
            _timers.Add((trip, time));
            Rift.Words(row, RewardLine(Expeditions.Preview(id, trip.hours, trip.level)), 34, Rift.Dim).rectTransform.At(0, 1, 214, -156, 734, 100);
            if (Expeditions.Done(trip, now))
            {
                // One waiting hunter's Collect is the page's orange button; with more, Collect all is.
                Ui.Button(row, "Collect", () => Collect(id), _ready == 1 ? Ui.Style.Primary : Ui.Style.Secondary, 46).Rt().At(1, 1, -20, -20, 270, 124);
            }
            else Rift.Buy(row, "Bring back", "crystals", Expeditions.ReturnNowCost(trip, now).ToString(), () => AskReturn(id), false, 40).Rt().At(1, 1, -20, -16, 270, 132);
            return y + h + 16;
        }

        float BenchRow(RectTransform content, string id, bool full, float y)
        {
            const float h = 266;
            var row = Row(content, id, "bench-" + id, y, h);
            var core = Expeditions.CoreType(id);
            Rift.Words(row, $"Level {Save.Hunter(id).level}, brings {core} cores", 36, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 214, -84, 720, 50);
            float w = (Rift.Wide - 214 - 20 - 2 * 14) / 3, x = 214;
            foreach (int hours in Expeditions.Hours)
            {
                int hrs = hours;
                var b = Ui.Button(row, $"{hrs} hours", () => AskSend(id, hrs), Ui.Style.Secondary, 42);
                b.Rt().At(0, 0, x, 18, w, 108);
                b.SetEnabled(!full, "Every trip is taken. Collect one first.");
                x += w + 14;
            }
            return y + h + 16;
        }

        static string TimeLine(ExpeditionTrip t, long now)
        {
            long left = Expeditions.SecondsLeft(t, now);
            if (left == 0) return "<color=#FFCF6B>Back with rewards</color>";
            return $"Back in {left / 3600}:{left / 60 % 60:00}:{left % 60:00}";
        }

        static string RewardLine(ExpeditionReward r)
        {
            var parts = new List<string> { $"{r.gold:N0} gold", $"{r.xp:N0} XP" };
            if (r.stones > 0) parts.Add(r.stones == 1 ? "1 Evolve stone" : $"{r.stones} Evolve stones");
            if (r.coreCount > 0) parts.Add($"{r.coreCount} {r.coreType} {(r.coreCount == 1 ? "core" : "cores")}");
            if (r.books > 0) parts.Add(r.books == 1 ? "1 skill book" : $"{r.books} skill books");
            return string.Join(", ", parts);
        }

        void AskSend(string id, int hours)
        {
            var r = Expeditions.Preview(id, hours, Expeditions.Level(Save));
            Chrome.Dialog($"Send {GameData.UnitName(id)}?",
                $"A {hours} hour trip. They'll bring back {RewardLine(r)}.\n\nThey can't join the team until they're back.", "Send", () =>
                {
                    if (!Chrome.Try(() => Expeditions.Start(Save, id, hours, Energy.Now()))) return;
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
            Chrome.Dialog("Bring them back?", $"Bring {GameData.UnitName(id)} back now for {cost} crystals? You have {Save.crystals:N0}. They still bring back the full rewards.", "Bring back", () =>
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
            Sfx.Play(Sfx.Ult, 0.25f, 1.3f);
            Haptics.Play(Buzz.Light);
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
            foreach (var r in got) rows.Add($"<color=#FFCF6B>{GameData.UnitName(r.hunterId)}</color>{(r.leveledUp ? "  <color=#7EE0B5>Level up</color>" : "")}\n<size=36>{RewardLine(r)}</size>");
            if (got.Count > 1) rows.Add($"<color=#FFCF6B>In all</color>\n<size=36>{RewardLine(sum)}{(cores > 0 ? $", {cores} cores" : "")}</size>");
            Chrome.Dialog(got.Count == 1 ? "Back from the trip" : $"{got.Count} hunters are back", string.Join("\n\n", rows), "Great", null, null);
        }
    }
}
