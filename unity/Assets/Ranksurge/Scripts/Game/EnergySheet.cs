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
            var shade = Popup.Shade(App.I.UiRoot, Rift.Ink.WithA(0.8f), "energy-sheet");
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            shade.Tappable(Close);
            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<Button>(); // swallow taps so they don't close the sheet

            int amount = Energy.Amount(s, now), cap = Energy.Cap(s, now);
            Rift.Coin(panel.transform, "energy").rectTransform.At(0, 1, 40, -34, 120, 120);
            Rift.Head(panel.transform, $"{amount} <size=60><color=#B9B2C8>of {cap}</color></size>", 104, Rift.Text, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 184, -34, 700, 120);
            var next = Rift.Words(panel.transform, NextLine(s, now), 38, Rift.Dim, TextAnchor.MiddleLeft).Fits(34);
            next.rectTransform.Strip(true, -160, 56, 44);
            next.gameObject.AddComponent<EnergyClock>().Bind(s, next, NextLine);
            Rift.Words(panel.transform, "Fighting a sealed breach again uses energy. New breaches are free, and losing a replay costs only 1.", 38, Rift.Text)
                .rectTransform.Strip(true, -228, 104, 44);

            float y = 356;
            // A saved free refill comes first: it costs nothing and doesn't use up today's paid refills.
            int free = s.energy?.freeRefills ?? 0;
            string noFree = Energy.RefillBlock(s, today, now, true);
            Row(panel.transform, ref y, "Free refill", free > 0 ? $"You have {free}" : "None left. The daily chest and day 7 give more",
                row => free > 0 ? Ui.Button(row, "Use", () => DoRefill(s, today, true, Close, done), noFree == null ? Ui.Style.Primary : Ui.Style.Secondary, 42) : null, noFree);
            int left = Energy.RefillsLeft(s, today), price = Energy.RefillPrice(s, today);
            Row(panel.transform, ref y, $"Refill +{cap}", left > 0 ? $"{left} of {Energy.MaxRefillsPerDay} left today. Each one costs more" : "No more today. They come back at midnight",
                row => left > 0 ? Rift.Buy(row, "Refill", "crystals", price.ToString("N0"),
                    () => Chrome.Dialog("Refill energy?", $"Spend {price:N0} crystals for {cap} energy? You'll have {s.crystals - price:N0} crystals left.", "Refill",
                        () => DoRefill(s, today, false, Close, done)), false, 40) : null, Energy.RefillBlock(s, today, now, false));
            Rift.Words(panel.transform, $"The Shop has an energy tonic too: {Energy.TonicEnergy} energy for {Energy.TonicShards} shards, twice a day.", 36, Rift.Dim)
                .rectTransform.Strip(true, -y - 8, 100, 44);
            Rift.Button(panel.transform, "Close", Close, 44, Rift.Lift).Rt().Strip(false, 40, 128, 44);
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 984, y + 300);
        }

        static string NextLine(PlayerSave s, long now)
        {
            int secs = Energy.SecondsToNext(s, now);
            return secs <= 0 ? "Full. Refills can still go past it"
                : $"+1 in {Energy.Clock(secs)}, one every {Energy.SecondsPerPoint / 60} minutes";
        }

        /// <summary>A way to get energy: what it is, a line about it, and its button when there is one to press.</summary>
        static void Row(Transform panel, ref float y, string title, string about, Func<Transform, Button> button, string why)
        {
            var row = Rift.Panel(panel, Rift.Raised, "row:" + title);
            row.rectTransform.Strip(true, -y, 176, 44);
            var b = button(row.transform);
            float right = b != null ? 290 : 30;
            Rift.Words(row.transform, title, 44, Rift.Text, TextAnchor.LowerLeft, true).rectTransform.At(0, 1, 28, -14, 868 - right, 56);
            Rift.Words(row.transform, about, 36, Rift.Dim).Fits(34).rectTransform.At(0, 1, 28, -74, 868 - right, 96);
            if (b != null)
            {
                b.Rt().At(1, 0.5f, -20, 0, 250, 136);
                b.SetEnabled(why == null, why);
            }
            y += 192;
        }

        static void DoRefill(PlayerSave s, string today, bool free, Action close, Action done)
        {
            int got = 0;
            if (!Chrome.Try(() => got = Energy.Refill(s, today, Energy.Now(), free))) return;
            close();
            Sfx.Play(Sfx.Ult, 0.25f, 1.3f);
            Chrome.Toast($"+{got} energy", Palette.Gold);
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
            var panel = Chrome.Dialog("Low on energy", $"{what}, and you have {have}.", "Refill", () => Open(s, refreshed),
                runsAffordable >= 1 && runsWanted > 1 ? $"Run {runsAffordable}" : "Cancel",
                runsAffordable >= 1 && runsWanted > 1 ? () => run(runsAffordable) : (Action)null);
            // A way out that does neither.
            var x = Ui.Button(panel, "×", () => { var d = panel.parent; if (d) UnityEngine.Object.Destroy(d.gameObject); }, Ui.Style.Secondary, 56);
            x.GetComponent<RectTransform>().At(1, 1, -20, -20, 108, 108);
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
