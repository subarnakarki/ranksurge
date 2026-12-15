using System;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Full-screen item details: the item's art, name and every stat (from <see cref="ItemSheet"/>), with Back,
    /// and Previous / Next to step through the other items it was opened with. Opens over the current screen.
    /// </summary>
    public static class ItemDetail
    {
        const float HeaderH = 560, NavH = 210;

        public static void Open(IList<GearItem> items, int index, Action back = null)
        {
            if (items == null || items.Count == 0) return;
            var shade = Ui.Image(App.I.UiRoot, Art.Pixel, Palette.NavyDeep.WithA(0.96f), "item-detail");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            Build(shade, items, Mathf.Clamp(index, 0, items.Count - 1), back);
        }

        static void Build(Image shade, IList<GearItem> items, int index, Action back)
        {
            Ui.Clear(shade.transform);
            var it = items[index];
            var save = App.I != null ? App.I.Save : null;
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); back?.Invoke(); }
            void Go(int i) { if (shade) Build(shade, items, i, back); }
            OverlayBack.Set(shade.gameObject, Close);

            var rc = ItemArt.Rarity(it.rarity);
            var glow = Ui.Image(shade.transform, Art.Glow, rc.WithA(0.35f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -280, 900, 560);
            glow.raycastTarget = false;

            var backBtn = Ui.Button(shade.transform, "Back", Close, Ui.Style.Secondary, 34);
            backBtn.GetComponent<RectTransform>().At(0, 1, 30, -30, 230, 100);
            var head = Ui.Text(shade.transform, "Item details", 40, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            head.rectTransform.At(0.5f, 1, 24, -30, 420, 100);
            head.raycastTarget = false;
            var headIcon = Ui.Image(shade.transform, Icons.Get("line-item-details"), Palette.Gold, "title-icon");
            headIcon.preserveAspect = true;
            headIcon.rectTransform.AtC(0.5f, 1, -150, -80, 56, 56);
            headIcon.raycastTarget = false;
            if (items.Count > 1)
            {
                var count = Ui.Text(shade.transform, $"{index + 1} of {items.Count}", 32, Palette.TextDim, TextAnchor.MiddleRight, true);
                count.rectTransform.At(1, 1, -40, -30, 220, 100);
                count.raycastTarget = false;
            }

            var tile = ItemTile.Make(shade.transform, it, 240);
            tile.rectTransform.AtC(0.5f, 1, 0, -280, 240, 240);
            var name = Ui.Text(shade.transform, it.name, 46, rc, TextAnchor.MiddleCenter, true).Shadowed();
            name.rectTransform.Strip(true, -418, 64, 40);
            name.raycastTarget = false;
            var sub = Ui.Text(shade.transform, ItemSheet.Subtitle(it), 28, Palette.TextDim, TextAnchor.MiddleCenter, true);
            sub.rectTransform.Strip(true, -484, 44, 40);
            sub.raycastTarget = false;

            bool many = items.Count > 1;
            var view = Scroll.Make(shade.rectTransform, "sections", 40, many ? NavH : 50, 40, HeaderH);
            float y = 0;
            foreach (var sec in ItemSheet.Build(save, it))
            {
                float h = 66;
                foreach (var line in sec.lines) h += LineHeight(line);
                h += 18;
                var card = Ui.Panel(view.content, Palette.PanelMid.WithA(0.85f), "section");
                card.rectTransform.Strip(true, -y, h);
                var title = Ui.Text(card.transform, sec.title, 32, Palette.Gold, TextAnchor.MiddleLeft, true);
                title.rectTransform.Strip(true, -10, 52, 28);
                title.raycastTarget = false;
                float ly = 66;
                foreach (var line in sec.lines)
                {
                    float lh = LineHeight(line);
                    var t = Ui.Text(card.transform, line, 30, Palette.TextMain, TextAnchor.UpperLeft);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    t.rectTransform.Strip(true, -ly, lh, 28);
                    t.raycastTarget = false;
                    ly += lh;
                }
                y += h + 16;
            }
            view.content.sizeDelta = new Vector2(0, y + 10);

            if (many)
            {
                var prev = Ui.Button(shade.transform, "Previous", () => Go(index - 1), Ui.Style.Secondary, 36);
                prev.GetComponent<RectTransform>().AtC(0.5f, 0, -250, 100, 440, 116);
                prev.SetEnabled(index > 0);
                var next = Ui.Button(shade.transform, "Next", () => Go(index + 1), Ui.Style.Primary, 36);
                next.GetComponent<RectTransform>().AtC(0.5f, 0, 250, 100, 440, 116);
                next.SetEnabled(index < items.Count - 1);
            }
            App.I.StartCoroutine(Tween.Punch(tile.transform, 0.06f, 0.2f));
        }

        /// <summary>About 52 characters fit a line at size 30 across the panel; long lines wrap.</summary>
        static float LineHeight(string line) => 42 * Mathf.Max(1, Mathf.CeilToInt(line.Length / 52f));
    }

    /// <summary>Every item from one battle or repeat chain as a grid; tap one for its details.</summary>
    public static class ItemList
    {
        const float Size = 180, Gap = 18;

        public static void Open(IList<GearItem> items, string title)
        {
            if (items == null || items.Count == 0) return;
            var shade = Ui.Image(App.I.UiRoot, Art.Pixel, Palette.NavyDeep.WithA(0.96f), "item-list");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            OverlayBack.Set(shade.gameObject, Close);

            var backBtn = Ui.Button(shade.transform, "Back", Close, Ui.Style.Secondary, 34);
            backBtn.GetComponent<RectTransform>().At(0, 1, 30, -30, 230, 100);
            var head = Ui.Text(shade.transform, $"{title}  ·  {items.Count}", 40, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            head.rectTransform.At(0.5f, 1, 0, -30, 560, 100);
            head.raycastTarget = false;
            var hint = Ui.Text(shade.transform, "Tap an item to see its details", 28, Palette.TextDim, TextAnchor.MiddleCenter, true);
            hint.rectTransform.Strip(true, -140, 44, 40);
            hint.raycastTarget = false;

            var view = Scroll.Make(shade.rectTransform, "grid", 0, 40, 0, 200);
            float left = (1080 - 5 * Size - 4 * Gap) / 2f;
            for (int i = 0; i < items.Count; i++)
            {
                var tile = ItemTile.Make(view.content, items[i], Size);
                tile.rectTransform.At(0, 1, left + (i % 5) * (Size + Gap), -(i / 5) * (Size + Gap), Size, Size);
                ItemTile.Tappable(tile, items, i);
            }
            int rows = (items.Count + 4) / 5;
            view.content.sizeDelta = new Vector2(0, rows * (Size + Gap) + 20);
        }
    }
}
