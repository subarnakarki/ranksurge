using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Short messages, one at a time, on their own canvas. Changing screens clears everything else, so a message such as
    /// "Moved the blade from Aya" has to live outside the screen that caused it.
    /// </summary>
    public sealed class Toasts : MonoBehaviour
    {
        const float In = 0.2f, Out = 0.3f;
        /// <summary>A message gives way after this long when another one waits.</summary>
        public const float Shortest = 0.9f;

        static Toasts _i;
        readonly Queue<(string text, Color color)> _next = new Queue<(string, Color)>();
        RectTransform _safe, _panel;
        CanvasGroup _group;
        string _text;
        float _age, _hold;

        /// <summary>The message on screen, or null.</summary>
        public static string Showing => _i != null && _i._panel ? _i._text : null;

        /// <summary>How long a message stays: longer for a longer one.</summary>
        public static float Seconds(string text) => Mathf.Clamp(1.6f + Mathf.Max(0, text.Length - 30) * 0.035f, 1.6f, 4.5f);

        public static void Show(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_i == null)
            {
                var canvas = Ui.MakeCanvas("Toasts", 95);
                DontDestroyOnLoad(canvas.gameObject);
                canvas.GetComponent<GraphicRaycaster>().enabled = false;
                _i = canvas.gameObject.AddComponent<Toasts>();
                _i._safe = Ui.Rect(canvas.transform, "Safe").Fill();
            }
            // Tapping the same thing again keeps the message up; it doesn't line up copies.
            if (_i._panel && _i._text == text) { _i._age = Mathf.Min(_i._age, In); return; }
            _i._next.Enqueue((text, color));
            if (!_i._panel) _i.Next();
        }

        void Next()
        {
            if (_panel) { Destroy(_panel.gameObject); _panel = null; }
            if (_next.Count == 0) return;
            var (text, color) = _next.Dequeue();
            _text = text; _age = 0; _hold = Seconds(text);
            if (App.I != null) { _safe.anchorMin = App.I.UiRoot.anchorMin; _safe.anchorMax = App.I.UiRoot.anchorMax; }
            var panel = Rift.Panel(_safe, Rift.Raised, "toast");
            _panel = panel.rectTransform;
            _panel.AtC(0.5f, 0.5f, 0, 340, 900, 120);
            Ui.Image(_panel, Art.CutEdge, Palette.GlassEdge, "edge").rectTransform.Fill();
            var t = Rift.Words(_panel, text, 38, color, TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill(30, 0, 30, 0);
            _panel.sizeDelta = new Vector2(900, Mathf.Max(120, t.preferredHeight + 56));
            _group = panel.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.alpha = 0;
        }

        void Update()
        {
            if (!_panel) return;
            _age += Time.unscaledDeltaTime;
            float hold = _next.Count > 0 ? Mathf.Min(_hold, Shortest) : _hold;
            if (_age >= In + hold + Out) { Next(); return; }
            _group.alpha = Mathf.Clamp01(Mathf.Min(_age / In, (In + hold + Out - _age) / Out));
            _panel.anchoredPosition = new Vector2(0, 340 - 40 * (1 - Ease.OutCubic(Mathf.Clamp01(_age / In))));
        }
    }
}
