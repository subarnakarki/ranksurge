using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Picking a piece for one place: what is on now, then the stash or what other hunters wear, best for this hunter first.
    /// A tap opens a piece in the list with every change it brings; only the button in it puts it on.
    /// </summary>
    public sealed class PickSheet
    {
        readonly PlayerSave _s;
        readonly string _key;
        readonly GearSlot _slot;
        readonly Action<string, WornGear> _done;
        Image _sheet;
        LazyGrid _grid;
        GearFit _fit;
        List<GearItem> _list;
        string _open;
        bool _others, _improved;

        /// <param name="done">Gets a line saying what happened and how to undo it.</param>
        public PickSheet(PlayerSave s, string key, GearSlot slot, Action<string, WornGear> done) { _s = s; _key = key; _slot = slot; _done = done; }

        void Close()
        {
            Rift.Close(_sheet);
            if (_improved) _done(null, null);
        }

        public void Open()
        {
            _sheet = Rift.Sheet("pick-gear", Close);
            Fill();
        }

        void Fill()
        {
            Rift.Reset(_sheet);
            var root = _sheet.transform;
            _fit = new GearFit(_s, _key);
            Rift.Header(root, $"{Rift.Whose(_key)} {StatWords.Slot(_slot)}", null, Close);
            var worn = _fit.Worn(_slot);
            Rift.Words(root, "Wearing now", Rift.Small + 2, Rift.Dim).rectTransform.At(0, 1, Rift.Side, -186, 500, 46);
            var now = Rift.Panel(root, worn != null ? Rift.Box : Rift.Box.WithA(0.45f), "worn");
            now.rectTransform.Strip(true, -238, 220, Rift.Side);
            if (worn != null)
            {
                Rift.Piece(now.transform, worn, 236);
                Rift.Button(now.transform, "Take off", TakeOff, 36, Rift.Ink).Rt().At(1, 1, -10, -6, 212, 102);
                Rift.Button(now.transform, "Improve", () => new ImproveSheet(_s, worn, () => { _improved = true; Fill(); }).Open(), 36, Rift.Ink).Rt().At(1, 1, -10, -112, 212, 102);
            }
            else Rift.Words(now.transform, "Nothing yet. Pick one below.", 42, Rift.Text, TextAnchor.MiddleCenter).rectTransform.Fill();

            var stash = _s.inventory.Where(g => g.slot == _slot && !g.Equipped).ToList();
            var others = _s.inventory.Where(g => g.slot == _slot && g.Equipped && g.equippedBy != _key).ToList();
            float half = Rift.Wide / 2 - 8;
            Rift.Choice(root, $"In your stash, {stash.Count}", !_others, () => { _others = false; _open = null; Fill(); }).Rt().At(0, 1, Rift.Side, -482, half, 124);
            Rift.Choice(root, $"Worn by others, {others.Count}", _others, () => { _others = true; _open = null; Fill(); }).Rt().At(1, 1, -Rift.Side, -482, half, 124);
            Rift.Words(root, $"Tap a piece to try it on. Best for {Rift.First(_key)} first.", Rift.Small + 1, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.Strip(true, -618, 52, Rift.Side);

            _list = (_others ? others : stash).Select(g => (g, gain: _fit.Gain(g))).OrderByDescending(x => x.gain).ThenByDescending(x => ItemRank.Of(x.g)).Select(x => x.g).ToList();
            var view = Scroll.Make((RectTransform)root, "pieces", 0, 0, 0, 684);
            _grid = LazyGrid.On(view, _list.Count, 1, 14, Rift.Side, r => _list[r].id == _open ? OpenHeight(_list[r]) : 220, Row,
                _list.Count == 0 ? _others ? "Nobody else wears one." : _slot == GearSlot.Relic ? "Relics drop from bosses." : "None in your stash. Fights drop more." : null);
        }

        // ---------- one piece ----------

        /// <summary>What wearing this would mean, a line each.</summary>
        List<(string text, Color color)> Notes(GearItem it)
        {
            var list = new List<(string, Color)>();
            double gain = _fit.Gain(it);
            string why = _fit.Why(it);
            if (_fit.Worn(_slot) != it) list.Add(($"{GearFit.Words(gain)} for {Rift.First(_key)}{(why != null ? ": " + why : "")}", gain > GearFit.Near ? Rift.Better : gain < -GearFit.Near ? Rift.Bad : Rift.Text));
            foreach (var (good, text) in _fit.SetChanges(it, _slot)) list.Add((text, good ? Rift.Better : Rift.Bad));
            foreach (var x in StatWords.Special(_s, it)) list.Add((x, Rift.Good));
            if (it.Equipped)
                list.Add(_fit.Worn(_slot) is GearItem mine ? ($"{Rift.First(it.equippedBy)} gets the {StatWords.ShortName(mine)}.", Rift.Ask)
                    : ($"{Rift.Whose(it.equippedBy)} {StatWords.Slot(_slot)} slot will be empty.", Rift.Ask));
            return list;
        }

        static float NoteHeight(string text) => 48 * Mathf.Ceil(text.Length / 46f) + 10;
        float OpenHeight(GearItem it) => 220 + 224 + Notes(it).Sum(n => NoteHeight(n.text)) + 190;

        void Row(RectTransform cell, int i)
        {
            var it = _list[i];
            bool open = it.id == _open;
            var row = Rift.Panel(cell, open ? Rift.Raised : Rift.Box, "piece");
            row.rectTransform.Fill();
            row.Tappable(() => { _open = open ? null : it.id; _grid.Again(); });
            Rift.Piece(row.transform, it, 230);
            if (it.Equipped)
            {
                var face = Ui.Image(row.transform, Chrome.KeyRound(it.equippedBy), Color.white, "wearer");
                face.preserveAspect = true;
                face.rectTransform.At(1, 1, -60, -24, 110, 110);
                Rift.Words(row.transform, Rift.First(it.equippedBy), 36, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.At(1, 1, -10, -138, 210, 48);
            }
            else
            {
                double gain = _fit.Gain(it);
                Rift.Words(row.transform, GearFit.Words(gain), 40, gain > GearFit.Near ? Rift.Better : gain < -GearFit.Near ? Rift.Bad : Rift.Dim, TextAnchor.MiddleRight, true).rectTransform.At(1, 1, -26, -28, 250, 60);
                // Points down while the row is shut and up while it is open: there is more in here.
                var more = Ui.Image(row.transform, Art.Up, Rift.Dim, "more");
                more.rectTransform.AtC(1, 1, -52, -156, 40, 40);
                more.rectTransform.localScale = new Vector3(1, open ? 1 : -1, 1);
            }
            if (!open) return;
            float w = cell.rect.width;
            Rift.Words(row.transform, "With this on", Rift.Small, Rift.Dim).rectTransform.At(0, 1, 32, -218, 500, 44);
            Rift.Stats(row.transform, StatDetail.WithItem(_s, _key, it), Progression.TotalStats(_s, _key), 260, 32, w - 64, 60);
            float y = 440;
            foreach (var (text, color) in Notes(it))
            {
                float h = NoteHeight(text);
                Rift.Words(row.transform, text, 38, color).Fits().rectTransform.Strip(true, -y, h, 32);
                y += h;
            }
            bool swap = it.Equipped && _fit.Worn(_slot) != null;
            Rift.Main(row.transform, !it.Equipped ? "Wear" : swap ? $"Swap with {Rift.First(it.equippedBy)}" : $"Move to {Rift.First(_key)}", () => Wear(it, swap)).Rt().Strip(false, 26, 150, 32);
        }

        void Wear(GearItem it, bool swap)
        {
            var undo = new WornGear(_s);
            string from = it.equippedBy;
            if (!Chrome.Try(() => { if (it.Equipped) Progression.MoveGear(_s, it.id, _key, swap); else Progression.Equip(_s, it.id, _key); })) return;
            Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
            Rift.Close(_sheet);
            _done(string.IsNullOrEmpty(from) ? $"{StatWords.ShortName(it)} is on" : swap ? $"Swapped with {Rift.First(from)}" : $"Moved from {Rift.First(from)}", undo);
        }

        void TakeOff()
        {
            var worn = _fit.Worn(_slot);
            var undo = new WornGear(_s);
            if (!Chrome.Try(() => Progression.Equip(_s, worn.id, null))) return;
            Rift.Close(_sheet);
            _done($"{StatWords.ShortName(worn)} is in your stash", undo);
        }
    }

    /// <summary>One piece up close: how it rolled and what gold, cores and stones can still do for it.</summary>
    public sealed class ImproveSheet
    {
        readonly PlayerSave _s;
        readonly Action _changed;
        GearItem _it;
        Image _sheet;
        bool _cores;

        public ImproveSheet(PlayerSave s, GearItem it, Action changed) { _s = s; _it = it; _changed = changed; }

        void Close()
        {
            if (_cores) { _cores = false; Fill(); return; }
            Rift.Close(_sheet);
            _changed();
        }

        public void Open()
        {
            _sheet = Rift.Sheet("improve-gear", Close);
            Fill();
        }

        void Fill()
        {
            Rift.Reset(_sheet);
            var root = _sheet.transform;
            string on = _it.Equipped ? "on " + Rift.First(_it.equippedBy) : "in your stash";
            var worn = _it.Equipped ? Gear.Slots.Select(x => Progression.GearOf(_s, _it.equippedBy).FirstOrDefault(g => g.slot == x)).Where(g => g != null).ToList() : new List<GearItem>();
            Rift.Header(root, StatWords.ShortName(_it), $"{Gear.RarityNames[Mathf.Clamp(_it.rarity, 0, 3)]} {StatWords.Slot(_it.slot)}, {on}", Close, worn.Count > 1 ? 300 : 0);
            if (worn.Count > 1) { Step(root, worn, -182, -1); Step(root, worn, -32, 1); }

            var glow = Ui.Image(root, Art.Glow, ItemArt.Rarity(_it.rarity).WithA(0.35f), "glow");
            glow.rectTransform.AtC(0, 1, 190, -340, 620, 620);
            Rift.GearIcon(root, _it, 260).rectTransform.At(0, 1, Rift.Side, -206, 260, 260);
            var g = ItemRank.Of(_it);
            float x = Rift.Side + 300;
            if (g != ItemGrade.None) { Rift.Grade(root, g, x, -214, 118); x += 142; }
            Rift.Words(root, g == ItemGrade.None ? "No rank" : ItemRank.Words(g), 48, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, x, -214, 1080 - x - Rift.Side, 60);
            Rift.Words(root, g == ItemGrade.None ? "Commons have no extra stats to rank." : "How close its extra stats came to the best roll. Enhancing doesn't change it.", 36, Rift.Dim).Fits()
                .rectTransform.At(0, 1, x, -276, 1080 - x - Rift.Side, 180);

            float y = 500;
            foreach (var r in _it.subs)
            {
                var (_, max) = ItemRank.Range(r.stat);
                bool best = ItemRank.IsBest(r);
                Rift.Words(root, StatWords.Sub(r), 42, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, Rift.Side, -y, 600, 50);
                Rift.Words(root, best ? "Best possible" : "Best is " + StatWords.Value(r.stat, max), 36, best ? Rift.Ask : Rift.Dim, TextAnchor.MiddleRight).rectTransform.At(1, 1, -Rift.Side, -y, 400, 50);
                var back = Ui.Image(root, Art.Pixel, Palette.Hex("#2B2342"), "bar");
                back.rectTransform.Strip(true, -y - 54, 18, Rift.Side);
                var fill = Ui.Image(back.transform, Art.Pixel, ItemRank.Quality(r) >= 0.5 ? Rift.Ask : Palette.Hex("#8D7FA8"), "fill");
                fill.rectTransform.Fill();
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)(r.value / max)), 1);
                y += 90;
            }
            y += 60;
            var dock = Rift.Dock(root, 0, y);
            var view = Scroll.Make(dock, "upgrades", 0, 20, 0, 20);
            float h = _cores ? Cores(view.content) : Upgrades(view.content);
            view.content.sizeDelta = new Vector2(0, h);
        }

        void Step(Transform root, List<GearItem> worn, float x, int step) => Rift.Step(root, x, step, () => { _it = worn[(worn.IndexOf(_it) + step + worn.Count) % worn.Count]; _cores = false; Fill(); });

        /// <summary>"Crit 17.1% to 18.8%", or both lines when the piece has more than one main stat.</summary>
        string Next()
        {
            string now = StatWords.Main(_it, _it.enhance), then = StatWords.Main(_it, _it.enhance + 1);
            return now.Contains(",") ? $"{now}\nto {then}" : $"{now} to {then.Substring(then.LastIndexOf(' ') + 1)}";
        }

        float Upgrades(RectTransform c)
        {
            float y = 46;
            void Row(string title, string about, string button, bool can, string why, Action act, Color? lit = null)
            {
                var b = Rift.Setting(c, y, 158, title, about, button, can, act, lit ?? Rift.Text);
                b.SetEnabled(can, why);
                y += 166;
            }
            bool full = _it.enhance >= Gear.MaxEnhance;
            int cost = full ? 0 : Gear.EnhanceCost(_it);
            Row(full ? $"Enhanced to +{_it.enhance}" : $"Enhance to +{_it.enhance + 1}", full ? "As far as it goes" : Next(),
                full ? "Done" : $"Enhance\n{cost:N0} gold", !full && _s.gold >= cost, full ? "It can't go higher" : $"You have {_s.gold:N0} gold", () =>
                {
                    if (!Chrome.Try(() => Progression.Enhance(_s, _it.id))) return;
                    Sfx.Play(Sfx.Shield, 0.5f, 1.4f); Fill();
                });
            if (Infusion.CanInfuse(_it))
                Row(Infusion.IsInfused(_it) ? $"Infused with {_it.infusion}" : "Infuse", Infusion.IsInfused(_it) ? Infusion.EffectText(_it.infusion) : "Adds Ember, Frost or Storm to every hit",
                    Infusion.Kinds.Any(a => Infusion.Block(_s, _it, a) == null) ? "Choose" : "Needs a core", Infusion.Kinds.Any(a => Infusion.Block(_s, _it, a) == null), "Cores drop in breaches", () => { _cores = true; Fill(); });
            if (GearGrowth.Grows(_it))
            {
                string why = GearGrowth.Block(_s, _it);
                bool top = _it.stage >= GearGrowth.MaxStage;
                Row(top ? "Fully evolved" : $"Evolve to {GearGrowth.StageNames[_it.stage + 1]}",
                    top ? "As far as it goes" : _it.growXp < GearGrowth.NextThreshold(_it) ? $"Grows in fights: {_it.growXp} of {GearGrowth.NextThreshold(_it)}. Adds a stat" : "A stronger main stat and one new extra stat",
                    top ? "Done" : why == null || _it.growXp >= GearGrowth.NextThreshold(_it) ? $"Evolve\n{GearGrowth.StoneCost[_it.stage]} stone{(GearGrowth.StoneCost[_it.stage] > 1 ? "s" : "")}" : "Not ready", why == null, why, () =>
                    {
                        if (!Chrome.Try(() => GearGrowth.Evolve(_s, _it.id, new Rng(DateTime.UtcNow.Ticks & 0x7fffffff)))) return;
                        Sfx.Play(Sfx.Ult, 0.3f, 1.1f);
                        Chrome.Toast($"{StatWords.ShortName(_it)} is {GearGrowth.StageNames[_it.stage]}", Rift.Ask); Fill();
                    });
            }
            Row("Keep safe", "Stops it being sold. You can still wear it", _it.locked ? "On" : "Off", true, null, () => { if (Chrome.Try(() => Progression.ToggleLock(_s, _it.id))) Fill(); }, _it.locked ? Rift.Good : Rift.Dim);

            foreach (var x in StatWords.Special(_s, _it).Where(t => !Infusion.IsInfused(_it) || !t.StartsWith(_it.infusion + ":"))) y = Line(c, x, y, Rift.Good);
            string end = _it.Equipped ? "To sell it, take it off first." : null;
            if (_it.slot == GearSlot.Weapon)
            {
                string held = _it.Equipped && GameData.Hunters.TryGetValue(_it.equippedBy, out var hunter) ? $"{Rift.First(_it.equippedBy)} still fights with their own {hunter.weapon.ToLowerInvariant()}." : "Hunters still fight with their own.";
                end = $"Weapons add stats. {held} {end}";
            }
            if (end != null) y = Line(c, end, y + 10, Rift.Dim);
            return y + 40;
        }

        static float Line(RectTransform c, string text, float y, Color color)
        {
            float h = 48 * Mathf.Ceil(text.Length / 46f) + 14;
            Rift.Words(c, text, 38, color).Fits().rectTransform.Strip(true, -y, h, Rift.Side);
            return y + h;
        }

        /// <summary>The three cores, in place of the upgrades. Each says what it does and what it replaces.</summary>
        float Cores(RectTransform c)
        {
            Rift.Head(c, Infusion.IsInfused(_it) ? $"Replace {_it.infusion} with" : "Infuse with", 56, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -20, 80, Rift.Side);
            float y = 116;
            foreach (var a in Infusion.Kinds)
            {
                var kind = a;
                string why = Infusion.Block(_s, _it, a);
                var b = Rift.Setting(c, y, 180, $"{a}, {Infusion.Cores(_s, a)} core{(Infusion.Cores(_s, a) == 1 ? "" : "s")}", Infusion.EffectText(a), _it.infusion == a ? "On now" : why == null ? "Use 1 core" : "Needs one", why == null, () =>
                {
                    if (!Chrome.Try(() => Infusion.Infuse(_s, _it.id, kind))) return;
                    Sfx.Play(Sfx.Shield, 0.6f, 1.2f); _cores = false; Fill();
                }, Rift.Text);
                b.SetEnabled(why == null, why);
                y += 190;
            }
            Rift.Button(c, "Back", Close).Rt().Strip(true, -y, 132, Rift.Side);
            return y + 170;
        }
    }
}
