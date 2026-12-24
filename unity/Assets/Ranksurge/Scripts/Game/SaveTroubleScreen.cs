using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Shown at start when the stored save can't be used. It explains, offers the last good save or a backup code, and
    /// only starts a new game when the player asks twice. A save from a newer version offers no new game, because
    /// updating brings it back. See plans/2026-12-23-save-safety-review.md, finding 1.
    /// </summary>
    public sealed class SaveTroubleScreen : GameScreen
    {
        readonly SaveState _why;
        public SaveTroubleScreen(SaveState why) { _why = why; }

        protected override void Build()
        {
            bool update = _why == SaveState.TooNew;
            var panel = Rift.Panel(Root, Rift.Box, "save-trouble");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 960, update ? 620 : 1080);
            var t = Rift.Head(panel.transform, update ? "Update needed" : "We couldn't read your save", 76, Rift.Text, TextAnchor.MiddleLeft).Fits(48);
            t.rectTransform.Strip(true, -36, 92, 60);
            var good = update ? null : SaveStore.LastGood();
            var body = Ui.Text(panel.transform, update
                ? "Your game was last played on a newer version. Your progress is safe. Update Rank Surge in the store to continue."
                : "Your save is still on this phone and nothing has been erased." + (good != null
                    ? $"\n\nA copy from an earlier launch works. It has {SaveSync.Describe(good)}."
                    : "\n\nIf you copied a backup code, you can load it here."), 40, Rift.Text);
            body.rectTransform.Fill(60, 150, 60, update ? 180 : 500);
            if (update)
            {
                Ui.Button(panel.transform, "Close game", Application.Quit, Ui.Style.Primary, 40).GetComponent<RectTransform>().AtC(0.5f, 0, 0, 100, 840, 130);
                return;
            }
            float y = 400;
            var restore = Ui.Button(panel.transform, "Restore last good save", () => { if (good != null) App.Recover(good); }, Ui.Style.Primary, 40);
            restore.GetComponent<RectTransform>().AtC(0.5f, 0, 0, y, 840, 124);
            restore.SetEnabled(good != null, "No earlier copy was found on this phone");
            Ui.Button(panel.transform, "Paste a backup code", Paste, good != null ? Ui.Style.Secondary : Ui.Style.Primary, 40).GetComponent<RectTransform>().AtC(0.5f, 0, 0, y - 140, 840, 124);
            Ui.Button(panel.transform, "Start a new game", () => Chrome.Dialog("Start a new game?",
                SaveStore.Kept ? "You begin again from the prologue. The save we couldn't read is kept aside, so an update may still bring it back."
                    : "You begin again from the prologue. There is no room to keep the save we couldn't read, so it is erased for good.",
                "Start new", () => App.Recover(null)), Ui.Style.Ghost, 36).GetComponent<RectTransform>().AtC(0.5f, 0, 0, y - 280, 840, 124);
        }

        void Paste()
        {
            var text = GUIUtility.systemCopyBuffer;
            if (!SaveCode.LooksLikeCode(text)) { Chrome.Toast("Copy a backup code first"); return; }
            PlayerSave next;
            try { next = SaveStore.FromCode(text); }
            catch (RulesException e) { Chrome.Toast(e.Message); return; }
            App.Recover(next);
        }
    }
}
