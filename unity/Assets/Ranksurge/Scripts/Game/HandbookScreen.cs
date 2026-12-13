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
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.85f);
            Chrome.TopBar(Root, Save, "Handbook", Back);

            var tips = Tips.Handbook(Save);
            if (tips.Count == 0)
            {
                var none = Ui.Text(Root, "Tips appear here as you unlock new things. Clear a breach to get started.", 36, Palette.TextDim);
                none.rectTransform.Fill(80, 400, 80, 400);
                return;
            }

            var view = Scroll.Make(Root, "tips", 30, 120, 30, 170);
            float y = 0;
            foreach (var t in tips)
            {
                var row = Ui.Panel(view.content, Palette.NavyDeep.WithA(0.55f), "tip-" + t.id);
                float h = 330;
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(0, h);
                var title = Ui.Text(row.transform, t.title, 40, Palette.GoldLight, TextAnchor.MiddleLeft, true);
                title.rectTransform.Strip(true, -16, 60, 30);
                var body = Ui.Text(row.transform, t.body, 30, Palette.TextMain, TextAnchor.UpperLeft);
                body.rectTransform.Fill(30, 70, 30, 84);
                if (!string.IsNullOrEmpty(t.where))
                {
                    var where = Ui.Text(row.transform, $"<color=#F2C86B>Find it:</color> {t.where}", 28, Palette.TextDim, TextAnchor.MiddleLeft);
                    where.rectTransform.Strip(false, 14, 50, 30);
                }
                y += h + 20;
            }
            view.content.sizeDelta = new Vector2(0, y + 40);
        }
    }
}
