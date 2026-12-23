using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The dimmed layer every popup sits on. It fills its parent, dims the whole display around it (notches, and the
    /// sides on a tablet), and answers the Back button, so no popup can be skipped over by Back.
    /// </summary>
    public static class Popup
    {
        /// <summary>Further than any screen reaches past the 1080 wide column.</summary>
        const float Past = 3000;

        /// <param name="back">What Back does. Left out, it closes the popup.</param>
        /// <param name="above">A sorting order, for a popup that can open over another canvas. 0 stays in the parent's.</param>
        public static Image Shade(Transform root, Color color, string name, Action back = null, int above = 0)
        {
            var shade = Ui.Image(root, Art.Pixel, Color.clear, name);
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            Dim(shade, color);
            // Popups are drawn above the summon reveal (50) and the hunter card (60), which have canvases of their own.
            if (above > 0)
            {
                var canvas = shade.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = above;
                shade.gameObject.AddComponent<GraphicRaycaster>();
            }
            OverlayBack.Set(shade.gameObject, back ?? (() => { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }));
            return shade;
        }

        /// <summary>The dimming itself. Call again after clearing the popup's children.</summary>
        public static void Dim(Image shade, Color color)
        {
            var dim = Ui.Image(shade.transform, Art.Pixel, color, "dim");
            dim.rectTransform.Fill(-Past, -Past, -Past, -Past);
            dim.raycastTarget = true; // a tap here counts as a tap on the shade, its parent
            dim.transform.SetAsFirstSibling();
        }
    }
}
