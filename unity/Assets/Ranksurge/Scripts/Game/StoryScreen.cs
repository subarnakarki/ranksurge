using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Replays the story scenes the player has unlocked, in story order. Locked ones show as a hint of what's next.</summary>
    public sealed class StoryScreen : GameScreen
    {
        readonly Func<GameScreen> _back;
        public StoryScreen(Func<GameScreen> back = null) { _back = back ?? (() => new HomeScreen()); }

        public override void Back() => App.Show(_back());

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, "kai-key", 0.8f);
            Chrome.TopBar(Root, Save, $"Story · Season {Story.Season}", Back);
            var view = Scroll.Make(Root, "scenes", 30, 60, 30, 170);
            var open = Story.Unlocked(Save).Select(s => s.id).ToHashSet();
            float y = 10;
            foreach (var sc in Story.All)
            {
                bool on = open.Contains(sc.id);
                var row = Ui.Panel(view.content, new Color(0, 0, 0, on ? 0.55f : 0.3f), "scene").rectTransform;
                row.Strip(true, -y, 150);
                string where = sc.kind == StoryKind.Prologue ? "Prologue" : GameData.Districts[sc.district].name + (sc.kind == StoryKind.Opening ? " · Opening" : " · Ending");
                var tag = Ui.Text(row, where.ToUpperInvariant(), 24, on ? Palette.SurgeGold : Palette.TextDim, TextAnchor.MiddleLeft, true);
                tag.rectTransform.At(0, 1, 30, -18, 700, 40);
                var title = Ui.Text(row, on ? sc.title : "Locked", 38, on ? Palette.Parchment : Palette.TextDim, TextAnchor.MiddleLeft, true);
                title.rectTransform.At(0, 1, 30, -62, 700, 64);
                if (on)
                {
                    string id = sc.id;
                    Ui.Button(row, "Watch", () => App.Show(new CutsceneScreen(id, () => new StoryScreen(_back))), Ui.Style.Secondary, 34)
                        .GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 220, 100);
                }
                y += 166;
            }
            view.content.sizeDelta = new Vector2(0, y + 30);
        }
    }
}
