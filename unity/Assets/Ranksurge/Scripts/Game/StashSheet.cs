using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Everything nobody is wearing, sorted by rank or by one stat. A green arrow marks the best upgrade somebody could put
    /// on. A tap says who a piece would help, and sells it or puts it on.
    /// </summary>
    public sealed class StashSheet
    {
        static readonly SubStat[] Stats = { SubStat.AtkPct, SubStat.HpPct, SubStat.DefPct, SubStat.Spd, SubStat.Crit };
        readonly PlayerSave _s;
        readonly string _key;
        readonly Action<string, WornGear> _done;
        Image _sheet;
        GearItem _piece;
        /// <summary>-1 by rank, else an index into Stats.</summary>
        int _sort = -1;
        GearSlot? _slot;
        bool _touched;
        string _said;
        Sale _sale;
        Dictionary<GearItem, List<string>> _best;

        /// <param name="key">The hunter whose gear screen this is over, or null.</param>
        /// <param name="done">Called on the way out when something changed: what to say, and how to undo it.</param>
        public StashSheet(PlayerSave s, string key, Action<string, WornGear> done) { _s = s; _key = key; _done = done; }

        void Close()
        {
            if (_piece != null) { _piece = null; Fill(); return; }
            Rift.Close(_sheet);
            if (_touched) _done?.Invoke(null, null);
        }

        public void Open()
        {
            _sheet = Rift.Sheet("stash", Close);
            Fill();
        }

        void Fill()
        {
            Rift.Reset(_sheet);
            if (_piece != null) { Piece(_piece); return; }
            var root = _sheet.transform;
            _best = Selling.BestUpgrades(_s);
            int have = Progression.StashCount(_s);
            bool near = have >= Progression.StashWarnAt;
            Rift.Header(root, "Stash", $"{have} of {Progression.StashLimit}{(have >= Progression.StashLimit ? ", full" : near ? ", nearly full" : "")}", Close, 0, near ? Rift.Ask : Rift.Dim);

            var names = new List<string> { "Rank" }; names.AddRange(Stats.Select(StatWords.Name));
            float total = names.Sum(n => n.Length + 4f), room = 1080 - 64 - 5 * 10, x = 32;
            for (int i = 0; i < names.Count; i++)
            {
                int k = i - 1; float w = room * (names[i].Length + 4f) / total;
                Rift.Choice(root, names[i], _sort == k, () => { _sort = k; Fill(); }, 36).Rt().At(0, 1, x, -192, w, 116);
                x += w + 10;
            }
            float cell = (1080 - 64) / 8f;
            for (int i = 0; i <= Gear.Slots.Length; i++)
            {
                GearSlot? slot = i == 0 ? (GearSlot?)null : Gear.Slots[i - 1];
                bool on = _slot == slot;
                var tab = Ui.Image(root, Art.Pixel, on ? Rift.Ask.WithA(0.3f) : Color.clear, "slot-" + (slot?.ToString() ?? "all"));
                tab.rectTransform.At(0, 1, 32 + i * cell, -322, cell, 124);
                tab.Tappable(() => { _slot = slot; Fill(); });
                if (on) Ui.Image(tab.transform, Art.Pixel, Rift.Ask, "on").rectTransform.Strip(false, 0, 6);
                if (slot == null) Rift.Words(tab.transform, "All", 40, Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Fill();
                else
                {
                    var icon = Ui.Image(tab.transform, Icons.Slot(slot.Value), Color.white, "icon");
                    icon.preserveAspect = true;
                    icon.rectTransform.Fill(18, 18, 18, 18);
                }
            }

            double Roll(GearItem g) => _sort < 0 ? 0 : g.subs.Where(r => r.stat == Stats[_sort]).Select(r => r.value).DefaultIfEmpty(0).Max();
            var list = _s.inventory.Where(g => !g.Equipped && (_slot == null || g.slot == _slot) && (_sort < 0 || Roll(g) > 0))
                .OrderByDescending(Roll).ThenByDescending(g => ItemRank.Of(g)).ThenByDescending(ItemRank.Quality).ThenByDescending(g => g.itemLevel).ToList();
            string pieces = $"{list.Count} {(_slot == null ? "piece" : StatWords.Slot(_slot.Value))}{(list.Count == 1 || _slot == GearSlot.Boots || _slot == GearSlot.Armor ? "" : _slot == GearSlot.Accessory ? "" : "s")}";
            if (_slot == GearSlot.Accessory) pieces = $"{list.Count} accessor{(list.Count == 1 ? "y" : "ies")}";
            Rift.Words(root, _sort < 0 ? pieces : $"{pieces} with extra {StatWords.Name(Stats[_sort]).ToLowerInvariant()}", 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 32, -456, 600, 60);
            if (_best.Count > 0)
            {
                var up = Ui.Image(root, Art.Up, Rift.Better, "arrow");
                up.rectTransform.At(1, 1, -478, -468, 36, 36);
                Rift.Words(root, "Best upgrade for someone", 34, Rift.Dim, TextAnchor.MiddleRight).Fits().rectTransform.At(1, 1, -32, -456, 436, 60);
            }

            float foot = _sale != null ? 380 : 230;
            var view = Scroll.Make((RectTransform)root, "stash-list", 0, foot, 0, 526);
            LazyGrid.On(view, list.Count, 4, 16, 32, _ => 270, (c, i) => Tile(c, list[i], _sort < 0 ? null : "+" + StatWords.Value(Stats[_sort], Roll(list[i]))), list.Count == 0 ? "Nothing here. Fights drop more." : null);

            if (_sale != null)
            {
                Rift.Head(root, _said, 52, Rift.Text, TextAnchor.MiddleLeft).Fits(34).rectTransform.At(0, 0, Rift.Side, 232, Rift.Wide - 210, 120);
                Rift.Button(root, "Undo", UndoSale).Rt().At(1, 0, -Rift.Side, 234, 190, 116);
            }
            bool relics = _slot == GearSlot.Relic;
            int spare = relics ? 0 : _s.inventory.Count(g => Selling.Spare(g) && (_slot == null || g.slot == _slot));
            if (have == 0)
            {
                // Nothing to sort or sell yet: the way to get some is the button.
                if (HomeScreen.NextFight(_s, out int d, out int b, out var tier))
                    Rift.Main(root, "Next fight", () => { Rift.Close(_sheet); App.I.Show(new FightScreen(d, b, tier)); }, "Fights drop gear").Rt().Strip(false, 40, 164, Rift.Side);
                return;
            }
            var sell = Rift.Main(root, "Sell spare gear", () => new SellSheet(_s, _slot, Sold).Open());
            sell.Rt().Strip(false, 40, 164, Rift.Side);
            if (spare == 0) sell.Off(relics ? "Relics always stay" : "Everything here is kept safe or special");
        }

        void Tile(RectTransform cell, GearItem it, string value)
        {
            var bg = Rift.GearTile(cell, it, 160, value);
            bg.rectTransform.Fill();
            bg.Tappable(() => { _piece = it; Fill(); });
            if (_best.ContainsKey(it)) Ui.Image(bg.transform, Art.Up, Rift.Better, "arrow").rectTransform.At(1, 1, -14, -14, 40, 40);
        }

        void Sold(Sale sale)
        {
            _touched = true; _sale = sale; _piece = null;
            _said = $"Sold {sale.items.Count} piece{(sale.items.Count == 1 ? "" : "s")} for {sale.gold:N0} gold";
            Fill();
        }

        void UndoSale()
        {
            var sale = _sale;
            if (!Chrome.Try(() => Selling.Undo(_s, sale))) return;
            _sale = null;
            Fill();
        }

        // ---------- one piece ----------

        void Piece(GearItem it)
        {
            var root = _sheet.transform;
            Rift.Header(root, StatWords.ShortName(it), $"{Gear.RarityNames[Mathf.Clamp(it.rarity, 0, 3)]} {StatWords.Slot(it.slot)}, in your stash", Close);
            var top = Rift.Panel(root, Rift.Box, "piece");
            top.rectTransform.Strip(true, -200, 220, Rift.Side);
            Rift.Piece(top.transform, it, 26);
            var main = StatWords.Adds(it);
            var notes = StatWords.Special(_s, it);
            Rift.Words(root, main + (notes.Count > 0 ? "\n" + string.Join("\n", notes) : ""), 40, Rift.Text).Fits().rectTransform.Strip(true, -440, notes.Count > 0 ? 190 : 56, Rift.Side);

            float y = notes.Count > 0 ? 650 : 520;
            // The hunter this was opened for comes first, then whoever gains most.
            var who = Progression.RosterKeys(_s).Select(k => (key: k, gain: new GearFit(_s, k).Gain(it))).Where(x => x.gain > GearFit.Near || x.key == _key)
                .OrderByDescending(x => x.key == _key).ThenByDescending(x => x.gain).ToList();
            Rift.Head(root, who.Any(x => x.gain > GearFit.Near) ? "Who it helps" : "Nobody needs it now", 58, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y, 80, Rift.Side);
            var view = Scroll.Make((RectTransform)root, "who", 0, 230, 0, y + 96);
            // A piece can raise every stat and still be worse, because it breaks a set: say so.
            var sets = who.Select(x => new GearFit(_s, x.key).SetChanges(it, it.slot).OrderBy(c => c.good).Select(c => ((bool good, string text)?)c).FirstOrDefault()).ToList();
            LazyGrid.On(view, who.Count, 1, 12, Rift.Side, i => sets[i] != null ? 208 : 160, (cell, i) =>
            {
                var (key, gain) = who[i];
                var row = Rift.Panel(cell, Rift.Box, "who-" + key);
                row.rectTransform.Fill();
                var face = Ui.Image(row.transform, Chrome.KeyRound(key), Color.white, "face");
                face.preserveAspect = true;
                face.rectTransform.At(0, 0.5f, 22, 0, 116, 116);
                Rift.Words(row.transform, Rift.First(key), 44, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, 164, -22, 440, 58);
                Rift.Words(row.transform, Gains(key, it, gain), 36, gain > GearFit.Near ? Rift.Better : gain < -GearFit.Near && sets[i] == null ? Rift.Bad : Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 164, -82, cell.rect.width - 164 - 240, 52);
                if (sets[i] is (bool good, string text)) Rift.Words(row.transform, text.Split(':')[0], 36, good ? Rift.Better : Rift.Bad, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 164, -134, cell.rect.width - 164 - 240, 52);
                Rift.Button(row.transform, "Wear", () => Wear(it, key), 40, Rift.Ink).Rt().At(1, 0.5f, -20, 0, 196, 116);
            });

            float third = (Rift.Wide - 40) / 3;
            Rift.Button(root, "Improve", () => new ImproveSheet(_s, it, () => { _touched = true; Fill(); }).Open(), 38).Rt().At(0, 0, Rift.Side, 60, third, 132);
            Rift.Button(root, it.locked ? "Kept safe" : "Keep safe", () => { if (Chrome.Try(() => Progression.ToggleLock(_s, it.id))) Fill(); }, 38, null, it.locked ? Rift.Good : Rift.Text).Rt().At(0.5f, 0, 0, 60, third, 132);
            var sell = Rift.Button(root, $"Sell for\n{Gear.SalvageValue(it):N0} gold", () => SellOne(it), 38);
            sell.Rt().At(1, 0, -Rift.Side, 60, third, 132);
            sell.SetEnabled(!it.locked, "It is kept safe. Turn that off to sell it");
        }

        string Gains(string key, GearItem it, double gain)
        {
            var was = StatDetail.Values(Progression.TotalStats(_s, key)); var with = StatDetail.Values(StatDetail.WithItem(_s, key, it));
            var moved = Enumerable.Range(0, 5).Where(i => Math.Abs(with[i] - was[i]) >= (i == 4 ? 0.0005 : 0.5)).ToList();
            // Room for three: what goes down is never the part left out.
            if (moved.Count > 3) moved = moved.OrderBy(i => with[i] > was[i]).Take(3).OrderBy(i => i).ToList();
            return moved.Count == 0 ? GearFit.Words(gain) : string.Join(", ", moved.Select(i => $"{StatWords.Names[i]}\u00A0{StatDetail.FormatDelta(i, with[i] - was[i])}"));
        }

        void Wear(GearItem it, string key)
        {
            var undo = new WornGear(_s);
            if (!Chrome.Try(() => Progression.Equip(_s, it.id, key))) return;
            Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
            Rift.Close(_sheet);
            _done?.Invoke($"{Rift.First(key)} has the {StatWords.ShortName(it)}", undo);
        }

        /// <summary>One piece goes at once with an Undo. Special gear can't be found again, so that asks first.</summary>
        void SellOne(GearItem it)
        {
            void Go()
            {
                Sale sale = null;
                if (Chrome.Try(() => sale = Selling.Sell(_s, new[] { it }))) Sold(sale);
            }
            if (Progression.IsSpecial(it)) Chrome.Dialog($"Sell {it.name}?", "It is a special piece, and special pieces are hard to find again.", "Sell it", Go, "Keep it");
            else Go();
        }
    }

    /// <summary>
    /// Selling many at once: tap a rank and it goes with everything below it. The bars and the button count along, and what
    /// anyone could use stays. The same choices can run on new drops.
    /// </summary>
    public sealed class SellSheet
    {
        static readonly SubStat[] Stats = { SubStat.AtkPct, SubStat.HpPct, SubStat.DefPct, SubStat.Spd, SubStat.Crit };
        readonly PlayerSave _s;
        readonly Action<Sale> _sold;
        readonly Action _closed;
        readonly SellRule _rule;
        Dictionary<GearItem, List<string>> _best;
        Image _sheet;
        bool _look;
        Sale _sale;

        /// <param name="slot">Only this kind of piece, or null for all.</param>
        /// <param name="sold">Gets the sale, which can be undone. Left out, this sheet says what was sold and offers the Undo itself.</param>
        /// <param name="closed">Called when the sheet closes, whatever happened.</param>
        public SellSheet(PlayerSave s, GearSlot? slot, Action<Sale> sold = null, Action closed = null)
        {
            _s = s; _sold = sold; _closed = closed;
            // Start from the rule already running on drops, so the two never disagree without the player seeing it.
            _rule = Selling.DropRule(s) ?? new SellRule();
            if (slot != null && slot != GearSlot.Relic) _rule.slot = slot;
            _best = Selling.BestUpgrades(s, true);
        }

        void Close()
        {
            if (_look) { _look = false; Fill(); return; }
            Rift.Close(_sheet);
            _closed?.Invoke();
        }

        public void Open()
        {
            _sheet = Rift.Sheet("sell-gear", Close);
            Fill();
        }

        void Fill()
        {
            Rift.Reset(_sheet);
            var root = _sheet.transform;
            if (_sale != null) { Gone(root); return; }
            Rift.Header(root, "Sell spare gear", "Worn, safe and special gear always stays", Close);
            var go = Selling.List(_s, _rule, _best);
            if (_look) Look(root, go); else Choices(root, go);
            Rift.Button(root, _look ? "Back to choices" : "See what goes", () => { _look = !_look; Fill(); }).Rt().Strip(false, 226, 132, Rift.Side);
            var sell = Rift.Main(root, go.Count == 0 ? "Nothing to sell" : $"Sell {go.Count} piece{(go.Count == 1 ? "" : "s")}", () => Sell(go), go.Count == 0 ? null : $"+{go.Sum(Gear.SalvageValue):N0} gold");
            sell.Rt().Strip(false, 40, 164, Rift.Side);
            if (go.Count == 0) sell.Off("Pick a higher rank to sell more");
        }

        void Choices(Transform root, List<GearItem> go)
        {
            var view = Scroll.Make((RectTransform)root, "sell-choices", 0, 376, 0, 186);
            var c = view.content;
            string only = Selling.Where(_rule);
            string what = _rule.upTo == ItemGrade.None ? "Selling nothing" : _rule.upTo == ItemGrade.S ? "Selling every rank" : _rule.upTo == ItemGrade.D ? "Selling rank D" : $"Selling rank {_rule.upTo} and below";
            Rift.Head(c, what + (only == "" ? "" : ", " + only), 58, Rift.Text, TextAnchor.MiddleLeft).Fits(36).rectTransform.Strip(true, -4, 70, Rift.Side);
            Rift.Words(c, "Tap a rank. It and everything below it goes.", 38, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -74, 50, Rift.Side);

            var spare = _s.inventory.Where(g => Selling.Spare(g) && (_rule.rarities & (1 << Mathf.Clamp(g.rarity, 0, 3))) != 0 && _rule.SlotOn(g.slot)).GroupBy(ItemRank.ForSelling).ToDictionary(g => g.Key, g => g.Count());
            var gone = go.GroupBy(ItemRank.ForSelling).ToDictionary(g => g.Key, g => g.Count());
            int most = Mathf.Max(1, spare.Values.DefaultIfEmpty(1).Max());
            float w = (Rift.Wide - 4 * 20) / 5;
            for (int i = 0; i < ItemRank.All.Length; i++)
            {
                var g = ItemRank.All[i];
                int all = spare.TryGetValue(g, out var n) ? n : 0, out_ = gone.TryGetValue(g, out var m) ? m : 0;
                bool sells = g <= _rule.upTo;
                var col = Ui.Image(c, Art.Pixel, Color.clear, "rank-" + g);
                col.rectTransform.At(0, 1, Rift.Side + i * (w + 20), -140, w, 390);
                col.Tappable(() => { _rule.upTo = _rule.upTo == g ? g - 1 : g; Fill(); });
                float h = 14 + 206f * all / most;
                var bar = Ui.Image(col.transform, Art.Pixel, Palette.Hex("#4A4060"), "all");
                bar.rectTransform.At(0.5f, 0, 0, 156, w, h);
                // Only the part that really goes is lit: kept upgrades show as the dark rest of the bar.
                if (sells && out_ > 0) Ui.Image(col.transform, Art.Pixel, Rift.Ask, "goes").rectTransform.At(0.5f, 0, 0, 156, w, Mathf.Max(8, h * out_ / Mathf.Max(1, all)));
                Rift.Grade(col.transform, g, w / 2 - 44, -390 + 146, 88);
                Rift.Words(col.transform, sells ? $"Sell {out_}" : $"Keep {all}", 38, sells ? Rift.Ask : Rift.Dim, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 4, 50);
            }

            float y = 560;
            Rift.Setting(c, y, 140, "Keep each hunter's best upgrade", "Even if its rank is low", _rule.keepUpgrades ? "On" : "Off", _rule.keepUpgrades, () => { _rule.keepUpgrades = !_rule.keepUpgrades; Fill(); });
            y += 164;
            Rift.Setting(c, y, 140, "Keep enhanced gear", "Anything at +1 or higher", _rule.keepEnhanced ? "On" : "Off", _rule.keepEnhanced, () => { _rule.keepEnhanced = !_rule.keepEnhanced; Fill(); });
            y += 164;
            y = Chips(c, y, "Kinds to sell", null, SellRule.Slots.Select(x => Gear.SlotName(x)).ToArray(), i => _rule.SlotOn(SellRule.Slots[i]), i => { _rule.SetSlot(SellRule.Slots[i], !_rule.SlotOn(SellRule.Slots[i])); Fill(); });
            y = Chips(c, y, "Keep the best rolls of", "Stays if that stat rolled as high as it can", Stats.Select(StatWords.Name).ToArray(), i => (_rule.keepStats & (1 << (int)Stats[i])) != 0, i => { _rule.keepStats ^= 1 << (int)Stats[i]; Fill(); });
            // A stash of nothing but Legendaries has no use for this choice.
            if (_s.inventory.Where(Selling.Spare).Select(g => g.rarity).Distinct().Count() > 1 || _rule.rarities != 15)
                y = Chips(c, y, "Rarities to sell", null, Gear.RarityNames, i => (_rule.rarities & (1 << i)) != 0, i => { _rule.rarities ^= 1 << i; Fill(); });
            // Changing the choices above never changes what drops do until the player says so here.
            var drops = Selling.DropRule(_s); bool same = Selling.Same(_rule, drops);
            var auto = Rift.Setting(c, y, 160, "Do this to new drops too", drops != null && !same ? $"New drops still follow: {Selling.Describe(drops)}" : "Sells them as they drop, by these rules",
                same ? "On" : drops != null ? "Update" : "Off", drops != null, () => { if (same) Drops(null); else AskDrops(); });
            if (!same) auto.SetEnabled(_rule.Sells, "Pick what to sell first");
            y += 180;
            if (drops != null && !same)
            {
                Rift.Button(c, "Stop selling new drops", () => Drops(null), 40).Rt().Strip(true, -y, 116, Rift.Side);
                y += 136;
            }
            c.sizeDelta = new Vector2(0, y);
        }

        void Drops(SellRule rule) { if (Chrome.Try(() => Selling.SetDropRule(_s, rule))) Fill(); }

        /// <summary>A drop sold on the way in can't be bought back, so Legendaries only go when the player says so.</summary>
        void AskDrops()
        {
            const int legendary = 1 << 3;
            int rest = _rule.rarities & ~legendary;
            var now = Selling.DropRule(_s);
            if ((_rule.rarities & legendary) == 0 || now != null && (now.rarities & legendary) != 0) { Drops(_rule); return; }
            void Only(int rarities)
            {
                int was = _rule.rarities;
                _rule.rarities = rarities; Drops(_rule); _rule.rarities = was;
                Fill();
            }
            Chrome.Dialog("Sell new Legendaries too?", $"{Selling.Describe(_rule)}. New drops sell at once, with no undo.", rest != 0 ? "Keep Legendaries" : "Keep them", () => { if (rest != 0) Only(rest); },
                "Sell them too", () => Only(_rule.rarities));
        }

        /// <summary>After a sale with no page of its own to go back to.</summary>
        void Gone(Transform root)
        {
            var sale = _sale;
            Rift.Header(root, $"Sold {sale.items.Count} piece{(sale.items.Count == 1 ? "" : "s")}", $"+{sale.gold:N0} gold", Close, 0, Rift.Ask);
            Rift.Words(root, "Changed your mind? Undo brings every piece back.", 42, Rift.Dim).rectTransform.Strip(true, -220, 120, Rift.Side);
            Rift.Button(root, "Undo", () => { if (Chrome.Try(() => Selling.Undo(_s, sale))) { _sale = null; Fill(); } }).Rt().Strip(false, 226, 132, Rift.Side);
            Rift.Main(root, "Done", Close).Rt().Strip(false, 40, 164, Rift.Side);
        }

        /// <summary>A chip's share of its row: by its letters, with W and M as wide as they are.</summary>
        static float Room(string name) => name.Length + 4f + name.Count(x => "WMwm".IndexOf(x) >= 0) * 0.8f;

        static float Chips(Transform c, float y, string title, string about, string[] names, Func<int, bool> on, Action<int> tap)
        {
            Rift.Words(c, title, 44, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.Strip(true, -y, 56, Rift.Side);
            if (about != null) Rift.Words(c, about, 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y - 56, 48, Rift.Side);
            float top = y + (about != null ? 114 : 66), total = names.Sum(Room), room = Rift.Wide - 10 * (names.Length - 1), x = Rift.Side;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i; float w = room * Room(names[i]) / total;
                Rift.Choice(c, names[i], on(i), () => tap(k), 34).Rt().At(0, 1, x, -top, w, 116);
                x += w + 10;
            }
            return top + 146;
        }

        /// <summary>Exactly what would go. A tap keeps one safe.</summary>
        void Look(Transform root, List<GearItem> go)
        {
            var list = go.OrderByDescending(ItemRank.ForSelling).ThenByDescending(ItemRank.Quality).ToList();
            Rift.Words(root, list.Count == 0 ? "Nothing would go." : "Highest ranks first. Tap a piece to keep it safe.", 38, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -192, 56, Rift.Side);
            var view = Scroll.Make((RectTransform)root, "sell-list", 0, 376, 0, 262);
            LazyGrid.On(view, list.Count, 5, 16, Rift.Side, _ => 232, (cell, i) =>
            {
                var it = list[i];
                var bg = Rift.GearTile(cell, it, 126);
                bg.rectTransform.Fill();
                bg.Tappable(() => { if (Chrome.Try(() => Progression.ToggleLock(_s, it.id))) { Chrome.Toast($"{StatWords.ShortName(it)} is kept safe"); Fill(); } });
            });
        }

        void Sell(List<GearItem> go)
        {
            Sale sale = null;
            if (!Chrome.Try(() => sale = Selling.Sell(_s, go))) return;
            Sfx.Play(Sfx.Shield, 0.5f, 0.9f);
            if (_sold == null) { _sale = sale; _look = false; Fill(); return; }
            Rift.Close(_sheet);
            _closed?.Invoke();
            _sold(sale);
        }
    }
}
