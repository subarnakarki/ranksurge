using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Painted icons for gear, one per base item type, in Resources/Art/Items.</summary>
    public static class ItemArt
    {
        static readonly string[] Bases =
        {
            "Dagger", "Longsword", "Katana", "War Lance", "Rune Staff", "Gauntlets", "Storm Bow", "Chain Blade",
            "Hunter Coat", "Breach Plate", "Shade Cloak", "Raid Vest",
            "Mana Ring", "Rift Amulet", "Echo Earring", "Guild Sigil",
        };

        /// <summary>Item names end with their base type ("Tempered Katana", "Moonfang's Katana").</summary>
        public static string BaseOf(GearItem it)
        {
            if (it?.name == null) return null;
            foreach (var b in Bases) if (it.name.EndsWith(b, StringComparison.Ordinal)) return b;
            return null;
        }

        public static Sprite Icon(GearItem it)
        {
            // Echo-forged signature pieces get a literal icon of the named item
            // (Hive Knight's Crest = crested helm, Eclipse Fang = fang, ...).
            var forged = Icons.Get("forged-" + Icons.Slug(it?.name ?? ""));
            if (forged != null) return forged;
            var b = BaseOf(it);
            return b == null ? null : Art.Painted("Items/" + b.ToLowerInvariant().Replace(' ', '-'));
        }

        public static Color Rarity(int r) => Palette.Hex(Gear.RarityColors[Mathf.Clamp(r, 0, 3)]);

        /// <summary>Rarity first (Legendary on top), then the stronger item.</summary>
        public static IEnumerable<GearItem> ByRarity(IEnumerable<GearItem> items) =>
            items.OrderByDescending(g => g.rarity).ThenByDescending(g => g.itemLevel).ThenByDescending(g => g.enhance).ThenByDescending(Gear.ItemScore);

        /// <summary>Main stat change if this item replaced the current one (green up, red down).</summary>
        public static string Diff(GearItem item, GearItem current)
        {
            var a = Gear.ItemStats(item);
            var b = current != null ? Gear.ItemStats(current) : new StatBlock();
            var parts = new List<string>();
            void P(string n, double d, bool pct = false)
            {
                if (Math.Abs(d) < 1e-6) return;
                string v = pct ? (d * 100).ToString("+0.#;-0.#") + "%" : d.ToString("+0;-0");
                parts.Add($"<color={(d > 0 ? "#4ADE80" : "#F87171")}>{v} {n}</color>");
            }
            P("HP", a.hp - b.hp); P("ATK", a.atk - b.atk); P("DEF", a.def - b.def); P("SPD", a.spd - b.spd); P("CRIT", a.crit - b.crit, true);
            return parts.Count == 0 ? "<color=#B9B2A6>same main stats</color>" : string.Join("  ", parts);
        }
    }

    /// <summary>A square gear tile: rarity frame and glow, the item's icon, +enhance and item level, and who wears it.</summary>
    public static class ItemTile
    {
        public static Image Make(Transform parent, GearItem it, float size, string viewer = null, bool focused = false)
        {
            var rc = ItemArt.Rarity(it.rarity);
            var bg = Ui.Panel(parent, Color.Lerp(new Color(0.06f, 0.065f, 0.09f, 0.97f), rc, 0.16f), "item-" + it.id);
            var glow = Ui.Image(bg.transform, Art.Glow, rc.WithA(it.rarity >= 2 ? 0.55f : 0.3f), "glow");
            glow.rectTransform.Fill(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.04f);
            if (it.rarity == 3) glow.gameObject.AddComponent<Pulse>();
            if (it.stage > 0)
            {
                // Evolved gear burns brighter with each stage: a gold ring that grows and pulses.
                var evo = Ui.Image(bg.transform, Art.RingTex != null ? Art.S(Art.RingTex) : Art.CircleRing, Palette.Gold.WithA(0.25f + 0.2f * it.stage), "evolved");
                evo.material = Art.Additive;
                evo.rectTransform.Fill(-size * 0.05f * it.stage, -size * 0.05f * it.stage, -size * 0.05f * it.stage, -size * 0.05f * it.stage);
                evo.gameObject.AddComponent<Pulse>();
            }
            var icon = Ui.Image(bg.transform, ItemArt.Icon(it), Color.white, "icon");
            if (icon.sprite != null) { icon.preserveAspect = true; icon.rectTransform.Fill(size * 0.09f, size * 0.09f, size * 0.09f, size * 0.09f); }
            else
            {
                // No painted base art (helm/boots/ring/relic pieces): the slot's custom icon.
                icon.sprite = Icons.Slot(it.slot); icon.color = Color.white; icon.preserveAspect = true;
                icon.rectTransform.Fill(size * 0.12f, size * 0.12f, size * 0.12f, size * 0.12f);
            }
            // Set + rarity badges, bottom-left, so a tile reads at a glance.
            var set = GearSets.Get(it.set);
            if (set != null && size >= 100)
            {
                var sb = Ui.Image(bg.transform, Icons.Set(set.id), Color.white, "set-badge");
                sb.preserveAspect = true;
                sb.rectTransform.At(0, 0, 4, 4, size * 0.3f, size * 0.3f);
            }
            if (size >= 100)
            {
                var rb = Ui.Image(bg.transform, Icons.Rarity(it.rarity), Color.white, "rarity-badge");
                rb.preserveAspect = true;
                rb.rectTransform.At(1, 1, -4, -4, size * 0.26f, size * 0.26f);
            }
            if (Infusion.IsInfused(it))
            {
                // An infused weapon carries a glowing gem of its type on its left edge.
                var tc = Palette.Hex(Affinities.Hex(it.infusion));
                var gem = Ui.Image(bg.transform, Art.Glow, tc.WithA(0.9f), "infusion-glow");
                gem.material = Art.Additive;
                gem.rectTransform.AtC(0, 0.5f, size * 0.1f, 0, size * 0.34f, size * 0.34f);
                var core = Ui.Image(bg.transform, Art.Diamond, tc, "infusion");
                core.rectTransform.AtC(0, 0.5f, size * 0.1f, 0, size * 0.14f, size * 0.14f);
            }
            if (Resonance.Get(it.duo) != null)
            {
                // A duo half shows a linked pair of rings on its right edge.
                var pink = Palette.Hex("#F9A8D4");
                for (int k = 0; k < 2; k++)
                {
                    var link = Ui.Image(bg.transform, Art.CircleRing, k == it.duoHalf ? pink : pink.WithA(0.45f), "duo-link");
                    link.rectTransform.AtC(1, 0.5f, -size * 0.1f, (k == 0 ? 1 : -1) * size * 0.06f, size * 0.15f, size * 0.15f);
                }
            }
            if (it.locked && size >= 100)
            {
                // A small gold padlock, top-left: a shackle ring over a rounded body.
                var shackle = Ui.Image(bg.transform, Art.CircleRing, Palette.Gold, "lock-shackle");
                shackle.rectTransform.At(0, 1, size * 0.07f, -size * 0.04f, size * 0.13f, size * 0.13f);
                var body = Ui.Panel(bg.transform, Palette.Gold, "lock");
                body.rectTransform.At(0, 1, size * 0.04f, -size * 0.12f, size * 0.19f, size * 0.14f);
            }
            bool mine = viewer != null && it.equippedBy == viewer;
            var frame = Ui.Image(bg.transform, Art.GlassEdge, mine ? Palette.Gold : rc, "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            if (mine || focused)
            {
                var frame2 = Ui.Image(bg.transform, Art.GlassEdge, mine ? Palette.Gold : Color.white.WithA(0.85f), "frame2");
                frame2.rectTransform.Fill(-6, -6, -6, -6);
            }
            bool small = size < 100;
            if (it.enhance > 0 && !small)
            {
                var e = Ui.Text(bg.transform, "+" + it.enhance, (int)(size * 0.17f), Palette.TextMain, TextAnchor.UpperLeft, true).Outlined(Color.black, 2);
                e.rectTransform.Fill(size * 0.07f, 0, 0, size * 0.04f);
            }
            if (!small)
            {
                var lv = Ui.Text(bg.transform, "iLv " + it.itemLevel, (int)(size * 0.12f), Palette.TextDim, TextAnchor.LowerRight, true).Outlined(Color.black, 2);
                lv.rectTransform.Fill(0, size * 0.04f, size * 0.08f, 0);
            }
            if (mine)
            {
                var tag = Ui.Image(bg.transform, Art.Pill, Palette.Gold, "worn");
                tag.rectTransform.At(1, 1, 4, 6, size * 0.5f, size * 0.2f);
                var t = Ui.Text(tag.transform, "ON", (int)(size * 0.12f), Palette.GoldInk, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
            }
            else if (it.Equipped)
            {
                var ring = Ui.Image(bg.transform, Art.Circle, Chrome.KeyColor(it.equippedBy), "wearer");
                ring.rectTransform.At(0, 0, -4, -4, size * 0.34f, size * 0.34f);
                var pic = Ui.Image(ring.transform, Chrome.KeyRound(it.equippedBy), Color.white, "pic");
                pic.preserveAspect = true; pic.rectTransform.Fill(3, 3, 3, 3);
            }
            return bg;
        }

        /// <summary>
        /// Makes a tile open the item details screen for items[index], stepping through the rest. Tiles of 100 px
        /// and up get a small details badge on their bottom edge so they read as tappable.
        /// </summary>
        public static void Tappable(Image tile, IList<GearItem> items, int index, bool badge = true)
        {
            tile.Tappable(() => ItemDetail.Open(items, index));
            float size = tile.rectTransform.rect.width > 0 ? tile.rectTransform.rect.width : tile.rectTransform.sizeDelta.x;
            if (!badge || size < 100) return;
            var disc = Ui.Image(tile.transform, Art.Circle, Palette.NavyDeep.WithA(0.92f), "details-badge");
            disc.rectTransform.AtC(0.5f, 0, 0, 0, size * 0.24f, size * 0.24f);
            disc.raycastTarget = false;
            var ring = Ui.Image(disc.transform, Art.CircleRing, Palette.Gold.WithA(0.8f), "ring");
            ring.rectTransform.Fill();
            ring.raycastTarget = false;
            var icon = Ui.Image(disc.transform, Icons.Get("line-item-details"), Palette.GoldLight, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Fill(size * 0.035f, size * 0.035f, size * 0.035f, size * 0.035f);
            icon.raycastTarget = false;
        }

        /// <summary>A letter or two for the slot, on items that have no painted icon yet.</summary>
        public static string Short(GearSlot s) => s switch
        {
            GearSlot.Accessory => "Ac", GearSlot.Ring => "Ri", GearSlot.Relic => "Re", _ => s.ToString().Substring(0, 1),
        };

        /// <summary>An empty gear slot.</summary>
        public static Image Empty(Transform parent, GearSlot slot, float size)
        {
            var bg = Ui.Panel(parent, new Color(1, 1, 1, 0.05f), "empty-" + slot);
            var frame = Ui.Image(bg.transform, Art.GlassEdge, new Color(1, 1, 1, 0.22f), "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var si = Ui.Image(bg.transform, Icons.Slot(slot), new Color(1, 1, 1, 0.5f), "slot-icon");
            si.preserveAspect = true;
            si.rectTransform.AtC(0.5f, 0.5f, 0, size * 0.14f, size * 0.52f, size * 0.52f);
            var t = Ui.Text(bg.transform, "<size=" + (int)(size * 0.13f) + ">" + Gear.SlotName(slot) + "</size>", (int)(size * 0.3f), Palette.TextDim, TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill();
            return bg;
        }
    }

    /// <summary>
    /// The Gear tab, laid out like a hero's equipment page: the three worn slots on top, the picked item's details,
    /// and the whole stash underneath, sorted by rarity. Tap any stash item to put it on; tap a worn one to take it off.
    /// </summary>
    public sealed class GearPanel
    {
        readonly GameScreen _screen; readonly RectTransform _c; readonly PlayerSave _s; readonly string _key;
        GearSlot? _filter; string _focus;

        public static GearSlot? Filter; public static string Focus; static string _for;
        /// <summary>How many stash tiles to draw: a page at a time, so a stash of thousands stays quick.</summary>
        public const int Page = 60;
        static int _shown = Page; static GearSlot? _shownFor;

        /// <summary>Called when something here changed the unit's numbers without reopening the page.</summary>
        readonly Action _changed;

        public GearPanel(GameScreen screen, RectTransform content, PlayerSave s, string key, Action changed = null)
        {
            _changed = changed;
            _screen = screen; _c = content; _s = s; _key = key;
            if (_for != key) { Filter = null; Focus = null; _for = key; _shown = Page; }
            _filter = Filter; _focus = Focus;
            if (_shownFor != _filter) { _shown = Page; _shownFor = _filter; }
            if (_focus != null && !_s.inventory.Any(g => g.id == _focus)) _focus = Focus = null;
        }

        /// <summary>Reopens the page: for changes that move tiles about (a new filter, an enhance, a salvage).</summary>
        void Refresh() { Filter = _filter; Focus = _focus; App.I.Show(_screen); }

        Image _wornRow, _detail;
        Text _count;
        ScrollRect _view;
        bool _full;
        readonly Dictionary<string, (Image tile, Vector2 at)> _tiles = new Dictionary<string, (Image, Vector2)>();

        /// <summary>
        /// After a pick, an equip or a lock no tile moves, so only the worn row, the detail and the tiles that
        /// changed are drawn again; rebuilding a page of 60 tiles made each tap lag.
        /// </summary>
        void Redraw(params string[] ids)
        {
            bool ok = _wornRow && _detail && _view && _count && _full == Progression.StashCount(_s) >= Progression.StashLimit
                && (_focus == null || _tiles.ContainsKey(_focus));
            if (!ok) { Refresh(); return; }
            Filter = _filter; Focus = _focus;
            Replace(ref _wornRow, Worn);
            Replace(ref _detail, Detail);
            _count.text = CountLine();
            foreach (var id in ids.Distinct())
            {
                var it = id == null ? null : _s.inventory.FirstOrDefault(g => g.id == id);
                if (it == null || !_tiles.TryGetValue(id, out var old)) continue;
                UnityEngine.Object.Destroy(old.tile.gameObject);
                StashTile(it, old.at);
            }
            _changed?.Invoke();
        }

        static void Replace(ref Image part, Action build)
        {
            var old = part;
            int at = old.transform.GetSiblingIndex();
            build();
            part.transform.SetSiblingIndex(at);
            old.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(old.gameObject);
        }

        const float TileSize = 188;

        void StashTile(GearItem item, Vector2 at)
        {
            var tile = ItemTile.Make(_view.content, item, TileSize, _key, item.id == _focus);
            tile.rectTransform.At(0, 1, at.x, at.y, TileSize, TileSize);
            tile.Tappable(() =>
            {
                string was = _focus;
                _focus = _focus == item.id ? null : item.id;
                Redraw(was, item.id);
            });
            _tiles[item.id] = (tile, at);
        }

        /// <summary>The stash count against the limit: amber when nearly full, red when full or over.</summary>
        string CountLine()
        {
            int stash = Progression.StashCount(_s);
            string tone = stash >= Progression.StashLimit ? "#EF4444" : stash >= Progression.StashWarnAt ? "#E39B2E" : "#B9B2A6";
            return (_filter == null ? "" : $"{Gear.SlotName(_filter.Value)} {_s.inventory.Count(g => g.slot == _filter)}  ·  ")
                + $"<color={tone}>Stash {stash:N0} / {Progression.StashLimit}</color>";
        }

        public void Build()
        {
            Worn();
            Detail();
            Chips();
            Stash();
        }

        GearItem WornIn(GearSlot slot) => _s.inventory.FirstOrDefault(g => g.equippedBy == _key && g.slot == slot);

        void Worn()
        {
            var row = Ui.Panel(_c, Palette.NavyDeep.WithA(0.5f), "worn");
            row.rectTransform.Strip(true, 0, 300);
            _wornRow = row;
            var slots = Gear.Slots;
            float colW = 1020f / slots.Length;
            const float tileSize = 128;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var it = WornIn(slot);
                float cx = colW * (i + 0.5f);
                bool sel = _filter == slot;
                if (sel)
                {
                    var glow = Ui.Image(row.transform, Art.Glow, Palette.Gold.WithA(0.45f), "sel-glow");
                    glow.rectTransform.AtC(0, 1, cx, -100, 210, 200);
                }
                var tile = it != null ? ItemTile.Make(row.transform, it, tileSize, _key, it.id == _focus) : ItemTile.Empty(row.transform, slot, tileSize);
                tile.rectTransform.AtC(0, 1, cx, -100, tileSize, tileSize);
                var label = Ui.Text(row.transform, Gear.SlotName(slot), 20, sel ? Palette.Gold : Palette.TextDim, TextAnchor.MiddleCenter, true);
                label.rectTransform.AtC(0, 1, cx, -190, colW, 30);
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 14; label.resizeTextMaxSize = 20;
                var main = Ui.Text(row.transform, it != null ? MainStat(it) : "empty", 20, it != null ? Palette.TextMain : Palette.TextDim, TextAnchor.UpperCenter, true);
                main.rectTransform.AtC(0, 1, cx, -244, colW - 4, 70);
                main.resizeTextForBestFit = true; main.resizeTextMinSize = 14; main.resizeTextMaxSize = 20;
                var s = slot; var item = it;
                tile.Tappable(() =>
                {
                    var filter = _filter; string was = _focus;
                    _filter = _filter == s && item?.id == _focus ? (GearSlot?)null : s;
                    _focus = item?.id;
                    if (_filter == filter) Redraw(was, _focus); else Refresh();
                });
            }
        }

        static string MainStat(GearItem it) => Gear.MainLine(it).Replace(" · ", "\n");

        /// <summary>Height of the selected-item panel: text on top, a row of small actions, then the main actions.</summary>
        const float DetailH = 410;

        void Detail()
        {
            var p = Ui.Panel(_c, new Color(1, 1, 1, 0.06f), "detail");
            p.rectTransform.Strip(true, -316, DetailH);
            _detail = p;
            var it = _focus != null ? _s.inventory.FirstOrDefault(g => g.id == _focus) : null;
            if (it == null)
            {
                string sets = SetSummary(Progression.GearOf(_s, _key));
                var hint = Ui.Text(p.transform, sets.Length > 0 ? sets :
                    $"Tap an item below to look at it, then Equip to put it on {GameData.UnitName(_key)}.\n<size=26><color=#B9B2A6>Tap a slot above to show only that slot.</color></size>",
                    sets.Length > 0 ? 24 : 30, Palette.TextMain, sets.Length > 0 ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter, true);
                hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                hint.rectTransform.Fill(20, 110, 20, 14);
                var auto = Ui.Button(p.transform, "Auto-equip best", () => StatSheet.AutoEquipPreview(_s, _key, pick =>
                {
                    if (Chrome.Try(() => Progression.AutoEquip(_s, _key, pick))) { Sfx.Play(Sfx.Shield, 0.6f); Refresh(); }
                }), Ui.Style.Primary, 30);
                auto.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 58, 420, 76);
                return;
            }
            var tile = ItemTile.Make(p.transform, it, 200, _key);
            tile.rectTransform.At(0, 0.5f, 22, 0, 200, 200);
            bool mine = it.equippedBy == _key;
            var cmpItem = it;
            // Small actions share one row above the main buttons, sized to fit, so none overlap on any phone.
            var small = new List<Button>();
            if (Infusion.CanInfuse(it))
            {
                var infBtn = Ui.Button(p.transform, Infusion.IsInfused(it) ? $"<color={Affinities.Hex(it.infusion)}>◆</color> {it.infusion}" : "Infuse", () => InfusePicker(it),
                    Ui.Style.Secondary, 22);
                small.Add(infBtn);
            }
            if (GearGrowth.Grows(it))
            {
                string why = GearGrowth.Block(_s, it);
                var evoBtn = Ui.Button(p.transform, it.stage >= GearGrowth.MaxStage ? "Mythic" : $"Evolve ◆{GearGrowth.StoneCost[it.stage]}", () =>
                {
                    if (Chrome.Try(() => GearGrowth.Evolve(_s, it.id, new Rng(DateTime.UtcNow.Ticks & 0x7fffffff))))
                    {
                        Sfx.Play(Sfx.Ult, 0.3f, 1.1f);
                        Chrome.Toast($"{it.name} evolved: {GearGrowth.StageNames[it.stage]}", Palette.Gold);
                        Refresh();
                    }
                }, why == null ? Ui.Style.Primary : Ui.Style.Ghost, 22);
                evoBtn.SetEnabled(why == null, why);
                small.Add(evoBtn);
            }
            var full = Ui.Button(p.transform, "Compare stats", () => StatSheet.ItemCompare(_s, _key, cmpItem, () => Tap(cmpItem)), Ui.Style.Secondary, 24);
            small.Add(full);
            string owner = mine ? $"<color=#F2C86B>On {GameData.UnitName(_key)}</color>"
                : it.Equipped ? $"<color=#B9B2A6>On {GameData.UnitName(it.equippedBy)}</color>  ·  vs worn: {ItemArt.Diff(it, WornIn(it.slot))}"
                : $"<color=#B9B2A6>In stash</color>  ·  vs worn: {ItemArt.Diff(it, WornIn(it.slot))}";
            string desc = GearPicker.Describe(it);
            if (GearGrowth.Grows(it))
                owner = (it.stage >= GearGrowth.MaxStage ? "<color=#F2C86B>Fully evolved</color>"
                    : $"<color=#F2C86B>Growth {it.growXp}/{GearGrowth.NextThreshold(it)}</color>  ·  stones {_s.evolveStones}") + "  ·  " + owner;
            var set = GearSets.Get(it.set);
            if (set != null)
            {
                int n = Progression.GearOf(_s, _key).Count(g => g.set == set.id && g.slot != it.slot) + 1;
                owner += $"  ·  <color=#C4B5FD>{set.name} {Mathf.Min(n, 4)}/4 with this</color>";
            }
            var up = UpgradePreview.Enhance(it);
            if (up.Count > 0)
            {
                // Swap the plain main stat line for one that shows what the next enhance adds.
                var lines = desc.Split('\n');
                lines[1] = "<size=26>" + string.Join(" · ", up.Select(HunterScreen.Arrow)) + $"  <size=22><color=#B9B2A6>at +{it.enhance + 1}</color></size></size>";
                desc = string.Join("\n", lines);
            }
            var t = Ui.Text(p.transform, desc + "\n<size=26>" + owner + "</size>", 30, Palette.TextMain, TextAnchor.UpperLeft, true);
            t.rectTransform.Fill(246, 200, 16, 12);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;

            var item = it;
            var eq = Ui.Button(p.transform, mine ? "Take off" : "Equip", () => Tap(item), mine ? Ui.Style.Secondary : Ui.Style.Primary, 26);
            eq.GetComponent<RectTransform>().At(0, 0, 246, 14, 220, 88);
            var en = Ui.Button(p.transform, it.enhance >= Gear.MaxEnhance ? "Max" : $"Enhance ● {Gear.EnhanceCost(it):N0}", () =>
            {
                if (Chrome.Try(() => Progression.Enhance(_s, item.id))) { Sfx.Play(Sfx.HeavyHit, 0.5f, 1.4f); Refresh(); }
            }, Ui.Style.Secondary, 26);
            en.GetComponent<RectTransform>().At(0, 0, 480, 14, 292, 88);
            en.SetEnabled(it.enhance < Gear.MaxEnhance && _s.gold >= Gear.EnhanceCost(it),
                it.enhance >= Gear.MaxEnhance ? "Fully enhanced" : $"Needs {Gear.EnhanceCost(it) - _s.gold:N0} more gold");
            var sv = Ui.Button(p.transform, $"Salvage +{Gear.SalvageValue(it):N0}", () =>
            {
                Chrome.Dialog("Salvage?", $"{item.name} breaks down into {Gear.SalvageValue(item):N0} gold.", "Salvage", style: Ui.Style.Danger, ok: () =>
                {
                    if (Chrome.Try(() => Progression.Salvage(_s, item.id))) { Sfx.Play(Sfx.Coin, 0.6f); _focus = null; Refresh(); }
                });
            }, Ui.Style.Ghost, 24);
            sv.GetComponent<RectTransform>().At(1, 0, -14, 14, 220, 88);
            sv.SetEnabled(!it.Equipped && !it.locked, it.Equipped ? "Take it off first" : "It is locked. Unlock it first.");
            var lk = Ui.Button(p.transform, it.locked ? "Locked" : "Lock", () =>
            {
                bool now = Progression.ToggleLock(_s, item.id);
                Chrome.Toast(now ? $"{item.name} is locked: it can't be salvaged" : $"{item.name} unlocked");
                Redraw(item.id);
            }, it.locked ? Ui.Style.Primary : Ui.Style.Secondary, 24);
            small.Add(lk);
            const float rowLeft = 246, rowRight = 14, rowGap = 10;
            float avail = 1020 - rowLeft - rowRight; // the gear page is 1020 wide, as in the worn row above
            float w = Mathf.Min(240, (avail - rowGap * (small.Count - 1)) / small.Count);
            for (int i = 0; i < small.Count; i++)
                small[i].GetComponent<RectTransform>().At(0, 0, rowLeft + i * (w + rowGap), 114, w, 76);
        }

        /// <summary>A sheet over the gear page to infuse a weapon with Ember, Frost or Storm, one core each.</summary>
        void InfusePicker(GearItem it)
        {
            var shade = Popup.Shade(App.I.UiRoot, Palette.NavyDeep.WithA(0.75f), "infuse-picker");
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            // A fixed-height panel, centred, so the three rows never cover Close on short screens.
            panel.rectTransform.anchorMin = new Vector2(0, 0.5f); panel.rectTransform.anchorMax = new Vector2(1, 0.5f);
            panel.rectTransform.offsetMin = new Vector2(30, -400); panel.rectTransform.offsetMax = new Vector2(-30, 400);
            var t = Ui.Text(panel.transform, "Infuse " + it.name, 40, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            t.rectTransform.Strip(true, -16, 70, 20);
            var sub = Ui.Text(panel.transform, Infusion.IsInfused(it)
                    ? $"Now <color={Affinities.Hex(it.infusion)}>{it.infusion}</color>. A new type replaces it. Each costs one core of that type."
                    : "Gives every hit this weapon's wearer lands a type effect. Each costs one core of that type.",
                24, Palette.TextDim, TextAnchor.MiddleCenter, true);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            sub.rectTransform.Strip(true, -86, 70, 30);
            var close = Ui.Button(panel.transform, "Close", () => UnityEngine.Object.Destroy(shade.gameObject), Ui.Style.Secondary, 34);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 70, 320, 96);
            float y = 170;
            foreach (var a in Infusion.Kinds)
            {
                var kind = a;
                int have = Infusion.Cores(_s, a);
                string why = Infusion.Block(_s, it, a);
                var row = Ui.Panel(panel.transform, Palette.PanelDark, "infuse-" + a);
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(-40, 150);
                var gem = Ui.Image(row.transform, Art.Diamond, Palette.Hex(Affinities.Hex(a)), "gem");
                gem.rectTransform.At(0, 0.5f, 30, 0, 80, 80);
                var n = Ui.Text(row.transform, $"<color={Affinities.Hex(a)}>{a}</color>  <size=26><color=#A7ADC4>cores: {have}</color></size>", 34, Palette.TextMain, TextAnchor.MiddleLeft, true);
                n.rectTransform.At(0, 1, 140, -12, 700, 56);
                var e = Ui.Text(row.transform, it.infusion == a ? "Infused now" : Infusion.EffectText(a), 24, Palette.TextDim, TextAnchor.UpperLeft, true);
                e.horizontalOverflow = HorizontalWrapMode.Wrap;
                e.rectTransform.At(0, 0, 140, 12, 760, 76);
                var go = Ui.Button(row.transform, "Infuse", () => Chrome.Dialog($"Infuse with {kind}?",
                    $"Spend one {kind} core on {it.name}." + (Infusion.IsInfused(it) ? $" It replaces {it.infusion}." : ""), "Infuse", () =>
                    {
                        if (Chrome.Try(() => Infusion.Infuse(_s, it.id, kind)))
                        {
                            UnityEngine.Object.Destroy(shade.gameObject);
                            Sfx.Play(Sfx.Shield, 0.6f, 1.2f);
                            Chrome.Toast($"{it.name} is {kind} infused", Palette.Hex(Affinities.Hex(kind)));
                            Refresh();
                        }
                    }), why == null ? Ui.Style.Primary : Ui.Style.Ghost, 28);
                go.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 180, 90);
                go.SetEnabled(why == null, why);
                y += 166;
            }
        }

        void BulkSalvagePicker() => BulkSalvageSheet.Open(_s, () =>
        {
            if (_focus != null && !_s.inventory.Any(g => g.id == _focus)) _focus = null;
            Refresh();
        }, _filter == GearSlot.Relic ? null : _filter);

        /// <summary>The sets this unit wears: pieces, the 2-piece stat and the 4-piece change, lit when active.</summary>
        static string SetSummary(IEnumerable<GearItem> worn)
        {
            var lines = new List<string>();
            foreach (var kv in GearSets.Count(worn).OrderByDescending(kv => kv.Value))
            {
                var set = GearSets.Get(kv.Key);
                string two = kv.Value >= GearSets.TwoPiece ? "<color=#4ADE80>" : "<color=#A7ADC4>";
                string four = kv.Value >= GearSets.FourPiece ? "<color=#4ADE80>" : "<color=#A7ADC4>";
                lines.Add($"<color=#C4B5FD>{set.name}</color> {kv.Value}/4   {two}2: {Gear.SubLabel(set.two)}</color>   {four}4: {GearSets.EffectText(set.four)}</color>");
            }
            return string.Join("\n", lines.Take(4));
        }

        void Chips()
        {
            var row = Ui.Rect(_c, "chips").Strip(true, -316 - DetailH - 16, 176);
            var opts = new List<(string label, GearSlot? slot)> { ("All", null) };
            var bySlot = _s.inventory.GroupBy(g => g.slot).ToDictionary(g => g.Key, g => g.Count());
            foreach (var sl in Gear.Slots) opts.Add((Gear.SlotName(sl), sl));
            // Two rows of four.
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                int n = o.slot == null ? _s.inventory.Count : bySlot.TryGetValue(o.slot.Value, out var c) ? c : 0;
                bool on = _filter == o.slot;
                var b = Ui.Button(row, $"{o.label} {n}", () => { _filter = o.slot; Refresh(); }, on ? Ui.Style.Primary : Ui.Style.Secondary, 24);
                b.GetComponent<RectTransform>().At(0, 1, (i % 4) * 255, -(i / 4) * 90, 245, 80);
            }
        }

        void Stash()
        {
            var items = ItemArt.ByRarity(_s.inventory.Where(g => _filter == null || g.slot == _filter)).ToList();
            var view = _view = Scroll.Make(_c, "stash", 0, 0, 0, 316 + DetailH + 206);
            if (items.Count == 0)
            {
                var none = Ui.Text(view.content, "No gear here yet. Clear breaches to find some.", 30, Palette.TextDim);
                none.rectTransform.Strip(true, -40, 100, 30);
                return;
            }
            int stash = Progression.StashCount(_s);
            bool full = _full = stash >= Progression.StashLimit;
            if (!full)
            {
                var bulk = Ui.Button(view.content, "Bulk salvage", BulkSalvagePicker, Ui.Style.Secondary, 26);
                bulk.GetComponent<RectTransform>().At(1, 1, -6, -6, 250, 66);
            }
            var autoBtn = Ui.Button(view.content, _s.autoSalvage != null && _s.autoSalvage.Any ? "Auto-salvage On" : "Auto-salvage",
                () => AutoSalvageSheet.Open(_s, Refresh), Ui.Style.Secondary, 24);
            autoBtn.GetComponent<RectTransform>().At(1, 1, full ? -6 : -266, -6, 250, 66);
            var count = _count = Ui.Text(view.content, CountLine(), 24, Palette.TextDim, TextAnchor.MiddleLeft, true);
            count.rectTransform.At(0, 1, 6, -6, 480, 66);
            const int cols = 5; const float size = TileSize, gap = 20;
            int lastRarity = -1; float y = 86; int col = 0;
            if (full)
            {
                var warn = Ui.Panel(view.content, Palette.HpEnemy.WithA(0.18f), "stash-full");
                warn.rectTransform.Strip(true, -y, 120, 6);
                string msg = stash > Progression.StashLimit
                    ? $"Stash over the limit: new drops turn into gold until you're under {Progression.StashLimit}."
                    : "Stash full: new drops turn into gold. Special pieces are always kept.";
                var wt = Ui.Text(warn.transform, msg, 26, Palette.TextMain, TextAnchor.MiddleLeft, true);
                wt.horizontalOverflow = HorizontalWrapMode.Wrap;
                wt.rectTransform.Fill(24, 0, 300, 0);
                var wb = Ui.Button(warn.transform, "Bulk salvage", BulkSalvagePicker, Ui.Style.Primary, 26);
                wb.GetComponent<RectTransform>().At(1, 0.5f, -16, 0, 260, 88);
                y += 136;
            }
            var perRarity = items.GroupBy(g => g.rarity).ToDictionary(g => g.Key, g => g.Count());
            // The picked item always shows, even past the current page.
            int focusAt = _focus == null ? -1 : items.FindIndex(g => g.id == _focus);
            if (focusAt >= _shown) _shown = (focusAt / Page + 1) * Page;
            foreach (var it in items.Take(_shown))
            {
                if (it.rarity != lastRarity)
                {
                    if (col != 0) { y += size + gap; col = 0; }
                    var h = Ui.Text(view.content, $"{Gear.RarityNames[it.rarity]}  ·  {perRarity[it.rarity]}", 24, ItemArt.Rarity(it.rarity), TextAnchor.MiddleLeft, true);
                    h.rectTransform.Strip(true, -y - 6, 40, 6);
                    y += 50;
                    lastRarity = it.rarity;
                }
                StashTile(it, new Vector2(col * (size + gap), -y));
                if (++col == cols) { col = 0; y += size + gap; }
            }
            if (col != 0) y += size + gap;
            if (items.Count > _shown)
            {
                int left = items.Count - _shown;
                var more = Ui.Button(view.content, $"Show {Math.Min(Page, left)} more  ·  {left} left", () => { _shown += Page; Refresh(); }, Ui.Style.Secondary, 28);
                more.GetComponent<RectTransform>().AtC(0.5f, 1, 0, -y - 50, 600, 80);
                y += 110;
            }
            view.content.sizeDelta = new Vector2(0, y + 20);
        }

        /// <summary>What the stash shows, so a refresh keeps its place and a new filter starts at the top.</summary>
        public static string Showing => Filter?.ToString() ?? "all";

        /// <summary>Puts the item on this unit, or takes it off if they already wear it. Asks before taking it off someone else.</summary>
        void Tap(GearItem it)
        {
            if (it.Equipped && it.equippedBy != _key)
            {
                Chrome.Dialog("Move this item?", $"{GameData.UnitName(it.equippedBy)} is wearing {it.name}. Take it off them and put it on {GameData.UnitName(_key)}?", "Move", () => Wear(it));
                return;
            }
            Wear(it);
        }

        void Wear(GearItem it)
        {
            string was = _focus, swapped = WornIn(it.slot)?.id;
            _focus = it.id;
            bool mine = it.equippedBy == _key;
            string from = it.Equipped && !mine ? it.equippedBy : null;
            if (Chrome.Try(() => Progression.Equip(_s, it.id, mine ? null : _key)))
            {
                Sfx.Play(Sfx.Shield, 0.5f, mine ? 0.9f : 1.25f);
                if (mine) Chrome.Toast("Took off " + it.name);
                else if (from != null) Chrome.Toast($"Moved {it.name} from {GameData.UnitName(from)}", Palette.Gold);
                Redraw(was, swapped, it.id);
            }
        }
    }
}
