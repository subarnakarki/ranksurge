using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Daily missions (reset at midnight, with a bonus chest) and one-time achievements.</summary>
    public sealed class MissionsScreen : GameScreen
    {
        static int _tab;
        public override string Place => base.Place + _tab;

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.8f);
            Chrome.TopBar(Root, Save, "Missions", () => App.Show(new HomeScreen()));
            string today = LoginCalendar.Today;

            var row = Ui.Rect(Root, "tabs").Strip(true, -150, 90, 30);
            string[] names = { "Daily", "Achievements" };
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                int waiting = i == 0 ? DailyWaiting(today) : AchievementsWaiting();
                var b = Ui.Button(row, waiting > 0 ? $"{names[i]}  ({waiting})" : names[i], () => { _tab = k; App.Show(this); }, i == _tab ? Ui.Style.Primary : Ui.Style.Secondary, 34);
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i / 2f, 0); rt.anchorMax = new Vector2((i + 1) / 2f, 1);
                rt.offsetMin = new Vector2(6, 0); rt.offsetMax = new Vector2(-6, 0);
            }

            var view = Scroll.Make(Root, "list", 0, 180, 0, 260);
            float y = 10;
            if (_tab == 0) y = Daily(view.content, today, y); else y = AchievementList(view.content, y);
            view.content.sizeDelta = new Vector2(0, y + 30);
            Chrome.BottomNav(Root, Chrome.Tab.Missions);
        }

        public override void Back() => App.Show(new HomeScreen());

        int DailyWaiting(string today)
        {
            int n = 0;
            for (int i = 0; i < Missions.Dailies.Length; i++) if (Missions.DailyDone(Save, i, today) && !Missions.DailyClaimed(Save, i, today)) n++;
            if (Missions.AllDailiesClaimed(Save, today) && !Missions.ChestClaimed(Save, today)) n++;
            return n;
        }

        int AchievementsWaiting()
        {
            int n = 0;
            for (int i = 0; i < Missions.Achievements.Length; i++) if (Missions.AchievementDone(Save, i) && !Missions.AchievementClaimed(Save, i)) n++;
            return n;
        }

        static string Reward(int crystals, int gold) =>
            crystals > 0 && gold > 0 ? $"<color=#7DD3FC>◆</color> {crystals}  <color=#F2C86B>●</color> {gold:N0}"
            : crystals > 0 ? $"<color=#7DD3FC>◆</color> {crystals} crystals" : $"<color=#F2C86B>●</color> {gold:N0} gold";

        float Daily(RectTransform c, string today, float y)
        {
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            var reset = Ui.Text(c, $"New missions in {(int)left.TotalHours}h {left.Minutes}m", 28, Palette.TextDim, TextAnchor.MiddleLeft, true);
            reset.rectTransform.Strip(true, -y, 50, 34);
            y += 60;
            y = ClaimAll(c, y, DailyWaiting(today), () => Missions.ClaimAllDaily(Save, today));

            // The breach quest pays out by itself after the third win of the day.
            int clears = Save.daily != null && !CalendarDay.IsNew(Save.daily.day, today) ? Save.daily.clears : 0;
            bool questDone = Save.daily != null && !CalendarDay.IsNew(Save.daily.day, today) && Save.daily.claimed;
            y = Row(c, y, "Clear 3 breaches <size=24><color=#B9B2A6>(paid on the spot)</color></size>", Math.Min(clears, Breach.DailyQuestBreaches), Breach.DailyQuestBreaches,
                Reward(Breach.DailyQuestCrystals, 0), questDone ? "Paid" : null, false, questDone, null);

            for (int i = 0; i < Missions.Dailies.Length; i++)
            {
                var d = Missions.Dailies[i]; int k = i;
                bool done = Missions.DailyDone(Save, i, today), claimed = Missions.DailyClaimed(Save, i, today);
                y = Row(c, y, d.title, Missions.DailyProgress(Save, i, today), d.target, Reward(d.crystals, d.gold),
                    claimed ? "Claimed" : done ? "Claim" : null, done && !claimed, claimed,
                    () => Claim(() => Missions.ClaimDaily(Save, k, today), Reward(d.crystals, d.gold)));
            }

            // Bonus chest for claiming all five.
            int got = Enumerable.Range(0, Missions.Dailies.Length).Count(i => Missions.DailyClaimed(Save, i, today));
            bool all = Missions.AllDailiesClaimed(Save, today), chest = Missions.ChestClaimed(Save, today);
            y += 10;
            var box = Ui.Panel(c, Palette.Gold.WithA(all && !chest ? 0.28f : 0.12f), "chest");
            box.rectTransform.Strip(true, -y, 190, 30);
            var frame = Ui.Image(box.transform, Art.GlassEdge, Palette.Gold.WithA(0.8f), "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            if (all && !chest) { var g = Ui.Image(box.transform, Art.Glow, Palette.Gold.WithA(0.5f), "glow"); g.rectTransform.Fill(-40, -40, -40, -40); g.transform.SetAsFirstSibling(); g.gameObject.AddComponent<Pulse>(); }
            var icon = Ui.Image(box.transform, Icons.Currency("chest"), Color.white, "icon");
            icon.preserveAspect = true; icon.rectTransform.At(0, 0.5f, 24, 0, 140, 140);
            var t = Ui.Text(box.transform, $"Daily chest  <size=26><color=#A7ADC4>{got} / {Missions.Dailies.Length} claimed</color></size>\n<size=28>{Reward(Missions.ChestCrystals, 0)} + an energy refill</size>", 34, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            t.rectTransform.Fill(190, 10, 280, 10);
            var b = Ui.Button(box.transform, chest ? "Opened" : "Open", () => Claim(() => Missions.ClaimChest(Save, today), Reward(Missions.ChestCrystals, 0) + " + an energy refill"), Ui.Style.Primary, 30);
            b.GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 230, 84);
            b.SetEnabled(all && !chest, chest ? null : "Claim every daily mission first");
            return y + 200;
        }

        /// <summary>One button for everything ready, once there is more than one.</summary>
        float ClaimAll(RectTransform c, float y, int waiting, Func<(int crystals, int gold, int refills)> claim)
        {
            if (waiting < 2) return y;
            var b = Ui.Button(c, $"Claim all  ({waiting})", () =>
            {
                (int crystals, int gold, int refills) got = default;
                Claim(() => got = claim(), () => Reward(got.crystals, got.gold) + (got.refills > 0 ? " + an energy refill" : ""));
            }, Ui.Style.Primary, 36);
            b.GetComponent<RectTransform>().Strip(true, -y, 110, 30);
            return y + 130;
        }

        float AchievementList(RectTransform c, float y)
        {
            y = ClaimAll(c, y, AchievementsWaiting(), () => Missions.ClaimAllAchievements(Save));
            var order = Enumerable.Range(0, Missions.Achievements.Length)
                .OrderBy(i => Missions.AchievementClaimed(Save, i) ? 2 : Missions.AchievementDone(Save, i) ? 0 : 1)
                .ThenByDescending(i => Missions.AchievementProgress(Save, i) / (float)Missions.Achievements[i].target);
            foreach (var i in order)
            {
                var a = Missions.Achievements[i]; int k = i;
                bool done = Missions.AchievementDone(Save, i), claimed = Missions.AchievementClaimed(Save, i);
                y = Row(c, y, a.title, Missions.AchievementProgress(Save, i), a.target, Reward(a.crystals, a.gold),
                    claimed ? "Claimed" : done ? "Claim" : null, done && !claimed, claimed,
                    () => Claim(() => Missions.ClaimAchievement(Save, k), Reward(a.crystals, a.gold)));
            }
            return y;
        }

        float Row(RectTransform c, float y, string title, int progress, int target, string reward, string button, bool ready, bool finished, Action claim)
        {
            var row = Ui.Panel(c, ready ? Palette.Gold.WithA(0.16f) : Palette.Glass.WithA(finished ? 0.45f : 0.7f), "row");
            row.rectTransform.Strip(true, -y, 150, 30);
            if (ready)
            {
                var f = Ui.Image(row.transform, Art.GlassEdge, Palette.Gold.WithA(0.9f), "frame");
                f.rectTransform.Fill(-2, -2, -2, -2);
            }
            var t = Ui.Text(row.transform, title, 32, finished ? Palette.TextDim : Palette.TextMain, TextAnchor.UpperLeft, true);
            t.rectTransform.Fill(28, 70, 290, 18);
            var r = Ui.Text(row.transform, reward, 26, Palette.TextMain, TextAnchor.UpperRight, true);
            r.rectTransform.Fill(28, 70, 290, 20);
            var bar = Bar.Make(row.transform, ready || finished ? Palette.Gold : Palette.Hex("#7DD3FC"), Palette.NavyDeep.WithA(0.6f));
            bar.GetComponent<RectTransform>().At(0, 0, 28, 30, 560, 22);
            bar.Set(target <= 0 ? 1 : progress / (float)target, true);
            var p = Ui.Text(row.transform, $"{progress} / {target}", 24, Palette.TextDim, TextAnchor.MiddleLeft, true);
            p.rectTransform.At(0, 0, 604, 22, 160, 40);
            if (button != null)
            {
                var b = Ui.Button(row.transform, button, () => claim?.Invoke(), Ui.Style.Primary, 30);
                b.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 230, 84);
                b.SetEnabled(ready);
                if (ready) b.gameObject.AddComponent<Pulse>();
            }
            return y + 166;
        }

        void Claim(Action act, string reward) => Claim(act, () => reward);

        void Claim(Action act, Func<string> reward)
        {
            if (!Chrome.Try(act)) return;
            Sfx.Play(Sfx.Coin, 0.7f);
            Chrome.Toast("Claimed " + reward(), Palette.Gold);
            App.Show(this);
        }
    }
}
