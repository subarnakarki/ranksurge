using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// A hunter's full card, opened by tapping them on the summon results: the whole painting, rank, title,
    /// weapon and role, type, level, stars and power, the five stats, every skill and the hunter's story.
    /// It sits on its own canvas above the summon reveal, so the results stay underneath and come back on Close.
    /// </summary>
    public static class HunterPeek
    {
        // The sheet is laid out at a fixed 1040 x 1900 and scaled down to fit short or notched screens.
        const float W = 1040, H = 1900, ArtH = 980, Buttons = 170;

        /// <param name="tag">Optional line for the top right corner, such as NEW or +8 shards.</param>
        /// <param name="openPage">Called before going to the hunter's own page, so the caller can tidy up.</param>
        /// <param name="allowPage">False hides the Hunter page button (the first-run guide's reveal, which must not be left).</param>
        public static void Show(PlayerSave save, string key, string tag = null, Action openPage = null, bool allowPage = true)
        {
            var app = App.I;
            var shade = Ui.Image(app.UiFullRoot, Art.Pixel, Palette.NavyDeep.WithA(0.86f), "hunter-peek");
            shade.rectTransform.Fill();
            var canvas = shade.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 60;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            Action close = () => { if (shade) UnityEngine.Object.Destroy(shade.gameObject); };
            OnTap(shade, close);
            OverlayBack.Set(shade.gameObject, close);

            var safe = Ui.Rect(shade.rectTransform, "safe");
            safe.anchorMin = app.UiRoot.anchorMin; safe.anchorMax = app.UiRoot.anchorMax;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var room = app.UiRoot.rect;
            float fit = Mathf.Max(0.5f, Mathf.Min(1f, (room.width - 20) / W, (room.height - 20) / H));

            var color = Chrome.KeyColor(key);
            string rank = Chrome.KeyRank(key, save);
            var rc = Palette.Rank(rank);

            var sheet = Ui.Panel(safe, new Color(0.06f, 0.055f, 0.07f, 0.98f), "sheet");
            sheet.rectTransform.AtC(0.5f, 0.5f, 0, 0, W, H);
            sheet.rectTransform.localScale = Vector3.one * fit;
            // Taps on the sheet itself do nothing, so reading it never closes it by accident.
            OnTap(sheet, null);
            var frame = Ui.Image(sheet.transform, Art.GlassEdge, rc, "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);

            // ---------- the painting ----------
            var artBox = Ui.Rect(sheet.rectTransform, "art");
            artBox.At(0.5f, 1, 0, -6, W - 12, ArtH);
            artBox.gameObject.AddComponent<RectMask2D>();
            var glow = Ui.Image(artBox, Art.Glow, color.WithA(0.55f), "glow");
            glow.rectTransform.AtC(0.5f, 0.5f, 0, 40, 1100, 1100);
            glow.gameObject.AddComponent<Pulse>();
            var pic = Ui.Image(artBox, Chrome.KeyBody(key), Color.white, "pic");
            pic.preserveAspect = true;
            pic.rectTransform.At(0.5f, 1, 0, 0, ArtH * 0.8f, ArtH);
            var fade = Ui.Image(artBox, Art.GradientV, new Color(0.06f, 0.055f, 0.07f, 1f), "fade");
            // The gradient is solid at its top, so it is flipped to darken the bottom of the painting under the name.
            var frt = fade.rectTransform;
            frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(1, 0);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(0, 420); frt.anchoredPosition = new Vector2(0, 210);
            frt.localScale = new Vector3(1, -1, 1);

            var badge = Ui.Image(sheet.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 30, -30, 140, 140);
            var tb = Icons.TypeBadgeFor(sheet.transform, key);
            if (tb) tb.rectTransform.AtC(1, 1, -52, -940, 92, 92);
            var rt = Ui.Text(badge.transform, rank, 70, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            rt.rectTransform.Fill();
            if (!string.IsNullOrEmpty(tag))
            {
                var tagBg = Ui.Panel(sheet.transform, Palette.NavyDeep.WithA(0.7f), "tag");
                tagBg.rectTransform.At(1, 1, -30, -40, 260, 76);
                var tagT = Ui.Text(tagBg.transform, tag, 36, Palette.TextMain, TextAnchor.MiddleCenter, true);
                tagT.rectTransform.Fill(8, 4, 8, 4);
                tagT.resizeTextForBestFit = true; tagT.resizeTextMinSize = 20; tagT.resizeTextMaxSize = 36;
            }

            var name = Ui.Text(sheet.transform, GameData.UnitName(key), 78, Palette.GoldLight, TextAnchor.MiddleLeft, true).Outlined(color.WithA(0.85f), 3).Shadowed(5, 0.8f);
            name.rectTransform.At(0, 1, 44, -(ArtH - 250), W - 88, 100);
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 40; name.resizeTextMaxSize = 78;
            var info = Ui.Text(sheet.transform, InfoLine(save, key), 30, Palette.TextMain, TextAnchor.UpperLeft, true).Shadowed();
            info.rectTransform.At(0, 1, 48, -(ArtH - 150), W - 96 - (tb ? 120 : 0), 150);

            // ---------- stats, skills and story, scrolled under the painting ----------
            var scroll = Scroll.Make(sheet.rectTransform, "details", 30, Buttons, 30, ArtH + 10);
            var c = scroll.content;
            float y = 0;
            y = Section(c, y, "Stats", Icons.System("hunter-info"));
            var parts = StatDetail.Breakdown(save, key);
            var vals = StatDetail.Values(parts.total);
            for (int i = 0; i < vals.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var cell = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "stat");
                cell.rectTransform.anchorMin = new Vector2(col / 2f, 1); cell.rectTransform.anchorMax = new Vector2((col + 1) / 2f, 1);
                cell.rectTransform.pivot = new Vector2(0.5f, 1);
                cell.rectTransform.offsetMin = new Vector2(col == 0 ? 0 : 8, -(y + row * 82 + 72));
                cell.rectTransform.offsetMax = new Vector2(col == 0 ? -8 : 0, -(y + row * 82));
                var n = Ui.Text(cell.transform, StatDetail.Names[i], 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
                n.rectTransform.Fill(20, 0, 20, 0);
                var v = Ui.Text(cell.transform, StatDetail.Format(i, vals[i]), 36, Palette.TextMain, TextAnchor.MiddleRight, true);
                v.rectTransform.Fill(20, 0, 20, 0);
            }
            y += ((vals.Length + 1) / 2) * 82 + 20;

            y = Section(c, y, "Abilities", Icons.System("abilities"));
            foreach (var s in SkillsOf(save, key))
            {
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "skill");
                row.rectTransform.Strip(true, -y, 210);
                var iconBg = Ui.Image(row.transform, Art.Circle, Color.Lerp(Palette.Glass, color, 0.4f), "iconbg");
                iconBg.rectTransform.At(0, 1, 16, -16, 110, 110);
                var ic = Ui.Image(iconBg.transform, Icons.Skill(s.name) ?? Art.S(Chrome.SkillIcon(s.fx, s.kind)), Color.white, "icon");
                ic.rectTransform.Fill(18, 18, 18, 18);
                ic.preserveAspect = true;
                string kind = s.id == SkillSlot.Ultimate ? "Ultimate" : s.id == SkillSlot.Skill ? $"Skill · cooldown {s.cooldown}"
                    : s.id == SkillSlot.Relic ? $"Relic · cooldown {s.cooldown}" : s.id >= SkillSlot.Inherit1 ? $"Inherited · cooldown {s.cooldown}" : "Basic";
                var title = Ui.Text(row.transform, $"{s.name}  <size=24><color=#A7ADC4>Lv {s.level} · {kind}</color></size>", 34, Palette.GoldLight, TextAnchor.UpperLeft, true);
                title.rectTransform.Fill(146, 150, 16, 14);
                var d = Ui.Text(row.transform, s.description, 27, Palette.TextMain, TextAnchor.UpperLeft);
                d.rectTransform.Fill(146, 12, 16, 64);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
                d.resizeTextForBestFit = true; d.resizeTextMinSize = 18; d.resizeTextMaxSize = 27;
                y += 222;
            }
            y += 8;

            string lore = Lore(key);
            if (!string.IsNullOrEmpty(lore))
            {
                y = Section(c, y, "Story", Icons.System("hunter-info"));
                var l = Ui.Text(c, lore, 29, Palette.TextMain, TextAnchor.UpperLeft);
                l.rectTransform.Strip(true, -y, 220);
                l.horizontalOverflow = HorizontalWrapMode.Wrap;
                l.resizeTextForBestFit = true; l.resizeTextMinSize = 20; l.resizeTextMaxSize = 29;
                y += 230;
            }
            c.sizeDelta = new Vector2(0, y);

            // ---------- the way out ----------
            var closeB = Ui.Button(sheet.transform, "Close", close, Ui.Style.Secondary, 36);
            closeB.GetComponent<RectTransform>().At(allowPage ? 0 : 0.5f, 0, allowPage ? 30 : 0, 30, 470, 110);
            if (allowPage)
            {
            var page = Ui.Button(sheet.transform, "Hunter page", () =>
            {
                openPage?.Invoke();
                App.I.Show(new HunterScreen(key));
            }, Ui.Style.Primary, 36);
            page.GetComponent<RectTransform>().At(1, 0, -30, 30, 470, 110);
            AddIcon(page.GetComponent<RectTransform>(), Icons.System("hunter-info"));
            }

            Sfx.Play(Sfx.Whoosh, 0.5f, 1.3f);
            app.StartCoroutine(Tween.Punch(sheet.transform, 0.05f, 0.2f));
        }

        static string InfoLine(PlayerSave save, string key)
        {
            var a = GameData.TypeOf(key);
            string type = $"<color={Affinities.Hex(a)}>● {Affinities.Describe(a)}</color>";
            string level = $"Lv {Progression.LevelOf(save, key)}   <color=#F2C86B>{Ui.Stars(Progression.StarsOf(save, key))}</color>   ⚡ {Progression.Power(save, key):N0}";
            if (GameData.Hunters.TryGetValue(key, out var h))
                return $"{h.title}  <size=26><color=#B9B2A6>{h.weapon} · {h.role}</color></size>\n<size=26>{type}</size>\n{level}";
            return $"<size=26>{type}</size>\n{level}";
        }

        static string Lore(string key) => GameData.Hunters.TryGetValue(key, out var h) ? h.lore : null;

        static float Section(RectTransform c, float y, string label, Sprite icon)
        {
            var t = Ui.Text(c, label, 30, Palette.Gold, TextAnchor.MiddleLeft, true);
            t.rectTransform.Strip(true, -y, 54, 0);
            t.rectTransform.offsetMin = new Vector2(icon != null ? 58 : 0, t.rectTransform.offsetMin.y);
            if (icon != null)
            {
                var ic = Ui.Image(c, icon, Color.white, "section-icon");
                ic.rectTransform.At(0, 1, 0, -y - 5, 44, 44);
                ic.preserveAspect = true;
            }
            return y + 64;
        }

        /// <summary>A tap target with no press animation, for full-screen shades and panels.</summary>
        public static void OnTap(Graphic g, Action onTap)
        {
            g.raycastTarget = true;
            var b = Ui.GetOrAdd<Button>(g.gameObject);
            b.transition = Selectable.Transition.None;
            if (onTap != null) b.onClick.AddListener(() => onTap());
        }

        static void AddIcon(RectTransform button, Sprite icon)
        {
            if (icon == null) return;
            var ic = Ui.Image(button, icon, Color.white, "icon");
            ic.rectTransform.At(0, 0.5f, 26, 0, 56, 56);
            ic.rectTransform.pivot = new Vector2(0, 0.5f);
            ic.preserveAspect = true;
        }

        /// <summary>The skills a hunter fights with right now, read from a throwaway battle so levels and upgrades show.</summary>
        public static List<SkillInfo> SkillsOf(PlayerSave save, string key)
        {
            var setup = new BattleSetup { seed = 1 };
            setup.allies.Add(Progression.UnitDefOf(save, key));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            var b = new Battle(setup);
            return b.Units.First(u => u.side == Side.Ally).skills;
        }
    }
}
