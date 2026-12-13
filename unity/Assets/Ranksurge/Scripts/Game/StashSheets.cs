using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// A sheet to break down spare gear in one go: everything in the stash that isn't worn, locked or special,
    /// up to the rarity picked, in every slot or just one. Legendary gear is never bulk salvaged.
    /// </summary>
    public static class BulkSalvageSheet
    {
        static readonly string[] Labels = { "Common", "Rare and below", "Epic and below" };

        /// <summary>Opens the sheet. <paramref name="done"/> runs after a salvage, to refresh the screen behind.</summary>
        public static void Open(PlayerSave s, Action done = null, GearSlot? slot = null)
        {
            var shade = Ui.Image(App.I.UiRoot, Art.Pixel, Palette.NavyDeep.WithA(0.75f), "bulk-salvage");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.anchorMin = new Vector2(0, 0.5f); panel.rectTransform.anchorMax = new Vector2(1, 0.5f);
            panel.rectTransform.offsetMin = new Vector2(30, -480); panel.rectTransform.offsetMax = new Vector2(-30, 480);
            var t = Ui.Text(panel.transform, "Bulk salvage", 40, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            t.rectTransform.Strip(true, -16, 70, 20);
            var sub = Ui.Text(panel.transform, "Breaks down stash gear into gold. Worn, locked, evolved, infused, Relic, Echo-forged and duo gear are kept.",
                24, Palette.TextDim, TextAnchor.MiddleCenter, true);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            sub.rectTransform.Strip(true, -86, 70, 30);
            void Close() => UnityEngine.Object.Destroy(shade.gameObject);
            var close = Ui.Button(panel.transform, "Close", Close, Ui.Style.Secondary, 34);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 70, 320, 96);

            // Slot row: All, or one slot. Relics are never bulk salvaged, so they have no chip.
            var slots = new GearSlot?[] { null }.Concat(Gear.Slots.Where(x => x != GearSlot.Relic).Select(x => (GearSlot?)x)).ToArray();
            const float chipW = 140, chipGap = 8;
            float rowW = slots.Length * chipW + (slots.Length - 1) * chipGap;
            for (int i = 0; i < slots.Length; i++)
            {
                var sl = slots[i];
                bool on = sl == slot;
                var chip = Ui.Button(panel.transform, sl == null ? "All" : Gear.SlotName(sl.Value), () => { Close(); Open(s, done, sl); },
                    on ? Ui.Style.Primary : Ui.Style.Secondary, 22);
                chip.GetComponent<RectTransform>().AtC(0.5f, 1, -rowW / 2 + chipW / 2 + i * (chipW + chipGap), -196, chipW, 60);
            }

            float y = 250;
            string where = slot == null ? "" : " " + Gear.SlotName(slot.Value).ToLowerInvariant();
            for (int r = 0; r < Labels.Length; r++)
            {
                int max = r;
                var list = Progression.BulkSalvageList(s, max, slot);
                int gold = list.Sum(Gear.SalvageValue);
                var row = Ui.Panel(panel.transform, Palette.PanelDark, "bulk-" + r);
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(-40, 150);
                var n = Ui.Text(row.transform, $"<color=#{ColorUtility.ToHtmlStringRGB(ItemArt.Rarity(max))}>{Labels[r]}</color>", 34, Palette.TextMain, TextAnchor.MiddleLeft, true);
                n.rectTransform.At(0, 1, 30, -12, 640, 56);
                var e = Ui.Text(row.transform, list.Count == 0 ? "Nothing to salvage" : $"{list.Count} pieces  ·  +{gold:N0} gold", 26, Palette.TextDim, TextAnchor.UpperLeft, true);
                e.rectTransform.At(0, 0, 30, 18, 640, 60);
                var go = Ui.Button(row.transform, "Salvage", () => Chrome.Dialog($"Salvage {list.Count} pieces?",
                    $"{Labels[max]}{where} gear in your stash breaks down into {gold:N0} gold. Lock anything you want to keep first.", "Salvage", () =>
                    {
                        var (count, got) = Progression.BulkSalvage(s, max, slot);
                        Close();
                        App.I.Persist();
                        Sfx.Play(Sfx.Coin, 0.7f);
                        Chrome.Toast($"Salvaged {count} pieces for {got:N0} gold", Palette.Gold);
                        done?.Invoke();
                    }), list.Count > 0 ? Ui.Style.Primary : Ui.Style.Ghost, 28);
                go.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 200, 90);
                go.SetEnabled(list.Count > 0);
                y += 166;
            }
        }
    }

    /// <summary>
    /// Auto-salvage settings: which rarities and slots of new drops turn straight into gold, and whether to keep
    /// drops that would be an upgrade. Opened from the stash and from Settings.
    /// </summary>
    public static class AutoSalvageSheet
    {
        static bool _legendaryArmed;

        public static void Open(PlayerSave s, Action done = null)
        {
            var a = s.autoSalvage ?? (s.autoSalvage = new AutoSalvage());
            var shade = Ui.Image(App.I.UiRoot, Art.Pixel, Palette.NavyDeep.WithA(0.75f), "auto-salvage");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.anchorMin = new Vector2(0, 0.5f); panel.rectTransform.anchorMax = new Vector2(1, 0.5f);
            panel.rectTransform.offsetMin = new Vector2(30, -560); panel.rectTransform.offsetMax = new Vector2(-30, 560);
            var t = Ui.Text(panel.transform, "Auto-salvage", 40, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            t.rectTransform.Strip(true, -16, 70, 20);
            var sub = Ui.Text(panel.transform, a.Any
                    ? "New drops that match a rarity and a slot below turn straight into gold. Gear you already have is never touched."
                    : "Off. Switch on a rarity to turn matching new drops straight into gold. Gear you already have is never touched.",
                24, Palette.TextDim, TextAnchor.MiddleCenter, true);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            sub.rectTransform.Strip(true, -86, 70, 30);

            void Close() => UnityEngine.Object.Destroy(shade.gameObject);
            void Reopen() { App.I.Persist(); Close(); Open(s, done); }
            var close = Ui.Button(panel.transform, "Done", () => { _legendaryArmed = false; Close(); done?.Invoke(); }, Ui.Style.Primary, 34);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 70, 320, 96);

            float y = 190;
            Label(panel, ref y, "Rarity");
            for (int r = 0; r < Gear.RarityNames.Length; r++)
            {
                int rarity = r;
                bool on = a.RarityOn(r);
                string label = $"<color=#{ColorUtility.ToHtmlStringRGB(ItemArt.Rarity(r))}>{Gear.RarityNames[r]}</color>  {(on ? "On" : "Off")}";
                var b = Ui.Button(panel.transform, label, () =>
                {
                    // Legendary takes a second tap to switch on, so it can't happen by accident.
                    if (rarity == 3 && !on && !_legendaryArmed)
                    {
                        _legendaryArmed = true;
                        Chrome.Toast("Tap Legendary again to auto-salvage Legendary drops", Palette.GoldDeep);
                        return;
                    }
                    _legendaryArmed = false;
                    a.SetRarity(rarity, !on);
                    Reopen();
                }, on ? Ui.Style.Primary : Ui.Style.Secondary, 26);
                b.GetComponent<RectTransform>().AtC(0.5f, 1, -369 + r * 246, -y - 40, 230, 80);
            }
            y += 110;

            Label(panel, ref y, "Slot (Relics are never auto-salvaged)");
            var slots = Gear.Slots.Where(x => x != GearSlot.Relic).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                var sl = slots[i];
                bool on = a.SlotOn(sl);
                var b = Ui.Button(panel.transform, $"{Gear.SlotName(sl)}  {(on ? "On" : "Off")}", () => { a.SetSlot(sl, !on); Reopen(); },
                    on ? Ui.Style.Primary : Ui.Style.Secondary, 26);
                b.GetComponent<RectTransform>().AtC(0.5f, 1, -330 + (i % 3) * 330, -y - 40 - (i / 3) * 96, 310, 80);
            }
            y += 2 * 96 + 20;

            Label(panel, ref y, "Safety");
            bool keep = !a.salvageUpgrades;
            var k = Ui.Button(panel.transform, keep ? "Keep upgrades  On" : "Keep upgrades  Off", () => { a.salvageUpgrades = keep; Reopen(); },
                keep ? Ui.Style.Primary : Ui.Style.Secondary, 26);
            k.GetComponent<RectTransform>().AtC(0.5f, 1, 0, -y - 40, 560, 80);
            y += 96;
            var kh = Ui.Text(panel.transform, "Keeps a drop that beats what someone on your team wears in that slot.", 24, Palette.TextDim, TextAnchor.MiddleCenter, true);
            kh.horizontalOverflow = HorizontalWrapMode.Wrap;
            kh.rectTransform.Strip(true, -y, 60, 40);
        }

        static void Label(Image panel, ref float y, string text)
        {
            var l = Ui.Text(panel.transform, text, 28, Palette.TextMain, TextAnchor.MiddleLeft, true);
            l.rectTransform.Strip(true, -y, 44, 40);
            y += 54;
        }
    }
}
