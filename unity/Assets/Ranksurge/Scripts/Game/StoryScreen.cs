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
            Ui.Image(FullRoot, Art.Pixel, Rift.Ink, "ink").rectTransform.Fill();
            var view = Scroll.Make(Root, "scenes", 0, 0, 0, 190);
            var open = Story.Unlocked(Save).Select(s => s.id).ToHashSet();
            float y = 0;
            foreach (var sc in Story.All)
            {
                bool on = open.Contains(sc.id);
                var row = Rift.Row(view.content, y, 160, "scene");
                if (!on) row.GetComponent<Image>().color = Rift.Box.WithA(0.55f);
                string where = sc.kind == StoryKind.Prologue ? "Prologue" : GameData.Districts[sc.district].name + (sc.kind == StoryKind.Opening ? ", opening" : ", ending");
                Rift.Words(row, where, 36, on ? Rift.Ask : Rift.Dim, TextAnchor.MiddleLeft, true).Fits(Rift.Small).rectTransform.At(0, 1, 30, -18, 640, 50);
                Rift.Head(row, on ? sc.title : "Not seen yet", 58, on ? Rift.Text : Rift.Dim, TextAnchor.MiddleLeft).Fits(40).rectTransform.At(0, 1, 30, -68, 640, 74);
                if (on)
                {
                    string id = sc.id;
                    Rift.Button(row, "Watch", () => App.Show(new CutsceneScreen(id, () => new StoryScreen(_back))), 42, Rift.Lift).Rt().At(1, 0.5f, -20, 0, 230, 120);
                }
                y += 176;
            }
            view.content.sizeDelta = new Vector2(0, y + 80);
            Chrome.TopBar(Root, null, "Story", Back);
        }
    }
}
