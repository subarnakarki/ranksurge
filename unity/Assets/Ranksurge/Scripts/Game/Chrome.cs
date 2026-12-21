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
            if (key == "kai") return GameData.KaiPortraitRank(s.kai.level, s.cleared);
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
                float h = App.I.HalfHeight * 2f, w = App.WorldWidth;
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
            shade.transform.localScale = new Vector3(App.WorldWidth / b.x * 1.05f, 7f / b.y, 1);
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

        /// <summary>The top bar: back button, title, crystals and gold, and (on the map and home screens) energy.</summary>
        public static RectTransform TopBar(RectTransform root, PlayerSave s, string title, Action back = null, bool energy = false)
        {
            var bar = Ui.Rect(root, "topbar").Strip(true, 0, 130);
            // Moonlit Glass: a navy wash that fades out downward, so the scene shows through under the bar.
            var bg = Ui.Image(bar, Art.GradientV, Palette.NavyDeep.WithA(0.85f), "bg");
            bg.rectTransform.Fill(0, -40, 0, 0);
            float x = 24;
            if (back != null)
            {
                // Round glass back button with the line "back" icon.
                var b = Ui.Button(bar, "", back, Ui.Style.Secondary);
                b.GetComponent<RectTransform>().At(0, 0.5f, 24, 0, 92, 92);
                var arrow = Ui.Image(b.transform, Icons.Get("line-back"), Palette.TextMain, "icon");
                arrow.preserveAspect = true;
                arrow.rectTransform.AtC(0.5f, 0.5f, -2, 0, 56, 56);
                x = 136;
            }
            var t = Ui.Title(bar, title, 46, Palette.TextMain, TextAnchor.MiddleLeft).Shadowed(2f, 0.6f);
            // With the energy pill there's less room, so a long title shrinks to fit rather than running under it.
            float titleW = energy ? 1080 - 516 - 230 - 12 - x : 520;
            t.rectTransform.At(0, 0.5f, x, 0, titleW, 100);
            if (energy) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 26; t.resizeTextMaxSize = 46; }
            var crystals = Currency(bar, "crystals", s.crystals, -24);
            Currency(bar, "gold", s.gold, -270);
            if (energy) EnergyPill(bar, s, -516, crystals);
            return bar;
        }

        /// <summary>Energy now and its cap, kept up to date; tapping it opens the energy sheet.</summary>
        static void EnergyPill(RectTransform bar, PlayerSave s, float x, Text crystals)
        {
            var pill = GlassPill(bar, "energy");
            pill.rectTransform.At(1, 0.5f, x, 0, 230, 70);
            var g = Ui.Image(pill.transform, Icons.Currency("energy"), Color.white, "icon");
            g.preserveAspect = true;
            g.rectTransform.At(0, 0.5f, 8, 0, 58, 58);
            var v = Ui.Text(pill.transform, "", 34, Palette.TextMain, TextAnchor.MiddleRight, true);
            v.rectTransform.At(1, 0.5f, -18, 0, 160, 60);
            v.gameObject.AddComponent<EnergyClock>().Bind(s, v, (sv, now) => $"{Energy.Amount(sv, now)}<size=24><color=#A7ADC4>/{Energy.Cap(sv, now)}</color></size>");
            v.text = $"{Energy.Amount(s, Energy.Now())}<size=24><color=#A7ADC4>/{Energy.Cap(s, Energy.Now())}</color></size>";
            pill.Tappable(() => EnergySheet.Open(s, () => { if (crystals) crystals.text = Short(s.crystals); }));
        }

        static Text Currency(RectTransform bar, string kind, int value, float x)
        {
            var pill = GlassPill(bar, "pill");
            pill.rectTransform.At(1, 0.5f, x, 0, 230, 70);
            var g = Ui.Image(pill.transform, Icons.Currency(kind), Color.white, "icon");
            g.preserveAspect = true;
            g.rectTransform.At(0, 0.5f, 8, 0, 58, 58);
            var v = Ui.Text(pill.transform, Short(value), 36, Palette.TextMain, TextAnchor.MiddleRight, true);
            v.rectTransform.At(1, 0.5f, -18, 0, 160, 60);
            return v;
        }

        /// <summary>A see-through navy pill with a thin white edge: the Moonlit Glass currency chip.</summary>
        static Image GlassPill(RectTransform parent, string name)
        {
            var pill = Ui.Image(parent, Art.Pill, Palette.Glass.WithA(0.7f), name);
            var edge = Ui.Image(pill.transform, Art.PillEdge, Palette.GlassEdge, "edge");
            edge.rectTransform.Fill();
            return pill;
        }

        public static string Short(int v) => v >= 1000000 ? (v / 1000000f).ToString("0.#") + "M" : v >= 10000 ? (v / 1000f).ToString("0.#") + "K" : v.ToString("N0");

        public enum Tab { Home, Map, Heroes, Recruit, Missions }

        public static void BottomNav(RectTransform root, Tab current)
        {
            var nav = Ui.Rect(root, "nav").Strip(false, 0, 170);
            // Glass bar with rounded top corners; the rounded bottom hangs off the screen.
            var bg = Ui.Image(nav, Art.Glass, Palette.Navy.WithA(0.86f), "bg");
            bg.rectTransform.Fill(0, -60, 0, 0);
            var edge = Ui.Image(bg.transform, Art.GlassEdge, Palette.GlassEdge, "edge");
            edge.rectTransform.Fill();
            string[] labels = { "Home", "Map", "Hunters", "Recruit", "Missions" };
            Func<GameScreen>[] make = { () => new HomeScreen(), () => new WorldMapScreen(), () => new RosterScreen(), () => new RecruitScreen(), () => new MissionsScreen() };
            int tabs = labels.Length;
            for (int i = 0; i < tabs; i++)
            {
                int k = i;
                bool on = (int)current == i;
                var cell = Ui.Image(nav, Art.Pixel, new Color(0, 0, 0, 0), "tab" + i);
                cell.rectTransform.anchorMin = new Vector2(i / (float)tabs, 0); cell.rectTransform.anchorMax = new Vector2((i + 1) / (float)tabs, 1);
                cell.rectTransform.offsetMin = cell.rectTransform.offsetMax = Vector2.zero;
                if (on)
                {
                    // A soft gold pill behind the active tab's icon.
                    var pill = Ui.Image(cell.transform, Art.Pill, Palette.Gold.WithA(0.2f), "active");
                    pill.rectTransform.AtC(0.5f, 0.5f, 0, 26, 132, 84);
                }
                var icon = Ui.Image(cell.transform, Icons.Nav((Tab)k), on ? Palette.Gold : Palette.TextMain.WithA(0.7f), "icon");
                icon.preserveAspect = true;
                icon.rectTransform.AtC(0.5f, 0.5f, 0, 26, 64, 64);
                var t = Ui.Text(cell.transform, labels[i], 28, on ? Palette.Gold : Palette.TextMain.WithA(0.7f), TextAnchor.MiddleCenter, on);
                t.rectTransform.AtC(0.5f, 0.5f, 0, -38, 216, 50);
                var unseen = App.I.Save?.unseen;
                if (k == 2 && !on && unseen != null && unseen.Count > 0)
                {
                    // A count on the Hunters tab while newly recruited hunters wait to be seen.
                    var dot = Ui.Image(cell.transform, Art.Circle, Palette.Hex("#BEF264"), "new-dot");
                    dot.rectTransform.AtC(0.5f, 0.5f, 40, 52, 44, 44);
                    var n = Ui.Text(dot.transform, unseen.Count.ToString(), 26, Palette.Ink, TextAnchor.MiddleCenter, true);
                    n.rectTransform.Fill();
                }
                else if (k == 2 && !on && App.I.Save != null && Nudges.Barracks(App.I.Save) > 0)
                {
                    // A plain red dot when something else waits in the Barracks: stat points, training or cores.
                    var dot = Ui.Image(cell.transform, Art.Circle, Palette.Hex("#F87171"), "todo-dot");
                    dot.rectTransform.AtC(0.5f, 0.5f, 40, 52, 26, 26);
                }
                int claim = k == 4 && !on && App.I.Save != null ? Missions.Claimable(App.I.Save, LoginCalendar.Today) : 0;
                if (claim > 0)
                {
                    // Rewards waiting on the Missions tab.
                    var dot = Ui.Image(cell.transform, Art.Circle, Palette.Hex("#F87171"), "claim-dot");
                    dot.rectTransform.AtC(0.5f, 0.5f, 40, 52, 44, 44);
                    dot.gameObject.AddComponent<Pulse>();
                    var n = Ui.Text(dot.transform, claim.ToString(), 26, Palette.Parchment, TextAnchor.MiddleCenter, true);
                    n.rectTransform.Fill();
                }
                // The Map tab also leads from a district's route map back up to the world map.
                if (!on || k == (int)Tab.Map) cell.Tappable(() => App.I.Show(make[k]()));
            }
        }

        // ---------- toasts and dialogs ----------

        public static void Toast(string message, Color? color = null)
        {
            var root = App.I.UiRoot;
            var panel = Ui.Panel(root, Palette.Navy.WithA(0.92f), "toast");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 300, 860, 120);
            var t = Ui.Text(panel.transform, message, 34, color ?? Palette.TextMain, TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill(20, 0, 20, 0);
            var g = panel.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            App.I.StartCoroutine(ToastRoutine(panel.rectTransform, g));
        }

        static IEnumerator ToastRoutine(RectTransform rt, CanvasGroup g)
        {
            g.alpha = 0;
            yield return Tween.All(Tween.Fade(g, 1, 0.15f), Tween.MoveLocal(rt, rt.localPosition + Vector3.up * 40, 0.25f, Ease.OutCubic, true));
            yield return Tween.WaitReal(1.6f);
            yield return Tween.Fade(g, 0, 0.3f);
            if (rt) UnityEngine.Object.Destroy(rt.gameObject);
        }

        /// <summary>Modal dialog with up to two buttons. Returns the panel so callers can add content.</summary>
        public static RectTransform Dialog(string title, string body, string okLabel, Action ok, string cancelLabel = "Cancel", Action cancel = null)
        {
            var root = App.I.UiRoot;
            var shade = Ui.Image(root, Art.Pixel, Palette.NavyDeep.WithA(0.72f), "dialog");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 900, 620);
            var t = Ui.Title(panel.transform, title, 52, Palette.Gold).Shadowed(2f, 0.6f);
            t.rectTransform.Strip(true, -30, 80);
            var b = Ui.Text(panel.transform, body, 36, Palette.TextMain, TextAnchor.UpperCenter);
            b.rectTransform.Fill(50, 160, 50, 130);
            void Close() { if (shade) UnityEngine.Object.Destroy(shade.gameObject); }
            var okBtn = Ui.Button(panel.transform, okLabel, () => { Close(); ok?.Invoke(); }, Ui.Style.Primary, 40);
            if (cancelLabel != null)
            {
                okBtn.GetComponent<RectTransform>().AtC(0.5f, 0, 200, 90, 360, 110);
                var c = Ui.Button(panel.transform, cancelLabel, () => { Close(); cancel?.Invoke(); }, Ui.Style.Secondary, 40);
                c.GetComponent<RectTransform>().AtC(0.5f, 0, -200, 90, 360, 110);
            }
            else okBtn.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 90, 420, 110);
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.08f, 0.25f));
            return panel.rectTransform;
        }

        /// <summary>Runs a progression action and shows its rule message instead of throwing.</summary>
        public static bool Try(Action action)
        {
            try { action(); App.I.Persist(); return true; }
            catch (RulesException e) { Toast(e.Message, Palette.Hex("#FCA5A5")); Sfx.Play(Sfx.Stun, 0.4f, 1.4f); return false; }
        }
    }
}
