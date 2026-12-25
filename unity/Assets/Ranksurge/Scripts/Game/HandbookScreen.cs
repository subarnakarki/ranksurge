using System;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Handbook: every tip the player has seen or unlocked, in teaching order, so a tip closed too fast can
    /// be read again. Opened from the Lantern House and from Settings.
    /// </summary>
    public sealed class HandbookScreen : GameScreen
    {
        readonly Func<GameScreen> _back;
        public HandbookScreen(Func<GameScreen> back = null) { _back = back ?? (() => new HomeScreen()); }

        public override void Back() => App.Show(_back());

        protected override void Build()
        {
            Ui.Image(FullRoot, Art.Pixel, Rift.Ink, "ink").rectTransform.Fill();
            var tips = Tips.Handbook(Save);
            if (tips.Count > 0)
            {
                var view = Scroll.Make(Root, "tips", 0, 0, 0, 190);
                float y = 0;
                foreach (var t in tips)
                {
                    var row = Rift.Row(view.content, y, 100, "tip-" + t.id);
                    Rift.Head(row, t.title, 64, Rift.Text, TextAnchor.MiddleLeft).Fits(44).rectTransform.Strip(true, -18, 80, 34);
                    var body = Rift.Words(row, t.body, 38, Rift.Text);
                    body.rectTransform.Strip(true, -104, 100, 34);
                    float h = 104 + body.preferredHeight + 28;
                    if (!string.IsNullOrEmpty(t.where))
                    {
                        var where = Rift.Words(row, $"<color=#FFCF6B>Find it:</color> {t.where}", 38, Rift.Dim);
                        where.rectTransform.Strip(true, -h + 10, 100, 34);
                        h += where.preferredHeight + 18;
                    }
                    row.sizeDelta = new Vector2(row.sizeDelta.x, h);
                    y += h + 16;
                }
                view.content.sizeDelta = new Vector2(0, y + 80);
            }
            Chrome.TopBar(Root, null, "Handbook", Back);
            if (tips.Count > 0) return;
            Rift.Words(Root, "Tips gather here as you play. Seal a breach to get the first ones.", 44, Rift.Text, TextAnchor.MiddleCenter).rectTransform.AtC(0.5f, 0.5f, 0, 120, 860, 200);
            Rift.Main(Root, "Next fight", () => App.Show(new WorldMapScreen())).Rt().AtC(0.5f, 0.5f, 0, -100, 700, 150);
        }
    }
}
