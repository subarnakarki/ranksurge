using System;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The invisible layer behind the home screen buttons: one finger drags to orbit and tilt the
    /// camera, two fingers (or the mouse wheel) zoom, and a tap that did not move is passed on as a tap.
    /// Unity only starts a drag past its drag threshold, so a small wobble still counts as a tap.
    /// </summary>
    public sealed class HomeCameraPad : MonoBehaviour,
        UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler,
        UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler,
        UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action<float> Swing;
        public Action<float> Tilt;
        public Action<float> Zoom;
        public Action<bool> Hold;
        public Action<Vector2> Tap;
        float _pinch = -1;
        int _down;

        /// <summary>Screen pixels to reference pixels, so a swipe swings the same on every phone.</summary>
        static float Scale => 1920f / Mathf.Max(1, Screen.height);

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { _down++; Hold?.Invoke(true); }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { _down = Mathf.Max(0, _down - 1); if (_down == 0) Hold?.Invoke(false); }
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) { }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (Input.touchCount >= 2) return;
            Swing?.Invoke(e.delta.x * Scale);
            Tilt?.Invoke(e.delta.y * Scale);
        }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e) { }
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.dragging || Input.touchCount >= 2) return;
            Tap?.Invoke(e.position);
        }

        void Update()
        {
            if (Input.touchCount == 2)
            {
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (_pinch > 0 && d > 1) Zoom?.Invoke(_pinch / d);
                _pinch = d;
            }
            else _pinch = -1;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) Zoom?.Invoke(1 - wheel * 0.08f);
        }

        void OnDisable() { if (_down > 0) { _down = 0; Hold?.Invoke(false); } }
    }
}
