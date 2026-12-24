using System;
using Ranksurge.Core;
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
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.85f);
            Chrome.TopBar(Root, Save, "Settings", Back);
            var view = Scroll.Make(Root, "body", 40, 120, 40, 170);
            var body = view.content;

            float y = -20;
            y = Section(body, y, "Sound");
            y = VolumeRow(body, y, "Music", Music.PlayersOwn ? "Paused while your own music plays" : "Calm in the city, faster in battle", () => Volumes.Music, v => Volumes.Music = v);
            y = VolumeRow(body, y, "Sound effects", "Hits, skills and rewards", () => Volumes.Effects, v => Volumes.Effects = v);
            y = VolumeRow(body, y, "Voices", "Spoken lines in story scenes", () => Volumes.Voices, v => Volumes.Voices = v);
            y = Section(body, y - 30, "Battle feel");
            y = ChoiceRow(body, y, "Screen shake", "How far hits move the picture", FeelSettings.ShakeName, FeelSettings.Shake > 0,
                () => FeelSettings.Shake = (FeelSettings.Shake + 2) % 3);
            y = ChoiceRow(body, y, "Reduce flashing", "Softer and fewer bright flashes", FeelSettings.ReduceFlashing ? "On" : "Off", FeelSettings.ReduceFlashing,
                () => FeelSettings.ReduceFlashing = !FeelSettings.ReduceFlashing);
            y = ChoiceRow(body, y, "Vibration", "On strong hits and knock-outs", FeelSettings.Vibration ? "On" : "Off", FeelSettings.Vibration, () =>
            {
                FeelSettings.Vibration = !FeelSettings.Vibration;
                Haptics.Play(Buzz.Medium);
            });
            y = Section(body, y - 30, "Gear");
            y = AutoSalvageRow(body, y);
            y = Section(body, y - 30, "Progress");
            y = CloudRow(body, y);
            y = BackupRow(body, y);
            y = LoadBackupRow(body, y);
            if (SaveStore.HasBroken) y = BrokenRow(body, y);
            y = ResetRow(body, y);
            y = StoryRow(body, y);
            y = Section(body, y - 30, "Tips");
            y = HandbookRow(body, y);
            y = TipsAgainRow(body, y);
            y = Section(body, y - 30, "About");
            y = ErrorRow(body, y);
            string build = ErrorReport.BuildLine;
            var guide = TutorialFlow.FinishedLine(App.Save);
            if (guide != null) build += "\n" + guide;
            var about = Ui.Text(body, $"Ranksurge {Application.version}\n{build}\nAll art, music and sound were made for this game.\n" +
                "Story voices made with Piper open voices. Veyra's voice uses the \"alba\" voice, trained on data from the University of Edinburgh (CC BY 4.0).",
                32, Palette.TextDim, TextAnchor.UpperLeft);
            about.rectTransform.At(0, 1, 10, y - 10, 980, 300);
            // Hidden: seven taps here show or hide the performance readout.
            int taps = 0;
            about.Tappable(() => { if (++taps % PerfReadout.Taps == 0) PerfReadout.Toggle(); });
            body.sizeDelta = new Vector2(0, -y + 340);
        }

        static float Section(RectTransform body, float y, string title)
        {
            var t = Ui.Text(body, title, 34, Palette.Gold, TextAnchor.MiddleLeft, true);
            t.rectTransform.At(0, 1, 10, y, 600, 60);
            var rule = Ui.Image(body, Art.Pixel, Palette.Gold.WithA(0.35f), "rule");
            rule.rectTransform.At(0, 1, 10, y - 62, 980, 3);
            return y - 80;
        }

        static RectTransform Row(RectTransform body, float y, string label, string hint)
        {
            var row = Ui.Panel(body, Palette.NavyDeep.WithA(0.5f), "row").rectTransform;
            row.At(0, 1, 0, y, 1000, 170);
            var l = Ui.Text(row, label, 40, Palette.TextMain, TextAnchor.MiddleLeft, true);
            l.rectTransform.At(0, 1, 30, -20, 560, 60);
            var h = Ui.Text(row, hint, 28, Palette.TextDim, TextAnchor.MiddleLeft);
            h.rectTransform.At(0, 1, 30, -86, 560, 60);
            return row;
        }

        float VolumeRow(RectTransform body, float y, string label, string hint, Func<float> get, Action<float> set)
        {
            var row = Row(body, y, label, hint);
            var bar = Bar.Make(row, Palette.Gold, new Color(1, 1, 1, 0.12f));
            bar.GetComponent<RectTransform>().At(0, 0, 30, 18, 560, 22);
            bar.Set(get(), true);
            var pct = Ui.Text(row, Pct(get()), 36, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            pct.rectTransform.At(1, 0.5f, -150, 0, 120, 70);
            void Step(float d)
            {
                set(Mathf.Round((get() + d) * 10) / 10f);
                bar.Set(get());
                pct.text = Pct(get());
            }
            Ui.Button(row, "−", () => Step(-0.1f), Ui.Style.Secondary, 56).GetComponent<RectTransform>().At(1, 0.5f, -280, 0, 110, 110);
            Ui.Button(row, "+", () => Step(0.1f), Ui.Style.Secondary, 56).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 110, 110);
            return y - 190;
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";

        float ChoiceRow(RectTransform body, float y, string label, string hint, string value, bool lit, Action change)
        {
            var row = Row(body, y, label, hint);
            Ui.Button(row, value, () =>
            {
                change();
                App.Show(this);
            }, lit ? Ui.Style.Primary : Ui.Style.Secondary, 38).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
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

        float AutoSalvageRow(RectTransform body, float y)
        {
            bool on = Save.autoSalvage != null && Save.autoSalvage.Any;
            var row = Row(body, y, "Sell new drops", on ? Selling.Describe(Selling.DropRule(Save)) : "Off: drops you don't want can sell themselves");
            Ui.Button(row, "Set up", () => new SellSheet(Save, null, sale => Chrome.Toast($"Sold {sale.items.Count} pieces for {sale.gold:N0} gold", Palette.Gold), () => App.Show(new SettingsScreen(_back))).Open(), Ui.Style.Secondary, 36)
                .GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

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

        float ErrorRow(RectTransform body, float y)
        {
            int n = ErrorReport.Count;
            var row = Row(body, y, "Error report", n == 0 ? "No errors recorded on this phone" : n == 1 ? "1 error kept on this phone" : n + " errors kept on this phone");
            Ui.Button(row, "Copy", () =>
            {
                GUIUtility.systemCopyBuffer = ErrorReport.Text();
                Chrome.Toast("Error report copied. Paste it in a message to us.");
            }, Ui.Style.Secondary, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float BackupRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Backup code", "Copy your progress as a code to keep in a note or email");
            Ui.Button(row, "Copy", () =>
            {
                App.Persist();
                GUIUtility.systemCopyBuffer = SaveStore.ToCode(Save);
                Chrome.Toast("Backup code copied. Paste it somewhere safe.");
            }, Ui.Style.Secondary, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float LoadBackupRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Load a backup", "Copy a backup code first, then tap Paste");
            Ui.Button(row, "Paste", () =>
            {
                var text = GUIUtility.systemCopyBuffer;
                if (!SaveCode.LooksLikeCode(text)) { Chrome.Toast("Copy a backup code first"); return; }
                PlayerSave next;
                try { next = SaveStore.FromCode(text); }
                catch (RulesException e) { Chrome.Toast(e.Message); return; }
                ConfirmLoad("Load this backup?", next);
            }, Ui.Style.Secondary, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        float BrokenRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Damaged save", "An older save couldn't be read and was kept aside");
            Ui.Button(row, "Restore", () =>
            {
                var old = SaveStore.ReadBroken(out int slot);
                if (old == null) { Chrome.Toast("That save still can't be read"); return; }
                ConfirmLoad("Restore the older save?", old, () => SaveStore.ClearBroken(slot));
            }, Ui.Style.Secondary, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }

        void ConfirmLoad(string title, PlayerSave next, Action after = null)
        {
            Chrome.Dialog(title,
                $"It has {SaveSync.Describe(next)}.\nYou have {SaveSync.Describe(Save)}.\n\nIt replaces the game on this phone and in your cloud save. Copy a backup code of this game first if you might want it back.",
                "Load", style: Ui.Style.Danger, ok: () =>
                {
                    App.ImportSave(next);
                    after?.Invoke();
                    Chrome.Toast("Backup loaded");
                });
        }

        float ResetRow(RectTransform body, float y)
        {
            var row = Row(body, y, "Start a new game", "Erases hunters, gear and progress, here and in the cloud");
            Ui.Button(row, "Erase", () => Chrome.Dialog("Start over?", "This erases your hunters, gear and progress on this phone and in your cloud save. It can't be undone." +
                "\n\nCopy a backup code first (above) if you might want this game back.", "Erase", style: Ui.Style.Danger, ok: () =>
            {
                App.ResetSave();
                Chrome.Toast("New game started");
                App.Show(new TitleScreen());
            }), Ui.Style.Danger, 36).GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 240, 110);
            return y - 190;
        }
    }
}
