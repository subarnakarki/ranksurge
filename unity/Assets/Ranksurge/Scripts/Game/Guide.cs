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
        public static bool NextTip(Action done = null)
        {
            var s = App.I?.Save;
            var tip = s == null || Tutorial.Active(s) ? null : Tips.Next(s);
            if (tip == null) return false;
            ShowTip(tip, false, done);
            return true;
        }

        /// <summary>Shows one tip and marks it seen. Battle tips go at the top so they don't cover the skills.</summary>
        public static void ShowTip(Tip tip, bool top, Action done)
        {
            Tips.Mark(App.I.Save, tip.id);
            App.I.Persist();
            var body = tip.body + (string.IsNullOrEmpty(tip.where) ? "" : $"\n<color=#F2C86B>Find it:</color> {tip.where}");
            Show(tip.title, body, null, top, done, 30);
        }

        public static void Show(string title, string body, RectTransform focus, bool top, Action done, int bodySize = 32)
        {
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Palette.NavyDeep.WithA(0.5f), "guide");

            var card = Ui.Panel(shade.transform, new Color(0.06f, 0.06f, 0.08f, 0.96f), "card");
            card.rectTransform.AtC(0.5f, top ? 1 : 0, 0, 0, 960, 380);
            var edge = Ui.Image(card.transform, Art.Pixel, Palette.Gold, "edge");
            edge.rectTransform.Strip(true, 0, 6);

            // Kai's portrait as the guide's voice.
            var face = Ui.Image(card.transform, Art.HeroRound("kai"), Color.white, "kai");
            face.rectTransform.At(0, 1, 30, -40, 140, 140);
            face.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(card.transform, "kai");
            if (tb) tb.rectTransform.AtC(0, 1, 149, -159, 46, 46);
            var t = Ui.Text(card.transform, title, 40, Palette.GoldLight, TextAnchor.UpperLeft, true).Shadowed();
            t.rectTransform.At(0, 1, 200, -40, 730, 56);
            var b = Ui.Text(card.transform, body, bodySize, Palette.TextMain, TextAnchor.UpperLeft);
            b.rectTransform.Fill(200, 120, 30, 100);
            b.lineSpacing = 1.05f;
            // As tall as its text: title, words, then the button with room above it.
            float height = Mathf.Max(380, 100 + b.preferredHeight + 150);
            card.rectTransform.AtC(0.5f, top ? 1 : 0, 0, top ? -230 - height / 2 : 370 + height / 2, 960, height);

            void Close()
            {
                if (shade) UnityEngine.Object.Destroy(shade.gameObject);
                if (focus) Ring(focus);
                done?.Invoke();
            }
            OverlayBack.Set(shade.gameObject, Close);
            var ok = Ui.Button(card.transform, "Got it", Close, Ui.Style.Primary, 36);
            ok.GetComponent<RectTransform>().At(1, 0, -30, 26, 260, 90);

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

    /// <summary>The 7-day login calendar, opened once a day from the map.</summary>
    public static class LoginCalendar
    {
        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        public static bool Ready => App.I?.Save != null && LoginRewards.CanClaim(App.I.Save, Today);

        public static void Open(Action closed = null)
        {
            var save = App.I.Save;
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Palette.NavyDeep.WithA(0.75f), "login");
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 40, 1000, 1040);
            var frame = Ui.Image(panel.transform, Art.GlassEdge, Palette.Gold.WithA(0.6f), "frame");
            frame.rectTransform.Fill(-4, -4, -4, -4);
            var title = Ui.Text(panel.transform, "Daily Hunter Supply", 52, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            title.rectTransform.Strip(true, -30, 80);
            var sub = Ui.Text(panel.transform, "Log in each day for a reward. Day 7 is the big one.", 30, Palette.TextDim, TextAnchor.MiddleCenter);
            sub.rectTransform.Strip(true, -110, 50, 40);

            bool ready = LoginRewards.CanClaim(save, Today);
            int next = LoginRewards.NextDay(save);
            int days = LoginRewards.Days;
            const float cw = 210, ch = 230, gap = 20;
            for (int i = 0; i < days; i++)
            {
                var r = LoginRewards.Cycle[i];
                bool big = i == days - 1;
                bool claimed = i < next;
                bool today = i == next && ready;
                int row = i < 4 ? 0 : 1;
                int col = i < 4 ? i : i - 4;
                float w = big ? cw * 2 + gap : cw;
                float rowWidth = row == 0 ? 4 * cw + 3 * gap : 2 * cw + gap + (cw * 2 + gap) + gap;
                float x = -rowWidth / 2 + col * (cw + gap) + w / 2;
                float y = row == 0 ? 210 : -50;

                var cell = Ui.Panel(panel.transform, today ? Palette.Gold.WithA(0.22f) : Palette.NavyDeep.WithA(0.45f), "day" + i);
                cell.rectTransform.AtC(0.5f, 0.5f, x, y, w, ch);
                if (today)
                {
                    var halo = Ui.Image(cell.transform, Art.Glow, Palette.Gold.WithA(0.6f), "halo");
                    halo.rectTransform.Fill(-40, -40, -40, -40);
                    halo.raycastTarget = false;
                    halo.gameObject.AddComponent<Pulse>();
                    halo.transform.SetAsFirstSibling();
                }
                var day = Ui.Text(cell.transform, $"Day {i + 1}", 28, today ? Palette.GoldLight : Palette.TextDim, TextAnchor.UpperCenter, true);
                day.rectTransform.Strip(true, -12, 40);
                var ticket = r.sTickets > 0 ? Icons.Currency("s-ticket") : null;
                if (ticket != null)
                {
                    // Day 7's S-rank ticket shows as its own icon.
                    var ti = Ui.Image(cell.transform, ticket, Color.white, "s-ticket");
                    ti.rectTransform.Fill(0, 60, 0, 50);
                    ti.preserveAspect = true;
                    ti.raycastTarget = false;
                }
                else
                {
                    string icon = r.crystals > 0 ? "◆" : "●";
                    var iconColor = r.crystals > 0 ? Palette.Hex("#7DD3FC") : Palette.Gold;
                    var ic = Ui.Text(cell.transform, icon, big ? 96 : 72, iconColor, TextAnchor.MiddleCenter, true).Shadowed();
                    ic.rectTransform.Fill(0, 60, 0, 50);
                }
                var amt = Ui.Text(cell.transform, Amount(r), 26, Palette.TextMain, TextAnchor.LowerCenter, true);
                amt.rectTransform.Strip(false, 12, 60, 6);
                if (claimed)
                {
                    var dim = Ui.Image(cell.transform, Art.Pixel, Palette.NavyDeep.WithA(0.55f), "claimed");
                    dim.rectTransform.Fill();
                    var tick = Ui.Text(cell.transform, "✓", 80, Palette.Heal, TextAnchor.MiddleCenter, true).Shadowed();
                    tick.rectTransform.Fill();
                }
            }

            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); closed?.Invoke(); }
            OverlayBack.Set(shade.gameObject, Close);
            if (ready)
            {
                var claim = Ui.Button(panel.transform, $"Claim day {next + 1}", () =>
                {
                    LoginRewards.Reward got = default;
                    if (!Chrome.Try(() => got = LoginRewards.Claim(save, Today))) return;
                    Sfx.Play(Sfx.Reveal, 0.6f);
                    Close();
                    Chrome.Toast("Claimed " + got.Label, Palette.SurgeCore);
                    App.I.Show(new HomeScreen());
                }, Ui.Style.Primary, 40);
                claim.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 90, 520, 116);
            }
            else
            {
                var done = Ui.Text(panel.transform, "Come back tomorrow for the next reward.", 32, Palette.TextDim, TextAnchor.MiddleCenter);
                done.rectTransform.Strip(false, 170, 50, 40);
                var ok = Ui.Button(panel.transform, "Close", Close, Ui.Style.Secondary, 40);
                ok.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 90, 360, 110);
            }
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.06f, 0.25f));
        }

        static string Amount(LoginRewards.Reward r) =>
            r.sTickets > 0 ? (r.crystals > 0 ? $"S-rank ticket + {r.crystals}◆" : "S-rank ticket")
            : r.crystals > 0 && r.gold > 0 ? $"{r.crystals}◆ + {r.gold / 1000}k gold" : r.crystals > 0 ? $"{r.crystals} crystals" : $"{r.gold:N0} gold";
    }
}
