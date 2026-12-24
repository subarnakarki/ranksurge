using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>One piece of loot on a page of its own: every number (from <see cref="ItemSheet"/>), and arrows to the others that dropped.</summary>
    public static class ItemDetail
    {
        public static void Open(IList<GearItem> items, int index)
        {
            if (items == null || items.Count == 0) return;
            Image sheet = null;
            void Close() => Rift.Close(sheet);
            sheet = Rift.Sheet("item-detail", Close);
            Fill(sheet, items, Mathf.Clamp(index, 0, items.Count - 1), Close);
        }

        static void Fill(Image sheet, IList<GearItem> items, int index, System.Action close)
        {
            Rift.Reset(sheet);
            var it = items[index];
            var root = sheet.transform;
            bool many = items.Count > 1;
            Rift.Header(root, StatWords.ShortName(it), many ? $"Drop {index + 1} of {items.Count}" : "Dropped just now", close, many ? 300 : 0);
            if (many)
            {
                Rift.Step(root, -182, -1, () => Fill(sheet, items, (index + items.Count - 1) % items.Count, close));
                Rift.Step(root, -32, 1, () => Fill(sheet, items, (index + 1) % items.Count, close));
            }
            var top = Rift.Panel(root, Rift.Box, "piece");
            top.rectTransform.Strip(true, -200, 220, Rift.Side);
            Rift.Piece(top.transform, it, 26);

            var list = Scroll.Make((RectTransform)root, "sections", 0, 20, 0, 446).content;
            float y = 10;
            foreach (var sec in ItemSheet.Build(App.I.Save, it))
            {
                Rift.Head(list, sec.title, 56, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y, 72, Rift.Side);
                y += 78;
                foreach (var line in sec.lines)
                {
                    // About half the letter size a letter: the font's own measure isn't ready before the first frame.
                    float h = 52 * Mathf.Max(1, Mathf.CeilToInt(line.Length * 20f / Rift.Wide)) + 4;
                    Rift.Words(list, line, 40, Rift.Dim).rectTransform.Strip(true, -y, h, Rift.Side);
                    y += h;
                }
                y += 34;
            }
            list.sizeDelta = new Vector2(0, y + 20);
        }
    }

    /// <summary>Every piece from a chain of repeat fights as a grid; tap one for its numbers.</summary>
    public static class ItemList
    {
        public static void Open(IList<GearItem> items, string title)
        {
            if (items == null || items.Count == 0) return;
            Image sheet = null;
            void Close() => Rift.Close(sheet);
            sheet = Rift.Sheet("item-list", Close);
            Rift.Header(sheet.transform, title, $"{items.Count} pieces. Tap one to look at it", Close);
            var view = Scroll.Make(sheet.rectTransform, "grid", 0, 20, 0, 200);
            LazyGrid.On(view, items.Count, 4, 16, 32, _ => 270, (cell, i) =>
            {
                var tile = Rift.GearTile(cell, items[i], 160);
                tile.rectTransform.Fill();
                tile.Tappable(() => ItemDetail.Open(items, i));
            });
        }
    }
}
