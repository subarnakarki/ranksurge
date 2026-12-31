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
            Ui.Image(FullRoot, Art.Pixel, Rift.Ink, "ink").rectTransform.Fill();
            var view = Scroll.Make(Root, "body", 0, 0, 0, 190);
            Chrome.TopBar(Root, null, "Settings", Back);
            var body = view.content;

            float y = 0;
            y = Section(body, y, "Sound");
            y = VolumeRow(body, y, "Music", () => Music.PlayersOwn ? "Off while your own music plays. Tap + to turn it on" : "Calm in the city, faster in battle", () => Volumes.Music, v => { if (v > Volumes.Music || v >= 1) Music.PlayOurs(); Volumes.Music = v; });
            y = VolumeRow(body, y, "Sound effects", () => "Hits, skills and rewards", () => Volumes.Effects, v => Volumes.Effects = v);
            y = VolumeRow(body, y, "Voices", () => "Spoken lines and story videos", () => Volumes.Voices, v => Volumes.Voices = v);
            y = Section(body, y, "Battle feel");
            y = ChoiceRow(body, y, "Screen shake", "How far hits move the picture", FeelSettings.ShakeName, FeelSettings.Shake > 0,
                () => FeelSettings.Shake = (FeelSettings.Shake + 2) % 3);
            y = ChoiceRow(body, y, "Reduce flashing", "Softer and fewer bright flashes", FeelSettings.ReduceFlashing ? "On" : "Off", FeelSettings.ReduceFlashing,
                () => FeelSettings.ReduceFlashing = !FeelSettings.ReduceFlashing);
            y = ChoiceRow(body, y, "Vibration", "On strong hits, new hunters and rewards", FeelSettings.Vibration ? "On" : "Off", FeelSettings.Vibration, () =>
            {
                FeelSettings.Vibration = !FeelSettings.Vibration;
                Haptics.Play(Buzz.Medium);
            });
            y = Section(body, y, "Gear");
            y = AutoSalvageRow(body, y);
            y = Section(body, y, "Progress");
            y = CloudRow(body, y);
            y = DeleteCloudRow(body, y);
            y = BackupRow(body, y);
            y = LoadBackupRow(body, y);
            y = KeptRows(body, y);
            if (SaveStore.HasBroken) y = BrokenRow(body, y);
            y = ResetRow(body, y);
            y = Section(body, y, "Story and tips");
            y = StoryRow(body, y);
            y = VideosRow(body, y);
            y = HandbookRow(body, y);
            y = TipsAgainRow(body, y);
            y = Section(body, y, "About");
            y = ErrorRow(body, y);
            y = ServerTestRow(body, y);
            string build = ErrorReport.BuildLine;
            var guide = TutorialFlow.FinishedLine(App.Save);
            if (guide != null) build += "\n" + guide;
            var about = Rift.Words(body, $"Rank Surge {Application.version}\n{build}\nAll art, music and sound were made for this game.\n" +
                "Story voices made with Piper open voices. Veyra's voice uses the \"alba\" voice, trained on data from the University of Edinburgh (CC BY 4.0).",
                Rift.Small, Rift.Dim);
            about.rectTransform.Strip(true, -y - 20, 420, Rift.Side);
            // Hidden: seven taps here show or hide the performance readout.
            int taps = 0;
            about.Tappable(() => { if (++taps % PerfReadout.Taps == 0) PerfReadout.Toggle(); });
            body.sizeDelta = new Vector2(0, y + 500);
        }

        static float Section(RectTransform body, float y, string title)
        {
            Rift.Head(body, title, 60, Rift.Text, TextAnchor.LowerLeft).rectTransform.Strip(true, -y - 14, 80, Rift.Side);
            return y + 112;
        }

        /// <summary>One setting in a box: its name, a line about it, and room on the right for what changes it.</summary>
        static RectTransform Row(RectTransform body, float y, string label, string hint, float right = 290)
        {
            var row = Rift.Row(body, y, 176, "row:" + label);
            Rift.Words(row, label, 44, Rift.Text, TextAnchor.LowerLeft, true).Fits(34).rectTransform.At(0, 1, 30, -14, Rift.Wide - right - 40, 56);
            Rift.Words(row, hint, 36, Rift.Dim, TextAnchor.UpperLeft, false, "about").Fits(Rift.Small).rectTransform.At(0, 1, 30, -72, Rift.Wide - right - 40, 96);
            return row;
        }

        const float Next = 192;

        static float Act(RectTransform body, float y, string label, string hint, string button, Action act, Color? fill = null, Color? ink = null)
        {
            Rift.Button(Row(body, y, label, hint), button, act, 42, fill ?? Rift.Lift, ink).Rt().At(1, 0.5f, -20, 0, 250, 136);
            return y + Next;
        }

        float VolumeRow(RectTransform body, float y, string label, Func<string> hint, Func<float> get, Action<float> set)
        {
            var row = Row(body, y, label, hint(), 420);
            var pct = Rift.Head(row, Pct(get()), 54, Rift.Text, TextAnchor.MiddleCenter);
            pct.rectTransform.At(1, 0.5f, -144, 0, 134, 120);
            void Step(float d)
            {
                set(Mathf.Round((get() + d) * 10) / 10f);
                pct.text = Pct(get());
                row.Find("about").GetComponent<Text>().text = hint();
            }
            Rift.Button(row, "−", () => Step(-0.1f), 60, Rift.Lift).Rt().At(1, 0.5f, -282, 0, 120, 136);
            Rift.Button(row, "+", () => Step(0.1f), 60, Rift.Lift).Rt().At(1, 0.5f, -20, 0, 120, 136);
            return y + Next;
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";

        float ChoiceRow(RectTransform body, float y, string label, string hint, string value, bool lit, Action change) =>
            Act(body, y, label, hint, value, () => { change(); App.Show(this); }, null, lit ? Rift.Good : Rift.Dim);

        Text _cloudText;
        bool _cloudOff, _cloudDeleting;

        float CloudRow(RectTransform body, float y)
        {
            bool can = CloudSync.Backend.Available;
            var row = Row(body, y, "Cloud save", "", can ? 290 : 20);
            _cloudText = row.Find("about").GetComponent<Text>();
            _cloudOff = CloudSync.IsOff; _cloudDeleting = CloudSync.IsDeleting;
            RefreshCloud();
            CloudSync.Changed += RefreshCloud;
            if (can)
                Rift.Button(row, _cloudOff ? "Turn on" : _cloudDeleting ? "Try now" : "Sync now", () =>
                {
                    App.Persist();
                    if (!CloudSync.IsOff) { CloudSync.SyncNow(); return; }
                    CloudSync.TurnOn();
                }, 42, Rift.Lift).Rt().At(1, 0.5f, -20, 0, 250, 136);
            return y + Next;
        }

        void RefreshCloud()
        {
            if (_cloudText == null) return;
            // Turned off, on or being deleted: other buttons and rows.
            if (_cloudOff != CloudSync.IsOff || _cloudDeleting != CloudSync.IsDeleting) { App.Show(this); return; }
            var text = CloudSync.Describe();
            if (!CloudSync.Backend.Available) text += ". Cloud save turns on once the game is linked online.";
            else if (CloudSync.Guest && CloudSync.Status == CloudState.Synced) text += "\nGuest: removing the game may lose it";
            _cloudText.text = text;
        }

        /// <summary>Google Play asks for this in any app that makes accounts.</summary>
        float DeleteCloudRow(RectTransform body, float y)
        {
            if (!CloudSync.Backend.Available || CloudSync.IsOff || CloudSync.IsDeleting) return y;
            string id = CloudSync.PlayerId;
            return Act(body, y, "Delete cloud data", id == "" ? "Your account and its save online" : $"Player {id.Substring(0, Math.Min(8, id.Length))} and its save online", "Delete", () =>
                Chrome.Dialog("Delete cloud data?", "This deletes your account and the save in the cloud for good. The game on this phone stays, and cloud save turns off here.",
                    "Delete", CloudSync.Delete, style: Ui.Style.Danger));
        }

        public override void Close() => CloudSync.Changed -= RefreshCloud;

        float AutoSalvageRow(RectTransform body, float y)
        {
            var rule = Selling.DropRule(Save); // null when it is off, and for an old save that kept a rarity on with every kind of gear off
            return Act(body, y, "Sell new drops", rule != null ? Selling.Describe(rule) : "Off. Drops you don't want can sell themselves", "Set up",
                () => new SellSheet(Save, null, null, () => App.Show(new SettingsScreen(_back))).Open());
        }

        float StoryRow(RectTransform body, float y) =>
            Act(body, y, "Story", "Watch the scenes you've unlocked again", "Watch", () => App.Show(new StoryScreen(() => new SettingsScreen(_back))));

        float VideosRow(RectTransform body, float y)
        {
            var about = VideoDownloads.Describe();
            if (about == null) return y;
            bool has = VideoDownloads.HasFiles;
            void Delete() { VideoDownloads.Delete(); Chrome.Toast("Story videos deleted"); App.Show(this); }
            void Download() { VideoDownloads.Download(); Chrome.Toast("Story videos will download in the background"); App.Show(this); }
            // Some are here and the rest is stuck: both choices, or the rest could only be fetched by deleting the first ones.
            if (has && VideoDownloads.Stuck)
                return Act(body, y, "Story videos", about, "Manage", () =>
                    Chrome.Dialog("Story videos", about + ".", "Download the rest", Download, "Delete all", Delete));
            return Act(body, y, "Story videos", about, has ? "Delete" : "Download", has ? Delete : (Action)Download);
        }

        float HandbookRow(RectTransform body, float y) =>
            Act(body, y, "Handbook", "Every tip you've unlocked, in one place", "Open", () => App.Show(new HandbookScreen(() => new SettingsScreen(_back))));

        float TipsAgainRow(RectTransform body, float y) => Act(body, y, "Show tips again", "They come back one per visit", "Reset", () =>
        {
            Ranksurge.Core.Tips.Reset(Save);
            App.Persist();
            Chrome.Toast("Tips will show again");
        });

        float ErrorRow(RectTransform body, float y)
        {
            int n = ErrorReport.Count;
            return Act(body, y, "Error report", n == 0 ? "No errors recorded on this phone" : n == 1 ? "1 error kept on this phone" : n + " errors kept on this phone", "Copy", () =>
            {
                GUIUtility.systemCopyBuffer = ErrorReport.Text();
                Chrome.Toast("Error report copied. Paste it in a message to us.");
            });
        }

        /// <summary>The server trial (plans/2026-12-31-no-save-files.md), in test builds only. It has its own record online and never touches the game's save.</summary>
        float ServerTestRow(RectTransform body, float y) => !CloudServer.Available || CloudSync.IsOff ? y :
            Act(body, y, "Server test", "Checks the new server from this phone. Your game isn't touched", "Run", CloudServer.Test);

        float BackupRow(RectTransform body, float y) => Act(body, y, "Backup code", "Copy your progress as a code to keep in a note", "Copy", () =>
        {
            App.Persist();
            GUIUtility.systemCopyBuffer = SaveStore.ToCode(Save);
            Chrome.Toast("Backup code copied. Paste it somewhere safe.");
        });

        float LoadBackupRow(RectTransform body, float y) => Act(body, y, "Load a backup", "Copy a backup code first, then tap Paste", "Paste", () =>
        {
            var text = GUIUtility.systemCopyBuffer;
            if (!SaveCode.LooksLikeCode(text)) { Chrome.Toast("Copy a backup code first"); return; }
            PlayerSave next;
            try { next = SaveStore.FromCode(text); }
            catch (RulesException e) { Chrome.Toast(e.Message); return; }
            ConfirmLoad("Load this backup?", next);
        });

        float BrokenRow(RectTransform body, float y) => Act(body, y, "Damaged save", "An older save couldn't be read and was kept aside", "Restore", () =>
        {
            var old = SaveStore.ReadBroken(out int slot);
            if (old == null) { Chrome.Toast("That save still can't be read"); return; }
            ConfirmLoad("Restore the older save?", old, () => SaveStore.ClearBroken(slot));
        });

        /// <summary>Undo for a save another copy replaced: one row each, for 30 days.</summary>
        float KeptRows(RectTransform body, float y)
        {
            foreach (var kept in SaveStore.Kept30.All(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
            {
                PlayerSave old;
                try { old = SaveStore.Read(kept.json); } catch (RulesException) { continue; } // an update may read it again
                y = Act(body, y, "Replaced " + CloudDialogs.When(kept.at), SaveSync.Describe(old), "Restore", () =>
                    ConfirmLoad("Restore this save?", old, kept: kept));
            }
            return y;
        }

        void ConfirmLoad(string title, PlayerSave next, Action after = null, KeptSave kept = null)
        {
            Chrome.Dialog(title,
                $"It has {SaveSync.Describe(next)}.\nYou have {SaveSync.Describe(Save)}.\n\nIt replaces the game on this phone and in your cloud save. The game you have now is kept in Settings for 30 days.",
                "Load", style: Ui.Style.Danger, ok: () =>
                {
                    if (!App.ImportSave(next, kept != null && SaveStore.Kept30.Holds(kept) ? kept.slot : -1)) return;
                    after?.Invoke();
                    Chrome.Toast("Save loaded");
                });
        }

        float ResetRow(RectTransform body, float y) => Act(body, y, "Start a new game", "Erases everything, here and in the cloud", "Erase",
            () => Chrome.Dialog("Start over?", "This erases your hunters, gear and progress on this phone and in your cloud save. It can't be undone." +
                "\n\nCopy a backup code first (above) if you might want this game back.", "Erase", style: Ui.Style.Danger, ok: () =>
            {
                App.ResetSave();
                Chrome.Toast("New game started");
                App.Show(new TitleScreen());
            }), Rift.Danger);
    }
}
