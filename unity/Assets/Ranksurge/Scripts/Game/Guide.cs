using System;
using System.Collections;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The first-play guide: short coach cards shown once each, the first time a player reaches each moment.
    /// Which cards were seen is kept in the save, so the guide never repeats after an update.
    /// </summary>
    public static class Guide
    {
        public const int MapIntro = 1, BattleIntro = 2, BattleUlt = 4, AfterFirstWin = 8, SummonIntro = 16, TeamIntro = 32, ArenaIntro = 64, HomeIntro = 128;

        static int _toldAt = -1;

        public static bool Seen(int step) => App.I?.Save != null && (App.I.Save.guideSeen & step) != 0;

        static void Mark(int step)
        {
            if (App.I?.Save == null) return;
            App.I.Save.guideSeen |= step;
            App.I.Persist();
        }

        /// <summary>
        /// Shows a coach card once. <paramref name="focus"/> gets a pulsing ring that stays until the screen changes.
        /// <paramref name="top"/> puts the card near the top so it doesn't cover the bottom controls.
        /// </summary>
        public static bool Once(int step, string title, string body, RectTransform focus = null, bool top = false, Action done = null)
        {
            // The guided first 10 minutes has its own one-line prompts; coach cards wait until it is over.
            if (Seen(step) || TutorialFlow.Active) return false;
            Mark(step);
            Show(title, body, focus, top, done);
            return true;
        }

        /// <summary>
        /// Shows the next tutorial tip (Core.Tips) once, if one is unlocked and unseen. One per visit, so call it
        /// only when no guide card was shown. False when there was nothing to show.
        /// </summary>
        public static bool NextTip(Action done = null, bool top = false)
        {
            var s = App.I?.Save;
            // At most one between two won fights: a new card on every visit to Home was in the way.
            if (s == null || Tutorial.Active(s) || s.stats.wins == _toldAt) return false;
            var tip = Tips.Next(s);
            if (tip == null) return false;
            _toldAt = s.stats.wins;
            ShowTip(tip, top, done);
            return true;
        }

        /// <summary>Shows one tip and marks it seen. Battle tips go at the top so they don't cover the skills.</summary>
        public static void ShowTip(Tip tip, bool top, Action done)
        {
            Tips.Mark(App.I.Save, tip.id);
            App.I.Persist();
            var body = tip.body + (string.IsNullOrEmpty(tip.where) ? "" : $"\n<color=#FFCF6B>Find it:</color> {tip.where}");
            Show(tip.title, body, null, top, done);
        }

        public static void Show(string title, string body, RectTransform focus, bool top, Action done)
        {
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Rift.Ink.WithA(0.5f), "guide");

            var card = Rift.Panel(shade.transform, Rift.Box, "card");
            card.rectTransform.AtC(0.5f, top ? 1 : 0, 0, 0, 984, 380);
            // Kai is the guide's voice.
            Rift.Portrait(Ui.Rect(card.transform, "kai").At(0, 1, 0, 0, 190, 220), "kai", 190, 220);
            Rift.Head(card.transform, title, 68, Rift.Text, TextAnchor.MiddleLeft, "title").Fits(44).rectTransform.At(0, 1, 226, -26, 720, 84);
            var b = Rift.Words(card.transform, body, 38, Rift.Text);
            b.rectTransform.Fill(226, 170, 38, 122);
            // As tall as its text: title, words, then the button with room above it.
            float height = Mathf.Max(420, 122 + b.preferredHeight + 184);
            card.rectTransform.AtC(0.5f, top ? 1 : 0, 0, top ? -200 - height / 2 : 220 + height / 2, 984, height);

            void Close()
            {
                if (shade) UnityEngine.Object.Destroy(shade.gameObject);
                if (focus) Ring(focus);
                done?.Invoke();
            }
            OverlayBack.Set(shade.gameObject, Close);
            var ok = Ui.Button(card.transform, "Got it", Close, Ui.Style.Primary, 44);
            ok.GetComponent<RectTransform>().At(1, 0, -36, 32, 340, 120);

            var g = card.gameObject.AddComponent<CanvasGroup>();
            App.I.StartCoroutine(FadeIn(g, card.rectTransform));
            Sfx.Play(Sfx.Reveal, 0.35f, 1.2f);
        }

        /// <summary>A pulsing gold ring drawn on a UI element to show where to tap.</summary>
        public static void Ring(RectTransform focus)
        {
            var ring = Ui.Image(focus, Art.Glow, Palette.Gold.WithA(0.85f), "guide-ring");
            ring.rectTransform.Fill(-70, -70, -70, -70);
            ring.raycastTarget = false;
            ring.gameObject.AddComponent<Pulse>();
            ring.transform.SetAsFirstSibling();
        }

        static IEnumerator FadeIn(CanvasGroup g, RectTransform rt)
        {
            g.alpha = 0;
            var home = rt.anchoredPosition;
            rt.anchoredPosition = home + new Vector2(0, -30);
            yield return Tween.Value(0.25f, k => { if (!rt) return; g.alpha = k; rt.anchoredPosition = home + new Vector2(0, -30 * (1 - k)); }, Ease.OutCubic);
        }
    }

    /// <summary>The seven daily rewards, opened from Today, and once by the tutorial.</summary>
    public static class LoginCalendar
    {
        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        public static bool Ready => App.I?.Save != null && LoginRewards.CanClaim(App.I.Save, Today);

        public static void Open(Action closed = null)
        {
            var save = App.I.Save;
            var shade = Popup.Shade(App.I.UiRoot, Rift.Ink.WithA(0.88f), "login");
            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 1000, 1130);
            Rift.Head(panel.transform, "Daily rewards", 92, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -30, 110, 40);
            Rift.Words(panel.transform, "One for each day you play. Missing a day loses nothing.", 38, Rift.Dim, TextAnchor.MiddleLeft).Fits(34).rectTransform.Strip(true, -138, 56, 42);

            bool ready = LoginRewards.CanClaim(save, Today);
            int next = LoginRewards.NextDay(save), days = LoginRewards.Days;
            const float gap = 14, w = (920 - 3 * gap) / 4, h = 300;
            for (int i = 0; i < days; i++)
            {
                var r = LoginRewards.Cycle[i];
                bool big = i == days - 1, taken = i < next, today = i == next && ready;
                int row = i / 4, col = i % 4;
                var cell = Rift.Panel(panel.transform, today ? Rift.Ask : Rift.Lift.WithA(taken ? 0.45f : 1), "day" + i);
                cell.rectTransform.At(0, 1, 40 + col * (w + gap), -218 - row * (h + gap), big ? 2 * w + gap : w, h);
                var ink = today ? Rift.Ink : taken ? Rift.Dim : Rift.Text;
                Rift.Words(cell.transform, today ? "Today" : $"Day {i + 1}", 36, ink, TextAnchor.MiddleCenter, true).rectTransform.Strip(true, -14, 48);
                var pic = Ui.Image(cell.transform, taken ? Icons.Get("line-check") : Icons.Currency(r.sTickets > 0 ? "s-ticket" : r.crystals > 0 ? "crystals" : "gold"), taken ? Rift.Good : Color.white, "icon");
                pic.preserveAspect = true;
                pic.rectTransform.Fill(24, 112, 24, 66);
                Rift.Words(cell.transform, taken ? "Taken" : Amount(r), 36, ink, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 12, 96, 8);
            }

            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); closed?.Invoke(); }
            OverlayBack.Set(shade.gameObject, Close);
            if (ready)
            {
                Rift.Main(panel.transform, $"Collect day {next + 1}", () =>
                {
                    LoginRewards.Reward got = default;
                    if (!Chrome.Try(() => got = LoginRewards.Claim(save, Today))) return;
                    Sfx.Play(Sfx.Reveal, 0.6f);
                    Haptics.Play(Buzz.Light);
                    Close();
                    Chrome.Toast("Collected " + got.Label, Rift.Ask);
                    App.I.Show(new HomeScreen());
                }).Rt().AtC(0.5f, 0, 0, 120, 760, 150);
            }
            else
            {
                Rift.Words(panel.transform, "Come back tomorrow for the next one.", 38, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 0, 42, 60, 560, 120);
                Rift.Button(panel.transform, "Close", Close, 44, Rift.Lift).Rt().At(1, 0, -40, 56, 300, 128);
            }
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.06f, 0.25f));
        }

        static string Amount(LoginRewards.Reward r) =>
            r.sTickets > 0 ? $"S-rank ticket\n+ {r.crystals} crystals"
            : r.crystals > 0 && r.gold > 0 ? $"{r.crystals} crystals\n{r.gold:N0} gold" : r.crystals > 0 ? $"{r.crystals}\ncrystals" : $"{r.gold:N0}\ngold";
    }
}
