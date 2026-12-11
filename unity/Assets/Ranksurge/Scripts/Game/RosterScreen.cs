using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Hunter collection and team building. Tap a team slot, then a hunter, to swap them in.</summary>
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
            Chrome.UiBackdrop(FullRoot, "old-market-bg", 0.72f);
            Chrome.TopBar(Root, Save, "Hunters", () => App.Show(new MapScreen()));
            BuildTeam();
            BuildGrid();
            Chrome.BottomNav(Root, Chrome.Tab.Heroes);
            Guide.Once(Guide.TeamIntro, "Build your team",
                "Four hunters go into each fight. Tap a hunter to see their skills and level them up. " +
                "Types matter: Ember beats Frost, Frost beats Storm, Storm beats Ember.", top: true);
        }

        public override void Back() => App.Show(new MapScreen());

        void BuildTeam()
        {
            _team = Ui.Rect(Root, "team").Strip(true, -140, 270, 30);
            var bg = Ui.Panel(_team, new Color(0, 0, 0, 0.55f), "bg");
            bg.rectTransform.Fill();
            var label = Ui.Text(_team, $"TEAM  ·  power {Progression.TeamPower(Save):N0}", 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
            label.rectTransform.Strip(true, -8, 44, 24);
            bool newcomers = _new.Any(k => !Save.team.Contains(k));
            string hintText = _slot >= 0 ? "Pick a hunter below for this slot" : newcomers ? "Tap a slot, then a NEW hunter" : "Tap a slot to change it";
            var hint = Ui.Text(_team, hintText, 26, _slot >= 0 || newcomers ? Palette.SurgeGold : Palette.TextDim, TextAnchor.MiddleRight, true);
            hint.rectTransform.Strip(true, -8, 44, 24);
            for (int i = 0; i < Progression.TeamSize; i++)
            {
                int slot = i;
                var key = Save.team[i];
                bool sel = slot == _slot;
                var f = Ui.Image(_team, Art.Circle, sel ? Palette.SurgeGold : string.IsNullOrEmpty(key) ? new Color(1, 1, 1, 0.12f) : Chrome.KeyColor(key), "slot" + i);
                f.rectTransform.At(0, 0, 40 + i * 250, 24, 180, 180);
                if (sel) { var glow = Ui.Image(f.transform, Art.Glow, Palette.SurgeGold.WithA(0.6f), "glow"); glow.rectTransform.Fill(-60, -60, -60, -60); glow.transform.SetAsFirstSibling(); glow.gameObject.AddComponent<Pulse>(); }
                if (string.IsNullOrEmpty(key))
                {
                    var plus = Ui.Text(f.transform, "+", 90, Palette.TextDim, TextAnchor.MiddleCenter, true);
                    plus.rectTransform.Fill();
                }
                else
                {
                    var pic = Ui.Image(f.transform, Chrome.KeyRound(key), Color.white, "pic");
                    pic.rectTransform.Fill(7, 7, 7, 7); pic.preserveAspect = true;
                    var n = Ui.Text(f.transform, GameData.UnitName(key), 24, Palette.Parchment, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
                    n.rectTransform.AtC(0.5f, 0, 0, -6, 240, 36);
                }
                f.Tappable(() =>
                {
                    if (_slot == slot && !string.IsNullOrEmpty(Save.team[slot]))
                    {
                        var t = Save.team.ToList(); t[slot] = "";
                        if (Chrome.Try(() => Progression.SetTeam(Save, t))) Chrome.Toast("Removed from the team");
                        _slot = -1;
                    }
                    else _slot = _slot == slot ? -1 : slot;
                    App.Show(this);
                });
            }
        }

        void BuildGrid()
        {
            var keys = Progression.RosterKeys(Save)
                .OrderByDescending(k => _new.Contains(k))
                .ThenByDescending(k => Progression.Power(Save, k)).ToList();
            var view = Scroll.Make(Root, "grid", 0, 180, 0, 430);
            const int cols = 3; const float w = 330, h = 430, gap = 20;
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                float x = 30 + (i % cols) * (w + gap), y = 10 + (i / cols) * (h + gap);
                var card = Card(view.content, key, w, h);
                card.rectTransform.At(0, 1, x, -y, w, h);
                card.Tappable(() =>
                {
                    if (_slot >= 0)
                    {
                        var t = Save.team.ToList();
                        int already = t.IndexOf(key);
                        if (already >= 0) t[already] = t[_slot];
                        t[_slot] = key;
                        if (Chrome.Try(() => Progression.SetTeam(Save, t))) { Sfx.Play(Sfx.Shield, 0.5f, 1.3f); _slot = -1; App.Show(this); }
                    }
                    else App.Show(new HunterScreen(key));
                });
            }
            view.content.sizeDelta = new Vector2(0, 20 + ((keys.Count + cols - 1) / cols) * (h + gap));
        }

        Image Card(RectTransform parent, string key, float w, float h)
        {
            var rank = Chrome.KeyRank(key, Save);
            var rc = Palette.Rank(rank);
            var card = Ui.Panel(parent, new Color(0.08f, 0.075f, 0.085f, 0.95f), "card-" + key);
            var frame = Ui.Image(card.transform, Art.RoundedOutline, rc.WithA(0.8f), "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var glow = Ui.Image(card.transform, Art.Glow, Chrome.KeyColor(key).WithA(0.35f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -150, 420, 360);
            var pic = Ui.Image(card.transform, Chrome.KeyRound(key), Color.white, "pic");
            pic.rectTransform.AtC(0.5f, 1, 0, -150, 240, 240); pic.preserveAspect = true;
            var badge = Ui.Image(card.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 12, -12, 70, 70);
            var r = Ui.Text(badge.transform, rank, 34, Palette.Ink, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();
            var type = GameData.TypeOf(key);
            var name = Ui.Text(card.transform, $"<color={Affinities.Hex(type)}>●</color> " + GameData.UnitName(key), 32, Palette.Parchment, TextAnchor.MiddleCenter, true).Shadowed();
            name.rectTransform.Strip(false, 92, 44, 10);
            int stars = Progression.StarsOf(Save, key);
            var info = Ui.Text(card.transform, $"Lv {Progression.LevelOf(Save, key)}  <color=#F5B83D>{Ui.Stars(stars)}</color>", 28, Palette.TextDim, TextAnchor.MiddleCenter, true);
            info.rectTransform.Strip(false, 52, 40, 10);
            var power = Ui.Text(card.transform, $"⚡ {Progression.Power(Save, key):N0}", 26, Palette.SurgeGold, TextAnchor.MiddleCenter, true);
            power.rectTransform.Strip(false, 14, 38, 10);
            if (Save.team.Contains(key))
            {
                var inTeam = Ui.Image(card.transform, Art.Blade, Palette.SurgeGold, "team");
                inTeam.rectTransform.At(1, 1, -10, -14, 110, 44);
                var t = Ui.Text(inTeam.transform, "TEAM", 24, Palette.Ink, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
            }
            if (_new.Contains(key))
            {
                var tag = Ui.Image(card.transform, Art.Blade, Palette.Hex("#BEF264"), "new");
                tag.rectTransform.At(1, 1, -10, Save.team.Contains(key) ? -64 : -14, 110, 44);
                var t = Ui.Text(tag.transform, "NEW", 24, Palette.Ink, TextAnchor.MiddleCenter, true);
                t.rectTransform.Fill();
                tag.gameObject.AddComponent<Pulse>();
            }
            return card;
        }
    }

    /// <summary>Vertical scroll area built in code.</summary>
    public static class Scroll
    {
        public static ScrollRect Make(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            var root = Ui.Rect(parent, name).Fill(left, bottom, right, top);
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
    }

    /// <summary>One unit up close: art, stats, Kai's stat points, training, skill upgrades and gear.</summary>
    public sealed class HunterScreen : GameScreen
    {
        readonly string _key;
        static int _tab;

        public HunterScreen(string key) { _key = key; }

        protected override void Build()
        {
            var color = Chrome.KeyColor(_key);
            Chrome.UiBackdrop(FullRoot, "old-market-bg", 0.8f);
            var glow = Ui.Image(Root, Art.Glow, color.WithA(0.55f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -560, 1300, 900);
            glow.gameObject.AddComponent<Pulse>();
            var body = Ui.Image(Root, Chrome.KeyBody(_key), Color.white, "art");
            body.preserveAspect = true;
            body.rectTransform.AtC(0.5f, 1, 120, -560, 900, 820);
            var shade = Ui.Image(Root, Art.GradientV, new Color(0, 0, 0, 0.9f), "shade");
            shade.rectTransform.Strip(false, 0, 1180);

            Chrome.TopBar(Root, Save, "", () => App.Show(new RosterScreen()));
            Header(color);
            Tabs();
            var content = Ui.Rect(Root, "content").Fill(30, 40, 30, 1090);
            if (_tab == 0) Stats(content); else if (_tab == 1) Skills(content); else GearTab(content);
        }

        public override void Back() => App.Show(new RosterScreen());

        void Header(Color color)
        {
            string rank = Chrome.KeyRank(_key, Save);
            int level = Progression.LevelOf(Save, _key);
            var info = HunterInfo();
            var name = Ui.Text(Root, GameData.UnitName(_key), 76, Palette.SurgeCore, TextAnchor.MiddleLeft, true).Outlined(color.WithA(0.8f), 3).Shadowed(5, 0.8f);
            name.rectTransform.At(0, 1, 40, -160, 800, 100);
            var title = Ui.Text(Root, info, 30, Palette.Parchment, TextAnchor.UpperLeft, true).Shadowed();
            title.rectTransform.At(0, 1, 44, -262, 560, 320);
            var badge = Ui.Image(Root, Art.Diamond, Palette.Rank(rank), "rank");
            badge.rectTransform.At(1, 1, -40, -160, 130, 130);
            var r = Ui.Text(badge.transform, rank, 64, Palette.Ink, TextAnchor.MiddleCenter, true);
            r.rectTransform.Fill();

            var lvl = Ui.Text(Root, $"Lv {level}   <color=#F5B83D>{Ui.Stars(Progression.StarsOf(Save, _key))}</color>   ⚡ {Progression.Power(Save, _key):N0}", 40, Palette.Parchment, TextAnchor.MiddleLeft, true).Shadowed();
            lvl.rectTransform.At(0, 1, 40, -760, 900, 60);
            int xp = _key == "kai" ? Save.kai.xp : _key.StartsWith("echo:") ? Save.EchoOf(_key.Substring(5)).xp : Save.Hunter(_key).xp;
            var bar = Bar.Make(Root, Palette.SurgeGold, new Color(0, 0, 0, 0.7f));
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

        void Tabs()
        {
            string[] names = { "Stats", "Skills", "Gear" };
            var row = Ui.Rect(Root, "tabs").Strip(true, -980, 90, 30);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = Ui.Button(row, names[i], () => { _tab = k; App.Show(this); }, i == _tab ? Ui.Style.Primary : Ui.Style.Secondary, 34);
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i / 3f, 0); rt.anchorMax = new Vector2((i + 1) / 3f, 1);
                rt.offsetMin = new Vector2(6, 0); rt.offsetMax = new Vector2(-6, 0);
            }
        }

        void Stats(RectTransform c)
        {
            var b = Progression.BaseStats(Save, _key);
            var t = Progression.TotalStats(Save, _key);
            string[] names = { "Health", "Attack", "Defense", "Speed", "Critical" };
            double[] baseV = { b.hp, b.atk, b.def, b.spd, b.crit };
            double[] totV = { t.hp, t.atk, t.def, t.spd, t.crit };
            for (int i = 0; i < 5; i++)
            {
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "stat" + i);
                row.rectTransform.Strip(true, -i * 84, 74);
                var n = Ui.Text(row.transform, names[i], 34, Palette.TextDim, TextAnchor.MiddleLeft, true);
                n.rectTransform.Fill(30, 0, 0, 0);
                double gear = totV[i] - baseV[i];
                string val = i == 4 ? $"{totV[i] * 100:0}%" : $"{Math.Round(totV[i]):N0}";
                string g = gear > 0.0001 ? (i == 4 ? $"  <color=#4ADE80>(+{gear * 100:0}%)</color>" : $"  <color=#4ADE80>(+{Math.Round(gear):N0})</color>") : "";
                var v = Ui.Text(row.transform, val + g, 36, Palette.Parchment, TextAnchor.MiddleRight, true);
                v.rectTransform.Fill(0, 0, 30, 0);
            }
            float y = 5 * 84 + 20;
            if (_key == "kai")
            {
                var pts = Ui.Text(c, $"Stat points to spend: <color=#F5B83D>{Save.kai.unspentPoints}</color>   STR {Save.kai.statPoints.str} · VIT {Save.kai.statPoints.vit} · AGI {Save.kai.statPoints.agi}", 30, Palette.Parchment, TextAnchor.MiddleLeft, true);
                pts.rectTransform.Strip(true, -y, 50);
                y += 60;
                string[] stats = { "str", "vit", "agi" };
                string[] labels = { "+ Strength", "+ Vitality", "+ Agility" };
                for (int i = 0; i < 3; i++)
                {
                    string st = stats[i];
                    var btn = Ui.Button(c, labels[i], () => { if (Chrome.Try(() => Progression.SpendStatPoint(Save, st))) { Sfx.Play(Sfx.Coin, 0.5f); App.Show(this); } }, Ui.Style.Secondary, 30);
                    btn.GetComponent<RectTransform>().At(0, 1, i * 345, -y, 330, 96);
                    btn.SetEnabled(Save.kai.unspentPoints > 0);
                }
                y += 110;
                var tip = Ui.Text(c, "Kai grows by fighting. Each level gives 5 stat points.", 26, Palette.TextDim, TextAnchor.MiddleLeft);
                tip.rectTransform.Strip(true, -y, 44);
            }
            else
            {
                int cost = Progression.TrainCost(Save, _key);
                bool cap = Progression.LevelOf(Save, _key) >= Breach.HunterLevelCap;
                var btn = Ui.Button(c, cap ? "Level cap reached" : $"Train to Lv {Progression.LevelOf(Save, _key) + 1}   ● {cost:N0}", () =>
                {
                    if (Chrome.Try(() => Progression.Train(Save, _key)))
                    {
                        Sfx.Play(Sfx.Reveal, 0.6f, 1.3f);
                        Chrome.Toast($"{GameData.UnitName(_key)} reached level {Progression.LevelOf(Save, _key)}", Palette.SurgeGold);
                        App.Show(this);
                    }
                }, Ui.Style.Primary, 36);
                btn.GetComponent<RectTransform>().Strip(true, -y, 110);
                btn.SetEnabled(!cap && Save.gold >= cost);
            }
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
            foreach (var s in skills)
            {
                var slot = s.id;
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "skill");
                row.rectTransform.Strip(true, -y, 250);
                var icon = Ui.Image(row.transform, Art.Circle, Color.Lerp(Palette.Slate, color, 0.4f), "iconbg");
                icon.rectTransform.At(0, 1, 20, -20, 130, 130);
                var ic = Ui.Image(icon.transform, Art.S(Chrome.SkillIcon(s.fx, s.kind)), color, "icon");
                ic.rectTransform.Fill(22, 22, 22, 22);
                ic.material = Art.Additive;
                string kind = slot == SkillSlot.Ultimate ? "ULTIMATE" : slot == SkillSlot.Skill ? $"SKILL · cooldown {s.cooldown}" : "BASIC";
                var n = Ui.Text(row.transform, $"{s.name}  <size=26><color=#B9B2A6>Lv {s.level} · {kind}</color></size>", 36, Palette.SurgeCore, TextAnchor.UpperLeft, true);
                n.rectTransform.Fill(170, 150, 20, 20);
                var d = Ui.Text(row.transform, s.description, 27, Palette.Parchment, TextAnchor.UpperLeft);
                d.rectTransform.Fill(170, 80, 20, 75);
                string block = Progression.SkillUpgradeBlock(Save, _key, slot);
                int cost = Progression.SkillUpgradeCost(Save, _key, slot);
                bool max = block == "Max level";
                var btn = Ui.Button(row.transform, max ? "Max level" : $"Upgrade  ● {cost:N0}", () =>
                {
                    if (Chrome.Try(() => Progression.UpgradeSkill(Save, _key, slot))) { Sfx.Play(Sfx.Ult, 0.5f, 1.4f); App.Show(this); }
                }, Ui.Style.Primary, 28);
                btn.GetComponent<RectTransform>().At(1, 0, -20, 16, 320, 70);
                btn.SetEnabled(block == null);
                if (block != null && !max)
                {
                    var why = Ui.Text(row.transform, block, 24, Palette.Hex("#FCA5A5"), TextAnchor.MiddleRight, true);
                    why.rectTransform.At(1, 0, -360, 16, 400, 70);
                }
                y += 266;
            }
        }

        void GearTab(RectTransform c)
        {
            float y = 0;
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var it = Progression.GearOf(Save, _key).FirstOrDefault(g => g.slot == slot);
                var row = Ui.Panel(c, new Color(1, 1, 1, 0.05f), "gear-" + slot);
                row.rectTransform.Strip(true, -y, 170);
                var icon = Ui.Image(row.transform, Art.Diamond, it != null ? Palette.Hex(Gear.RarityColors[it.rarity]) : new Color(1, 1, 1, 0.15f), "icon");
                icon.rectTransform.At(0, 0.5f, 24, 0, 120, 120);
                var letter = Ui.Text(icon.transform, slot.ToString().Substring(0, 1), 50, Palette.Ink, TextAnchor.MiddleCenter, true);
                letter.rectTransform.Fill();
                var text = it == null ? $"<color=#B9B2A6>{slot}: empty</color>" : GearPicker.Describe(it);
                var t = Ui.Text(row.transform, text, 30, Palette.Parchment, TextAnchor.MiddleLeft, true);
                t.rectTransform.Fill(170, 10, 20, 10);
                var s = slot;
                row.Tappable(() => new GearPicker(Root, Save, _key, s, () => App.Show(this)).Open());
                y += 186;
            }
            var auto = Ui.Button(c, "Auto-equip best", () => { if (Chrome.Try(() => Progression.AutoEquip(Save, _key))) { Sfx.Play(Sfx.Shield, 0.6f); App.Show(this); } }, Ui.Style.Primary, 36);
            auto.GetComponent<RectTransform>().Strip(true, -y - 10, 110);
            var count = Ui.Text(c, $"{Save.inventory.Count} items in your stash. Tap a slot to equip, enhance or salvage.", 26, Palette.TextDim, TextAnchor.MiddleCenter);
            count.rectTransform.Strip(true, -y - 140, 50);
        }
    }

    /// <summary>Stash for one gear slot: equip, enhance and salvage.</summary>
    public sealed class GearPicker
    {
        readonly RectTransform _root; readonly PlayerSave _s; readonly string _key; readonly GearSlot _slot; readonly Action _changed;

        public GearPicker(RectTransform root, PlayerSave s, string key, GearSlot slot, Action changed) { _root = root; _s = s; _key = key; _slot = slot; _changed = changed; }

        public static string Describe(GearItem it)
        {
            var m = Gear.ItemStats(it);
            string main = it.slot == GearSlot.Weapon ? $"ATK +{m.atk}" : it.slot == GearSlot.Armor ? $"HP +{m.hp} · DEF +{m.def}" : $"SPD +{m.spd} · CRIT +{m.crit * 100:0.#}%";
            string subs = string.Join(" · ", it.subs.Select(Gear.SubLabel));
            string enh = it.enhance > 0 ? $" +{it.enhance}" : "";
            return $"<color={Gear.RarityColors[it.rarity]}>{it.name}{enh}</color>  <size=24><color=#B9B2A6>iLv {it.itemLevel}</color></size>\n<size=26>{main}</size>\n<size=24><color=#B9B2A6>{subs}</color></size>";
        }

        public void Open()
        {
            var shade = Ui.Image(_root, Art.Pixel, new Color(0, 0, 0, 0.75f), "picker");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.Fill(20, 120, 20, 200);
            var title = Ui.Text(panel.transform, $"{_slot} for {GameData.UnitName(_key)}", 44, Palette.SurgeCore, TextAnchor.MiddleLeft, true);
            title.rectTransform.Strip(true, -20, 70, 30);
            var gold = Ui.Text(panel.transform, $"● {_s.gold:N0}", 34, Palette.SurgeGold, TextAnchor.MiddleRight, true);
            gold.rectTransform.Strip(true, -20, 70, 30);
            var close = Ui.Button(panel.transform, "Done", () => { UnityEngine.Object.Destroy(shade.gameObject); _changed(); }, Ui.Style.Secondary, 36);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 70, 360, 100);

            var items = _s.inventory.Where(g => g.slot == _slot).OrderByDescending(g => g.equippedBy == _key).ThenByDescending(Gear.ItemScore).ToList();
            var view = Scroll.Make(panel.rectTransform, "list", 20, 140, 20, 110);
            if (items.Count == 0)
            {
                var none = Ui.Text(view.content, "No gear for this slot yet. Clear breaches to find some.", 32, Palette.TextDim);
                none.rectTransform.Strip(true, -40, 100, 30);
            }
            float y = 0;
            foreach (var it in items)
            {
                var item = it;
                var row = Ui.Panel(view.content, it.equippedBy == _key ? Palette.SurgeGold.WithA(0.18f) : new Color(1, 1, 1, 0.05f), "item");
                row.rectTransform.Strip(true, -y, 220, 10);
                var t = Ui.Text(row.transform, Describe(it), 32, Palette.Parchment, TextAnchor.UpperLeft, true);
                t.rectTransform.Fill(24, 80, 24, 14);
                if (it.Equipped && it.equippedBy != _key)
                {
                    var who = Ui.Text(row.transform, "Worn by " + GameData.UnitName(it.equippedBy), 24, Palette.TextDim, TextAnchor.UpperRight, true);
                    who.rectTransform.Fill(24, 80, 24, 14);
                }
                bool mine = it.equippedBy == _key;
                var eq = Ui.Button(row.transform, mine ? "Unequip" : "Equip", () =>
                {
                    if (Chrome.Try(() => Progression.Equip(_s, item.id, mine ? null : _key))) { Sfx.Play(Sfx.Shield, 0.5f, 1.2f); Reopen(shade); }
                }, mine ? Ui.Style.Secondary : Ui.Style.Primary, 28);
                eq.GetComponent<RectTransform>().At(0, 0, 20, 14, 230, 64);
                var en = Ui.Button(row.transform, it.enhance >= Gear.MaxEnhance ? "Max" : $"Enhance ● {Gear.EnhanceCost(it):N0}", () =>
                {
                    if (Chrome.Try(() => Progression.Enhance(_s, item.id))) { Sfx.Play(Sfx.HeavyHit, 0.5f, 1.4f); Reopen(shade); }
                }, Ui.Style.Secondary, 26);
                en.GetComponent<RectTransform>().At(0, 0, 270, 14, 340, 64);
                en.SetEnabled(it.enhance < Gear.MaxEnhance && _s.gold >= Gear.EnhanceCost(it));
                var sv = Ui.Button(row.transform, $"Salvage +{Gear.SalvageValue(it):N0}", () =>
                {
                    Chrome.Dialog("Salvage?", $"{item.name} breaks down into {Gear.SalvageValue(item):N0} gold.", "Salvage", () =>
                    {
                        if (Chrome.Try(() => Progression.Salvage(_s, item.id))) { Sfx.Play(Sfx.Coin, 0.6f); Reopen(shade); }
                    });
                }, Ui.Style.Ghost, 26);
                sv.GetComponent<RectTransform>().At(1, 0, -20, 14, 300, 64);
                sv.SetEnabled(!it.Equipped);
                y += 236;
            }
            view.content.sizeDelta = new Vector2(0, y + 20);
        }

        void Reopen(Image shade)
        {
            UnityEngine.Object.Destroy(shade.gameObject);
            Open();
        }
    }
}
