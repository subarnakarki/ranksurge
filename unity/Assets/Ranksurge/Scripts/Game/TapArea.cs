using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Makes a small button easier to hit without changing how it looks: the area that takes taps grows to 144 units
    /// (48 dp) each way, but never past half way to the next thing that can be tapped.
    /// </summary>
    public sealed class TapArea : MonoBehaviour
    {
        /// <summary>48 dp, the size Android asks for, on a screen 1080 units (360 dp) wide.</summary>
        public const float Least = 144;

        static readonly List<(Rect rect, OverlayBack layer)> All = new List<(Rect, OverlayBack)>();
        static readonly Vector3[] Corners = new Vector3[4];
        static int _frame = -1;
        int _born;

        void OnEnable() => _born = Time.frameCount;

        void Update()
        {
            // The frame after it was made: the old screen is gone and the new one is laid out.
            if (Time.frameCount <= _born) return;
            enabled = false;
            var g = GetComponent<Graphic>();
            var canvas = GetComponentInParent<Canvas>();
            if (g == null || canvas == null) return;
            var rt = (RectTransform)transform;
            float unit = canvas.rootCanvas.transform.lossyScale.x, own = rt.lossyScale.x;
            if (unit <= 0 || own <= 0) return;
            var me = RectOf(rt);
            if (me.width >= Least * unit && me.height >= Least * unit) return;
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                All.Clear();
                foreach (var b in canvas.rootCanvas.GetComponentsInChildren<Button>())
                    All.Add((RectOf((RectTransform)b.transform), b.GetComponentInParent<OverlayBack>()));
            }
            var layer = GetComponentInParent<OverlayBack>();
            var others = new List<Rect>();
            foreach (var o in All) if (o.layer == layer) others.Add(o.rect);
            g.raycastPadding = -Grow(me, others, Least * unit) / own;
        }

        static Rect RectOf(RectTransform rt)
        {
            rt.GetWorldCorners(Corners);
            return Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
        }

        /// <summary>
        /// How far each side may grow (left, bottom, right, top) so <paramref name="me"/> reaches <paramref name="least"/>
        /// both ways. A card the button sits on, or something inside the button, is not a neighbour.
        /// </summary>
        public static Vector4 Grow(Rect me, List<Rect> others, float least)
        {
            float w = Mathf.Max(0, (least - me.width) / 2), h = Mathf.Max(0, (least - me.height) / 2);
            float left = w, right = w, down = h, up = h;
            foreach (var o in others)
            {
                if (Holds(o, me) || Holds(me, o)) continue;
                bool beside = o.yMin < me.yMax + h && o.yMax > me.yMin - h, over = o.xMin < me.xMax + w && o.xMax > me.xMin - w;
                if (beside && o.xMin >= me.xMax) right = Mathf.Min(right, (o.xMin - me.xMax) / 2);
                else if (beside && o.xMax <= me.xMin) left = Mathf.Min(left, (me.xMin - o.xMax) / 2);
                if (over && o.yMin >= me.yMax) up = Mathf.Min(up, (o.yMin - me.yMax) / 2);
                else if (over && o.yMax <= me.yMin) down = Mathf.Min(down, (me.yMin - o.yMax) / 2);
            }
            return new Vector4(left, down, right, up);
        }

        static bool Holds(Rect a, Rect b) => a.xMin <= b.xMin + 0.5f && a.xMax >= b.xMax - 0.5f && a.yMin <= b.yMin + 0.5f && a.yMax >= b.yMax - 0.5f;
    }

    /// <summary>Says why a faded button can't be used, when it is tapped.</summary>
    public sealed class WhyNot : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public string reason;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b != null && !b.interactable && !string.IsNullOrEmpty(reason)) Chrome.Toast(reason);
        }
    }
}
