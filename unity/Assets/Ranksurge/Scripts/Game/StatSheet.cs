using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Full-number comparisons for gear: a table of every stat now and with a change (an item, auto-equip),
    /// the difference in green or red, and the change in power. Opens over the current screen.
    /// </summary>
    public static class StatSheet
    {
        /// <summary>What the hunter's stats would be with this item worn, against now and against the slot empty.</summary>
        public static void ItemCompare(PlayerSave s, string key, GearItem it, Action equip)
        {
            bool mine = it.equippedBy == key;
            var now = Progression.TotalStats(s, key);
            var with = mine ? StatDetail.WithoutSlot(s, key, it.slot) : StatDetail.WithItem(s, key, it);
            string colB = mine ? "Taken off" : "With it";
            string intro = GearPicker.Describe(it);
            if (it.Equipped && !mine) intro += $"\n<size=24><color=#F2C86B>Worn by {GameData.UnitName(it.equippedBy)}: equipping moves it.</color></size>";
            Show($"{GameData.UnitName(key)}: {(mine ? "without" : "with")} this item", intro, "Now", colB, now, with,
                mine ? "Take off" : "Equip", equip, key);
        }

        /// <summary>Before and after for the auto-equip button, applied only on confirm.</summary>
        public static void AutoEquipPreview(PlayerSave s, string key, Action<List<GearItem>> apply)
        {
            var now = Progression.TotalStats(s, key);
            var pick = Gear.BestGear(Progression.AutoEquipPool(s, key));
            var best = StatDetail.WithGear(s, key, pick);
            string items = pick.Count == 0 ? "No gear to put on yet." : string.Join("\n", pick.Select(g => $"<color={Gear.RarityColors[g.rarity]}>{g.name}{(g.enhance > 0 ? " +" + g.enhance : "")}</color> <color=#B9B2A6>({g.slot})</color>"));
            Show($"Auto-equip {GameData.UnitName(key)}", items, "Now", "Best gear", now, best, "Equip all", () => apply(pick), key);
        }

        static void Show(string title, string intro, string colA, string colB, StatBlock a, StatBlock b, string okLabel, Action ok, string key = null)
        {
            var root = App.I.UiRoot;
            var shade = Ui.Image(root, Art.Pixel, Palette.NavyDeep.WithA(0.75f), "stat-sheet");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }

            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 980, 1240);
            var frame = Ui.Image(panel.transform, Art.GlassEdge, Palette.Gold.WithA(0.6f), "frame");
            frame.rectTransform.Fill(-4, -4, -4, -4);
            frame.raycastTarget = false;

            var t = Ui.Text(panel.transform, title, 44, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.Strip(true, -24, 70, 30);
            // No portrait on this sheet; the hunter's type badge sits beside the title instead.
            var tb = key != null ? Icons.TypeBadgeFor(panel.transform, key) : null;
            if (tb) tb.rectTransform.At(1, 1, -30, -24, 64, 64);
            var info = Ui.Text(panel.transform, intro, 30, Palette.TextMain, TextAnchor.UpperCenter, true);
            info.rectTransform.Strip(true, -104, 260, 40);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Table: stat | now | with | change.
            float y = -390;
            Header(panel.transform, y, "Stat", colA, colB, "Change");
            y -= 64;
            var av = StatDetail.Values(a); var bv = StatDetail.Values(b);
            for (int i = 0; i < 5; i++)
            {
                var row = Ui.Panel(panel.transform, new Color(1, 1, 1, i % 2 == 0 ? 0.06f : 0.02f), "row" + i);
                row.rectTransform.Strip(true, y, 80, 30);
                double d = bv[i] - av[i];
                bool same = i == 4 ? Math.Abs(d) < 0.0005 : Math.Abs(Math.Round(d)) < 0.5;
                string change = same ? "<color=#B9B2A6>no change</color>" : $"<color={(d > 0 ? "#4ADE80" : "#F87171")}>{StatDetail.FormatDelta(i, d)}</color>";
                Cells(row.transform, StatDetail.Names[i], StatDetail.Format(i, av[i]), StatDetail.Format(i, bv[i]), change, 32);
                y -= 86;
            }
            int pa = StatDetail.Power(a), pb = StatDetail.Power(b);
            var power = Ui.Text(panel.transform, $"Power  {pa:N0} → {pb:N0}  <color={(pb >= pa ? "#4ADE80" : "#F87171")}>({pb - pa:+#,0;-#,0;0})</color>", 36, Palette.Gold, TextAnchor.MiddleCenter, true);
            power.rectTransform.Strip(true, y - 20, 60, 30);
            var note = Ui.Text(panel.transform, "Extra stats in percent scale off the hunter's own stats, so they're included above.", 24, Palette.TextDim, TextAnchor.MiddleCenter);
            note.rectTransform.Strip(true, y - 86, 40, 40);

            var okBtn = Ui.Button(panel.transform, okLabel, () => { Close(); ok?.Invoke(); }, Ui.Style.Primary, 38);
            okBtn.GetComponent<RectTransform>().AtC(0.5f, 0, 200, 80, 360, 104);
            var cancel = Ui.Button(panel.transform, "Close", Close, Ui.Style.Secondary, 38);
            cancel.GetComponent<RectTransform>().AtC(0.5f, 0, -200, 80, 360, 104);
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.06f, 0.2f));
        }

        static void Header(Transform parent, float y, string a, string b, string c, string d)
        {
            var row = Ui.Rect(parent, "head");
            row.Strip(true, y, 56, 30);
            Cells(row, a, b, c, d, 26, Palette.TextDim);
        }

        static void Cells(Transform row, string a, string b, string c, string d, int size, Color? color = null)
        {
            float[] x = { 0f, 0.34f, 0.56f, 0.78f, 1f };
            string[] v = { a, b, c, d };
            for (int i = 0; i < 4; i++)
            {
                var txt = Ui.Text(row, v[i], size, color ?? (i == 0 ? Palette.TextDim : Palette.TextMain), i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true);
                var rt = txt.rectTransform;
                rt.anchorMin = new Vector2(x[i], 0); rt.anchorMax = new Vector2(x[i + 1], 1);
                rt.offsetMin = new Vector2(i == 0 ? 24 : 4, 0); rt.offsetMax = new Vector2(-4, 0);
                txt.raycastTarget = false;
            }
        }
    }
}
