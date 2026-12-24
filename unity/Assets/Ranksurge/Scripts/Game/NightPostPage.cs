using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Kaelport Night Post on screen: a paper front page over Home after some hours away. What it says comes from
    /// Core.NightPost; when the player was last here and the last boss news are kept on the phone, not in the save.
    /// </summary>
    public static class NightPostPage
    {
        const string SeenKey = "nightpost.seen", NewsKey = "nightpost.news", WhoKey = "nightpost.who", TurnsKey = "nightpost.turns";
        static readonly Color Paper = Palette.Hex("#D9D5D1"), Print = Palette.Hex("#1B1820"), Faded = Palette.Hex("#4A4550");
        /// <summary>When the player was here before the hours away that are still to be told about. 0 when there are none.</summary>
        static long _since;
        static Image _sheet;
        /// <summary>The save the open page was written from.</summary>
        static PlayerSave _for;

        /// <summary>Marks that the player is here now, and remembers a long gap until Home can show the page.</summary>
        public static void Stamp()
        {
            long now = Energy.Now(), last = PlayerPrefs.GetInt(SeenKey, 0);
            if (last > 0 && now - last >= Core.NightPost.HoursAway * 3600L) _since = last;
            PlayerPrefs.SetInt(SeenKey, (int)now);
        }

        /// <summary>Keeps a boss's first fall for the next page.</summary>
        public static void Note(int district, Difficulty tier, string who, int turns)
        {
            PlayerPrefs.SetInt(NewsKey, 1 + district + 100 * (int)tier);
            PlayerPrefs.SetInt(TurnsKey, turns);
            PlayerPrefs.SetString(WhoKey, who ?? "");
        }

        static BossNews News()
        {
            int n = PlayerPrefs.GetInt(NewsKey, 0) - 1;
            return n < 0 ? null : new BossNews { district = n % 100, tier = (Difficulty)(n / 100), turns = PlayerPrefs.GetInt(TurnsKey, 0), who = PlayerPrefs.GetString(WhoKey, "") };
        }

        /// <summary>Opens the page if one is due. False when there is none.</summary>
        public static bool Show(PlayerSave s, Action done)
        {
            Stamp();
            // A sheet on its way out with its screen (after a save was replaced) still counts as there until the frame ends.
            if (_sheet && _for == s) return true;
            _sheet = null;
            // Not due now is not due later either: an old gap must not turn up after the guided start.
            if (!Core.NightPost.Due(s, _since, Energy.Now())) { _since = 0; return false; }
            _for = s;
            Open(s, Core.NightPost.Write(s, News(), LoginCalendar.Today, Energy.Now()), done);
            return true;
        }

        static void Open(PlayerSave s, NightPage page, Action done)
        {
            void Shut(bool collect)
            {
                string got = null;
                if (collect && page.ready > 0)
                {
                    var all = new Haul();
                    if (!Chrome.Try(() => { foreach (var (_, h) in TodayScreen.TakeAll(s)) all.Add(h); })) return;
                    got = all.Words;
                    Sfx.Play(Sfx.Coin, 0.7f);
                }
                // Told once: the same news is not printed again.
                _since = 0;
                PlayerPrefs.SetInt(NewsKey, 0);
                Rift.Close(_sheet);
                _sheet = null;
                done?.Invoke();
                if (!string.IsNullOrEmpty(got)) Chrome.Toast("Collected " + got, Rift.Ask);
            }
            _sheet = Rift.Sheet("night-post", () => Shut(false));
            var root = _sheet.transform;
            const float edge = 38, buttons = 350;
            var paper = Ui.Image(root, Art.Pixel, Paper, "paper").rectTransform.Fill(edge, buttons + 40, edge, 30);
            var torn = Ui.Image(root, Art.TornEdge, Paper, "torn").rectTransform;
            torn.Strip(false, buttons - 14, 56, edge);
            torn.pivot = new Vector2(0.5f, 0.5f);
            torn.anchoredPosition = new Vector2(0, buttons + 14);
            torn.localScale = new Vector3(1, -1, 1);
            Front(paper, page);

            bool share = Share.Can;
            Rift.Main(root, page.ready > 0 ? "Collect and head out" : "Head out", () => Shut(true), page.ready > 1 ? $"{page.ready} rewards" : page.ready == 1 ? "1 reward" : null, 72)
                .Rt().At(0.5f, 0, 0, 164, Rift.Wide, 156);
            // With nothing to collect, the orange button is already the way out.
            float w = share && page.ready > 0 ? (Rift.Wide - 16) / 2 : Rift.Wide;
            if (page.ready > 0) Rift.Button(root, "Not now", () => Shut(false), 42).Rt().At(0, 0, Rift.Side, 26, w, 118);
            if (share) Rift.Button(root, "Share this page", () => Share.Picture(paper, "Kaelport Night Post"), 42).Rt().At(1, 0, -Rift.Side, 26, w, 118);
        }

        static Text Set(Transform p, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Rift.Words(p, text, size, c, align);
            t.font = Ui.TitleFont;
            return t;
        }

        static void Rule(RectTransform p, float y, float thick) => Ui.Image(p, Art.Pixel, Print, "rule").rectTransform.Strip(true, -y, thick, 50);

        /// <summary>The printed part. The picture takes what height the words leave.</summary>
        static void Front(RectTransform p, NightPage page)
        {
            const float side = 50, stories = 330, head = 210;
            float w = 1080 - 2 * 38 - 2 * side;
            Set(p, "Kaelport Night Post", 92, Print, TextAnchor.MiddleCenter).Fits(60).rectTransform.Strip(true, -28, 116, side);
            Rule(p, 152, 5);
            var day = System.DateTime.Now;
            Rift.Words(p, day.ToString("dddd d MMMM", System.Globalization.CultureInfo.InvariantCulture), 36, Print, TextAnchor.MiddleLeft).rectTransform.Strip(true, -162, 58, side);
            Rift.Words(p, "While you were away", 36, Print, TextAnchor.MiddleRight).rectTransform.Strip(true, -162, 58, side);
            Rule(p, 224, 2);
            Set(p, page.headline, 86, Print, TextAnchor.MiddleLeft).Fits(52).rectTransform.Strip(true, -240, head, side);
            float top = 240 + head + 16, room = p.rect.height - top - 76 - stories - 10, pic = Mathf.Min(Art.PrintH, room);
            var raw = Ui.Rect(p, "picture").At(0.5f, 1, 0, -top, w, pic).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.texture = Art.Newsprint(GameData.Districts[page.district].bossMonsterId);
            raw.uvRect = new Rect(0, 1 - pic / Art.PrintH, 1, pic / Art.PrintH);
            float y = top + pic;
            Rift.Words(p, page.caption, 38, Print, TextAnchor.MiddleLeft).Fits(30).rectTransform.Strip(true, -y - 6, 60, side);
            y += 76;
            Rule(p, y, 2);
            float col = (w - 50) / 2;
            // Both heads take the same height, so the two stories start on one line.
            float heads = page.stories.Any(t => t.head.Length * 23 > col) ? 128 : 66;
            for (int i = 0; i < page.stories.Count; i++)
            {
                float x = side + i * (col + 50);
                Set(p, page.stories[i].head, 50, Print, TextAnchor.UpperLeft).Fits(38).rectTransform.At(0, 1, x, -y - 20, col, heads);
                Rift.Words(p, page.stories[i].body, 38, Faded).Fits(30).rectTransform.At(0, 1, x, -y - 26 - heads, col, stories - 36 - heads);
            }
            if (page.stories.Count > 1) Ui.Image(p, Art.Pixel, Faded, "fold").rectTransform.At(0.5f, 1, 0, -y - 24, 2, stories - 50);
        }
    }
}
