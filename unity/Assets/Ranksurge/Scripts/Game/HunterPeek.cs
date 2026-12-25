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
        const float W = 1040, H = 1900, ArtH = 980, Buttons = 180;

        /// <param name="tag">Optional line for the top right corner, such as NEW or +8 shards.</param>
        /// <param name="openPage">Called before going to the hunter's own page, so the caller can tidy up.</param>
        /// <param name="allowPage">False hides the Hunter page button (the first-run guide's reveal, which must not be left).</param>
        public static void Show(PlayerSave save, string key, string tag = null, Action openPage = null, bool allowPage = true)
        {
            var app = App.I;
            var shade = Ui.Image(app.UiFullRoot, Art.Pixel, Rift.Ink.WithA(0.88f), "hunter-peek");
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

            var sheet = Rift.Panel(safe, Rift.Ink, "sheet");
            sheet.rectTransform.AtC(0.5f, 0.5f, 0, 0, W, H);
            sheet.rectTransform.localScale = Vector3.one * fit;
            // Taps on the sheet itself do nothing, so reading it never closes it by accident.
            OnTap(sheet, null);
            var frame = Ui.Image(sheet.transform, Art.CutEdge, rc, "frame");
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
            var fade = Ui.Image(artBox, Art.GradientV, Rift.Ink, "fade");
            // The gradient is solid at its top, so it is flipped to darken the bottom of the painting under the name.
            var frt = fade.rectTransform;
            frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(1, 0);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(0, 420); frt.anchoredPosition = new Vector2(0, 210);
            frt.localScale = new Vector3(1, -1, 1);

            var badge = Ui.Image(sheet.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 30, -30, 140, 140);
            var tb = Icons.TypeBadgeFor(sheet.transform, key);
            if (tb) tb.rectTransform.AtC(1, 1, -84, -916, 104, 104);
            Rift.Head(badge.transform, rank, 92, Rift.Ink, TextAnchor.MiddleCenter).rectTransform.Fill();
            if (!string.IsNullOrEmpty(tag))
            {
                var tagBg = Rift.Panel(sheet.transform, Rift.Ask, "tag", 0.6f);
                tagBg.rectTransform.At(1, 1, -30, -40, 300, 76);
                Rift.Words(tagBg.transform, tag, 40, Rift.Ink, TextAnchor.MiddleCenter, true).Fits().rectTransform.Fill(8, 4, 8, 4);
            }

            Rift.Head(sheet.transform, GameData.UnitName(key), 116, Rift.Text, TextAnchor.MiddleLeft).Shadowed(5, 0.8f).Fits(60).rectTransform.At(0, 1, 44, -(ArtH - 290), W - 88, 132);
            Rift.Words(sheet.transform, InfoLine(save, key), 38, Rift.Text).Shadowed().rectTransform.At(0, 1, 48, -(ArtH - 158), W - 96 - (tb ? 120 : 0), 160);

            // ---------- stats, skills and story, scrolled under the painting ----------
            var scroll = Scroll.Make(sheet.rectTransform, "details", 30, Buttons, 30, ArtH + 10);
            var c = scroll.content;
            float y = 0;
            float wide = W - 60;
            var stats = Rift.Panel(c, Rift.Box, "stats").rectTransform.Strip(true, -y, 158);
            Rift.Stats(stats, StatDetail.Breakdown(save, key).total, null, 18, 24, wide - 48, 64);
            y += 174;
            foreach (var s in SkillsOf(save, key))
            {
                var row = Rift.Panel(c, Rift.Box, "skill");
                var disc = Ui.Image(row.transform, Art.Circle, Rift.Lift, "iconbg");
                disc.rectTransform.At(0, 1, 20, -20, 112, 112);
                var ic = Ui.Image(disc.transform, Icons.Skill(s.name) ?? Art.S(Chrome.SkillIcon(s.fx, s.kind)), Color.white, "icon");
                ic.rectTransform.Fill(16, 16, 16, 16);
                ic.preserveAspect = true;
                string kind = s.id == SkillSlot.Ultimate ? "Ultimate" : s.id == SkillSlot.Skill ? $"Skill, every {s.cooldown} turns"
                    : s.id == SkillSlot.Relic ? $"Relic, every {s.cooldown} turns" : s.id >= SkillSlot.Inherit1 ? $"Inherited, every {s.cooldown} turns" : "Basic attack";
                Rift.Words(row.transform, s.name, 44, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, 154, -16, wide - 180, 58);
                Rift.Words(row.transform, $"{kind}, level {s.level}", 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 154, -72, wide - 180, 48);
                var d = Rift.Words(row.transform, s.description, 38, Rift.Text);
                d.rectTransform.At(0, 1, 154, -124, wide - 180, 100);
                float h = Mathf.Max(156, 124 + d.preferredHeight + 22);
                row.rectTransform.Strip(true, -y, h);
                y += h + 14;
            }
            string lore = Lore(key);
            if (!string.IsNullOrEmpty(lore))
            {
                Rift.Head(c, "Story", 60, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y - 4, 76);
                var l = Rift.Words(c, lore, 38, Rift.Text);
                l.rectTransform.Strip(true, -y - 84, 100);
                y += 84 + l.preferredHeight + 20;
            }
            c.sizeDelta = new Vector2(0, y + 20);

            // ---------- the way out ----------
            var closeB = Ui.Button(sheet.transform, "Close", close, Ui.Style.Secondary, 44);
            closeB.GetComponent<RectTransform>().At(allowPage ? 0 : 0.5f, 0, allowPage ? 30 : 0, 30, 476, 124);
            if (allowPage)
            {
            var page = Ui.Button(sheet.transform, "Hunter page", () =>
            {
                openPage?.Invoke();
                App.I.Show(new HunterScreen(key));
            }, Ui.Style.Primary, 44);
            page.GetComponent<RectTransform>().At(1, 0, -30, 30, 476, 124);
            }

            Sfx.Play(Sfx.Whoosh, 0.5f, 1.3f);
            app.StartCoroutine(Tween.Punch(sheet.transform, 0.05f, 0.2f));
        }

        static string InfoLine(PlayerSave save, string key)
        {
            var a = GameData.TypeOf(key);
            string type = $"<color={Affinities.Hex(a)}>{Affinities.Describe(a)}</color>";
            string level = $"Level {Progression.LevelOf(save, key)}, {Progression.StarsOf(save, key)} stars, power {Progression.Power(save, key):N0}";
            return (GameData.Hunters.TryGetValue(key, out var h) ? $"{h.title}. {h.weapon}, {h.role.ToLowerInvariant()}\n" : "") + $"{type}\n{level}";
        }

        static string Lore(string key) => GameData.Hunters.TryGetValue(key, out var h) ? h.lore : null;

        /// <summary>A tap target with no press animation, for full-screen shades and panels.</summary>
        public static void OnTap(Graphic g, Action onTap)
        {
            g.raycastTarget = true;
            var b = Ui.GetOrAdd<Button>(g.gameObject);
            b.transition = Selectable.Transition.None;
            if (onTap != null) b.onClick.AddListener(() => onTap());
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
