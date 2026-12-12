using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Music volume, sound effects on or off, starting over, and the build version.</summary>
    public sealed class SettingsScreen : GameScreen
    {
        readonly Func<GameScreen> _back;
        public SettingsScreen(Func<GameScreen> back = null) { _back = back ?? (() => new HomeScreen()); }

        public override void Back() => App.Show(_back());

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, "old-market-bg", 0.85f);
            Chrome.TopBar(Root, Save, "Settings", Back);
            var view = Scroll.Make(Root, "body", 40, 120, 40, 170);
            var body = view.content;

            float y = -20;
            y = Section(body, y, "Sound");
            y = MusicRow(body, y);
            y = SfxRow(body, y);
            y = Section(body, y - 30, "Progress");
            y = CloudRow(body, y);
            y = ResetRow(body, y);
            y = StoryRow(body, y);
            y = Section(body, y - 30, "Tips");
            y = HandbookRow(body, y);
            y = TipsAgainRow(body, y);
            y = Section(body, y - 30, "About");
            var about = Ui.Text(body, $"Ranksurge {Application.version}\nAll art, music and sound were made for this game.\n" +
                "Story voices made with Piper open voices. Veyra's voice uses the \"alba\" voice, trained on data from the University of Edinburgh (CC BY 4.0).",
                32, Palette.TextDim, TextAnchor.UpperLeft);
            about.rectTransform.At(0, 1, 10, y - 10, 980, 260);
            body.sizeDelta = new Vector2(0, -y + 300);
        }

        static float Section(RectTransform body, float y, string title)
        {
            var t = Ui.Text(body, title.ToUpperInvariant(), 34, Palette.SurgeGold, TextAnchor.MiddleLeft, true);
            t.rectTransform.At(0, 1, 10, y, 600, 60);
            var rule = Ui.Image(body, Art.Pixel, Palette.SurgeGold.WithA(0.35f), "rule");
            rule.rectTransform.At(0, 1, 10, y - 62, 980, 3);
            return y - 80;
        }

        static RectTransform Row(RectTransform body, float y, string label, string hint)
        {
            var row = Ui.Panel(body, new Color(0, 0, 0, 0.5f), "row").rectTransform;
            row.At(0, 1, 0, y, 1000, 170);
            var l = Ui.Text(row, label, 40, Palette.Parchment, TextAnchor.MiddleLeft, true);
            l.rectTransform.At(0, 1, 30, -20, 560, 60);
            var h = Ui.Text(row, hint, 28, Palette.TextDim, TextAnchor.MiddleLeft);
            h.rectTransform.At(0, 1, 30, -86, 560, 60);
            return row;
        }

        float MusicRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Music", "Calm in the city, faster in battle");
            var bar = Bar.Make(row, Palette.SurgeGold, new Color(1, 1, 1, 0.12f));
            bar.GetComponent<RectTransform>().At(0, 0, 30, 18, 560, 22);
            bar.Set(Music.Volume, true);
            var pct = Ui.Text(row, Pct(Music.Volume), 36, Palette.SurgeCore, TextAnchor.MiddleCenter, true);
            pct.rectTransform.At(1, 0.5f, -150, 0, 120, 70);
            void Step(float d)
            {
                Music.Volume = Mathf.Round((Music.Volume + d) * 10) / 10f;
                bar.Set(Music.Volume);
                pct.text = Pct(Music.Volume);
                Sfx.Play(Sfx.Click);
            }
            Ui.Button(row, "−", () => Step(-0.1f), Ui.Style.Secondary, 56).GetComponent<RectTransform>().At(1, 0.5f, -280, 0, 110, 110);
            Ui.Button(row, "+", () => Step(0.1f), Ui.Style.Secondary, 56).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 110, 110);
            return y - 190;
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";

        float SfxRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Sound effects", "Hits, skills and rewards");
            Button b = null;
            b = Ui.Button(row, Sfx.Muted ? "Off" : "On", () =>
            {
                Sfx.SetMuted(!Sfx.Muted);
                Sfx.Play(Sfx.Click);
                App.Show(this);
            }, Sfx.Muted ? Ui.Style.Secondary : Ui.Style.Primary, 38);
            b.GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        Text _cloudText;

        float CloudRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Cloud save", "");
            _cloudText = Ui.Text(row, "", 28, Palette.TextDim, TextAnchor.UpperLeft);
            _cloudText.rectTransform.At(0, 1, 30, -66, 660, 96);
            RefreshCloud();
            CloudSync.Changed += RefreshCloud;
            if (CloudSync.Backend.Available)
            {
                Ui.Button(row, "Sync now", () =>
                {
                    Sfx.Play(Sfx.Click);
                    if (CloudSync.Status == CloudSync.State.Synced) { App.Persist(); _ = CloudSync.Push(); }
                    else CloudSync.Start();
                }, Ui.Style.Secondary, 34).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 260, 110);
            }
            return y - 190;
        }

        void RefreshCloud()
        {
            if (_cloudText == null) return;
            var text = CloudSync.Describe();
            if (!CloudSync.Backend.Available) text += ". Cloud save turns on once the game is linked online.";
            else if (CloudSync.PlayerId != "") text += $"\nPlayer {CloudSync.PlayerId.Substring(0, Math.Min(8, CloudSync.PlayerId.Length))}";
            _cloudText.text = text;
        }

        public override void Close() => CloudSync.Changed -= RefreshCloud;

        float StoryRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Story", "Watch the scenes you've unlocked again");
            Ui.Button(row, "Watch", () => App.Show(new StoryScreen(() => new SettingsScreen(_back))), Ui.Style.Secondary, 36)
                .GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float HandbookRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Handbook", "Every tip you've unlocked, in one place");
            Ui.Button(row, "Open", () => App.Show(new HandbookScreen(() => new SettingsScreen(_back))), Ui.Style.Secondary, 36)
                .GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float TipsAgainRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Show tips again", "Tips come back one per visit, starting now");
            Ui.Button(row, "Reset", () =>
            {
                Ranksurge.Core.Tips.Reset(Save);
                App.Persist();
                Chrome.Toast("Tips will show again");
            }, Ui.Style.Secondary, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float ResetRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Start a new game", "Erases hunters, gear and progress, here and in the cloud");
            Ui.Button(row, "Erase", () => Chrome.Dialog("Start over?", "This erases your hunters, gear and progress on this phone and in your cloud save. It can't be undone.", "Erase", () =>
            {
                App.ResetSave();
                Chrome.Toast("New game started");
                App.Show(new TitleScreen());
            }), Ui.Style.Danger, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }
    }
}
