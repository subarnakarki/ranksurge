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

            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            Rift.Head(panel.transform, "Paused", 92, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -26, 110, 48);
            float y = 160;
            RectTransform Row(string label)
            {
                var row = Ui.Rect(panel.transform, "row:" + label).Strip(true, -y, 120, 48);
                Rift.Words(row, label, 42, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.Fill(0, 0, 430, 0);
                y += 134;
                return row;
            }
            void Choice(string label, string value, bool on, Action change) =>
                Rift.Button(Row(label), value, () => { change(); Again(); }, 40, Rift.Lift, on ? Rift.Good : Rift.Dim).Rt().At(1, 0.5f, 0, 0, 400, 116);
            void Level(string label, Func<float> get, Action<float> set)
            {
                var row = Row(label);
                var pct = Rift.Head(row, Percent(get()), 54, Rift.Text, TextAnchor.MiddleCenter);
                pct.rectTransform.At(1, 0.5f, -130, 0, 140, 116);
                void Step(float d) { set(Mathf.Round((get() + d) * 10) / 10f); pct.text = Percent(get()); }
                Rift.Button(row, "−", () => Step(-0.1f), 56, Rift.Lift).Rt().At(1, 0.5f, -280, 0, 120, 116);
                Rift.Button(row, "+", () => Step(0.1f), 56, Rift.Lift).Rt().At(1, 0.5f, 0, 0, 120, 116);
            }
            Level("Music", () => Volumes.Music, v => Volumes.Music = v);
            Level("Sound effects", () => Volumes.Effects, v => Volumes.Effects = v);
            Choice("Screen shake", FeelSettings.ShakeName, FeelSettings.Shake > 0, () => FeelSettings.Shake = (FeelSettings.Shake + 2) % 3);
            Choice("Reduce flashing", FeelSettings.ReduceFlashing ? "On" : "Off", FeelSettings.ReduceFlashing, () => FeelSettings.ReduceFlashing = !FeelSettings.ReduceFlashing);
            Choice("Vibration", FeelSettings.Vibration ? "On" : "Off", FeelSettings.Vibration, () => FeelSettings.Vibration = !FeelSettings.Vibration);

            Rift.Words(panel.transform, leaveHint, 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y - 6, 60, 48);
            y += 80;
            Ui.Button(panel.transform, leaveLabel, () => { App.I.Paused = false; leave(); }, Ui.Style.Secondary, 44).Rt().AtC(0.5f, 0, -216, 112, 412, 136);
            Ui.Button(panel.transform, "Resume", Resume, Ui.Style.Primary, 44).Rt().AtC(0.5f, 0, 216, 112, 412, 136);
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 940, y + 210);
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100) + "%";
    }
}
