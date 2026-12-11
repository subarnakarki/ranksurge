using System;
using System.Collections;
using UnityEngine;

namespace Ranksurge.Game
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutQuad(float t) => 1 - (1 - t) * (1 - t);
        public static float InQuad(float t) => t * t;
        public static float OutCubic(float t) => 1 - Mathf.Pow(1 - t, 3);
        public static float InCubic(float t) => t * t * t;
        public static float InOutCubic(float t) => t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
        public static float OutExpo(float t) => t >= 1 ? 1 : 1 - Mathf.Pow(2, -10 * t);
        public static float OutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
        public static float OutElastic(float t)
        {
            if (t <= 0) return 0; if (t >= 1) return 1;
            return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
        }
    }

    /// <summary>Small coroutine tween kit. Everything runs on App's MonoBehaviour and scaled time unless noted.</summary>
    public static class Tween
    {
        public static Coroutine Run(IEnumerator routine) => App.I.StartCoroutine(routine);

        public static IEnumerator Value(float duration, Action<float> step, Func<float, float> ease = null, bool unscaled = false)
        {
            ease = ease ?? Ease.OutCubic;
            float t = 0;
            step(ease(0));
            while (t < duration)
            {
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                step(ease(Mathf.Clamp01(t / duration)));
            }
            step(ease(1));
        }

        public static IEnumerator Move(Transform tr, Vector3 to, float duration, Func<float, float> ease = null)
        {
            if (tr == null) yield break;
            var from = tr.position;
            yield return Value(duration, k => { if (tr) tr.position = Vector3.LerpUnclamped(from, to, k); }, ease);
        }

        public static IEnumerator MoveLocal(Transform tr, Vector3 to, float duration, Func<float, float> ease = null, bool unscaled = false)
        {
            if (tr == null) yield break;
            var from = tr.localPosition;
            yield return Value(duration, k => { if (tr) tr.localPosition = Vector3.LerpUnclamped(from, to, k); }, ease, unscaled);
        }

        public static IEnumerator Scale(Transform tr, Vector3 to, float duration, Func<float, float> ease = null, bool unscaled = false)
        {
            if (tr == null) yield break;
            var from = tr.localScale;
            yield return Value(duration, k => { if (tr) tr.localScale = Vector3.LerpUnclamped(from, to, k); }, ease, unscaled);
        }

        /// <summary>Quick squash and stretch, then back to the starting scale.</summary>
        public static IEnumerator Punch(Transform tr, float amount = 0.15f, float duration = 0.25f)
        {
            if (tr == null) yield break;
            var baseScale = tr.localScale;
            yield return Value(duration, k =>
            {
                if (!tr) return;
                float s = Mathf.Sin(k * Mathf.PI) * amount * (1 - k * 0.5f);
                tr.localScale = new Vector3(baseScale.x * (1 + s), baseScale.y * (1 - s * 0.6f), baseScale.z);
            }, Ease.Linear);
            if (tr) tr.localScale = baseScale;
        }

        public static IEnumerator Fade(SpriteRenderer sr, float to, float duration, Func<float, float> ease = null)
        {
            if (sr == null) yield break;
            var c = sr.color; float from = c.a;
            yield return Value(duration, k => { if (sr) { var cc = sr.color; cc.a = Mathf.LerpUnclamped(from, to, k); sr.color = cc; } }, ease);
        }

        public static IEnumerator Fade(CanvasGroup g, float to, float duration, bool unscaled = true)
        {
            if (g == null) yield break;
            float from = g.alpha;
            yield return Value(duration, k => { if (g) g.alpha = Mathf.Lerp(from, to, k); }, Ease.OutQuad, unscaled);
        }

        public static IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }
        public static IEnumerator WaitReal(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        /// <summary>Runs several routines side by side and waits for all of them.</summary>
        public static IEnumerator All(params IEnumerator[] routines)
        {
            int left = routines.Length;
            foreach (var r in routines) App.I.StartCoroutine(Track(r, () => left--));
            while (left > 0) yield return null;
        }

        static IEnumerator Track(IEnumerator r, Action done) { yield return r; done(); }

        public static IEnumerator Then(IEnumerator first, Action after) { yield return first; after(); }

        public static IEnumerator Delay(float seconds, Action action) { yield return new WaitForSeconds(seconds); action(); }
    }
}
