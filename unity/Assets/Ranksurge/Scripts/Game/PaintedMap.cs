using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// A painted 9:16 map (the Kaelport world map or a district's route map) laid over the whole screen.
    /// The painting covers the screen width and is slid up or down so its spots (district pins or
    /// breach rings) sit between the top bar and the bottom nav on any phone shape; a dimmed copy fills
    /// whatever edge the slide uncovers, which stays under the bars. Spots are positioned as fractions
    /// of the painting (x from the left, y from the top), so they stay on the painted rings.
    /// </summary>
    public sealed class PaintedMap : MonoBehaviour
    {
        public const float Aspect = 1152f / 2048f;
        /// <summary>Height of the bars the painting may slide under: the bottom nav and the top bar.</summary>
        public const float NavBar = 170f, TopBar = 130f;

        RectTransform _full, _safe, _rt;
        float _yMin, _yMax, _padBottom, _padTop;
        Vector4 _last = new Vector4(-1, -1, -1, -1);

        /// <summary>
        /// Builds the map on the full-screen root. padBottom and padTop are the room a spot needs from
        /// the safe area's bottom and top edges (bar plus the spot's own size and label).
        /// </summary>
        public static PaintedMap Make(RectTransform full, RectTransform safe, string art, IList<Vector2> spots, float padBottom, float padTop, int district = 0)
        {
            // Behind: the same painting, enveloping the screen and dimmed, for any uncovered edge.
            Chrome.UiBackdrop(full, art, 0.6f);
            var img = Ui.Image(full, Art.Painted(art), Color.white, "painted-map");
            img.preserveAspect = false;
            img.raycastTarget = false;
            var m = img.gameObject.AddComponent<PaintedMap>();
            m._full = full; m._safe = safe; m._rt = img.rectTransform;
            m._padBottom = padBottom; m._padTop = padTop;
            m._yMin = 1; m._yMax = 0;
            foreach (var s in spots) { m._yMin = Mathf.Min(m._yMin, s.y); m._yMax = Mathf.Max(m._yMax, s.y); }
            m._rt.anchorMin = m._rt.anchorMax = new Vector2(0.5f, 0);
            m._rt.pivot = new Vector2(0.5f, 0);
            m.Layout();
            return m;
        }

        public RectTransform Rect => _rt;

        /// <summary>An empty point on the painting at (x from the left, y from the top); build a spot's marker under it.</summary>
        public RectTransform Spot(Vector2 at, string name)
        {
            var rt = Ui.Rect(_rt, name);
            rt.anchorMin = rt.anchorMax = new Vector2(at.x, 1 - at.y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        void Update() => Layout();

        void Layout()
        {
            if (_full == null || _rt == null) return;
            float W = _full.rect.width, H = _full.rect.height;
            if (W <= 1 || H <= 1) return;
            float sb = _safe != null ? _safe.anchorMin.y * H : 0, st = _safe != null ? (1 - _safe.anchorMax.y) * H : 0;
            var key = new Vector4(W, H, sb, st);
            if (key == _last) return;
            _last = key;
            var p = Place(W, H, sb, st, _yMin, _yMax, _padBottom, _padTop);
            _rt.sizeDelta = new Vector2(p.x, p.y);
            _rt.anchoredPosition = new Vector2(0, p.z);
        }

        /// <summary>
        /// Width, height and bottom offset of the painting for a W x H screen with safe-area insets sb
        /// (bottom) and st (top). The spots' vertical span is centred in the band the pads leave, and the
        /// painting never slides further than the bars can hide.
        /// </summary>
        public static Vector3 Place(float W, float H, float sb, float st, float yMin, float yMax, float padBottom, float padTop)
        {
            float h = Mathf.Max(W / Aspect, H), w = h * Aspect;
            float lo = sb + padBottom, hi = H - st - padTop;
            float o = (lo + hi) * 0.5f - (1 - (yMin + yMax) * 0.5f) * h;
            o = Mathf.Min(o, sb + NavBar);
            o = Mathf.Max(o, H - st - TopBar - h);
            return new Vector3(w, h, o);
        }
    }
}
