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

        /// <summary>True (once) right after a hold fired, so the tap that ends it can be ignored.</summary>
        public static bool Consume()
        {
            if (Time.unscaledTime > _suppressUntil) return false;
            _suppressUntil = 0;
            return true;
        }

        public void OnPointerDown(PointerEventData e) { _downAt = Time.unscaledTime; _fired = false; }
        public void OnPointerUp(PointerEventData e) => _downAt = -1;
        public void OnPointerExit(PointerEventData e) => _downAt = -1;

        void Update()
        {
            if (_downAt < 0 || _fired || Time.unscaledTime - _downAt < Delay) return;
            _fired = true;
            _downAt = -1;
            // The finger is still down: the click it ends with comes later, so keep the window open a while.
            _suppressUntil = Time.unscaledTime + 10f;
            Held?.Invoke();
        }
    }
}
