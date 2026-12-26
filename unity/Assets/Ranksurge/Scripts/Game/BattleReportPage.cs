using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// What everyone did in the battle just played: damage, healing, shields and status effects for both sides, and a page for
    /// each fighter (plans/2026-12-26-battle-report.md). It knows nothing about battle modes: any page that ends a battle puts
    /// <see cref="Button"/> on it with a <see cref="BattleReport"/>.
    /// </summary>
    public sealed class BattleReportPage
    {
        enum Tab { All, Damage, Healing, Shields, Effects }

        static readonly Color Dealt = Rift.Ask, Taken = Rift.Bad, Healed = Rift.Better, Shield = Rift.Good, Ground = Palette.Hex("#6A6484"), Line = new Color(0.96f, 0.94f, 0.91f, 0.14f);
        const float Top = 396, Foot = 210, Face = 128, TextX = 156, Label = 150, Bar = 440;
        const float Inner = Rift.Wide - TextX;

        readonly BattleReport _report;
        readonly Image _sheet;
        Tab _tab;
        /// <summary>The fight shown, from 1; 0 for all of them together.</summary>
        int _run;
        /// <summary>The fighter whose page is open, or -1.</summary>
        int _who = -1;
        /// <summary>How far each list was scrolled, so coming back from a fighter or stepping to the next fight keeps the place.</summary>
        readonly Dictionary<string, float> _at = new Dictionary<string, float>();

        FightTotals Fight => _report.Show(_run);

        /// <summary>The one Report button, the same on every page that ends a battle. Place it yourself.</summary>
        public static Button Button(Transform parent, RectTransform root, BattleReport report, Color? fill = null) =>
            Rift.Button(parent, "Report", () => Open(root, report), 40, fill);

        public static BattleReportPage Open(RectTransform root, BattleReport report) => new BattleReportPage(root, report);

        BattleReportPage(RectTransform root, BattleReport report)
        {
            _report = report;
            _sheet = Popup.Shade(root, Rift.Ink, "battle-report", Back);
            Draw();
        }

        void Back()
        {
            if (_who >= 0) { _who = -1; Draw(); }
            else Rift.Close(_sheet);
        }

        void Draw()
        {
            if (!_sheet) return;
            foreach (var l in Scroll.Read(_sheet.transform)) if (l.Key != "fighter") _at[l.Key] = l.Value;
            Rift.Reset(_sheet);
            if (_who >= 0) { Fighter(Fight.fighters[_who]); return; }
            Everyone();
            Scroll.Write(_sheet.transform, _at);
        }

        // ---------- everyone ----------

        void Everyone()
        {
            var root = _sheet.rectTransform;
            string how = _report.ResultLine(_run);
            // A chain that was won and then lost is neither.
            bool mixed = _report.Chain && _run == 0 && Fight.won && _report.fights.Any(f => !f.won);
            var tone = mixed ? Rift.Text : Fight.won ? Rift.Good : Rift.Bad;
            Rift.Header(root, "Battle report", $"{_report.place}. <color={Hex(tone)}>{how}</color>", Back);
            Tabs(root);
            if (_tab == Tab.All) for (int i = 0; i < 4; i++) Cell(root, ColumnName[i], i, -336, 50, 38, ColumnColor[i], false);
            float top = _tab == Tab.All ? Top : Top - 50;
            var list = Scroll.Make(root, "report-" + _tab, 0, Foot, 0, top).content;
            float y = 0;
            if (_tab == Tab.Damage) Key(list, ref y);
            foreach (var side in new[] { Core.Side.Ally, Core.Side.Enemy }) Side(list, side, ref y);
            list.sizeDelta = new Vector2(0, y);
            More(root, y, top);
            if (_report.Chain) Picker(root);
            else Rift.Button(root, "Back to the result", Back, 44, Rift.Raised).Rt().Strip(false, 40, 150, Rift.Side);
        }

        /// <summary>A fade over the end of a list that goes on, or a row that ends right at the edge looks like the last one.</summary>
        static void More(RectTransform root, float tall, float top)
        {
            if (tall <= root.rect.height - Foot - top + 30) return;
            var fade = Ui.Image(root, Art.GradientV, Rift.Ink, "more").rectTransform;
            fade.Strip(false, Foot, 64);
            fade.pivot = new Vector2(0.5f, 0.5f);
            fade.anchoredPosition = new Vector2(0, Foot + 32);
            fade.localScale = new Vector3(1, -1, 1); // GradientV is clear at the bottom
        }

        void Tabs(RectTransform root)
        {
            var names = new[] { "All", "Damage", "Healing", "Shields", "Effects" };
            var share = new[] { 0.135f, 0.225f, 0.215f, 0.215f, 0.21f };
            const float gap = 14;
            float x = Rift.Side, room = Rift.Wide - gap * 4;
            for (int i = 0; i < names.Length; i++)
            {
                var tab = (Tab)i;
                Rift.Choice(root, names[i], _tab == tab, () => { _tab = tab; Draw(); }).Rt().At(0, 1, x, -196, room * share[i], 126);
                x += room * share[i] + gap;
            }
        }

        /// <summary>Steps through the fights of a chain. Round and round, so all of them together is one step from the last.</summary>
        void Picker(RectTransform root)
        {
            var box = Rift.Panel(root, Rift.Raised, "picker");
            box.rectTransform.Strip(false, 40, 150, Rift.Side);
            string one = _report.one;
            Rift.Words(box.transform, _run == 0 ? $"All {_report.fights.Count} {one.ToLowerInvariant()}s together" : $"{one} {_run} of {_report.fights.Count}", 44, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Fill(190, 0, 190, 0);
            for (int d = -1; d <= 1; d += 2)
            {
                int step = d;
                var b = Ui.Image(box.transform, Art.Pixel, Color.clear, d < 0 ? "previous" : "next");
                b.Tappable(() => { int n = _report.fights.Count + 1; _run = (_run + step + n) % n; Draw(); });
                b.rectTransform.At(d < 0 ? 0 : 1, 0.5f, 0, 0, 180, 150);
                Arrow(b.transform, d).AtC(0.5f, 0.5f, 0, 0, 60, 60);
            }
        }

        static RectTransform Arrow(Transform parent, int step)
        {
            var i = Ui.Image(parent, Icons.Get("line-back"), Rift.Text, "icon");
            i.preserveAspect = true;
            i.rectTransform.localScale = new Vector3(step < 0 ? 1 : -1, 1, 1);
            return i.rectTransform;
        }

        static readonly string[] ColumnName = { "Dealt", "Taken", "Healed", "Shield" };
        static readonly Color[] ColumnColor = { Dealt, Taken, Healed, Shield };
        static readonly Func<FighterTotals, double>[] Column = { f => f.dealt, f => f.taken, f => f.healed, f => f.shield };

        /// <summary>A number in one of the four columns, right aligned.</summary>
        static void Cell(Transform parent, string words, int i, float y, float h, int size, Color c, bool number)
        {
            const float w = Inner / 4;
            var t = number ? Rift.Head(parent, words, size, c, TextAnchor.MiddleRight).Fits(30) : Rift.Words(parent, words, size, c, TextAnchor.MiddleRight, true).Fits(30);
            t.rectTransform.At(0, 1, Rift.Side + TextX + i * w, y, w - (i < 3 ? 8 : 0), h);
        }

        void Side(RectTransform list, Side side, ref float y)
        {
            var all = Fight.fighters.Where(f => f.side == side).ToList();
            string name = side == Core.Side.Ally ? "Your team" : _report.foes;
            if (_tab == Tab.All)
            {
                Rift.Head(list, name, 50, Rift.Text, TextAnchor.MiddleLeft).Fits(34).rectTransform.At(0, 1, Rift.Side, -y, 190, 70);
                for (int i = 0; i < 4; i++) Cell(list, ReportWords.Short(all.Sum(Column[i])), i, -y, 70, 46, Rift.Dim, true);
                y += 78;
            }
            else
            {
                double sum = _tab == Tab.Damage ? all.Sum(f => f.dealt) : _tab == Tab.Healing ? all.Sum(f => f.healed) : all.Sum(f => f.shield);
                Rift.Head(list, name, 62, Rift.Text, TextAnchor.MiddleLeft).Fits(44).rectTransform.At(0, 1, Rift.Side, -y, 480, 80);
                bool none = sum < 0.5 && (_tab == Tab.Healing || _tab == Tab.Shields);
                if (_tab != Tab.Effects && !none)
                    Rift.Head(list, ReportWords.N(sum) + (_tab == Tab.Damage ? " dealt" : _tab == Tab.Healing ? " healed" : " of shield"), 50, Rift.Dim, TextAnchor.MiddleRight).Fits(34).rectTransform.At(1, 1, -Rift.Side, -y, 470, 80);
                y += 92;
                if (none)
                {
                    Divider(list, y);
                    Rift.Words(list, _tab == Tab.Healing ? "Nobody healed" : "Nobody shielded", 40, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y - 20, 60, Rift.Side);
                    y += 130;
                    return;
                }
            }
            foreach (var f in all)
            {
                var row = Ui.Image(list, Art.Pixel, Color.clear, "fighter:" + f.First);
                float h = _tab == Tab.All ? AllRow(row.transform, f, all) : _tab == Tab.Effects ? EffectsRow(row.transform, f) : BarsRow(row.transform, f);
                row.rectTransform.Strip(true, -y, h);
                int who = Fight.fighters.IndexOf(f);
                row.Tappable(() => { _who = who; Draw(); });
                Divider(row.transform, 0);
                y += h;
            }
            y += 28;
        }

        static void Divider(Transform parent, float y) => Ui.Image(parent, Art.Pixel, Line, "line").rectTransform.Strip(true, -y, 3, Rift.Side);

        /// <summary>The face, and the name with when they fell. <paramref name="right"/> is kept free at the end.</summary>
        void Who(Transform row, FighterTotals f, float right)
        {
            var at = Ui.Rect(row, "face").At(0, 1, Rift.Side, -20, Face, 140);
            Picture(at, f, Face, 140);
            if (f.fell > 0) Ui.Image(at, Art.Pixel, Rift.Ink.WithA(f.Hunter ? 0.45f : 0.25f), "down").rectTransform.Fill();
            string fell = ReportWords.Fell(f);
            Pair(row, f.First, 42, true, fell, Rift.Bad, true, Rift.Side + TextX, -16, Inner - right);
        }

        /// <summary>
        /// Words with smaller ones after them. Two texts, because one with two sizes in it can't shrink and would drop its end: here
        /// the first gives way and the second always shows.
        /// </summary>
        static void Pair(Transform parent, string first, int size, bool bold, string then, Color c, bool thenBold, float x, float y, float room)
        {
            var a = Rift.Words(parent, first, size, Rift.Text, TextAnchor.MiddleLeft, bold);
            float w = Mathf.Ceil(a.preferredWidth) + 6;
            if (then != "")
            {
                var b = Rift.Words(parent, then, 36, c, TextAnchor.MiddleLeft, thenBold);
                float tag = Mathf.Ceil(b.preferredWidth) + 6;
                w = Mathf.Min(w, room - tag - 16);
                b.horizontalOverflow = HorizontalWrapMode.Overflow;
                b.rectTransform.At(0, 1, x + w + 16, y, tag, 58);
            }
            a.Fits(24).rectTransform.At(0, 1, x, y, Mathf.Min(w, room), 58);
        }

        static void Picture(Transform parent, FighterTotals f, float w, float h)
        {
            if (f.Hunter) { Rift.Portrait(parent, f.defId, w, h); return; }
            // The upper part of the monster's painting, on a light ground: most of them are nearly black.
            var back = Ui.Image(parent, Art.Pixel, Ground, "portrait");
            back.rectTransform.At(0.5f, 1, 0, 0, w, h);
            var tex = Art.MonsterBody(f.defId, f.boss || f.kind == UnitKind.Echo).texture;
            float wide = Mathf.Min(tex.width * 0.9f, tex.height * 0.72f * w / h), tall = wide * h / w;
            var raw = Ui.Rect(back.transform, "face").Fill().gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            raw.uvRect = new Rect(0.5f - wide / 2 / tex.width, 1 - tall / tex.height, wide / tex.width, tall / tex.height);
        }

        float AllRow(Transform row, FighterTotals f, List<FighterTotals> side)
        {
            // Their effects, from the right edge inwards, then what they are.
            float x = Rift.Side;
            int icons = f.falls > 0 ? 3 : 4, more = f.gave.Count - icons;
            if (more > 0) { Rift.Words(row, "+" + more, 36, Rift.Dim, TextAnchor.MiddleRight, true).rectTransform.At(1, 1, -x, -16, 48, 58); x += 60; }
            foreach (var g in f.gave.OrderBy(g => g.Value).ThenByDescending(g => (int)g.Key).Skip(Math.Max(0, more)))
            {
                var n = Rift.Words(row, g.Value.ToString(), 36, Rift.Dim, TextAnchor.MiddleLeft, true);
                float w = Mathf.Ceil(n.preferredWidth) + 8;
                n.rectTransform.At(1, 1, -x, -16, w, 58);
                x += w + 6;
                Status(row, g.Key).At(1, 1, -x, -18, 54, 54);
                x += 54 + 16;
            }
            if (f.gave.Count > 0) { Rift.Words(row, "Used", 36, Rift.Dim, TextAnchor.MiddleRight).rectTransform.At(1, 1, -x, -16, 100, 58); x += 100; }
            Who(row, f, x - Rift.Side + 10);
            for (int i = 0; i < 4; i++)
            {
                double v = Column[i](f); bool best = v >= 0.5 && v >= side.Max(Column[i]);
                Cell(row, ReportWords.Short(v), i, -82, 80, 58, best ? ColumnColor[i] : v >= 0.5 ? Rift.Text : Rift.Dim.WithA(0.75f), true);
            }
            return 176;
        }

        // ---------- bars ----------

        void Key(RectTransform list, ref float y)
        {
            var parts = new List<(Color, string)> { (Dealt, "Hits") };
            foreach (var s in new[] { StatusId.Burn, StatusId.Poison }) if (Fight.fighters.Any(f => f.ticks.ContainsKey(s))) parts.Add((StatusColor(s), s.ToString()));
            parts.Add((Taken, "Health lost")); parts.Add((Shield, "Blocked"));
            float x = Rift.Side;
            foreach (var (c, words) in parts)
            {
                Ui.Image(list, Art.Pixel, c, "key").rectTransform.At(0, 1, x, -y - 10, 32, 28);
                var t = Rift.Words(list, words, 36, Rift.Dim, TextAnchor.MiddleLeft);
                float w = Mathf.Ceil(t.preferredWidth) + 4;
                t.rectTransform.At(0, 1, x + 44, -y, w, 48);
                x += 44 + w + 30;
            }
            y += 76;
        }

        float BarsRow(Transform row, FighterTotals f)
        {
            Who(row, f, 0);
            // One scale for both sides, so your team and the others compare.
            double most = Math.Max(1, Fight.fighters.Max(u => _tab == Tab.Damage ? Math.Max(u.dealt, u.taken) : _tab == Tab.Healing ? Math.Max(u.healed, u.healGot) : Math.Max(u.shield, u.blocked)));
            float y = 78;
            void One(string label, double value, params (double v, Color c)[] parts)
            {
                Rift.Words(row, label, 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side + TextX, -y, Label, 58);
                float x = Rift.Side + TextX + Label;
                foreach (var (v, c) in parts)
                {
                    if (v < 0.5) continue;
                    float w = Mathf.Max(6, (float)(v / most) * Bar);
                    Ui.Image(row, Art.Pixel, c, "bar").rectTransform.At(0, 1, x, -y - 15, w, 28);
                    x += w + 4;
                }
                Rift.Head(row, ReportWords.N(value), 52, Rift.Text, TextAnchor.MiddleRight).Fits(32).rectTransform.At(1, 1, -Rift.Side, -y, 200, 58);
                y += 62;
            }
            string note;
            if (_tab == Tab.Damage)
            {
                double Ticks(StatusId s) => f.ticks.TryGetValue(s, out var v) ? v : 0;
                One("Dealt", f.dealt, (f.dealt - f.ticks.Values.Sum(), Dealt), (Ticks(StatusId.Burn), StatusColor(StatusId.Burn)), (Ticks(StatusId.Poison), StatusColor(StatusId.Poison)));
                One("Taken", f.taken, (f.taken - f.blocked, Taken), (f.blocked, Shield));
                note = string.Join(". ", f.ticks.Where(t => t.Value >= 0.5).Select(t => $"{t.Key} {ReportWords.N(t.Value)}").Append(ReportWords.Crits(f)).Where(s => s != ""));
            }
            else if (_tab == Tab.Healing)
            {
                if (f.healed >= 0.5) One("Gave", f.healed, (f.healed, Healed));
                One("Got", f.healGot, (f.healGot, Rift.Dim));
                note = f.healOver >= 0.5 ? $"{ReportWords.N(f.healOver)} more went past full health" : "";
            }
            else
            {
                if (f.shield >= 0.5) One("Gave", f.shield, (f.shield, Shield));
                One("Blocked", f.blocked, (f.blocked, Rift.Dim));
                note = f.shieldGot >= 0.5 ? $"Got {ReportWords.N(f.shieldGot)} of shield" : "";
            }
            if (note != "") { Rift.Words(row, note, 36, Rift.Dim, TextAnchor.MiddleLeft).Fits(28).rectTransform.At(0, 1, Rift.Side + TextX, -y, Inner, 50); y += 50; }
            return Mathf.Max(182, y + 20);
        }

        // ---------- effects ----------

        static RectTransform Status(Transform parent, StatusId s)
        {
            var i = Ui.Image(parent, Art.StatusIcon(s), Color.white, "status-" + s);
            i.preserveAspect = true;
            return i.rectTransform;
        }

        static Color StatusColor(StatusId s) => Palette.Hex(UnitView.StatusHex(s));

        float EffectsRow(Transform row, FighterTotals f)
        {
            Who(row, f, 0);
            float y = 80;
            void Part(string label, Dictionary<StatusId, int> statuses, string words)
            {
                if (statuses.Count == 0 && words == "") return;
                const float left = Rift.Side + TextX + 124, right = Rift.Side + Rift.Wide;
                Rift.Words(row, label, 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side + TextX, -y, 120, 66);
                float x = left;
                foreach (var s in statuses)
                {
                    var t = Rift.Words(row, UnitView.StatusName(s.Key), 38, Rift.Text, TextAnchor.MiddleLeft);
                    var n = Rift.Words(row, s.Value.ToString(), 38, Rift.Text, TextAnchor.MiddleLeft, true);
                    t.horizontalOverflow = n.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float name = Mathf.Ceil(t.preferredWidth) + 6, count = Mathf.Ceil(n.preferredWidth) + 6, w = name + 8 + count;
                    if (x > left && x + 78 + w > right) { x = left; y += 74; }
                    Status(row, s.Key).At(0, 1, x, -y, 66, 66);
                    t.rectTransform.At(0, 1, x + 78, -y, name, 66);
                    n.rectTransform.At(0, 1, x + 78 + name + 8, -y, count, 66);
                    x += 78 + w + 30;
                }
                if (statuses.Count > 0) y += 70;
                if (words != "") y += Sentence(row, words, left, y + 4, right - left) + 8;
                y += 12;
            }
            Part("Used", f.gave, ReportWords.Did(f));
            Part("Got", f.got, ReportWords.Felt(f));
            if (y == 80) { Rift.Words(row, "No effects, used or got", 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side + TextX, -y, Inner, 56); y += 56; }
            return Mathf.Max(182, y + 14);
        }

        /// <summary>Words that wrap. The width comes first: words measured without one wrap at every letter.</summary>
        static float Sentence(Transform parent, string words, float x, float y, float w, Color? c = null)
        {
            var t = Rift.Words(parent, words, 36, c ?? Rift.Dim);
            t.rectTransform.At(0, 1, x, -y, w, 50);
            float h = t.preferredHeight;
            t.rectTransform.sizeDelta = new Vector2(w, h);
            return h;
        }

        // ---------- one fighter ----------

        void Fighter(FighterTotals f)
        {
            var root = _sheet.rectTransform;
            const float picW = 400, picH = 460;
            var pic = Ui.Rect(root, "picture").At(1, 1, -Rift.Side, -22, picW, picH);
            Picture(pic, f, picW, picH);
            Rift.BackButton(root, Back);
            float words = Rift.Wide - picW - 30;
            Rift.Head(root, f.name, 100, Rift.Text, TextAnchor.LowerLeft).Fits(56).rectTransform.At(0, 1, Rift.Side, -170, words, 206);
            Icons.TypeBadge(root, f.affinity).rectTransform.At(0, 1, Rift.Side + 4, -388, 48, 48);
            Rift.Words(root, $"{Affinities.Name(f.affinity)}, {(f.lowLevel < f.level ? $"levels {f.lowLevel} to {f.level}" : $"level {f.level}")}", 40, Rift.Text, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, Rift.Side + 70, -386, words - 70, 52);
            Rift.Words(root, ReportWords.Fate(f, _report.one), 38, f.falls > 0 ? Rift.Bad : Rift.Good, TextAnchor.MiddleLeft, true).Fits(28).rectTransform.At(0, 1, Rift.Side, -440, words, 52);

            var c = Scroll.Make(root, "fighter", 0, Foot, 0, 506).content;
            float y = 0;
            var side = Fight.fighters.Where(u => u.side == f.side).ToList();
            var names = Fight.fighters.ToDictionary(u => u.id, u => u.First);
            double of = side.Sum(u => u.dealt);
            string share = of >= 1 && f.dealt >= 0.5 ? $"{f.dealt / of * 100:0}% of the {(f.side == Core.Side.Ally ? "team's" : _report.foes.ToLowerInvariant() + "'")}" : "";
            IEnumerable<(string, string, double, Color)> Moves(Func<MoveTotals, double> v, Color col) => f.moves.Where(m => v(m.Value) >= 0.5).Select(m => (m.Key, "Used " + ReportWords.Times(m.Value.used), v(m.Value), col));

            Section(c, ref y, "Damage dealt", share, f.dealt, Dealt,
                Moves(m => m.damage, Dealt).Concat(f.ticks.Select(t => (t.Key.ToString(), "Over time", t.Value, StatusColor(t.Key)))).Append(("Reflected", "Sent back by a shield", f.reflected, Shield)),
                ReportWords.Crits(f, "critical hit"), f.best >= 0.5 ? $"Hardest hit: {ReportWords.N(f.best)}, {f.bestMove} on {f.bestOn}" : "",
                f.missed > 0 ? $"{ReportWords.Count(f.missed, "hit")} missed because of Blind" : "", f.kills > 0 ? $"Knocked out {f.kills}" : "");
            Section(c, ref y, "Damage taken", "", f.taken, Taken,
                f.from.Select(x => (names.TryGetValue(x.Key, out var n) ? n : "Someone", "", x.Value, Taken)).Concat(f.fromStatus.Select(x => (x.Key.ToString(), "", x.Value, StatusColor(x.Key)))),
                f.blocked >= 0.5 ? $"{ReportWords.N(f.blocked)} of it hit a shield, not health" : "");
            Section(c, ref y, "Healing given", "", f.healed, Healed, Moves(m => m.healed, Healed),
                f.healOver >= 0.5 ? $"{ReportWords.N(f.healOver)} more went past full health" : "", f.healGot >= 0.5 ? $"Got {ReportWords.N(f.healGot)} health back" : "");
            Section(c, ref y, "Shield given", "", f.shield, Shield, Moves(m => m.shield, Shield), f.shieldGot >= 0.5 ? $"Got {ReportWords.N(f.shieldGot)} of shield" : "");
            Effects(c, ref y, "Effects used", f.gave, ReportWords.Did(f));
            Effects(c, ref y, "Effects got", f.got, ReportWords.Felt(f));
            c.sizeDelta = new Vector2(0, y + 30);

            float half = Rift.Wide / 2 - 10;
            for (int d = -1; d <= 1; d += 2)
            {
                int step = d, n = Fight.fighters.Count;
                var b = Rift.Button(root, d < 0 ? "Previous" : "Next", () => { _who = (_who + step + n) % n; Draw(); }, 44, Rift.Raised);
                b.Rt().At(d < 0 ? 0 : 1, 0, -d * Rift.Side, 40, half, 150);
                Arrow(b.transform, d).AtC(d < 0 ? 0 : 1, 0.5f, -d * 65, 0, 50, 50);
            }
        }

        static void Section(RectTransform c, ref float y, string title, string about, double total, Color col, IEnumerable<(string name, string note, double v, Color c)> parts, params string[] facts)
        {
            Divider(c, y);
            y += 26;
            var t = Rift.Head(c, title, 64, Rift.Text, TextAnchor.MiddleLeft);
            float w = Mathf.Ceil(t.preferredWidth) + 10;
            t.rectTransform.At(0, 1, Rift.Side, -y, w, 80);
            Rift.Words(c, about, 36, Rift.Dim, TextAnchor.MiddleLeft).Fits(26).rectTransform.At(0, 1, Rift.Side + w + 20, -y - 6, Rift.Wide - w - 290, 74);
            Rift.Head(c, ReportWords.N(total), 78, total >= 0.5 ? col : Rift.Dim, TextAnchor.MiddleRight).Fits(44).rectTransform.At(1, 1, -Rift.Side, -y, 260, 80);
            y += 92;
            var rows = parts.Where(p => p.v >= 0.5).OrderByDescending(p => p.v).ToList();
            foreach (var p in rows)
            {
                Pair(c, p.name, 42, false, p.note, Rift.Dim, false, Rift.Side, -y, Rift.Wide - 220);
                Rift.Head(c, ReportWords.N(p.v), 52, Rift.Text, TextAnchor.MiddleRight).Fits(32).rectTransform.At(1, 1, -Rift.Side, -y, 210, 58);
                Ui.Image(c, Art.Pixel, p.c, "bar").rectTransform.At(0, 1, Rift.Side, -y - 62, Mathf.Max(6, (float)(p.v / rows[0].v) * Rift.Wide), 16);
                y += 104;
            }
            foreach (var f in facts.Where(f => f != "")) y += Sentence(c, f, Rift.Side, y, Rift.Wide) + 12;
            y += 24;
        }

        static void Effects(RectTransform c, ref float y, string title, Dictionary<StatusId, int> statuses, string words)
        {
            Divider(c, y);
            y += 26;
            Rift.Head(c, title, 64, Rift.Text, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side, -y, 700, 80);
            y += 92;
            if (statuses.Count == 0 && words == "") { Rift.Words(c, "None", 38, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side, -y, 400, 50); y += 74; return; }
            foreach (var s in statuses.OrderByDescending(s => s.Value))
            {
                Status(c, s.Key).At(0, 1, Rift.Side, -y, 104, 104);
                Rift.Words(c, UnitView.StatusName(s.Key), 42, Rift.Text, TextAnchor.LowerLeft, true).rectTransform.At(0, 1, Rift.Side + 132, -y, 640, 54);
                string about = UnitView.StatusEffect(s.Key);
                Rift.Words(c, char.ToUpperInvariant(about[0]) + about.Substring(1), 36, Rift.Dim).Fits(28).rectTransform.At(0, 1, Rift.Side + 132, -y - 56, 640, 50);
                Rift.Head(c, s.Value.ToString(), 66, Rift.Text, TextAnchor.MiddleRight).rectTransform.At(1, 1, -Rift.Side, -y, 180, 104);
                y += 124;
            }
            if (words != "") y += Sentence(c, words, Rift.Side, y, Rift.Wide, Rift.Text) + 12;
            y += 24;
        }

        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
