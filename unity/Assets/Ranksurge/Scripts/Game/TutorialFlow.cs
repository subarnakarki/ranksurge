using System;
using System.Collections;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Runs the guided first 10 minutes (plans/2026-12-14-first-10-minutes-tutorial.md). The rules and the saved step live
    /// in Core.Tutorial; this class only picks the screen for the saved step, so a relaunch at any point lands on the same
    /// step with exactly one thing to do.
    /// </summary>
    public static class TutorialFlow
    {
        static TutorialPacing _pacing;
        /// <summary>The reward pacing from Resources/TutorialPacing (TutorialPacingAsset).</summary>
        public static TutorialPacing Pacing => _pacing ?? (_pacing = TutorialPacingAsset.Load());

        /// <summary>Unix seconds, for the analytics timings. The capture test swaps in game time (Clock).</summary>
        public static long Now => Clock != null ? Clock() : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static Func<long> Clock { get; set; }

        public static bool Active => Tutorial.Active(App.I?.Save);

        /// <summary>The capture test turns this on: every guided prompt closes itself and every guided tap is made for the player.</summary>
        public static bool AutoPlay { get; set; }

        /// <summary>Called once at start-up: points the analytics at the log and stamps the install time.</summary>
        public static void Boot(App app)
        {
            Analytics.Sink = (name, seconds) => Debug.Log($"[analytics] {name} +{seconds}s");
            var s = app.Save;
            Analytics.Boot(s, Now);
            if (Tutorial.Active(s)) Analytics.Log(s, "first_boot", Now);
            app.Persist();
        }

        /// <summary>The screen for the saved step. Free play (the home screen) once the guide is over.</summary>
        public static GameScreen Route()
        {
            var app = App.I;
            var s = app.Save;
            switch (Tutorial.Step(s))
            {
                case TutorialStep.Prologue:
                    Tutorial.StartPrologue(s, Now);
                    app.Persist();
                    return new CutsceneScreen(Story.PrologueId, () =>
                    {
                        Tutorial.FinishPrologue(App.I.Save, Now);
                        App.I.Persist();
                        return Route();
                    });
                case TutorialStep.PrologueBattle: return BattleScreen.Prologue();
                case TutorialStep.FirstSummon: return new RecruitScreen(tutorial: true);
                case TutorialStep.TeamUp:
                case TutorialStep.Stage1: return new TeamUpScreen();
                case TutorialStep.RankUp: return new RankUpScreen();
                case TutorialStep.Hook: return new MapScreen(0);
                default: return new HomeScreen();
            }
        }

        /// <summary>Runs <paramref name="then"/> after some unscaled game seconds (AutoPlay's guided taps).</summary>
        public static IEnumerator After(float seconds, Action then)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            then();
        }

        /// <summary>"Guide finished in 6:52" once the tutorial is over, for Settings (the on-device timer).</summary>
        public static string FinishedLine(PlayerSave s)
        {
            var done = s?.analytics?.Find(e => e.name == "tutorial_complete");
            return done == null ? null : $"First-run guide finished in {done.seconds / 60}:{done.seconds % 60:00}";
        }

        /// <summary>Shows the screen for the saved step.</summary>
        public static void Go() => App.I.Show(Route());

        /// <summary>Marks the coach cards the guided flow already covered, so they don't repeat once free play starts.</summary>
        public static void MarkCoveredGuides(PlayerSave s) =>
            s.guideSeen |= Guide.MapIntro | Guide.BattleIntro | Guide.BattleUlt | Guide.AfterFirstWin | Guide.SummonIntro | Guide.TeamIntro;

        /// <summary>Puts an icon at the left of a button's label.</summary>
        public static void IconLeft(Button b, Sprite icon, float size = 64)
        {
            if (b == null || icon == null) return;
            var img = Ui.Image(b.transform, icon, Color.white, "icon");
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.At(0, 0.5f, 30, 0, size, size);
            var label = b.GetComponentInChildren<Text>();
            if (label) label.rectTransform.offsetMin = new Vector2(30 + size, label.rectTransform.offsetMin.y);
        }
    }

    /// <summary>
    /// A guided prompt: one line in the cutscene subtitle box, spoken by a story character, with a gold ring on the one
    /// thing to tap. A tap anywhere closes it, and a tap on the ringed thing works at once; nothing else can be pressed.
    /// </summary>
    public static class TutorialPrompt
    {
        /// <summary>Seconds an AutoPlay prompt stays up before it closes itself.</summary>
        public const float AutoClose = 1.4f;

        /// <summary>
        /// Shows <paramref name="line"/> said by <paramref name="speakerId"/>. <paramref name="focus"/> gets a pulsing ring
        /// that stays after the prompt closes (Clear removes it). <paramref name="top"/> moves the box to the top of the
        /// screen so it doesn't cover the controls it points at. <paramref name="hint"/> says what to tap, under the line.
        /// </summary>
        public static GameObject Show(string speakerId, string line, RectTransform focus = null, Action done = null, bool top = false, IList<RectTransform> avoid = null, string hint = null)
        {
            var app = App.I;
            var shade = Ui.Image(app.UiFullRoot, Art.Pixel, Palette.NavyDeep.WithA(0.35f), "tutorial-prompt");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            // Its own canvas so it sits over every overlay a screen adds (reveals, the login calendar).
            var canvas = shade.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            if (focus) Spotlight.On(shade, focus);

            var safe = Ui.Rect(shade.rectTransform, "safe");
            safe.anchorMin = app.UiRoot.anchorMin; safe.anchorMax = app.UiRoot.anchorMax;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var box = new SubtitleBox(safe);
            if (top)
            {
                box.Box.anchorMin = box.Box.anchorMax = new Vector2(0.5f, 1);
                box.Box.pivot = new Vector2(0.5f, 1);
                box.Box.anchoredPosition = new Vector2(0, -300);
            }
            // With things to keep clear (a map's stages), the box takes the height that covers the fewest
            // of them, the focus counting most, once the screen has laid out (UI fixes plan 1.0, fix 8).
            if (!top && avoid != null && avoid.Count > 0) app.StartCoroutine(PlaceClear(safe, box.Box, focus, avoid));
            var target = focus ? focus.GetComponent<Button>() : null;
            bool works = target != null && target.interactable;
            box.SetSpeaker(speakerId);
            box.Line.text = line;
            // As tall as its words, with the hint under them.
            box.Box.sizeDelta = new Vector2(1000, Mathf.Max(BoxHeight, 50 + box.Line.preferredHeight + 84));
            Rift.Words(box.Box, hint ?? (works ? "Tap the bright one" : "Tap to continue"), Rift.Small, Rift.Dim, TextAnchor.LowerRight).rectTransform.Strip(false, 16, 46, 36);

            // The ring shows from the start, and a tap on what it points at works straight away.
            if (focus) Ring(focus);
            bool closed = false;
            void Close()
            {
                if (closed) return;
                closed = true;
                if (shade) UnityEngine.Object.Destroy(shade.gameObject);
                done?.Invoke();
            }
            shade.Tappable(Close);
            if (works)
            {
                shade.gameObject.AddComponent<TapThrough>().At = focus;
                // What the button does comes first. If it opened another screen, this prompt went with the old one.
                target.onClick.AddListener(() => { if (shade) Close(); });
            }

            var g = box.Box.gameObject.AddComponent<CanvasGroup>();
            app.StartCoroutine(Tween.Value(0.2f, k => { if (g) g.alpha = k; }, Ease.OutCubic, unscaled: true));
            Sfx.Play(Sfx.Reveal, 0.3f, 1.3f);
            if (TutorialFlow.AutoPlay) app.StartCoroutine(TutorialFlow.After(AutoClose, Close));
            return shade.gameObject;
        }

        /// <summary>The box's bottom edge, from the safe area's bottom, when nothing needs avoiding.</summary>
        public const float BoxBottom = 320, BoxHeight = 270, ClearBelow = 180, ClearAbove = 140;

        static IEnumerator PlaceClear(RectTransform safe, RectTransform box, RectTransform focus, IList<RectTransform> avoid)
        {
            yield return null;
            if (!safe || !box) yield break;
            Canvas.ForceUpdateCanvases();
            var bands = new List<ScreenLayout.Band>();
            var corners = new Vector3[4];
            void Add(RectTransform rt, float weight)
            {
                if (!rt || !rt.gameObject.activeInHierarchy) return;
                rt.GetWorldCorners(corners);
                float lo = safe.InverseTransformPoint(corners[0]).y - safe.rect.yMin;
                float hi = safe.InverseTransformPoint(corners[1]).y - safe.rect.yMin;
                // Room for a stage's name under it and a little air.
                bands.Add(new ScreenLayout.Band(Mathf.Min(lo, hi) - 60, Mathf.Max(lo, hi) + 20, weight));
            }
            foreach (var rt in avoid) if (rt != focus) Add(rt, 1);
            Add(focus, 10);
            float y = ScreenLayout.BestBand(BoxHeight, ClearBelow, safe.rect.height - ClearAbove, bands, BoxBottom);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0);
            box.pivot = new Vector2(0.5f, 0);
            box.anchoredPosition = new Vector2(0, y);
        }

        /// <summary>The glow on the thing to tap.</summary>
        public static GameObject Ring(RectTransform focus)
        {
            Guide.Ring(focus);
            var t = focus.Find("guide-ring");
            return t ? t.gameObject : null;
        }

        /// <summary>Removes the rings drawn on <paramref name="focus"/>.</summary>
        public static void ClearRing(RectTransform focus)
        {
            if (!focus) return;
            for (int i = focus.childCount - 1; i >= 0; i--)
                if (focus.GetChild(i).name == "guide-ring") UnityEngine.Object.Destroy(focus.GetChild(i).gameObject);
        }
    }

    /// <summary>Leaves one thing bright: the shade is drawn as four sides around it, and follows it when it moves.</summary>
    public sealed class Spotlight : MonoBehaviour
    {
        const float Air = 12;
        RectTransform _shade, _at;
        readonly RectTransform[] _sides = new RectTransform[4];
        readonly Vector3[] _corners = new Vector3[4];
        Vector4 _hole = new Vector4(-1, -1, -1, -1);

        public static void On(Image shade, RectTransform at)
        {
            var s = shade.gameObject.AddComponent<Spotlight>();
            s._shade = shade.rectTransform; s._at = at;
            for (int i = 0; i < 4; i++)
            {
                var side = Ui.Image(shade.transform, Art.Pixel, shade.color, "side");
                side.raycastTarget = false;
                s._sides[i] = side.rectTransform;
            }
            // The shade itself still takes the taps.
            shade.color = shade.color.WithA(0);
            s.Place();
        }

        void LateUpdate() => Place();

        void Place()
        {
            var hole = Vector4.zero;
            var r = _shade.rect;
            if (_at && r.width > 0 && r.height > 0)
            {
                _at.GetWorldCorners(_corners);
                Vector3 lo = _shade.InverseTransformPoint(_corners[0]), hi = _shade.InverseTransformPoint(_corners[2]);
                hole = new Vector4(Mathf.Clamp01((lo.x - Air - r.xMin) / r.width), Mathf.Clamp01((lo.y - Air - r.yMin) / r.height),
                    Mathf.Clamp01((hi.x + Air - r.xMin) / r.width), Mathf.Clamp01((hi.y + Air - r.yMin) / r.height));
            }
            if (hole == _hole) return;
            _hole = hole;
            Side(0, 0, 0, 1, hole.y); Side(1, 0, hole.w, 1, 1);
            Side(2, 0, hole.y, hole.x, hole.w); Side(3, hole.z, hole.y, 1, hole.w);
        }

        void Side(int i, float x0, float y0, float x1, float y1)
        {
            var s = _sides[i];
            s.anchorMin = new Vector2(x0, y0); s.anchorMax = new Vector2(x1, y1);
            s.offsetMin = s.offsetMax = Vector2.zero;
        }
    }

    /// <summary>A full-screen shade that lets a tap through where one thing stands.</summary>
    public sealed class TapThrough : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform At;
        public bool IsRaycastLocationValid(Vector2 point, Camera cam) => !At || !RectTransformUtility.RectangleContainsScreenPoint(At, point, null);
    }
}
