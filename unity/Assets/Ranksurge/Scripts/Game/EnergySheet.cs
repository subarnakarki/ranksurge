using System;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Energy for replays: the meter, when the next point comes, and the ways to top it up (a saved free refill, or a
    /// refill for crystals). Opened from the energy pill in the top bar and whenever a replay is short on energy.
    /// </summary>
    public static class EnergySheet
    {
        /// <summary>Opens the sheet. <paramref name="done"/> runs after a refill, to refresh what's behind.</summary>
        public static void Open(PlayerSave s, Action done = null)
        {
            string today = LoginCalendar.Today;
            long now = Energy.Now();
            var shade = Ui.Image(App.I.UiRoot, Art.Pixel, new Color(0, 0, 0, 0.75f), "energy-sheet");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            shade.Tappable(Close);
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 1000, 900);
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<Button>(); // swallow taps so they don't close the sheet

            var icon = Ui.Image(panel.transform, Icons.Currency("energy"), Color.white, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.AtC(0.5f, 1, -230, -100, 120, 120);
            int amount = Energy.Amount(s, now), cap = Energy.Cap(s, now);
            var big = Ui.Text(panel.transform, $"{amount} <size=40><color=#B9B2A6>/ {cap}</color></size>", 76, Palette.SurgeCore, TextAnchor.MiddleLeft, true).Shadowed();
            big.rectTransform.AtC(0.5f, 1, 90, -100, 460, 110);
            var next = Ui.Text(panel.transform, NextLine(s, now), 30, Palette.TextDim, TextAnchor.MiddleCenter);
            next.rectTransform.Strip(true, -180, 50, 40);
            next.gameObject.AddComponent<EnergyClock>().Bind(s, next, NextLine);
            var how = Ui.Text(panel.transform, "Replaying a cleared breach uses energy, by hand or on Auto. First clears are free, and a lost replay costs only 1.",
                28, Palette.Parchment, TextAnchor.MiddleCenter);
            how.horizontalOverflow = HorizontalWrapMode.Wrap;
            how.rectTransform.Strip(true, -240, 100, 50);

            float y = 370;
            // A saved free refill comes first: it costs nothing and doesn't use up today's paid refills.
            int free = s.energy?.freeRefills ?? 0;
            Row(panel.transform, ref y, $"Free refill  <size=26><color=#B9B2A6>You have {free}. From the daily mission chest and day 7 of the login calendar.</color></size>",
                free > 0 ? "Use" : "None", free > 0 && Energy.RefillBlock(s, today, now, true) == null,
                () => DoRefill(s, today, true, Close, done));
            int left = Energy.RefillsLeft(s, today), price = Energy.RefillPrice(s, today);
            Row(panel.transform, ref y, $"Refill +{cap}  <size=26><color=#B9B2A6>{(left > 0 ? $"{left} of {Energy.MaxRefillsPerDay} left today. Price goes up after each one." : "No refills left today. They reset at midnight.")}</color></size>",
                left > 0 ? $"◆ {price}" : "Done", Energy.RefillBlock(s, today, now, false) == null,
                () => Chrome.Dialog("Refill energy?", $"Spend {price} crystals for {cap} energy? You'll have {s.crystals - price:N0} crystals left.", "Refill",
                    () => DoRefill(s, today, false, Close, done)));
            var tonic = Ui.Text(panel.transform, $"The Shard Shop sells an energy tonic too: {Energy.TonicEnergy} energy for {Energy.TonicShards} shards, twice a day.",
                26, Palette.TextDim, TextAnchor.MiddleCenter);
            tonic.horizontalOverflow = HorizontalWrapMode.Wrap;
            tonic.rectTransform.Strip(true, -y - 10, 70, 50);

            var close = Ui.Button(panel.transform, "Close", Close, Ui.Style.Secondary, 34);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 70, 320, 96);
        }

        static string NextLine(PlayerSave s, long now)
        {
            int secs = Energy.SecondsToNext(s, now);
            return secs <= 0 ? "The timer stops at the cap. Refills can go past it."
                : $"+1 in {Energy.Clock(secs)}  ·  1 every {Energy.SecondsPerPoint / 60} minutes";
        }

        static void Row(Transform panel, ref float y, string text, string label, bool on, Action act)
        {
            var row = Ui.Panel(panel, Palette.PanelDark, "row");
            row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
            row.rectTransform.pivot = new Vector2(0.5f, 1);
            row.rectTransform.anchoredPosition = new Vector2(0, -y);
            row.rectTransform.sizeDelta = new Vector2(-60, 150);
            var t = Ui.Text(row.transform, text, 34, Palette.Parchment, TextAnchor.MiddleLeft, true);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.rectTransform.Fill(30, 10, 260, 10);
            var b = Ui.Button(row.transform, label, act, Ui.Style.Primary, 32);
            b.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 220, 100);
            b.SetEnabled(on);
            y += 166;
        }

        static void DoRefill(PlayerSave s, string today, bool free, Action close, Action done)
        {
            int got = 0;
            if (!Chrome.Try(() => got = Energy.Refill(s, today, Energy.Now(), free))) return;
            close();
            Sfx.Play(Sfx.Ult, 0.5f, 1.3f);
            Chrome.Toast($"+{got} energy", Palette.SurgeGold);
            done?.Invoke();
        }

        /// <summary>
        /// A replay that energy doesn't cover: says how much it needs and offers a refill, or fewer runs when some fit.
        /// <paramref name="run"/> takes the number of runs to play.
        /// </summary>
        public static void Short(PlayerSave s, int need, int runsWanted, int runsAffordable, Action<int> run, Action refreshed = null)
        {
            int have = Energy.Amount(s, Energy.Now());
            string what = runsWanted > 1 ? $"{runsWanted} runs need {need} energy" : $"This replay needs {need} energy";
            var panel = Chrome.Dialog("Not enough energy", $"{what}, and you have {have}.", "Refill", () => Open(s, refreshed),
                runsAffordable >= 1 && runsWanted > 1 ? $"Run {runsAffordable}" : "Cancel",
                runsAffordable >= 1 && runsWanted > 1 ? () => run(runsAffordable) : (Action)null);
            // A way out that does neither.
            var x = Ui.Button(panel, "×", () => { var d = panel.parent; if (d) UnityEngine.Object.Destroy(d.gameObject); }, Ui.Style.Ghost, 44);
            x.GetComponent<RectTransform>().At(1, 1, -10, -10, 90, 90);
        }
    }

    /// <summary>Keeps an energy line up to date once a second while it's on screen.</summary>
    public sealed class EnergyClock : MonoBehaviour
    {
        PlayerSave _s; Text _t; Func<PlayerSave, long, string> _line; float _next;
        public void Bind(PlayerSave s, Text t, Func<PlayerSave, long, string> line) { _s = s; _t = t; _line = line; }
        void Update()
        {
            if (_s == null || _t == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1;
            _t.text = _line(_s, Energy.Now());
        }
    }
}
