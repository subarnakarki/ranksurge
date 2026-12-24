using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The look of the redesigned screens (plans/2026-12-24-rift-ui-redesign.md): ink panels with one cut corner, a torn
    /// orange edge between the art and the panel, one torn orange button per screen, Big Shoulders headlines. Teal is good,
    /// pink is bad, yellow asks for something. Shapes are drawn in code (Art.Cut, Torn, TornEdge), so nothing needs new art.
    /// </summary>
    public static class Rift
    {
        public static readonly Color Ink = Palette.Hex("#0B0912"), Raised = Palette.Hex("#231F31"), Box = Palette.Hex("#201E27"),
            Text = Palette.Hex("#F5F0E8"), Dim = Palette.Hex("#B9B2C8"), Go = Palette.Hex("#FF7F45"), GoInk = Palette.Hex("#1C0903"),
            Ask = Palette.Hex("#FFCF6B"), Good = Palette.Hex("#7DE8DF"), Better = Palette.Hex("#7EE0B5"), Bad = Palette.Hex("#FF8792"),
            /// <summary>A button on a box.</summary>
            Lift = Palette.Hex("#3B3550"),
            /// <summary>A button that destroys something.</summary>
            Danger = Palette.Hex("#A3304A"),
            Shard = Palette.Hex("#C9A0FF"),
            /// <summary>Behind pictures of gear: light enough that a dark helm or boot still shows its shape.</summary>
            Disc = Palette.Hex("#3E3A52");

        /// <summary>The smallest text on these screens: about 11 dp.</summary>
        public const int Small = 34;
        public const float Side = 56, Wide = 1080 - 2 * Side;
        const float Past = 3000;

        // ---------- words ----------

        public static Text Words(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false, string name = "text") =>
            Ui.Text(parent, text, size, color, align, false, name).Weight(bold);

        static Text Weight(this Text t, bool bold) { if (bold) t.font = Ui.BoldFont; return t; }

        /// <summary>A Big Shoulders headline or number.</summary>
        public static Text Head(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, string name = "head")
        {
            var t = Ui.Text(parent, text, size, color, align, false, name);
            t.font = Ui.HeadFont;
            return t;
        }

        /// <summary>Lets a line shrink to its box, for names and numbers that can be long.</summary>
        public static Text Fits(this Text t, int least = Small)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Min(least, t.fontSize); t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>The name used in sentences: "Haru", "Goblin Warlord Echo".</summary>
        public static string First(string key) => key.StartsWith("echo:") ? GameData.UnitName(key) : GameData.UnitName(key).Split(' ')[0];
        /// <summary>"Haru's", "Ines'".</summary>
        public static string Whose(string key) { var n = First(key); return n.EndsWith("s") ? n + "'" : n + "'s"; }

        // ---------- boxes and buttons ----------

        public static Image Panel(Transform parent, Color color, string name = "panel", float corner = 1f)
        {
            var img = Ui.Image(parent, Art.Cut, color, name);
            img.pixelsPerUnitMultiplier = 1f / corner;
            return img;
        }

        public static Button Button(Transform parent, string label, Action onClick, int size = 40, Color? fill = null, Color? ink = null)
        {
            var bg = Panel(parent, fill ?? Box, "button:" + label);
            var b = bg.Tappable(onClick);
            var t = Words(bg.transform, label, size, ink ?? Text, TextAnchor.MiddleCenter, true, "label").Fits();
            t.rectTransform.Fill(16, 4, 16, 4);
            return b;
        }

        /// <summary>One choice of several: light with dark words when it is on.</summary>
        public static Button Choice(Transform parent, string label, bool on, Action onClick, int size = 38) =>
            Button(parent, label, onClick, size, on ? Text : (Color?)null, on ? Ink : (Color?)null);

        /// <summary>The screen's one main button.</summary>
        public static Button Main(Transform parent, string label, Action onClick, string sub = null, int size = 76)
        {
            var bg = Ui.Image(parent, Art.Torn, Go, "button:" + label);
            var b = bg.Tappable(onClick);
            var t = Head(bg.transform, label, size, GoInk, TextAnchor.MiddleCenter, "label").Fits(44);
            t.rectTransform.Fill(50, sub == null ? 0 : 52, 50, sub == null ? 0 : 10);
            if (sub != null) Words(bg.transform, sub, 38, GoInk, TextAnchor.MiddleCenter, true, "sub").Fits().rectTransform.Strip(false, 16, 50, 50);
            return b;
        }

        /// <summary>
        /// Turns an orange button off: grey, with what is missing in yellow. A faded orange one still looked like it would work.
        /// Tapping it says <paramref name="why"/>.
        /// </summary>
        public static Button Off(this Button b, string why)
        {
            b.SetEnabled(false, why);
            foreach (var t in b.GetComponentsInChildren<Text>()) if (t.gameObject.name == "sub") t.color = Ask;
            return b;
        }

        public static RectTransform Rt(this Component c) => (RectTransform)c.transform;

        /// <summary>A picture with a sentence beside it and a button on the right, for one setting or upgrade.</summary>
        public static Button Setting(Transform parent, float y, float h, string title, string about, string button, bool on, Action onClick, Color? lit = null)
        {
            var row = Ui.Rect(parent, "row:" + title).Strip(true, -y, h, Side);
            Words(row, title, 44, Text, TextAnchor.LowerLeft, true).Fits().rectTransform.At(0, 1, 0, -4, Wide - 310, 56);
            var a = Words(row, about, Small + 2, Dim);
            a.rectTransform.At(0, 1, 0, -62, Wide - 310, h - 66);
            a.Fits();
            var b = Button(row, button, onClick, 40, null, on ? lit ?? Good : Dim);
            b.Rt().At(1, 1, 0, -6, 280, 132);
            return b;
        }

        // ---------- money ----------

        /// <summary>
        /// An amount behind its painted icon ("crystals", "gold", "shards", "energy", "sigil", "shards"). As wide as its words: place it with
        /// <see cref="Put"/>.
        /// </summary>
        public static RectTransform Money(Transform parent, string kind, string amount, int size, Color color)
        {
            var row = Ui.Rect(parent, "money:" + kind);
            float ic = size * 1.35f;
            Coin(row, kind).rectTransform.At(0, 0.5f, 0, 0, ic, ic);
            var t = Words(row, amount, size, color, TextAnchor.MiddleLeft, true, "sub");
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Ceil(t.preferredWidth) + 12;
            t.rectTransform.At(0, 0.5f, ic + 8, 0, w, size * 1.5f);
            row.sizeDelta = new Vector2(ic + 8 + w, size * 1.5f);
            return row;
        }

        /// <summary>The picture of a kind of money. Shards have a line icon only, drawn in their violet.</summary>
        public static Image Coin(Transform parent, string kind)
        {
            var pic = Ui.Image(parent, kind == "shards" ? Icons.Get("line-shard") : Icons.Currency(kind), kind == "shards" ? Shard : Color.white, "icon");
            pic.preserveAspect = true;
            return pic;
        }

        /// <summary>A box in a scrolling list, this far down, over the page's full width.</summary>
        public static RectTransform Row(Transform list, float y, float h, string name) => Panel(list, Box, name).rectTransform.Strip(true, -y, h, Side);

        /// <summary>Anchors a box at a point of its parent and keeps its size.</summary>
        public static RectTransform Put(this RectTransform rt, float ax, float ay, float x, float y) => rt.At(ax, ay, x, y, rt.sizeDelta.x, rt.sizeDelta.y);

        /// <summary>A button that spends something: what it does, over the price with its icon. Orange when <paramref name="main"/>.</summary>
        public static Button Buy(Transform parent, string label, string kind, string price, Action onClick, bool main, int size = 44)
        {
            var bg = Panel(parent, main ? Go : Lift, "button:" + label);
            var b = bg.Tappable(onClick);
            var ink = main ? GoInk : Text;
            Words(bg.transform, label, size, ink, TextAnchor.MiddleCenter, true, "label").Fits().rectTransform.Fill(14, 0, 14, 0);
            ((RectTransform)bg.transform.GetChild(0)).anchorMin = new Vector2(0, 0.46f);
            var m = Money(bg.transform, kind, price, Mathf.Max(Small, size - 8), ink);
            m.AtC(0.5f, 0.28f, 0, 0, m.sizeDelta.x, m.sizeDelta.y);
            return b;
        }

        // ---------- the page ----------

        /// <summary>Back, a headline and a line under it. Returns the line, so it can be changed.</summary>
        public static Text Header(Transform parent, string title, string sub, Action back, float right = 0, Color? tone = null)
        {
            Fade(parent, 300);
            BackButton(parent, back);
            var t = Head(parent, title, 104, Text, TextAnchor.MiddleLeft).Shadowed(4, 0.7f).Fits(56);
            t.rectTransform.Strip(true, sub == null ? -28 : -8, 120);
            t.rectTransform.offsetMin = new Vector2(200, t.rectTransform.offsetMin.y); t.rectTransform.offsetMax = new Vector2(-40 - right, t.rectTransform.offsetMax.y);
            var s = Words(parent, sub ?? "", 40, tone ?? Text, TextAnchor.MiddleLeft).Shadowed(3, 0.7f).Fits();
            s.rectTransform.Strip(true, -118, 56);
            s.rectTransform.offsetMin = new Vector2(204, s.rectTransform.offsetMin.y); s.rectTransform.offsetMax = new Vector2(-40, s.rectTransform.offsetMax.y);
            return s;
        }

        /// <summary>A dark fade down from the top edge, so a headline reads over any painting.</summary>
        public static void Fade(Transform parent, float height)
        {
            var fade = Ui.Image(parent, Art.GradientV, Ink.WithA(0.88f), "header-fade").rectTransform;
            fade.Strip(true, 100, height + 100, -Past); // up past the camera's notch, and over a tablet's sides
        }

        /// <summary>Back, on a plate with a light edge.</summary>
        public static void BackButton(Transform parent, Action back)
        {
            var b = Panel(parent, Raised, "back");
            b.Tappable(back);
            b.rectTransform.At(0, 1, 32, -22, 132, 132);
            Ui.Image(b.transform, Art.CutEdge, Palette.GlassEdge, "edge").rectTransform.Fill();
            var i = Ui.Image(b.transform, Icons.Get("line-back"), Text, "icon");
            i.preserveAspect = true;
            i.rectTransform.AtC(0.5f, 0.5f, 0, 0, 60, 60);
        }

        /// <summary>An arrow at the top right, to the one before (-1) or after (1).</summary>
        public static void Step(Transform parent, float x, int step, Action go)
        {
            var b = Panel(parent, Raised, step < 0 ? "previous" : "next");
            b.Tappable(go);
            b.rectTransform.At(1, 1, x, -22, 132, 132);
            var i = Ui.Image(b.transform, Icons.Get("line-back"), Text, "icon");
            i.preserveAspect = true;
            i.rectTransform.AtC(0.5f, 0.5f, 0, 0, 60, 60);
            i.rectTransform.localScale = new Vector3(step < 0 ? 1 : -1, 1, 1);
        }

        /// <summary>The headline of a page the bottom bar opens, which needs no Back. Returns the line under it.</summary>
        public static Text Title(Transform parent, string title, string sub, float right = 0)
        {
            Fade(parent, 260);
            var t = Head(parent, title, 104, Text, TextAnchor.MiddleLeft).Shadowed(4, 0.7f).Fits(56);
            t.rectTransform.Strip(true, -14, 128);
            t.rectTransform.offsetMin = new Vector2(Side, t.rectTransform.offsetMin.y); t.rectTransform.offsetMax = new Vector2(-40 - right, t.rectTransform.offsetMax.y);
            var s = Words(parent, sub ?? "", 40, Text, TextAnchor.MiddleLeft).Shadowed(3, 0.7f).Fits();
            s.rectTransform.Strip(true, -136, 56, Side);
            return s;
        }

        /// <summary>The ink panel with the torn orange edge at the bottom of the screen: this high, or up to <paramref name="top"/> from the top. Reaches past the safe area.</summary>
        public static RectTransform Dock(Transform root, float height, float top = -1)
        {
            var dock = Ui.Rect(root, "dock");
            if (top >= 0) dock.Fill(0, 0, 0, top); else dock.Strip(false, 0, height);
            var glow = Ui.Image(dock, Art.GradientV, Go.WithA(0.32f), "glow");
            // GradientV is clear at the bottom; this one fades upwards.
            glow.rectTransform.Strip(true, 70, 130, -Past);
            glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            glow.rectTransform.anchoredPosition = new Vector2(0, 5);
            glow.rectTransform.localScale = new Vector3(1, -1, 1);
            for (int side = -1; side <= 1; side++)
                foreach (var (c, up) in new[] { (Go, 7f), (Ink, 0f) })
                    Ui.Image(dock, Art.TornEdge, c, "edge").rectTransform.At(0.5f, 1, side * 1078, up, 1080, 56);
            var fill = Ui.Image(dock, Art.Pixel, Ink, "fill");
            fill.rectTransform.Fill(-Past, -Past, -Past, 55);
            fill.raycastTarget = true; // the 3D view behind must not turn when the panel is dragged
            return dock;
        }

        /// <summary>A full page over the screen, in ink. Back closes it.</summary>
        public static Image Sheet(string name, Action back) => Popup.Shade(App.I.UiRoot, Ink, name, back);

        public static void Reset(Image sheet) { Ui.Clear(sheet.transform); Popup.Dim(sheet, Ink); }

        public static void Close(Image sheet) { if (sheet) UnityEngine.Object.Destroy(sheet.gameObject); }

        /// <summary>
        /// Energy, crystals and gold at the top right. Each opens the place that gives more of it: the refill sheet, Recruit
        /// (where crystals go), and Trips (which bring gold).
        /// </summary>
        public static void Purse(Transform parent, PlayerSave s, bool energy = true)
        {
            int parts = energy ? 3 : 2;
            float w = energy ? 640 : 430;
            var box = Panel(parent, Ink.WithA(0.78f), "purse");
            box.rectTransform.At(1, 1, -32, -22, w, 112);
            Text One(int i, string icon, string value, Action go)
            {
                var part = Ui.Image(box.transform, Art.Pixel, Color.clear, icon);
                part.rectTransform.anchorMin = new Vector2(i / (float)parts, 0); part.rectTransform.anchorMax = new Vector2((i + 1) / (float)parts, 1);
                part.rectTransform.offsetMin = part.rectTransform.offsetMax = Vector2.zero;
                var pic = Ui.Image(part.transform, Icons.Currency(icon), Color.white, "icon");
                pic.preserveAspect = true;
                pic.rectTransform.At(0, 0.5f, 14, 0, 60, 60);
                var t = Words(part.transform, value, 40, Text, TextAnchor.MiddleLeft, true).Fits();
                t.rectTransform.Fill(82, 0, 14, 0);
                if (go != null) part.Tappable(go);
                return t;
            }
            Text crystals = null;
            if (energy)
            {
                var e = One(0, "energy", Energy.Amount(s, Energy.Now()).ToString(), () => EnergySheet.Open(s, () => { if (crystals) crystals.text = Chrome.Short(s.crystals); }));
                e.gameObject.AddComponent<EnergyClock>().Bind(s, e, (sv, now) => Energy.Amount(sv, now).ToString());
            }
            // Money at the top of Recruit, the shop and Trips themselves only counts: it doesn't lead to where you already are.
            crystals = One(parts - 2, "crystals", Chrome.Short(s.crystals), energy ? () => App.I.Show(new RecruitScreen()) : (Action)null);
            One(parts - 1, "gold", Chrome.Short(s.gold), energy && Expeditions.Unlocked(s) ? () => App.I.Show(new ExpeditionsScreen()) : (Action)null);
        }

        // ---------- hunters ----------

        /// <summary>The hunter's face and chest from their own portrait, cropped by the game's face table.</summary>
        public static void Portrait(Transform parent, string key, float w, float h)
        {
            var back = Ui.Image(parent, Art.Pixel, Color.Lerp(Ink, Chrome.KeyColor(key), 0.25f), "portrait");
            back.rectTransform.At(0.5f, 1, 0, 0, w, h);
            if (!key.StartsWith("echo:") && Art.FaceCrop(key, h / w, out var tex, out var uv))
            {
                var raw = Ui.Rect(back.transform, "face").Fill().gameObject.AddComponent<RawImage>();
                raw.texture = tex; raw.uvRect = uv; raw.raycastTarget = false;
                return;
            }
            var pic = Ui.Image(back.transform, Chrome.KeyRound(key), Color.white, "face");
            pic.preserveAspect = true;
            pic.rectTransform.Fill(8, 8, 8, 8);
        }

        public static void Outline(Transform parent, Color c, float thick = 8)
        {
            for (int i = 0; i < 4; i++)
            {
                var e = Ui.Image(parent, Art.Pixel, c, "outline").rectTransform;
                if (i < 2) e.Strip(i == 0, 0, thick);
                else
                {
                    e.anchorMin = new Vector2(i - 2, 0); e.anchorMax = new Vector2(i - 2, 1); e.pivot = new Vector2(i - 2, 0.5f);
                    e.anchoredPosition = Vector2.zero; e.sizeDelta = new Vector2(thick, 0);
                }
            }
        }

        // ---------- gear ----------

        public static Color GradeColor(ItemGrade g) => Palette.Rank(g.ToString());

        /// <summary>A piece's rank on a coloured tile. Hunters' ranks are diamonds, so the two never look alike. Commons have none.</summary>
        public static void Grade(Transform parent, ItemGrade g, float x, float y, float size)
        {
            if (g == ItemGrade.None) return;
            var bg = Panel(parent, GradeColor(g), "grade", size / 130f);
            bg.rectTransform.At(0, 1, x, y, size, size);
            Head(bg.transform, g.ToString(), (int)(size * 0.78f), Ink, TextAnchor.MiddleCenter).rectTransform.Fill();
        }

        public static Image GearIcon(Transform parent, GearItem it, float size)
        {
            var rc = ItemArt.Rarity(it.rarity);
            var disc = Ui.Image(parent, Art.Circle, Color.Lerp(Disc, rc, 0.2f), "gear-icon");
            // The paintings are dark: a light behind them, so helms and boots can be told apart by their outline.
            Ui.Image(disc.transform, Art.Glow, Color.Lerp(Color.white, rc, 0.35f).WithA(0.55f), "light").rectTransform.Fill();
            var icon = Ui.Image(disc.transform, ItemArt.Icon(it) ?? Icons.Slot(it.slot), Color.white, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Fill(size * 0.03f, size * 0.03f, size * 0.03f, size * 0.03f);
            var ring = Ui.Image(disc.transform, Art.CircleRing, rc, "rarity");
            ring.rectTransform.Fill(-size * 0.03f, -size * 0.03f, -size * 0.03f, -size * 0.03f);
            if (it.locked)
            {
                // Kept safe: a shield. A padlock only ever means "not open yet".
                var safe = Ui.Image(disc.transform, Art.Circle, Ink, "safe");
                safe.rectTransform.At(1, 0, size * 0.08f, -size * 0.04f, size * 0.4f, size * 0.4f);
                var s = Ui.Image(safe.transform, Icons.Get("line-guard"), Good, "shield");
                s.preserveAspect = true;
                s.rectTransform.Fill(size * 0.06f, size * 0.06f, size * 0.06f, size * 0.06f);
            }
            return disc;
        }

        /// <summary>"Lv 12 +3"</summary>
        public static string LevelOf(GearItem it) => $"Lv {it.itemLevel}{(it.enhance > 0 ? " +" + it.enhance : "")}";

        /// <summary>A piece in a grid: its picture, its rank, and its level (or <paramref name="value"/>) under it. Place and tap it yourself.</summary>
        public static Image GearTile(Transform parent, GearItem it, float icon, string value = null)
        {
            var bg = Panel(parent, Box, "tile");
            GearIcon(bg.transform, it, icon).rectTransform.At(0.5f, 1, 0, -40, icon, icon);
            Grade(bg.transform, ItemRank.Of(it), 0, 0, 72);
            Words(bg.transform, value ?? LevelOf(it), 38, Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 10, 50, 8);
            return bg;
        }

        /// <summary>"Rare, Lv 12 +3, Rail Runner"</summary>
        public static string About(GearItem it)
        {
            var set = GearSets.Get(it.set);
            return $"{Gear.RarityNames[Mathf.Clamp(it.rarity, 0, 3)]}, {LevelOf(it)}{(set != null ? ", " + set.name : "")}";
        }

        /// <summary>Icon, rank, name, set and extra stats, filling a row that is 220 high. Leaves <paramref name="right"/> free at the end.</summary>
        public static void Piece(Transform row, GearItem it, float right)
        {
            GearIcon(row, it, 124).rectTransform.At(0, 1, 26, -46, 124, 124);
            var g = ItemRank.Of(it);
            Grade(row, g, 176, -72, 72);
            float x = g == ItemGrade.None ? 180 : 274;
            void Line(string s, float y, float h, int size, Color c, bool bold)
            {
                var t = Words(row, s, size, c, TextAnchor.MiddleLeft, bold).Fits();
                t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1); t.rectTransform.pivot = new Vector2(0, 1);
                t.rectTransform.offsetMin = new Vector2(x, y - h); t.rectTransform.offsetMax = new Vector2(-right, y);
            }
            Line(StatWords.ShortName(it), -16, 54, 44, Text, true);
            Line(right > 200 && it.set != null ? About(it).Split(new[] { ", " }, 2, StringSplitOptions.None)[1] : About(it), -70, 46, Small, Dim, false); // the ring and the page say the rarity when there is no room
            Line(StatWords.Subs(it), -116, 88, Small, Dim, false);
        }

        /// <summary>Five stats in a row, and what changes under each when <paramref name="was"/> is given.</summary>
        public static void Stats(Transform parent, StatBlock now, StatBlock? was, float y, float inset, float width, int size = 66)
        {
            var v = StatDetail.Values(now); var old = was != null ? StatDetail.Values(was.Value) : null;
            float[] share = { 0.24f, 0.21f, 0.2f, 0.17f, 0.18f };
            float x = inset;
            for (int i = 0; i < 5; i++)
            {
                float w = width * share[i];
                Words(parent, StatWords.Names[i], Small + 2, Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, x, -y, w, 44);
                Head(parent, StatDetail.Format(i, v[i]), size, Text, TextAnchor.MiddleLeft).Fits(40).rectTransform.At(0, 1, x, -y - 40, w - 10, size + 14);
                if (old != null)
                {
                    double d = v[i] - old[i]; bool same = Math.Abs(d) < (i == 4 ? 0.0005 : 0.5);
                    Words(parent, same ? "same" : StatDetail.FormatDelta(i, d), Small + 2, same ? Dim : d > 0 ? Better : Bad, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, x, -y - 50 - size, w, 44);
                }
                x += w;
            }
        }
    }

    /// <summary>
    /// A long list or grid that only builds the cells near the screen, and lets them go once they are far away. A full stash
    /// is 600 pieces; building them all at once froze the screen.
    /// </summary>
    public sealed class LazyGrid : MonoBehaviour
    {
        ScrollRect _view;
        int _count, _cols;
        float _gap, _side;
        Func<int, float> _height;
        Action<RectTransform, int> _make;
        string _end;
        float[] _tops;
        readonly Dictionary<int, GameObject> _live = new Dictionary<int, GameObject>();

        /// <param name="side">Room left and right of the cells.</param>
        /// <param name="rowHeight">A row's height, by row.</param>
        /// <param name="end">A sentence under the last row.</param>
        public static LazyGrid On(ScrollRect view, int count, int cols, float gap, float side, Func<int, float> rowHeight, Action<RectTransform, int> make, string end = null)
        {
            var g = view.gameObject.AddComponent<LazyGrid>();
            g._end = end;
            g._view = view; g._count = count; g._cols = cols; g._gap = gap; g._side = side; g._height = rowHeight; g._make = make;
            g.Again();
            if (end != null) Rift.Words(view.content, end, Rift.Small + 2, Rift.Dim, TextAnchor.MiddleCenter).rectTransform.Strip(false, 10, 100, side);
            return g;
        }

        int Rows => (_count + _cols - 1) / _cols;

        /// <summary>Builds every cell on screen again, after something they show has changed. Keeps the place.</summary>
        public void Again()
        {
            foreach (var go in _live.Values) if (go) { go.SetActive(false); Destroy(go); }
            _live.Clear();
            _tops = new float[Rows + 1];
            for (int r = 0; r < Rows; r++) _tops[r + 1] = _tops[r] + _height(r) + _gap;
            _view.content.sizeDelta = new Vector2(0, _tops[Rows] + (_end != null ? 130 : 40));
            Fill();
        }

        void LateUpdate() => Fill();

        void Fill()
        {
            float at = _view.content.anchoredPosition.y, tall = Mathf.Max(400, _view.viewport.rect.height);
            float width = (_view.viewport.rect.width - 2 * _side - _gap * (_cols - 1)) / _cols;
            List<int> gone = null;
            foreach (var i in _live.Keys) if (!Near(i / _cols, at, tall, 900)) (gone ??= new List<int>()).Add(i);
            if (gone != null) foreach (var i in gone) { Destroy(_live[i]); _live.Remove(i); }
            for (int r = 0; r < Rows; r++)
            {
                if (!Near(r, at, tall, 300)) continue;
                for (int c = 0; c < _cols && r * _cols + c < _count; c++)
                {
                    int i = r * _cols + c;
                    if (_live.ContainsKey(i)) continue;
                    var cell = Ui.Rect(_view.content, "cell" + i).At(0, 1, _side + c * (width + _gap), -_tops[r], width, _height(r));
                    _live[i] = cell.gameObject;
                    _make(cell, i);
                }
            }
        }

        bool Near(int row, float at, float tall, float margin) => _tops[row + 1] > at - margin && _tops[row] < at + tall + margin;
    }
}
