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
            var glow = Ui.Image(Root, Art.Glow, Palette.Gold.WithA(0.45f), "glow");
            glow.rectTransform.AtC(0.5f, 0, 0, 520, 1200, 420);
            var logo = Ui.Text(Root, "RANKSURGE", 150, Palette.GoldLight, TextAnchor.MiddleCenter, true).Outlined(Palette.GoldDeep, 4).Shadowed(8, 0.8f);
            logo.rectTransform.AtC(0.5f, 0, 0, 520, 1100, 200);
            var tag = Ui.Text(Root, "Hunters of Kaelport", 44, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            tag.rectTransform.AtC(0.5f, 0, 0, 410, 900, 60);
            var tap = Ui.Text(Root, "Tap to start", 44, Palette.Gold, TextAnchor.MiddleCenter, true).Shadowed();
            tap.rectTransform.AtC(0.5f, 0, 0, 230, 700, 70);
            tap.gameObject.AddComponent<Pulse>();
            var ver = Ui.Text(Root, "v" + Application.version, 24, Palette.TextDim, TextAnchor.LowerRight);
            ver.rectTransform.At(1, 0, -24, 20, 400, 40);

            var hit = Ui.Image(Root, Art.Pixel, new Color(0, 0, 0, 0), "start");
            hit.rectTransform.Fill();
            hit.transform.SetAsLastSibling();
            hit.Tappable(Start);
            App.StartCoroutine(LogoIn(logo.rectTransform));

            var set = Ui.Button(Root, "Settings", () => App.Show(new SettingsScreen(() => new TitleScreen())), Ui.Style.Ghost, 26);
            set.GetComponent<RectTransform>().At(0, 0, 24, 20, 220, 64);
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
