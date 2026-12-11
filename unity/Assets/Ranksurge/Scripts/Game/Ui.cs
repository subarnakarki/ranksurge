using System;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Builds uGUI in code. Reference resolution 1080x1920, portrait.</summary>
    public static class Ui
    {
        public static readonly Vector2 Reference = new Vector2(1080, 1920);
        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = Reference;
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0f; // keep the width, let tall phones get more height
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(Transform parent, string name = "rect")
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Stretch to fill the parent with optional insets (left, bottom, right, top).</summary>
        public static RectTransform Fill(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Anchor at a point of the parent (0..1 each axis) and set the pivot there too.</summary>
        public static RectTransform At(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Like At, but with a centred pivot.</summary>
        public static RectTransform AtC(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Full-width strip anchored to the top or bottom.</summary>
        public static RectTransform Strip(this RectTransform rt, bool top, float y, float h, float inset = 0)
        {
            rt.anchorMin = new Vector2(0, top ? 1 : 0); rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 1 : 0);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(-inset * 2, h);
            return rt;
        }

        public static Image Image(Transform parent, Sprite sprite, Color color, string name = "image")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Text Text(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false, string name = "text")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        /// <summary>Soft drop shadow, readable over busy art.</summary>
        public static T Shadowed<T>(this T g, float dist = 3f, float alpha = 0.75f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(dist, -dist);
            return g;
        }

        public static T Outlined<T>(this T g, Color c, float dist = 2f) where T : Graphic
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(dist, -dist);
            return g;
        }

        public enum Style { Primary, Secondary, Ghost, Danger }

        public static Button Button(Transform parent, string label, Action onClick, Style style = Style.Primary, int fontSize = 40)
        {
            var bg = Image(parent, Art.Blade, Color.white, "button:" + label);
            bg.raycastTarget = true;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            Color fill, ink;
            switch (style)
            {
                case Style.Primary: fill = Palette.SurgeGold; ink = Palette.Ink; break;
                case Style.Danger: fill = Palette.Ember; ink = Palette.Parchment; break;
                case Style.Ghost: fill = new Color(1, 1, 1, 0.08f); ink = Palette.Parchment; break;
                default: fill = Palette.Slate; ink = Palette.Parchment; break;
            }
            bg.color = fill;
            if (style == Style.Primary)
            {
                // Inner highlight band gives the gold a forged look.
                var hi = Image(bg.transform, Art.GradientV, new Color(1, 1, 1, 0.35f), "shine");
                hi.rectTransform.Fill(6, 0, 6, 0);
                hi.rectTransform.anchorMin = new Vector2(0, 0.5f);
            }
            var edge = Image(bg.transform, Art.Blade, style == Style.Primary ? Palette.SurgeCore.WithA(0.0f) : Palette.SurgeGold.WithA(0.35f), "edge");
            edge.rectTransform.Fill(-3, -3, -3, -3);
            edge.transform.SetAsFirstSibling();
            var txt = Text(bg.transform, label, fontSize, ink, TextAnchor.MiddleCenter, true, "label");
            txt.rectTransform.Fill(12, 0, 12, 0);
            btn.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.5f); onClick?.Invoke(); });
            bg.gameObject.AddComponent<Pressable>();
            return btn;
        }

        public static void SetLabel(this Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        public static void SetEnabled(this Button b, bool on)
        {
            b.interactable = on;
            var g = Ui.GetOrAdd<CanvasGroup>(b.gameObject);
            g.alpha = on ? 1f : 0.45f;
        }

        /// <summary>Makes any graphic tappable.</summary>
        public static Button Tappable(this Graphic g, Action onClick)
        {
            g.raycastTarget = true;
            var b = GetOrAdd<Button>(g.gameObject);
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.4f); onClick?.Invoke(); });
            if (g.gameObject.GetComponent<Pressable>() == null) g.gameObject.AddComponent<Pressable>();
            return b;
        }

        public static Image Panel(Transform parent, Color color, string name = "panel") => Image(parent, Art.Rounded, color, name);

        /// <summary>GetComponent or AddComponent. Avoids ?? on Unity objects, which can hide missing components.</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Screen point to a local position in a RectTransform (overlay canvas).</summary>
        public static Vector2 ScreenToLocal(RectTransform rt, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local);
            return local;
        }

        public static string Stars(int n) => new string('★', Mathf.Clamp(n, 0, Ascension.MaxStars));
    }

    /// <summary>Scales a button down while pressed: tactile feedback for every tap.</summary>
    public sealed class Pressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _base = Vector3.one;
        float _target = 1, _cur = 1;
        void Awake() { _base = transform.localScale; }
        public void OnPointerDown(PointerEventData e) { _target = 0.93f; }
        public void OnPointerUp(PointerEventData e) { _target = 1f; }
        public void OnPointerExit(PointerEventData e) { _target = 1f; }
        void Update()
        {
            if (Mathf.Abs(_cur - _target) < 0.001f) return;
            _cur = Mathf.Lerp(_cur, _target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 25f));
            transform.localScale = _base * _cur;
        }
    }

    /// <summary>Health-style bar with a lagging "ghost" fill that drains after a hit.</summary>
    public sealed class Bar : MonoBehaviour
    {
        public Image fill, ghost, extra;
        float _value = 1, _ghost = 1, _extra;
        float _hold;

        public static Bar Make(Transform parent, Color color, Color back, bool withExtra = false)
        {
            var bg = Ui.Image(parent, Art.Rounded, back, "bar");
            var bar = bg.gameObject.AddComponent<Bar>();
            bar.ghost = Ui.Image(bg.transform, Art.Rounded, new Color(1, 0.95f, 0.85f, 0.85f), "ghost");
            bar.fill = Ui.Image(bg.transform, Art.Rounded, color, "fill");
            if (withExtra) bar.extra = Ui.Image(bg.transform, Art.Rounded, Palette.Shield.WithA(0.9f), "extra");
            foreach (var img in new[] { bar.ghost, bar.fill, bar.extra })
            {
                if (img == null) continue;
                img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = new Vector2(1, 1);
                img.rectTransform.offsetMin = new Vector2(2, 2); img.rectTransform.offsetMax = new Vector2(-2, -2);
                img.rectTransform.pivot = new Vector2(0, 0.5f);
            }
            return bar;
        }

        public void Set(float value, bool instant = false, float extraValue = 0)
        {
            value = Mathf.Clamp01(value);
            if (value < _value) _hold = 0.35f;
            _value = value;
            _extra = Mathf.Clamp01(extraValue);
            if (instant || value > _ghost) _ghost = value;
            Apply();
        }

        void Update()
        {
            if (_hold > 0) { _hold -= Time.unscaledDeltaTime; return; }
            if (_ghost > _value) { _ghost = Mathf.MoveTowards(_ghost, _value, Time.unscaledDeltaTime * 0.9f); Apply(); }
        }

        void Apply()
        {
            SetWidth(fill, _value);
            SetWidth(ghost, _ghost);
            if (extra != null) SetWidth(extra, _extra);
        }

        static void SetWidth(Image img, float k)
        {
            if (img == null) return;
            img.rectTransform.anchorMax = new Vector2(Mathf.Max(0.0001f, k), 1);
            img.enabled = k > 0.002f;
        }
    }
}
