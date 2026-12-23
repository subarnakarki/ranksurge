using System;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The battle's pause: game time stops, and the player can carry on, change sound and feel, or leave the fight.
    /// Back resumes.
    /// </summary>
    public static class PauseSheet
    {
        public static void Open(string leaveLabel, string leaveHint, Action leave)
        {
            App.I.Paused = true;
            var shade = Popup.Shade(App.I.UiRoot, Palette.NavyDeep.WithA(0.8f), "pause");
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            void Resume() { Close(); App.I.Paused = false; }
            void Again() { Close(); Open(leaveLabel, leaveHint, leave); }
            OverlayBack.Set(shade.gameObject, Resume);

            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            var title = Ui.Title(panel.transform, "Paused", 60, Palette.Gold).Shadowed(2f, 0.6f);
            title.rectTransform.Strip(true, -30, 90);
            float y = 150;
            void Row(string label, Action<RectTransform> fill)
            {
                var row = Ui.Panel(panel.transform, Palette.PanelDark, "row").rectTransform;
                row.Strip(true, -y, 124, 40);
                var t = Ui.Text(row, label, 36, Palette.TextMain, TextAnchor.MiddleLeft, true);
                t.rectTransform.Fill(30, 0, 430, 0);
                fill(row);
                y += 138;
            }
            void Choice(string label, string value, bool lit, Action change) => Row(label, row =>
                Ui.Button(row, value, () => { change(); Again(); }, lit ? Ui.Style.Primary : Ui.Style.Secondary, 36)
                    .GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 240, 96));
            void Level(string label, Func<float> get, Action<float> set) => Row(label, row =>
            {
                var pct = Ui.Text(row, Percent(get()), 36, Palette.GoldLight, TextAnchor.MiddleCenter, true);
                pct.rectTransform.At(1, 0.5f, -138, 0, 140, 70);
                void Step(float d) { set(Mathf.Round((get() + d) * 10) / 10f); pct.text = Percent(get()); Sfx.Play(Sfx.Click); }
                Ui.Button(row, "−", () => Step(-0.1f), Ui.Style.Secondary, 52).GetComponent<RectTransform>().At(1, 0.5f, -290, 0, 110, 96);
                Ui.Button(row, "+", () => Step(0.1f), Ui.Style.Secondary, 52).GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 110, 96);
            });
            Level("Music", () => Music.Volume, v => Music.Volume = v);
            Choice("Sound effects", Sfx.Muted ? "Off" : "On", !Sfx.Muted, () => Sfx.SetMuted(!Sfx.Muted));
            Choice("Screen shake", FeelSettings.ShakeName, FeelSettings.Shake > 0, () => FeelSettings.Shake = (FeelSettings.Shake + 2) % 3);
            Choice("Reduce flashing", FeelSettings.ReduceFlashing ? "On" : "Off", FeelSettings.ReduceFlashing, () => FeelSettings.ReduceFlashing = !FeelSettings.ReduceFlashing);
            Choice("Vibration", FeelSettings.Vibration ? "On" : "Off", FeelSettings.Vibration, () => FeelSettings.Vibration = !FeelSettings.Vibration);

            var hint = Ui.Text(panel.transform, leaveHint, 28, Palette.TextDim, TextAnchor.MiddleCenter);
            hint.rectTransform.Strip(true, -y, 60, 40);
            y += 80;
            var no = Ui.Button(panel.transform, leaveLabel, () => { App.I.Paused = false; leave(); }, Ui.Style.Danger, 40);
            no.GetComponent<RectTransform>().AtC(0.5f, 0, -215, 100, 400, 120);
            var yes = Ui.Button(panel.transform, "Resume", Resume, Ui.Style.Primary, 40);
            yes.GetComponent<RectTransform>().AtC(0.5f, 0, 215, 100, 400, 120);
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 940, y + 190);
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100) + "%";
    }
}
