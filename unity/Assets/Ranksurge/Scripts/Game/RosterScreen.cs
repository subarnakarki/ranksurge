using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Hunter collection and team building. The team is pinned in a gold panel on top; the rest are grouped below.</summary>
    public sealed class RosterScreen : GameScreen
    {
        int _slot = -1;
        RectTransform _team;
        /// <summary>Hunters recruited since the last visit. Captured once, so the NEW badges survive rebuilds.</summary>
        HashSet<string> _new;

        protected override void Build()
        {
            if (_new == null)
            {
                _new = new HashSet<string>(Save.unseen ?? new List<string>());
                if (_new.Count > 0) { Save.unseen.Clear(); App.I.Persist(); }
            }
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.72f);
            Chrome.TopBar(Root, Save, "Hunters", () => App.Show(new HomeScreen()));
            BuildTeam();
            BuildGrid();
            Chrome.BottomNav(Root, Chrome.Tab.Heroes);
            Guide.Once(Guide.TeamIntro, "Build your team",
                "Four hunters go into each fight. Tap a hunter to see their skills and level them up. " +
                "Types matter: Ember beats Frost, Frost beats Storm, Storm beats Ember.", top: true);
        }

        public override void Back() => App.Show(new HomeScreen());

        void BuildTeam()
        {
            _team = Ui.Rect(Root, "team").Strip(true, -140, 450, 20);
            var bg = Ui.Panel(_team, new Color(0.13f, 0.095f, 0.03f, 0.94f), "bg");
            bg.rectTransform.Fill();
            var shine = Ui.Image(_team, Art.GradientV, Palette.Gold.WithA(0.14f), "shine");
            shine.rectTransform.Fill(4, 4, 4, 4);
            var frame = Ui.Image(_team, Art.GlassEdge, Palette.Gold.WithA(0.95f), "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);
            var label = Ui.Text(_team, $"YOUR TEAM  <color=#A7ADC4>·</color>  ⚡ {Progression.TeamPower(Save):N0}", 30, Palette.Gold, TextAnchor.MiddleLeft, true);
            label.rectTransform.Strip(true, -10, 50, 24);
            bool newcomers = _new.Any(k => !Save.team.Contains(k));
            if (_slot >= 0)
            {
                var hint = Ui.Text(_team, $"Pick a hunter below for slot {_slot + 1}", 26, Palette.GoldLight, TextAnchor.MiddleRight, true);
                hint.rectTransform.Strip(true, -10, 50, 190);
                var cancel = Ui.Button(_team, "Cancel", () => { _slot = -1; App.Show(this); }, Ui.Style.Secondary, 24);
                cancel.GetComponent<RectTransform>().At(1, 1, -16, -8, 150, 54);
            }
            else
            {
                var hint = Ui.Text(_team, newcomers ? "Tap Swap, then a new hunter" : "Tap a hunter for details", 24, newcomers ? Palette.GoldLight : Palette.TextDim, TextAnchor.MiddleRight, true);
                hint.rectTransform.Strip(true, -10, 50, 24);
            }
            const float w = 241, h = 366, gap = 14;
            for (int i = 0; i < Progression.TeamSize; i++)
            {
                var card = TeamCard(i, w, h);
                card.rectTransform.At(0, 1, 16 + i * (w + gap), -68, w, h);
            }
        }

        Image TeamCard(int slot, float w, float h)
        {
            var key = Save.team[slot];
            bool sel = slot == _slot;
            if (string.IsNullOrEmpty(key))
            {
                var empty = Ui.Panel(_team, Palette.NavyDeep.WithA(0.45f), "slot" + slot);
                var f = Ui.Image(empty.transform, Art.GlassEdge, sel ? Palette.Gold : Palette.Gold.WithA(0.35f), "frame");
                f.rectTransform.Fill(-2, -2, -2, -2);
                if (sel) f.gameObject.AddComponent<Pulse>();
                var t = Ui.Text(empty.transform, $"+\n<size=26>Slot {slot + 1}\n{(sel ? "pick below" : "tap to fill")}</size>", 80, sel ? Palette.Gold : Palette.TextDim, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
                empty.Tappable(() => { _slot = sel ? -1 : slot; App.Show(this); });
                return empty;
            }
            var color = Chrome.KeyColor(key);
            var rank = Chrome.KeyRank(key, Save);
            var card = Ui.Panel(_team, new Color(0.2f, 0.15f, 0.06f, 0.98f), "slot" + slot);
            if (sel)
            {
                var glow = Ui.Image(card.transform, Art.Glow, Palette.Gold.WithA(0.7f), "glow");
                glow.rectTransform.Fill(-50, -50, -50, -50); glow.transform.SetAsFirstSibling(); glow.gameObject.AddComponent<Pulse>();
            }
            var tint = Ui.Image(card.transform, Art.Glow, color.WithA(0.45f), "tint");
            tint.rectTransform.AtC(0.5f, 1, 0, -130, 300, 260);
            var frame = Ui.Image(card.transform, Art.GlassEdge, Palette.Gold, "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);
            var frame2 = Ui.Image(card.transform, Art.GlassEdge, Palette.Gold.WithA(0.45f), "frame2");
            frame2.rectTransform.Fill(5, 5, 5, 5);
            var ring = Ui.Image(card.transform, Art.Circle, color, "ring");
            ring.rectTransform.AtC(0.5f, 1, 0, -128, 176, 176);
            var pic = Ui.Image(ring.transform, Chrome.KeyRound(key), Color.white, "pic");
            pic.rectTransform.Fill(6, 6, 6, 6); pic.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(card.transform, key);
            if (tb) tb.rectTransform.AtC(0.5f, 1, 62, -190, 56, 56);
            var num = Ui.Image(card.transform, Art.Circle, Palette.Gold, "num");
            num.rectTransform.At(0, 1, 8, -8, 52, 52);
            var n = Ui.Text(num.transform, (slot + 1).ToString(), 30, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            n.rectTransform.Fill();
            var badge = Ui.Image(card.transform, Art.Diamond, Palette.Rank(rank), "rank");
            badge.rectTransform.At(1, 1, -8, -8, 56, 56);
            var r = Ui.Text(badge.transform, rank, 28, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();
            var name = Ui.Text(card.transform, GameData.UnitName(key), 26, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            name.rectTransform.Strip(false, 104, 36, 6);
            var info = Ui.Text(card.transform, $"Lv {Progression.LevelOf(Save, key)}  <color=#F2C86B>⚡ {Progression.Power(Save, key):N0}</color>", 22, Palette.TextDim, TextAnchor.MiddleCenter, true);
            info.rectTransform.Strip(false, 72, 32, 6);
            var swap = Ui.Button(card.transform, sel ? "Remove" : "Swap", () =>
            {
                if (sel)
                {
                    var t = Save.team.ToList(); t[slot] = "";
                    if (Chrome.Try(() => Progression.SetTeam(Save, t))) Chrome.Toast("Removed from the team");
                    _slot = -1;
                }
                else _slot = slot;
                App.Show(this);
            }, sel ? Ui.Style.Danger : Ui.Style.Secondary, 22);
            swap.GetComponent<RectTransform>().Strip(false, 12, 52, 14);
            card.Tappable(() => App.Show(new HunterScreen(key)));
            return card;
        }

        static int RankOrder(string r) => r switch { "S" => 6, "A" => 5, "B" => 4, "C" => 3, "D" => 2, _ => 1 };

        void BuildGrid()
        {
            var others = Progression.RosterKeys(Save).Where(k => !Save.team.Contains(k));
            var ordered = others
                .OrderByDescending(k => _new.Contains(k))
                .ThenByDescending(k => RankOrder(Chrome.KeyRank(k, Save)))
                .ThenByDescending(k => Progression.Power(Save, k)).ToList();
            var hunters = ordered.Where(k => !k.StartsWith("echo:")).ToList();
            var echoes = ordered.Where(k => k.StartsWith("echo:")).ToList();
            var view = Scroll.Make(Root, "grid", 0, 180, 0, 610);
            _toMake.Clear();
            _trainable = Nudges.Trainable(Save);
            float y = 6;
            if (hunters.Count == 0 && echoes.Count == 0)
            {
                var none = Ui.Text(view.content, "Everyone you have is on the team. Recruit more hunters at the Gate.", 30, Palette.TextDim);
                none.rectTransform.Strip(true, -40, 120, 40);
                y = 200;
            }
            y = Section(view.content, "Hunters", hunters, y);
            y = Section(view.content, "Boss echoes", echoes, y);
            view.content.sizeDelta = new Vector2(0, y + 20);
            _grid = view;
            FillCards(_gridAt, 0);
        }

        ScrollRect _grid;
        List<string> _trainable;
        /// <summary>Where the list was scrolled to, so a rebuild makes the cards on screen first.</summary>
        float _gridAt;
        /// <summary>Cards not made yet: top edge down from the list's top, and what makes them.</summary>
        readonly List<(float top, Action make)> _toMake = new List<(float, Action)>();
        const float CardH = 430;

        /// <summary>
        /// Makes the cards in view (and a row either side) at once, then a few more each frame. All fifty with
        /// their portraits in one go froze the screen as it opened.
        /// </summary>
        void FillCards(float at, int extra)
        {
            float top = at - CardH, bottom = at + (_grid ? _grid.viewport.rect.height : 0) + CardH;
            for (int i = 0; i < _toMake.Count; i++)
            {
                var c = _toMake[i];
                bool inView = c.top + CardH > top && c.top < bottom;
                if (!inView && extra <= 0) continue;
                if (!inView) extra--;
                _toMake.RemoveAt(i--);
                c.make();
            }
        }

        public override void Tick(float dt)
        {
            if (!_grid) return;
            _gridAt = _grid.content.anchoredPosition.y;
            if (_toMake.Count > 0) FillCards(_gridAt, 2);
        }

        float Section(RectTransform content, string title, List<string> keys, float y)
        {
            if (keys.Count == 0) return y;
            var head = Ui.Text(content, $"{title}  <color=#8A8478>·  {keys.Count}</color>", 30, Palette.TextMain, TextAnchor.MiddleLeft, true).Shadowed();
            head.rectTransform.Strip(true, -y, 56, 34);
            var line = Ui.Image(content, Art.Pixel, Palette.Gold.WithA(0.35f), "rule");
            line.rectTransform.Strip(true, -y - 56, 2, 30);
            y += 72;
            const int cols = 3; const float w = 330, h = CardH, gap = 20;
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                float x = 30 + (i % cols) * (w + gap), cy = y + (i / cols) * (h + gap);
                _toMake.Add((cy, () =>
                {
                    var card = Card(content, key, w, h);
                    card.rectTransform.At(0, 1, x, -cy, w, h);
                    card.Tappable(() =>
                    {
                        if (_slot >= 0)
                        {
                            var t = Save.team.ToList();
                            t[_slot] = key;
                            if (Chrome.Try(() => Progression.SetTeam(Save, t))) { Sfx.Play(Sfx.Shield, 0.5f, 1.3f); Chrome.Toast($"{GameData.UnitName(key)} joined the team", Palette.Gold); _slot = -1; App.Show(this); }
                        }
                        else App.Show(new HunterScreen(key));
                    });
                }));
            }
            return y + ((keys.Count + cols - 1) / cols) * (h + gap) + 10;
        }

        Image Card(RectTransform parent, string key, float w, float h)
        {
            var rank = Chrome.KeyRank(key, Save);
            var rc = Palette.Rank(rank);
            var card = Ui.Panel(parent, new Color(0.08f, 0.075f, 0.085f, 0.95f), "card-" + key);
            var frame = Ui.Image(card.transform, Art.GlassEdge, rc.WithA(0.8f), "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var glow = Ui.Image(card.transform, Art.Glow, Chrome.KeyColor(key).WithA(0.35f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -150, 420, 360);
            var pic = Ui.Image(card.transform, Chrome.KeyRound(key), Color.white, "pic");
            pic.rectTransform.AtC(0.5f, 1, 0, -150, 240, 240); pic.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(card.transform, key);
            if (tb) tb.rectTransform.AtC(0.5f, 1, 85, -235, 64, 64);
            var badge = Ui.Image(card.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 12, -12, 70, 70);
            var r = Ui.Text(badge.transform, rank, 34, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();
            var name = Ui.Text(card.transform, GameData.UnitName(key), 32, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            name.rectTransform.Strip(false, 92, 44, 10);
            int stars = Progression.StarsOf(Save, key);
            var info = Ui.Text(card.transform, $"Lv {Progression.LevelOf(Save, key)}  <color=#F2C86B>{Ui.Stars(stars)}</color>", 28, Palette.TextDim, TextAnchor.MiddleCenter, true);
            info.rectTransform.Strip(false, 52, 40, 10);
            var power = Ui.Text(card.transform, $"⚡ {Progression.Power(Save, key):N0}", 26, Palette.Gold, TextAnchor.MiddleCenter, true);
            power.rectTransform.Strip(false, 14, 38, 10);
            if (_slot >= 0)
            {
                var place = Ui.Image(card.transform, Art.Pill, Palette.Gold.WithA(0.92f), "place");
                place.rectTransform.At(1, 1, -10, -14, 150, 44);
                var t = Ui.Text(place.transform, $"TO SLOT {_slot + 1}", 22, Palette.GoldInk, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
            }
            else if (_new.Contains(key))
            {
                var tag = Ui.Image(card.transform, Art.Pill, Palette.Hex("#BEF264"), "new");
                tag.rectTransform.At(1, 1, -10, -14, 110, 44);
                var t = Ui.Text(tag.transform, "NEW", 24, Palette.GoldInk, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
                tag.gameObject.AddComponent<Pulse>();
            }
            else if ((key == "kai" && Save.kai.unspentPoints > 0) || _trainable.Contains(key))
            {
                // A red dot when this hunter has something waiting: Kai's stat points, or training the gold covers.
                var dot = Ui.Image(card.transform, Art.Circle, Palette.Hex("#F87171"), "todo-dot");
                dot.rectTransform.AtC(1, 1, -24, -24, 30, 30);
                dot.gameObject.AddComponent<Pulse>();
            }
            return card;
        }
    }

    /// <summary>Vertical scroll area built in code.</summary>
    public static class Scroll
    {
        public static ScrollRect Make(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            // Its own canvas, so scrolling a long list doesn't rebuild the rest of the screen each frame.
            var root = Ui.Rect(parent, name).Fill(left, bottom, right, top).OwnCanvas(touch: true);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Ui.Rect(root, "viewport").Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect(viewport, "content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, 100);
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40;
            sr.decelerationRate = 0.12f;
            return sr;
        }

        /// <summary>Where each list under a screen is scrolled to, by the list's name.</summary>
        public static Dictionary<string, float> Read(Transform root)
        {
            var at = new Dictionary<string, float>();
            foreach (var sr in root.GetComponentsInChildren<ScrollRect>()) if (sr.content) at[sr.name] = sr.content.anchoredPosition.y;
            return at;
        }

        /// <summary>Puts lists back, never past the end of one that got shorter.</summary>
        public static void Write(Transform root, Dictionary<string, float> at)
        {
            foreach (var sr in root.GetComponentsInChildren<ScrollRect>())
                if (sr.content && at.TryGetValue(sr.name, out var y))
                    sr.content.anchoredPosition = new Vector2(0, Mathf.Clamp(y, 0, Mathf.Max(0, sr.content.rect.height - sr.viewport.rect.height)));
        }
    }

    /// <summary>One unit up close: art, stats, Kai's stat points, training, skill upgrades and gear.</summary>
    public sealed class HunterScreen : GameScreen
    {
        readonly string _key;
        static int _tab;

        public override string Place => $"{base.Place} {_key} {_tab} {(_tab == 2 ? GearPanel.Showing : "")}";
        public HunterScreen(string key) { _key = key; }
        /// <summary>Opens on a tab: 0 stats, 1 skills, 2 gear.</summary>
        public HunterScreen(string key, int tab) { _key = key; _tab = tab; }

        protected override void Build()
        {
            var color = Chrome.KeyColor(_key);
            if (_tab == 2) { BuildGear(color); return; }
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.8f);
            var glow = Ui.Image(Root, Art.Glow, color.WithA(0.55f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -560, 1300, 900);
            glow.gameObject.AddComponent<Pulse>();
            // Stars show on the portrait: aura, rune and wings behind it, sparks and a halo in front.
            int stars = RankLook.ForKey(Save, _key);
            var lookColor = _key.StartsWith("echo:") ? Palette.SurgeGold : color;
            UiRankLook.Add(Root, new Vector2(120, -560), new Vector2(560, 820), stars, lookColor, false);
            var body = Ui.Image(Root, Chrome.KeyBody(_key), Color.white, "art");
            body.preserveAspect = true;
            body.rectTransform.AtC(0.5f, 1, 120, -560, 900, 820);
            UiRankLook.Add(Root, new Vector2(120, -560), new Vector2(560, 820), stars, lookColor, true);
            var shade = Ui.Image(Root, Art.GradientV, Palette.NavyDeep.WithA(0.9f), "shade");
            shade.rectTransform.Strip(false, 0, 1180);

            Chrome.TopBar(Root, Save, "", () => App.Show(new RosterScreen()));
            Header(color);
            Tabs(-980);
            if (_tab == 0) Stats(Scroll.Make(Root, "stats", 30, 40, 30, 1090).content);
            else Skills(Scroll.Make(Root, "skills", 30, 40, 30, 1090).content); // scrolls on short screens
        }

        /// <summary>The gear page trades the big portrait for room: a compact header, then gear and stash.</summary>
        void BuildGear(Color color)
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.88f);
            var glow = Ui.Image(Root, Art.Glow, color.WithA(0.4f), "glow");
            glow.rectTransform.AtC(0, 1, 140, -240, 520, 420);
            Chrome.TopBar(Root, Save, "", () => App.Show(new RosterScreen()));
            var ring = Ui.Image(Root, Art.Circle, color, "ring");
            ring.rectTransform.At(0, 1, 40, -150, 170, 170);
            var pic = Ui.Image(ring.transform, Chrome.KeyRound(_key), Color.white, "pic");
            pic.preserveAspect = true; pic.rectTransform.Fill(6, 6, 6, 6);
            var tb = Icons.TypeBadgeFor(Root, _key);
            if (tb) tb.rectTransform.AtC(0, 1, 185, -295, 54, 54);
            var name = Ui.Text(Root, GameData.UnitName(_key), 60, Palette.GoldLight, TextAnchor.MiddleLeft, true).Outlined(color.WithA(0.8f), 3).Shadowed(4, 0.8f);
            name.rectTransform.At(0, 1, 236, -150, 640, 84);
            string Line() => $"Lv {Progression.LevelOf(Save, _key)}   <color=#F2C86B>{Ui.Stars(Progression.StarsOf(Save, _key))}</color>   ⚡ {Progression.Power(Save, _key):N0}";
            var lvl = Ui.Text(Root, Line(), 34, Palette.TextMain, TextAnchor.MiddleLeft, true).Shadowed();
            lvl.rectTransform.At(0, 1, 238, -236, 700, 50);
            string rank = Chrome.KeyRank(_key, Save);
            var badge = Ui.Image(Root, Art.Diamond, Palette.Rank(rank), "rank");
            badge.rectTransform.At(1, 1, -40, -150, 120, 120);
            var r = Ui.Text(badge.transform, rank, 58, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();
            Tabs(-340);
            var content = Ui.Rect(Root, "content").Fill(30, 40, 30, 450);
            new GearPanel(this, content, Save, _key, () => lvl.text = Line()).Build();
        }

        public override void Back() => App.Show(new RosterScreen());

        void Header(Color color)
        {
            string rank = Chrome.KeyRank(_key, Save);
            int level = Progression.LevelOf(Save, _key);
            var info = HunterInfo();
            // A dark glass panel behind the title, type and lore, so they read over the portrait art
            // (UI fixes plan 1.0, fix 7). Made before the name so it never draws over the name's descenders.
            var backing = Ui.Panel(Root, Palette.NavyDeep.WithA(0.66f), "info-backing");
            backing.rectTransform.At(0, 1, 26, -248, 600, 348);
            backing.raycastTarget = false;
            var name = Ui.Text(Root, GameData.UnitName(_key), 76, Palette.GoldLight, TextAnchor.MiddleLeft, true).Outlined(color.WithA(0.8f), 3).Shadowed(5, 0.8f);
            name.rectTransform.At(0, 1, 40, -160, 800, 100);
            var title = Ui.Text(Root, info, 30, Palette.TextMain, TextAnchor.UpperLeft, true).Shadowed();
            title.rectTransform.At(0, 1, 44, -262, 568, 320);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = 30;
            var badge = Ui.Image(Root, Art.Diamond, Palette.Rank(rank), "rank");
            badge.rectTransform.At(1, 1, -40, -160, 130, 130);
            var r = Ui.Text(badge.transform, rank, 64, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();
            var tbadge = Icons.TypeBadgeFor(Root, _key);
            if (tbadge) tbadge.rectTransform.AtC(1, 1, -230, -225, 100, 100);

            var lvl = Ui.Text(Root, $"Lv {level}   <color=#F2C86B>{Ui.Stars(Progression.StarsOf(Save, _key))}</color>   ⚡ {Progression.Power(Save, _key):N0}", 40, Palette.TextMain, TextAnchor.MiddleLeft, true).Shadowed();
            lvl.rectTransform.At(0, 1, 40, -760, 900, 60);
            int xp = _key == "kai" ? Save.kai.xp : _key.StartsWith("echo:") ? Save.EchoOf(_key.Substring(5)).xp : Save.Hunter(_key).xp;
            var bar = Bar.Make(Root, Palette.Gold, Palette.NavyDeep.WithA(0.7f));
            bar.GetComponent<RectTransform>().At(0, 1, 40, -830, 700, 26);
            bar.Set(xp / (float)GameData.XpToNext(level), true);
            var xpT = Ui.Text(Root, $"{xp} / {GameData.XpToNext(level)} XP", 24, Palette.TextDim, TextAnchor.MiddleLeft, true);
            xpT.rectTransform.At(0, 1, 760, -822, 300, 40);

            bool inTeam = Save.team.Contains(_key);
            {
                var tb = Ui.Button(Root, inTeam ? "Remove from team" : "Add to team", ToggleTeam, inTeam ? Ui.Style.Secondary : Ui.Style.Primary, 30);
                tb.GetComponent<RectTransform>().At(1, 1, -40, -880, 380, 84);
            }
        }

        string TypeLine()
        {
            var a = GameData.TypeOf(_key);
            return $"<size=26><color={Affinities.Hex(a)}>● {Affinities.Describe(a)}</color></size>";
        }

        string HunterInfo()
        {
            if (_key.StartsWith("echo:"))
            {
                var m = GameData.Monsters[_key.Substring(5)];
                return $"Bound echo of a district boss\n<size=26><color=#B9B2A6>Fights with its old fury.</color></size>\n{TypeLine()}";
            }
            var h = GameData.Hunters[_key];
            return $"{h.title}\n<size=26><color=#B9B2A6>{h.weapon} · {h.role}</color></size>\n{TypeLine()}\n<size=24><color=#B9B2A6>{h.lore}</color></size>";
        }

        void ToggleTeam()
        {
            var t = Save.team.ToList();
            int i = t.IndexOf(_key);
            if (i >= 0) t[i] = "";
            else
            {
                int free = t.IndexOf("");
                if (free < 0) { Chrome.Toast("Team is full. Remove someone first."); return; }
                t[free] = _key;
            }
            if (Chrome.Try(() => Progression.SetTeam(Save, t))) App.Show(this);
        }

        void Tabs(float y)
        {
            string[] names = { "Stats", "Skills", "Gear" };
            var row = Ui.Rect(Root, "tabs").Strip(true, y, 90, 30);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = Ui.Button(row, names[i], () => { _tab = k; App.Show(this); }, i == _tab ? Ui.Style.Primary : Ui.Style.Secondary, 34);
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i / 3f, 0); rt.anchorMax = new Vector2((i + 1) / 3f, 1);
                rt.offsetMin = new Vector2(6, 0); rt.offsetMax = new Vector2(-6, 0);
            }
        }

        static bool _withoutGear;

        void Stats(RectTransform c)
        {
            // Each stat: the total (or the total without gear), and where it comes from.
            var parts = StatDetail.Breakdown(Save, _key);
            var shown = StatDetail.Values(_withoutGear ? parts.withoutGear : parts.total);
            var start = StatDetail.Values(parts.start); var lv = StatDetail.Values(parts.levels);
            var starV = StatDetail.Values(parts.stars); var pt = StatDetail.Values(parts.points); var gr = StatDetail.Values(parts.gear); var sg = StatDetail.Values(parts.sigils);
            for (int i = 0; i < 5; i++)
            {
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "stat" + i);
                row.rectTransform.Strip(true, -i * 100, 92);
                var n = Ui.Text(row.transform, StatDetail.Names[i], 34, Palette.TextDim, TextAnchor.UpperLeft, true);
                n.rectTransform.Fill(30, 0, 0, 8);
                var v = Ui.Text(row.transform, StatDetail.Format(i, shown[i]), 38, Palette.TextMain, TextAnchor.UpperRight, true);
                v.rectTransform.Fill(0, 0, 30, 6);
                string Part(string label, double d) => Math.Abs(d) < 1e-6 ? null : $"{label} {StatDetail.FormatDelta(i, d)}";
                var bits = new[] { $"Base {StatDetail.Format(i, start[i])}", Part("Levels", lv[i]), Part("Stars", starV[i]), Part("Points", pt[i]), Part("Sigils", sg[i]),
                    _withoutGear ? null : Part("<color=#4ADE80>Gear</color>", gr[i]) }.Where(x => x != null);
                if (i == 4 && shown[i] > 1) bits = bits.Append($"over 100% adds {(Battle.CritDamage(shown[i]) - Battle.Rules.CritMult) * 100:0}% crit damage");
                var detail = Ui.Text(row.transform, string.Join("  ·  ", bits), 24, Palette.TextDim, TextAnchor.LowerLeft);
                detail.rectTransform.Fill(30, 8, 30, 0);
            }
            var toggle = Ui.Button(c, _withoutGear ? "Showing without gear" : "Showing with gear", () => { _withoutGear = !_withoutGear; App.Show(this); }, _withoutGear ? Ui.Style.Primary : Ui.Style.Ghost, 26);
            toggle.GetComponent<RectTransform>().At(1, 1, 0, -500, 380, 64);
            var powerText = Ui.Text(c, $"Power {Progression.Power(Save, _key):N0}  <color=#A7ADC4>({StatDetail.Power(parts.withoutGear):N0} without gear)</color>", 28, Palette.Gold, TextAnchor.MiddleLeft, true);
            powerText.rectTransform.At(0, 1, 10, -500, 600, 64);
            float y = 5 * 100 + 84;
            if (_key == "kai")
            {
                var pts = Ui.Text(c, $"Stat points to spend: <color=#F2C86B>{Save.kai.unspentPoints}</color>   STR {Save.kai.statPoints.str} · VIT {Save.kai.statPoints.vit} · AGI {Save.kai.statPoints.agi}", 30, Palette.TextMain, TextAnchor.MiddleLeft, true);
                pts.rectTransform.Strip(true, -y, 50);
                y += 60;
                string[] stats = { "str", "vit", "agi" };
                string[] labels = { "+ Strength", "+ Vitality", "+ Agility" };
                for (int i = 0; i < 3; i++)
                {
                    string st = stats[i];
                    var btn = Ui.Button(c, labels[i], () => { if (Chrome.Try(() => Progression.SpendStatPoint(Save, st))) { Sfx.Play(Sfx.Coin, 0.5f); App.Show(this); } }, Ui.Style.Secondary, 30);
                    btn.GetComponent<RectTransform>().At(0, 1, i * 345, -y, 330, 96);
                    btn.SetEnabled(Save.kai.unspentPoints > 0, "No stat points. Each level gives 5.");
                }
                y += 110;
                var tip = Ui.Text(c, $"One point: STR +{GameData.StrAtk:0.#} attack · VIT +{GameData.VitHp:0} health, +{GameData.VitDef:0.#} defense · AGI +{GameData.AgiSpd:0.#} speed, +{GameData.AgiCrit * 100:0.##}% crit", 26, Palette.TextDim, TextAnchor.MiddleLeft);
                tip.rectTransform.Strip(true, -y, 44);
                tip.resizeTextForBestFit = true; tip.resizeTextMinSize = 20; tip.resizeTextMaxSize = 26;
                y += 60;
                var sp = Save.kai.statPoints;
                if (Save.kai.statResets > 0 && sp.str + sp.vit + sp.agi > 0)
                {
                    var reset = Ui.Button(c, "Take all points back  (free, once)", () => Chrome.Dialog("Take all points back?",
                        $"All {sp.str + sp.vit + sp.agi} spent points come back for you to spend again. You can do this once.", "Take back", () =>
                        {
                            int n = 0;
                            if (Chrome.Try(() => n = Progression.ResetStatPoints(Save))) { Chrome.Toast($"{n} points to spend", Palette.Gold); App.Show(this); }
                        }), Ui.Style.Secondary, 30);
                    reset.GetComponent<RectTransform>().Strip(true, -y, 90);
                    y += 110;
                }
            }
            else
            {
                int cost = Progression.TrainCost(Save, _key);
                bool cap = Progression.LevelOf(Save, _key) >= Progression.LevelCapOf(Save, _key);
                bool echoKey = _key.StartsWith("echo:");
                var btn = Ui.Button(c, cap ? (echoKey ? "Rank up to raise the cap" : "Level cap reached") : $"Train to Lv {Progression.LevelOf(Save, _key) + 1}   ● {cost:N0}", () =>
                {
                    if (Chrome.Try(() => Progression.Train(Save, _key)))
                    {
                        Sfx.Play(Sfx.Reveal, 0.6f, 1.3f);
                        Chrome.Toast($"{GameData.UnitName(_key)} reached level {Progression.LevelOf(Save, _key)}", Palette.Gold);
                        App.Show(this);
                    }
                }, Ui.Style.Primary, 36);
                btn.GetComponent<RectTransform>().Strip(true, -y, 110);
                btn.SetEnabled(!cap && Save.gold >= cost, cap ? (echoKey ? "Rank this Echo up to raise the cap" : "Level cap reached") : $"Needs {cost - Save.gold:N0} more gold");
                var gain = UpgradePreview.Train(Save, _key);
                if (gain.Count > 0)
                {
                    var next = Ui.Text(c, "<color=#A7ADC4>At the next level:</color>  " + string.Join("   ", gain.Select(Arrow)), 28, Palette.TextMain, TextAnchor.MiddleCenter, true);
                    next.rectTransform.Strip(true, -(y + 120), 50);
                    next.resizeTextForBestFit = true; next.resizeTextMinSize = 18; next.resizeTextMaxSize = 28;
                }
                y += 190;
                if (Save.Hunter(_key) is HunterProgress hp) y = AscensionPanel(c, hp, y);
                else if (echoKey) y = EchoRankPanel(c, Save.EchoOf(_key.Substring(5)), y);
            }
            if (!_key.StartsWith("echo:")) { y = SigilPanel(c, y); y = LooksPanel(c, y); }
            c.sizeDelta = new Vector2(0, y + 20);
        }

        /// <summary>Surge Sigils on this hunter: +1% attack or health each, five at most, and two refunds for the whole game.</summary>
        float SigilPanel(RectTransform c, float y)
        {
            var on = Sigils.On(Save, _key);
            // Before the first one there is nothing to decide here yet.
            if (Save.sigils == 0 && on.Total == 0 && Save.sigilRefunds == 0 && !Difficulties.Unlocked(Save, Difficulty.Medium)) return y;
            bool worn = on.Total > 0;
            float h = worn ? 370 : 260;
            var box = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "sigils");
            box.rectTransform.Strip(true, -y, h);
            var head = Ui.Text(box.transform, $"Surge Sigils   <color=#F2C86B>{new string('◆', on.Total)}</color><color=#8A8FA8>{new string('◇', Sigils.MaxPerHunter - on.Total)}</color>", 36, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            head.rectTransform.Strip(true, -16, 56, 30);
            string has = worn ? $"+{on.atk}% attack, +{on.hp}% health.  " : "";
            var sub = Ui.Text(box.transform, $"{has}You have {Save.sigils}. Each Medium and Hard boss pays one the first time.", 28, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.Strip(true, -72, 44, 30);
            sub.resizeTextForBestFit = true; sub.resizeTextMinSize = 20; sub.resizeTextMaxSize = 28;
            var why = Sigils.Block(Save, _key);
            void Add(string label, bool attack, float x)
            {
                var b = Ui.Button(box.transform, label, () =>
                {
                    if (!Chrome.Try(() => Sigils.Place(Save, _key, attack))) return;
                    Sfx.Play(Sfx.Reveal, 0.6f, 1.2f);
                    App.Show(this);
                }, Ui.Style.Primary, 32);
                b.GetComponent<RectTransform>().AtC(x, 1, 0, -182, 450, 100);
                b.SetEnabled(why == null, why);
            }
            Add("+1% attack", true, 0.26f);
            Add("+1% health", false, 0.74f);
            if (worn)
            {
                int left = Sigils.RefundsLeft(Save);
                var back = Ui.Button(box.transform, $"Take them back  ({left} of {Sigils.FreeRefunds} left)", () => Chrome.Dialog("Take these sigils back?",
                    $"All {on.Total} sigils on {GameData.UnitName(_key)} come back to you. You can do this {(left == 1 ? "one more time" : "twice")}, on any hunter.", "Take back", () =>
                    {
                        if (Chrome.Try(() => Sigils.Refund(Save, _key))) App.Show(this);
                    }), Ui.Style.Ghost, 30);
                back.GetComponent<RectTransform>().AtC(0.5f, 1, 0, -302, 620, 96);
                back.SetEnabled(left > 0, Sigils.RefundBlock(Save, _key));
            }
            return y + h + 20;
        }

        /// <summary>The Echo's rank, its shards toward the next one, what each rank gives, and the rank-up button.</summary>
        float EchoRankPanel(RectTransform c, EchoProgress e, float y)
        {
            var track = EchoRank.Track(e.tier);
            float h = 110 + track.Count * 50 + 10;
            var box = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "echo-rank");
            box.rectTransform.Strip(true, -y, h);
            var head = Ui.Text(box.transform, $"Echo rank {e.tier}  <color=#F2C86B>{EchoRank.Names[e.tier - 1]}</color>", 36, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            head.rectTransform.Strip(true, -16, 56, 30);
            int need = EchoRank.CostToNext(e.tier);
            string subText = e.tier >= EchoRank.MaxTier
                ? "Top rank. This Echo is sworn to you."
                : $"Echo shards {e.shards} / {need}. Beat its boss again, or buy them in the Shard Shop.";
            var sub = Ui.Text(box.transform, subText, 26, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.Strip(true, -70, 40, 30);
            sub.resizeTextForBestFit = true; sub.resizeTextMinSize = 18; sub.resizeTextMaxSize = 26;
            float ty = 116;
            foreach (var (tier, text, unlocked) in track)
            {
                string mark = unlocked ? "<color=#4ADE80>✓</color>" : "<color=#A7ADC4>○</color>";
                var line = Ui.Text(box.transform, $"{mark}  <color=#F2C86B>{tier}  </color>{text}", 27, unlocked ? Palette.TextMain : Palette.TextDim, TextAnchor.MiddleLeft);
                line.rectTransform.Strip(true, -ty, 46, 30);
                line.resizeTextForBestFit = true; line.resizeTextMinSize = 18; line.resizeTextMaxSize = 27;
                ty += 50;
            }
            bool top = e.tier >= EchoRank.MaxTier;
            var b = Ui.Button(box.transform, top ? "Sworn" : $"Rank up   {e.shards} / {need}", () =>
            {
                if (Chrome.Try(() => EchoRank.RankUp(Save, e.id)))
                {
                    Sfx.Play(Sfx.Ult, 0.3f, 1.2f);
                    Chrome.Toast($"{GameData.UnitName(_key)} reached Echo rank {e.tier}", Palette.Gold);
                    App.Show(this);
                }
            }, Ui.Style.Primary, 30);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(24, 20); rt.offsetMax = new Vector2(-24, 100);
            b.SetEnabled(!top && e.shards >= need, top ? null : $"Needs {need - e.shards} more Echo shards");
            return y + h + 20;
        }

        /// <summary>Stars and what each milestone gives.</summary>
        float AscensionPanel(RectTransform c, HunterProgress hp, float y)
        {
            var track = Ascension.Track(hp.stars);
            float h = 110 + track.Count * 50 + 120;
            var box = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "ascension");
            box.rectTransform.Strip(true, -y, h);
            var head = Ui.Text(box.transform, $"Ascension   <color=#F2C86B>{Ui.Stars(hp.stars)}</color><color=#8A8FA8>{new string('★', Ascension.MaxStars - hp.stars)}</color>", 36, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            head.rectTransform.Strip(true, -16, 56, 30);
            var sub = Ui.Text(box.transform, hp.stars < Ascension.MaxStars ? "Summon this hunter again to add a star." : $"Max stars. New copies give {Ascension.ShardsPerCopy[GameData.Hunters[_key].rank ?? HunterRank.B]} shards.", 26, Palette.TextDim, TextAnchor.MiddleLeft);
            sub.rectTransform.Strip(true, -70, 40, 30);
            float ty = 116;
            foreach (var (stars, text, unlocked) in track)
            {
                string mark = unlocked ? "<color=#4ADE80>✓</color>" : "<color=#A7ADC4>○</color>";
                string label = stars > Ascension.MaxStars ? "" : $"{stars}★  ";
                var line = Ui.Text(box.transform, $"{mark}  <color=#F2C86B>{label}</color>{text}", 27, unlocked ? Palette.TextMain : Palette.TextDim, TextAnchor.MiddleLeft);
                line.rectTransform.Strip(true, -ty, 46, 30);
                line.resizeTextForBestFit = true; line.resizeTextMinSize = 18; line.resizeTextMaxSize = 27;
                ty += 50;
            }
            return y + h + 20;
        }

        /// <summary>
        /// The looks picker: Base, Awakened (6 stars) and every skin for this hunter. Owned looks are worn with a tap;
        /// a skin not owned yet opens its preview in the Wardrobe. While skins are off (Features.Skins) it has only
        /// Base and Awakened and no Wardrobe button, and Kai, who has no Awakened look, gets no panel.
        /// </summary>
        float LooksPanel(RectTransform c, float y)
        {
            var hp = Save.Hunter(_key);
            bool skins = Skins.Enabled;
            if (!skins && hp == null) return y;
            string current = Skins.LookOf(Save, _key);
            var options = new List<(string look, string label, bool can, string note)> { ("", "Base look", true, "") };
            if (hp != null)
            {
                bool awake = Ascension.Awakened(hp.stars);
                options.Add((Ascension.AwakenedLook, "Awakened", awake, awake ? "" : "6★"));
            }
            foreach (var k in Skins.For(_key))
                options.Add((k.id, k.name, Skins.Owns(Save, k.id), Skins.Owns(Save, k.id) ? "" : "◆ " + k.price));
            int rows = (options.Count + 1) / 2;
            float h = 90 + rows * 110 + (skins ? 90 : 20);
            var box = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "looks");
            box.rectTransform.Strip(true, -y, h);
            var head = Ui.Text(box.transform, "Looks", 36, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            head.rectTransform.Strip(true, -16, 56, 30);
            for (int i = 0; i < options.Count; i++)
            {
                var (look, label, can, note) = options[i];
                bool on = current == look;
                var skin = Skins.Get(look);
                string text = note == "" ? label : $"{label}  <size=24><color=#B9B2A6>{note}</color></size>";
                var b = Ui.Button(box.transform, text, () =>
                {
                    if (skin != null && !Skins.Owns(Save, look)) { App.Show(new SkinPreviewScreen(look, () => new HunterScreen(_key))); return; }
                    if (Chrome.Try(() => Skins.Wear(Save, _key, look))) { App.Persist(); Sfx.Play(Sfx.Reveal, 0.5f, 1.2f); App.Show(this); }
                }, on ? Ui.Style.Primary : Ui.Style.Secondary, 28);
                var rt = b.GetComponent<RectTransform>();
                int col = i % 2, row = i / 2;
                rt.anchorMin = new Vector2(col / 2f, 1); rt.anchorMax = new Vector2((col + 1) / 2f, 1);
                rt.pivot = new Vector2(0.5f, 1);
                rt.offsetMin = new Vector2(24, -(90 + row * 110 + 96)); rt.offsetMax = new Vector2(-24, -(90 + row * 110));
                b.SetEnabled(!on && (can || skin != null), on ? null : "Opens at 6 stars");
            }
            if (skins)
            {
                var shop = Ui.Button(box.transform, "Open the Wardrobe", () => App.Show(new WardrobeScreen(() => new HunterScreen(_key))), Ui.Style.Ghost, 28);
                var srt = shop.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0.5f, 0);
                srt.offsetMin = new Vector2(24, 14); srt.offsetMax = new Vector2(-24, 84);
            }
            return y + h + 20;
        }

        List<SkillInfo> SkillList()
        {
            var setup = new BattleSetup { seed = 1 };
            setup.allies.Add(Progression.UnitDefOf(Save, _key));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            var b = new Battle(setup);
            return b.Units.First(u => u.side == Side.Ally).skills;
        }

        void Skills(RectTransform c)
        {
            var skills = SkillList();
            var color = Chrome.KeyColor(_key);
            float y = 0;
            // Kai's inherited skills show once, in the "Inherited from bosses" list below.
            foreach (var s in skills.Where(x => _key != "kai" || x.id < SkillSlot.Inherit1))
            {
                var slot = s.id;
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "skill");
                row.rectTransform.Strip(true, -y, 300);
                var icon = Ui.Image(row.transform, Art.Circle, Color.Lerp(Palette.Glass, color, 0.4f), "iconbg");
                icon.rectTransform.At(0, 1, 20, -20, 130, 130);
                var ic = Ui.Image(icon.transform, Icons.Skill(s.name) ?? Art.S(Chrome.SkillIcon(s.fx, s.kind)), Color.white, "icon");
                ic.rectTransform.Fill(22, 22, 22, 22);
                ic.preserveAspect = true;
                string kind = slot == SkillSlot.Ultimate ? "Ultimate" : slot == SkillSlot.Skill ? $"Skill · cooldown {s.cooldown}"
                    : slot == SkillSlot.Relic ? $"Relic · cooldown {s.cooldown}" : slot >= SkillSlot.Inherit1 ? $"Inherited · cooldown {s.cooldown}" : "Basic";
                var n = Ui.Text(row.transform, $"{s.name}  <size=26><color=#A7ADC4>Lv {s.level} · {kind}</color></size>", 36, Palette.GoldLight, TextAnchor.UpperLeft, true);
                n.rectTransform.Fill(170, 150, 20, 20);
                var d = Ui.Text(row.transform, s.description, 27, Palette.TextMain, TextAnchor.UpperLeft);
                // Between the title and the next-level line: the old box (bottom 80, top 140) sat
                // ON the next-level line, so any description past one line printed over it.
                d.rectTransform.Fill(170, 146, 20, 62);
                d.resizeTextForBestFit = true; d.resizeTextMinSize = 20; d.resizeTextMaxSize = 27;
                // A Relic's skill and Kai's inherited skills have no level of their own (inherited ones grow with his
                // skill level), so they get no upgrade controls.
                if (slot > SkillSlot.Ultimate) { y += 316; continue; }
                // What the next level changes, so the player knows what the gold buys.
                var change = UpgradePreview.Skill(Save, _key, slot);
                if (change.Count > 0)
                {
                    var next = Ui.Text(row.transform, "<color=#A7ADC4>Next level:</color>  " + string.Join("   ", change.Select(Arrow)), 26, Palette.TextMain, TextAnchor.MiddleLeft, true);
                    next.rectTransform.At(0, 0, 170, 96, 820, 44);
                    next.horizontalOverflow = HorizontalWrapMode.Wrap;
                    next.resizeTextForBestFit = true; next.resizeTextMinSize = 18; next.resizeTextMaxSize = 26;
                }
                string block = Progression.SkillUpgradeBlock(Save, _key, slot);
                int cost = Progression.SkillUpgradeCost(Save, _key, slot);
                bool max = block == "Max level";
                var btn = Ui.Button(row.transform, max ? "Max level" : $"Upgrade  ● {cost:N0}", () =>
                {
                    if (Chrome.Try(() => Progression.UpgradeSkill(Save, _key, slot))) { Sfx.Play(Sfx.Ult, 0.25f, 1.4f); App.Show(this); }
                }, Ui.Style.Primary, 28);
                btn.GetComponent<RectTransform>().At(1, 0, -20, 16, 320, 70);
                btn.SetEnabled(block == null, block == "Not enough gold" ? $"Needs {cost - Save.gold:N0} more gold" : block);
                bool bookOk = false;
                if (!max && Save.skillBooks > 0)
                {
                    // Skill books from the Shard Shop pay for an upgrade in place of gold.
                    bookOk = Progression.SkillUpgradeBlock(Save, _key, slot, useBook: true) == null;
                }
                if (bookOk)
                {
                    var book = Ui.Button(row.transform, $"Use book ({Save.skillBooks})", () =>
                    {
                        if (Chrome.Try(() => Progression.UpgradeSkill(Save, _key, slot, useBook: true))) { Sfx.Play(Sfx.Ult, 0.25f, 1.4f); App.Show(this); }
                    }, Ui.Style.Secondary, 26);
                    book.GetComponent<RectTransform>().At(1, 0, -350, 16, 260, 70);
                }
                if (block != null && !max && !bookOk)
                {
                    var why = Ui.Text(row.transform, block, 24, Palette.Hex("#FCA5A5"), TextAnchor.MiddleRight, true);
                    why.rectTransform.At(1, 0, -360, 16, 400, 70);
                }
                y += 316;
            }
            if (_key == "kai") y = KaiInheritances(c, y, color);
            // Bottom padding, and more than the other lists' 20: with four skills the content
            // barely exceeds a tall phone's viewport, which left almost no scroll range and the
            // fourth card stuck below the fold (Subarna, 2026-12-14). The pad gives the scroll
            // real range and lets the last card lift fully into view.
            c.sizeDelta = new Vector2(0, y + 120);
        }

        /// <summary>Everything Kai inherits from the Season 1 bosses (KaiKit), learned or still locked, under his skills.</summary>
        float KaiInheritances(RectTransform c, float y, Color color)
        {
            int beaten = KaiKit.BossesBeaten(Save);
            var head = Ui.Text(c, "Inherited from bosses", 34, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            head.rectTransform.Strip(true, -y, 60);
            y += 70;
            foreach (var x in KaiKit.All)
            {
                bool learned = x.district < beaten;
                var row = Ui.Panel(c, new Color(1, 1, 1, learned ? 0.05f : 0.02f), "inherit");
                row.rectTransform.Strip(true, -y, 170);
                var icon = Ui.Image(row.transform, Art.Circle, Color.Lerp(Palette.Glass, color, learned ? 0.4f : 0.1f), "iconbg");
                icon.rectTransform.At(0, 1, 20, -20, 110, 110);
                var sprite = Icons.Skill(x.Name) ?? Art.S(x.skill != null ? Chrome.SkillIcon(x.skill.fx, x.skill.kind) : Art.ChainTex);
                var ic = Ui.Image(icon.transform, sprite, learned ? Color.white : new Color(1, 1, 1, 0.35f), "icon");
                ic.rectTransform.Fill(18, 18, 18, 18);
                ic.preserveAspect = true;
                string state = learned ? "<color=#4ADE80>Learned</color>" : $"<color=#A7ADC4>Beat the {x.boss} to learn</color>";
                var n = Ui.Text(row.transform, $"{x.Name}  <size=24>{state}</size>", 32, learned ? Palette.GoldLight : Palette.TextDim, TextAnchor.UpperLeft, true);
                n.rectTransform.Fill(150, 110, 20, 14);
                var d = Ui.Text(row.transform, x.Description, 25, learned ? Palette.TextMain : Palette.TextDim, TextAnchor.UpperLeft);
                d.rectTransform.Fill(150, 14, 20, 60);
                d.resizeTextForBestFit = true; d.resizeTextMinSize = 18; d.resizeTextMaxSize = 25;
                y += 184;
            }
            return y;
        }

        /// <summary>"ATK 46 → 52" with the new value in green.</summary>
        public static string Arrow(StatChange c) => $"{c.label} {c.from} → <color=#4ADE80>{c.to}</color>";
    }

    /// <summary>Text for one gear item: name with rarity colour, item level, main stat and substats.</summary>
    public static class GearPicker
    {
        public static string Describe(GearItem it)
        {
            string main = Gear.MainLine(it);
            string subs = string.Join(" · ", it.subs.Select(Gear.SubLabel));
            var relic = Relics.SkillFor(it);
            if (relic != null) subs = $"<color=#F2C86B>{relic.name}</color>, every {relic.cooldown} turns: {relic.description}" + (subs.Length > 0 ? "  ·  " + subs : "");
            if (Resonance.Get(it.duo) is Duo duo)
            {
                var save = App.I != null ? App.I.Save : null;
                string partner = save != null ? Resonance.PartnerOf(save, it) : null;
                string other = duo.halves[1 - it.duoHalf];
                subs = $"<color=#F9A8D4>Duo · {duo.name}</color>: {Resonance.EffectText(duo.effect)} " +
                       (partner != null ? $"<color=#4ADE80>(linked with {GameData.UnitName(partner)})</color>" : $"<color=#B9B2A6>(a teammate needs {other})</color>") +
                       (subs.Length > 0 ? "  ·  " + subs : "");
            }
            if (Infusion.IsInfused(it)) subs = $"<color={Affinities.Hex(it.infusion)}>{it.infusion} infused</color>: {Infusion.EffectText(it.infusion)}" + (subs.Length > 0 ? "  ·  " + subs : "");
            var set = GearSets.Get(it.set);
            if (set != null) subs = $"<color=#C4B5FD>{set.name} set</color>" + (subs.Length > 0 ? "  ·  " + subs : "");
            if (EchoForge.Of(it.forged) is ForgedPiece fp)
            {
                var save = App.I != null ? App.I.Save : null;
                bool live = save != null && save.EchoOf(fp.bossId) != null;
                string boss = GameData.Monsters[fp.bossId].name;
                subs = $"<color=#F2C86B>Echo-forged · {fp.perkName}</color>: {EchoForge.PerkText(fp.perk)} " +
                       (live ? "<color=#4ADE80>(active)</color>" : $"<color=#F87171>(bind the {boss} Echo to wake it)</color>") +
                       (subs.Length > 0 ? "  ·  " + subs : "");
            }
            string enh = it.enhance > 0 ? $" +{it.enhance}" : "";
            if (it.stage > 0) enh = $" <color=#F2C86B>{new string('✦', it.stage)}</color>" + enh;
            return $"<color={Gear.RarityColors[it.rarity]}>{it.name}{enh}</color>  <size=24><color=#B9B2A6>iLv {it.itemLevel}</color></size>\n<size=26>{main}</size>\n<size=24><color=#B9B2A6>{subs}</color></size>";
        }
    }
}
