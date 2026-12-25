using System.Collections;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>The loading banner (plans/2026-12-15-loading-banner.md), the logo with a gold surge and tap to start.</summary>
    public sealed class TitleScreen : GameScreen
    {
        float _spark;

        protected override void Build()
        {
            // World-space art so the drifting surge sparks render over it.
            Chrome.WorldBackdrop(World, "loading-banner", 0, 0.0f);
            var glow = Ui.Image(Root, Art.Glow, Rift.Ink.WithA(0.9f), "glow");
            glow.rectTransform.AtC(0.5f, 0, 0, 520, 1200, 420);
            var logo = Rift.Head(Root, "Rank Surge", 250, Rift.Text, TextAnchor.MiddleCenter).Shadowed(8, 0.8f);
            logo.rectTransform.AtC(0.5f, 0, 0, 540, 1080, 270);
            Rift.Words(Root, "Hunters of Kaelport", 48, Rift.Text, TextAnchor.MiddleCenter, true).Shadowed().rectTransform.AtC(0.5f, 0, 0, 400, 900, 66);
            var tap = Rift.Words(Root, "Tap to start", 52, Rift.Go, TextAnchor.MiddleCenter, true).Shadowed();
            // Just above the banner's KAELPORT sign.
            tap.rectTransform.AtC(0.5f, 0, 0, 320, 700, 76);
            tap.gameObject.AddComponent<Pulse>();
            Rift.Words(Root, "Version " + Application.version, Rift.Small, Rift.Text, TextAnchor.MiddleRight).Shadowed().rectTransform.At(1, 0, -32, 30, 500, 108);

            var hit = Ui.Image(Root, Art.Pixel, new Color(0, 0, 0, 0), "start");
            hit.rectTransform.Fill();
            hit.transform.SetAsLastSibling();
            hit.Tappable(Start);
            App.StartCoroutine(LogoIn(logo.rectTransform));

            var set = Ui.Button(Root, "Settings", () => App.Show(new SettingsScreen(() => new TitleScreen())), Ui.Style.Secondary, 40);
            set.Rt().At(0, 0, 32, 30, 280, 108);
        }

        static IEnumerator LogoIn(RectTransform t)
        {
            t.localScale = Vector3.one * 1.3f;
            var g = t.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0;
            yield return Tween.Value(0.6f, k => { if (!t) return; t.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, k); g.alpha = k; }, Ease.OutCubic);
            Sfx.Play(Sfx.Reveal, 0.5f);
        }

        public override void Back() { if (!TutorialFlow.Active) Chrome.LeaveGame(); }

        public override void Tick(float dt)
        {
            _spark -= dt;
            if (_spark > 0) return;
            _spark = 0.06f;
            float hh = App.HalfHeight;
            Fx.Burst(Fx.Kind.Ember, new Vector3(Random.Range(-5.4f, 5.4f), -hh + Random.Range(0f, 3f), 0), Palette.SurgeGold, 1, 1.2f, 0.14f, 3.5f, 90, 40, 0.1f);
        }

        void Start()
        {
            Sfx.Play(Sfx.Whoosh, 0.8f);
            // A save still in the guided first 10 minutes picks up where it left off.
            if (TutorialFlow.Active) { TutorialFlow.Go(); return; }
            // First start: the skippable prologue, then home.
            CutsceneScreen.PlayOnce(Story.PrologueId, () => new HomeScreen());
        }
    }
}
