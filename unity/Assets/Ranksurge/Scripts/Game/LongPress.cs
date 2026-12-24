using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ranksurge.Game
{
    /// <summary>
    /// Press and hold on a UI element. Fires once after Delay seconds without lifting or sliding off.
    /// A tap that turned into a hold doesn't also count as a tap: check Consume() in the tap handler.
    /// </summary>
    public sealed class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float Delay = 0.45f;
        public event Action Held;

        float _downAt = -1;
        bool _fired;
        static float _suppressUntil;
        static LongPress _held;

        /// <summary>True (once) right after a hold fired, so the tap that ends it can be ignored.</summary>
        public static bool Consume()
        {
            if (!_held && _suppressUntil == float.MaxValue) _suppressUntil = 0; // the unit went away while held
            if (Time.unscaledTime > _suppressUntil) return false;
            _suppressUntil = 0;
            return true;
        }

        public void OnPointerDown(PointerEventData e) { _downAt = Time.unscaledTime; _fired = false; }
        public void OnPointerUp(PointerEventData e) { _downAt = -1; if (_held == this) Lifted(); }
        public void OnPointerExit(PointerEventData e) => _downAt = -1;

        static void Lifted() { _held = null; _suppressUntil = Time.unscaledTime + 0.1f; }

        void Update()
        {
            // The finger that held has lifted, on this unit or on the sheet now over it. Its click arrives by the next
            // frame, so the next real tap always counts.
            if (_held == this && Input.touchCount == 0 && !Input.GetMouseButton(0)) Lifted();
            if (_downAt < 0 || _fired || Time.unscaledTime - _downAt < Delay) return;
            _fired = true;
            _downAt = -1;
            // The finger is still down: the click it ends with comes later. The window closes when the finger lifts.
            _suppressUntil = float.MaxValue;
            _held = this;
            Held?.Invoke();
        }
    }
}
