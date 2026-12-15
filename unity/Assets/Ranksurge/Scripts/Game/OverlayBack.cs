using System;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Put on a full-screen overlay so the phone's Back key closes it, the same as its own Back button. The newest
    /// overlay closes first, so item details opened from the loot grid go back to the grid.
    /// </summary>
    public sealed class OverlayBack : MonoBehaviour
    {
        public Action onBack;

        public static void Set(GameObject overlay, Action onBack)
        {
            var h = overlay.GetComponent<OverlayBack>();
            if (!h) h = overlay.AddComponent<OverlayBack>();
            h.onBack = onBack;
        }

        /// <summary>Runs the Back of the top overlay under <paramref name="root"/>. False when there is none.</summary>
        public static bool CloseTop(Transform root)
        {
            if (!root) return false;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var c = root.GetChild(i);
                if (!c.gameObject.activeInHierarchy) continue;
                var h = c.GetComponent<OverlayBack>();
                if (h && h.onBack != null) { h.onBack(); return true; }
            }
            return false;
        }
    }
}
