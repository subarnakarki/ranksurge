using System;
using System.Collections;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Shared screen pieces: backgrounds, the currency bar, bottom navigation, toasts and dialogs.</summary>
    public static class Chrome
    {
        // ---------- colours and icons per unit ----------

        public static Color UnitColor(string defId, bool isHunter)
        {
            if (isHunter && GameData.Hunters.TryGetValue(defId, out var h)) return Palette.Hex(h.glow);
            if (!isHunter && GameData.Monsters.TryGetValue(defId, out var m)) return Palette.Hex(m.glow);
            return Palette.SurgeGold;
        }

        /// <summary>Colour for a roster key ("kai", a hunter id or "echo:id").</summary>
        public static Color KeyColor(string key) => key.StartsWith("echo:") ? UnitColor(key.Substring(5), false) : UnitColor(key, true);

        public static Sprite KeyRound(string key) => key.StartsWith("echo:")
            ? Art.MonsterRound(key.Substring(5), true)
            : Art.HeroRound(key);

        public static Sprite KeyBody(string key) => key.StartsWith("echo:")
            ? Art.MonsterBody(key.Substring(5), true)
            : Art.HeroBody(key);

        public static string KeyRank(string key, PlayerSave s)
        {
            if (key == "kai") return GameData.KaiRank(s.cleared);
            if (key.StartsWith("echo:")) { var e = s.EchoOf(key.Substring(5)); return e != null ? e.rank : "E"; }
            return GameData.Hunters.TryGetValue(key, out var h) ? h.RankLabel : "D";
        }

        /// <summary>Effect texture that stands for a skill on its button.</summary>
        public static Texture2D SkillIcon(string fx, SkillKind kind)
        {
            switch (fx)
            {
                case "chain": case "surge-hook": case "tether-storm": return Art.ChainTex;
                case "volt": case "volt-arrow": case "thunder-rain": case "arc-storm": return Art.BoltTex;
                case "heal": case "sanctuary": return Art.PlusTex;
                case "shield": case "titan-wall": case "ice": case "ice-lance": case "blizzard": return Art.HexTex;
                case "fire": case "fireball": case "meteor": case "hell": return Art.GlowTex;
                case "petals": return Art.PetalTex;
                case "arrow": return Art.SparkTex;
                case "punch": case "meteor-fist": case "slam": return Art.RingTex;
                case "verdict": return Art.BeamTex;
            }
            return kind == SkillKind.Heal ? Art.PlusTex : kind == SkillKind.Shield ? Art.HexTex : Art.SlashTex;
        }

        // ---------- backgrounds ----------

        static readonly string[] DistrictTint = { "#FFFFFF", "#7DD3FC", "#A3E635", "#CBD5E1", "#F87171", "#E879F9", "#FDE68A" };

        public static Color DistrictColor(int d) => Palette.Hex(DistrictTint[Mathf.Clamp(d, 0, DistrictTint.Length - 1)]);

        /// <summary>World-space backdrop that covers the camera, tinted toward the district's colour past the first.</summary>
        public static SpriteRenderer WorldBackdrop(Transform parent, string art, int district, float dim = 0.15f)
        {
            var go = new GameObject("backdrop");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Painted(art);
            sr.sortingOrder = Fx.OrderBack - 10;
            var tint = district == 0 || Painting(art) ? Color.white : Color.Lerp(Color.white, DistrictColor(district), 0.45f) * 0.8f;
            tint.a = 1;
            sr.color = Color.Lerp(tint, Color.black, dim);
            if (sr.sprite != null)
            {
                var size = sr.sprite.bounds.size;
                float h = App.I.HalfHeight * 2f, w = App.I.VisibleWidth;
                float s = Mathf.Max(w / size.x, h / size.y) * 1.02f;
                go.transform.localScale = new Vector3(s, s, 1);
            }
            // A soft dark band at the bottom keeps the controls readable.
            var shade = new GameObject("shade").AddComponent<SpriteRenderer>();
            shade.transform.SetParent(parent, false);
            shade.sprite = Art.GradientV;
            shade.color = new Color(0, 0, 0, 0.85f);
            shade.sortingOrder = Fx.OrderBack - 5;
            shade.flipY = true;
            var b = shade.sprite.bounds.size;
            shade.transform.localScale = new Vector3(App.I.VisibleWidth / b.x * 1.05f, 7f / b.y, 1);
            shade.transform.position = new Vector3(0, -App.I.HalfHeight + 3.5f, 0);
            return sr;
        }

        /// <summary>A full-screen UI image (painted art) behind everything else.</summary>
        /// <summary>The district paintings (stage backdrops and maps) already carry their district's colour, so they skip the tint.</summary>
        static bool Painting(string art) => art != null && (art.StartsWith("Backdrops/") || art.StartsWith("Maps/"));

        public static Image UiBackdrop(RectTransform parent, string art, float dim = 0.25f, int district = 0)
        {
            var img = Ui.Image(parent, Art.Painted(art), Color.white, "backdrop");
            img.preserveAspect = false;
            img.rectTransform.Fill();
            var aspect = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 0.5625f;
            img.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            img.GetComponent<AspectRatioFitter>().aspectRatio = aspect;
            var tint = district == 0 || Painting(art) ? Color.white : Color.Lerp(Color.white, DistrictColor(district), 0.45f);
            img.color = Color.Lerp(tint, Color.black, dim);
            img.transform.SetAsFirstSibling();
            return img;
        }

        // ---------- top bar and navigation ----------

        /// <summary>The top of a screen: Back, a headline, and crystals and gold when <paramref name="s"/> is given. It is 170 high.</summary>
        public static void TopBar(RectTransform root, PlayerSave s, string title, Action back = null)
        {
            Rift.Fade(root, 230);
            if (back != null) Rift.BackButton(root, back);
            float left = back != null ? 200 : Rift.Side, right = s != null ? 480 : 40;
            var t = Rift.Head(root, title, 104, Rift.Text, TextAnchor.MiddleLeft).Shadowed(4, 0.7f).Fits(56);
            t.rectTransform.Strip(true, -22, 132);
            t.rectTransform.offsetMin = new Vector2(left, t.rectTransform.offsetMin.y); t.rectTransform.offsetMax = new Vector2(-right, t.rectTransform.offsetMax.y);
            if (s != null) Rift.Purse(root, s, energy: false);
        }

        public static string Short(int v) => v >= 1000000000 ? (v / 1000000000f).ToString("0.#") + "B" : v >= 1000000 ? (v / 1000000f).ToString("0.#") + "M" : v >= 10000 ? (v / 1000f).ToString("0.#") + "K" : v.ToString("N0");

        public enum Tab { Home, Map, Heroes, Recruit, Missions }

        static readonly (Tab tab, string label, Func<GameScreen> open)[] Tabs =
        {
            (Tab.Home, "Home", () => new HomeScreen()), (Tab.Heroes, "Hunters", () => new RosterScreen()), (Tab.Map, "Map", () => new WorldMapScreen()),
            (Tab.Recruit, "Recruit", () => new RecruitScreen()), (Tab.Missions, "Today", () => new TodayScreen()),
        };

        /// <summary>The five places, on ink. A line over the open one; a count or a dot where something waits.</summary>
        public static void BottomNav(RectTransform root, Tab current)
        {
            var nav = Ui.Rect(root, "nav").Strip(false, 0, 170);
            var bg = Ui.Image(nav, Art.Pixel, Rift.Ink, "bg");
            bg.rectTransform.Fill(-3000, -3000, -3000, 0); // past the home bar, and the sides of a tablet
            bg.raycastTarget = true;
            var s = App.I.Save;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var (tab, label, open) = Tabs[i];
                bool on = tab == current;
                var cell = Ui.Image(nav, Art.Pixel, new Color(0, 0, 0, 0), "tab" + i);
                cell.rectTransform.anchorMin = new Vector2(i / (float)Tabs.Length, 0); cell.rectTransform.anchorMax = new Vector2((i + 1) / (float)Tabs.Length, 1);
                cell.rectTransform.offsetMin = cell.rectTransform.offsetMax = Vector2.zero;
                var ink = on ? Rift.Text : Rift.Dim;
                if (on) Ui.Image(cell.transform, Art.Pixel, Rift.Text, "on").rectTransform.Strip(true, 0, 8, 14);
                var icon = Ui.Image(cell.transform, Icons.Nav(tab), ink, "icon");
                icon.preserveAspect = true;
                icon.rectTransform.AtC(0.5f, 0.5f, 0, 24, 68, 68);
                Rift.Words(cell.transform, label, 36, ink, TextAnchor.MiddleCenter, true).Fits().rectTransform.AtC(0.5f, 0.5f, 0, -42, 210, 50);
                if (!on && s != null)
                {
                    int fresh = tab == Tab.Heroes ? s.unseen?.Count ?? 0 : 0, claim = tab == Tab.Missions ? Today.Ready(s, LoginCalendar.Today, Energy.Now()) : 0;
                    if (fresh + claim > 0)
                    {
                        // Hunters nobody has looked at yet, or rewards to take.
                        var dot = Ui.Image(cell.transform, Art.Circle, Rift.Ask, tab == Tab.Heroes ? "new-dot" : "claim-dot");
                        dot.rectTransform.AtC(0.5f, 0.5f, 44, 52, 48, 48);
                        Rift.Words(dot.transform, (fresh + claim).ToString(), 30, Rift.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill();
                    }
                    else if (tab == Tab.Heroes && Nudges.Barracks(s) > 0) // stat points, training or cores
                        Ui.Image(cell.transform, Art.Circle, Rift.Ask, "todo-dot").rectTransform.AtC(0.5f, 0.5f, 44, 52, 24, 24);
                }
                // The Map tab also leads from a district's route map back up to the world map.
                if (!on || tab == Tab.Map) cell.Tappable(() => App.I.Show(open()));
            }
        }

        // ---------- toasts and dialogs ----------

        public static void Toast(string message, Color? color = null) => Toasts.Show(message, color ?? Palette.TextMain);

        /// <summary>
        /// Modal dialog with up to two buttons, as tall as its text. Returns the panel so callers can add content.
        /// Back closes it without choosing either button. Use <see cref="Ui.Style.Danger"/> when OK destroys something.
        /// </summary>
        public static RectTransform Dialog(string title, string body, string okLabel, Action ok, string cancelLabel = "Cancel", Action cancel = null,
            Ui.Style style = Ui.Style.Primary, Action closed = null)
        {
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Palette.NavyDeep.WithA(0.72f), "dialog", above: 70);
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            OverlayBack.Set(shade.gameObject, () => { Close(); closed?.Invoke(); });
            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 940, 620);
            var t = Rift.Head(panel.transform, title, 76, Rift.Text, TextAnchor.MiddleLeft, "title").Fits(48);
            t.rectTransform.Strip(true, -34, 96, 48);
            var b = Rift.Words(panel.transform, body, 40, Rift.Text, TextAnchor.UpperLeft);
            b.rectTransform.Fill(48, 210, 48, 142);
            // Sized from the words, so a long question never runs under its own buttons.
            float room = Mathf.Max(620, root.rect.height - 80);
            while (b.fontSize > 30 && b.preferredHeight + 372 > room) b.fontSize -= 2;
            panel.rectTransform.sizeDelta = new Vector2(940, Mathf.Clamp(b.preferredHeight + 372, 480, room));
            var okBtn = Ui.Button(panel.transform, okLabel, () => { Close(); ok?.Invoke(); }, style, 44);
            if (cancelLabel != null)
            {
                okBtn.GetComponent<RectTransform>().AtC(0.5f, 0, 216, 110, 412, 132);
                var c = Ui.Button(panel.transform, cancelLabel, () => { Close(); cancel?.Invoke(); }, Ui.Style.Secondary, 44);
                c.GetComponent<RectTransform>().AtC(0.5f, 0, -216, 110, 412, 132);
            }
            else okBtn.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 110, 844, 132);
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.08f, 0.25f));
            return panel.rectTransform;
        }

        /// <summary>Back on the first screens: asks before closing the game.</summary>
        public static void LeaveGame() => Dialog("Leave the game?", "Your progress is saved.", "Leave", () => { App.I.Persist(); Application.Quit(); }, "Stay");

        /// <summary>Runs a progression action and shows its rule message instead of throwing.</summary>
        public static bool Try(Action action)
        {
            try { action(); App.I.Persist(); return true; }
            catch (RulesException e) { Toast(e.Message, Palette.Hex("#FCA5A5")); Sfx.Play(Sfx.Stun, 0.4f, 1.4f); return false; }
        }
    }
}
