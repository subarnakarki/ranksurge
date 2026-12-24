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
        static Font _font, _bold, _title, _head, _builtin;

        /// <summary>Unity's own font: the fallback when a bundled font is missing.</summary>
        static Font Builtin => _builtin != null ? _builtin : (_builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>Body text: Nunito Sans SemiBold (Resources/Fonts, SIL Open Font License).</summary>
        public static Font Font => _font != null ? _font : (_font = Load("NunitoSans-SemiBold"));
        /// <summary>Bold small text: Nunito Sans ExtraBold.</summary>
        public static Font BoldFont => _bold != null ? _bold : (_bold = Load("NunitoSans-ExtraBold"));
        /// <summary>Marcellus: only the Night Post, which is a newspaper.</summary>
        public static Font TitleFont => _title != null ? _title : (_title = Load("Marcellus-Regular"));

        /// <summary>Headlines and big numbers: Big Shoulders (see Rift).</summary>
        public static Font HeadFont => _head != null ? _head : (_head = Load("BigShoulders-Bold"));

        static Font Load(string name)
        {
            var f = Resources.Load<Font>("Fonts/" + name);
            return f != null ? f : Builtin;
        }

        /// <summary>Bold text 44 px and up is a headline (Big Shoulders); smaller bold text is ExtraBold.</summary>
        public const int TitleSize = 44;

        public static Font FontFor(int size, bool bold) => !bold ? Font : size >= TitleSize ? HeadFont : BoldFont;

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
            FitCanvas(s);
            return c;
        }

        /// <summary>True on a screen squatter than 9:16: an open foldable or a tablet.</summary>
        public static bool Wide(float width, float height) => width * Reference.y > height * Reference.x + 0.5f;

        /// <summary>
        /// Phones keep the 1080 width and get more height when they are tall. A screen squatter than 9:16 keeps the 1920
        /// height instead: the controls stay in a 1080 wide column in the middle (App.ApplySafeArea) and art fills the sides.
        /// </summary>
        public static void FitCanvas(CanvasScaler s) => s.matchWidthOrHeight = Wide(Screen.width, Screen.height) ? 1f : 0f;

        /// <summary>
        /// Gives a part of the screen its own canvas, so a change in it doesn't make Unity put the rest together
        /// again. It keeps its place in the drawing order. Pass touch when something in it can be tapped.
        /// </summary>
        public static RectTransform OwnCanvas(this RectTransform rt, bool touch = false)
        {
            rt.gameObject.AddComponent<Canvas>();
            if (touch) rt.gameObject.AddComponent<GraphicRaycaster>();
            return rt;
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
            t.font = FontFor(size, bold);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            // The weight comes from the font file, so never let Unity fake a bold on top.
            t.fontStyle = FontStyle.Normal;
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

        /// <summary>
        /// A button with one cut corner. Primary is orange: the one next step on a screen. Secondary is a lighter ink, Ghost
        /// a fainter one, Danger a deep red. The root Image keeps the fill colour (BattleScreen recolours it).
        /// </summary>
        public static Button Button(Transform parent, string label, Action onClick, Style style = Style.Primary, int fontSize = 40)
        {
            var bg = Image(parent, Art.Cut, style switch
            {
                Style.Primary => Rift.Go,
                Style.Danger => Rift.Danger,
                Style.Ghost => Rift.Lift.WithA(0.6f),
                _ => Rift.Lift,
            }, "button:" + label);
            bg.raycastTarget = true;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var txt = Text(bg.transform, label, Mathf.Max(fontSize, Rift.Small), style == Style.Primary ? Rift.GoInk : Rift.Text, TextAnchor.MiddleCenter, false, "label");
            txt.font = BoldFont;
            txt.rectTransform.Fill(18, 0, 18, 0);
            // A long word shrinks to its button. Two sizes in one label can't, so those keep theirs.
            if (label.IndexOf('\n') < 0) txt.Fits(28);
            btn.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.5f); onClick?.Invoke(); });
            bg.gameObject.AddComponent<Pressable>();
            bg.gameObject.AddComponent<TapArea>();
            return btn;
        }

        public static void SetLabel(this Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        /// <summary>
        /// Turns a button on or off. An orange one goes grey while it is off, because a faded orange still looked like it would
        /// work; the others fade.
        /// </summary>
        /// <param name="why">Shown when the button is tapped while off, for example "Needs 1,200 more gold".</param>
        public static void SetEnabled(this Button b, bool on, string why = null)
        {
            b.interactable = on;
            var was = b.GetComponent<OrangeOff>();
            var img = b.GetComponent<Image>();
            bool orange = was != null || (img != null && img.color == Rift.Go);
            GetOrAdd<CanvasGroup>(b.gameObject).alpha = on || orange ? 1f : 0.6f;
            if (orange && !on && was == null) b.gameObject.AddComponent<OrangeOff>().Off();
            else if (on && was != null) was.On();
            if (why != null || b.GetComponent<WhyNot>()) GetOrAdd<WhyNot>(b.gameObject).reason = on ? null : why;
        }

        /// <summary>Makes any graphic tappable.</summary>
        public static Button Tappable(this Graphic g, Action onClick)
        {
            g.raycastTarget = true;
            var b = GetOrAdd<Button>(g.gameObject);
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.4f); onClick?.Invoke(); });
            if (g.gameObject.GetComponent<Pressable>() == null) g.gameObject.AddComponent<Pressable>();
            GetOrAdd<TapArea>(g.gameObject);
            return b;
        }

        /// <summary>
        /// A box with one cut corner. Dark colours become the box ink (solid enough to read on over a painting); a coloured
        /// fill keeps its colour.
        /// </summary>
        public static Image Panel(Transform parent, Color color, string name = "panel") => Image(parent, Art.Cut, BoxTint(color), name);

        /// <summary>Maps the old near-black panel colours onto the box ink; anything brighter stays as given.</summary>
        public static Color BoxTint(Color c)
        {
            Color.RGBToHSV(c, out _, out var sat, out var val);
            if (val > 0.28f || (sat > 0.45f && val > 0.12f)) return c;
            return Rift.Box.WithA(Mathf.Max(c.a, 0.92f));
        }

        /// <summary>GetComponent or AddComponent. Avoids ?? on Unity objects, which can hide missing components.</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        public static void Clear(Transform t)
        {
            // Same edit-mode rule as OrangeOff.On: DestroyImmediate when not playing.
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(child); else UnityEngine.Object.DestroyImmediate(child);
            }
        }

        /// <summary>Screen point to a local position in a RectTransform (overlay canvas).</summary>
        public static Vector2 ScreenToLocal(RectTransform rt, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local);
            return local;
        }

        public static string Stars(int n) => new string('★', Mathf.Clamp(n, 0, Ascension.MaxStars));
    }

    /// <summary>An orange button that is off: grey, and back to its own colours when it is on again.</summary>
    public sealed class OrangeOff : MonoBehaviour
    {
        Color[] _was;

        public void Off()
        {
            GetComponent<Image>().color = Rift.Raised;
            var words = GetComponentsInChildren<Text>();
            _was = new Color[words.Length];
            for (int i = 0; i < words.Length; i++) { _was[i] = words[i].color; words[i].color = Rift.Dim; }
        }

        public void On()
        {
            GetComponent<Image>().color = Rift.Go;
            var words = GetComponentsInChildren<Text>();
            for (int i = 0; i < words.Length && i < _was.Length; i++) words[i].color = _was[i];
            // Plain Destroy is banned in edit mode, where the screen rule tests run this.
            if (Application.isPlaying) Destroy(this); else DestroyImmediate(this);
        }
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
            var bg = Ui.Image(parent, Art.Pixel, back, "bar");
            var bar = bg.gameObject.AddComponent<Bar>();
            bar.ghost = Ui.Image(bg.transform, Art.Pixel, new Color(1, 0.95f, 0.85f, 0.85f), "ghost");
            bar.fill = Ui.Image(bg.transform, Art.Pixel, color, "fill");
            if (withExtra) bar.extra = Ui.Image(bg.transform, Art.Pixel, Palette.Shield.WithA(0.9f), "extra");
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
