using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Everything about one hunter on one page, with the team pinned at the top: a tap on a teammate shows them instead, without
    /// leaving. Their live model stands between the seven gear places; skills and training are upgraded right below
    /// (plans/2026-12-30-one-hunter-page.md). Picking a piece, stars, stats and the story open over it (HunterSheets).
    /// </summary>
    public sealed partial class HunterScreen : GameScreen
    {
        static readonly GearSlot[] Left = { GearSlot.Weapon, GearSlot.Helm, GearSlot.Armor, GearSlot.Boots }, Right = { GearSlot.Accessory, GearSlot.Ring, GearSlot.Relic };
        const float ModelHeight = 1.9f, HFov = 26f, StripAt = 186, StripH = 172, Zone = StripAt + StripH + 14, SkillH = 112, TileGap = 10, DockH = 1010;

        string _key;
        readonly Action _back;
        /// <summary>Who the arrows go through.</summary>
        readonly List<string> _among;
        bool _improve;

        Transform _set;
        Arena _arena;
        HunterStage _hunter;
        RectTransform _ui, _panel, _numbers, _fill, _go;
        Text _title, _power;
        float _t, _near = 1, _lastTurned;
        /// <summary>The level picked for training.</summary>
        int _to;
        /// <summary>A full team is being asked who makes room for this hunter.</summary>
        bool _ask;
        string _said;
        Action _undo;
        /// <summary>The best set in the stash, looked for again only after the gear or the hunter changed.</summary>
        List<GearItem> _best;

        public override string Place => $"{base.Place} {_key}";
        /// <param name="back">Where Back goes. Left out, the hunter list.</param>
        /// <param name="among">Who the arrows go through. Left out, everyone, the team first.</param>
        /// <param name="improve">Opens on the upgrades of the weapon they wear.</param>
        public HunterScreen(string key, Action back = null, List<string> among = null, bool improve = false) { _key = key; _back = back; _among = among; _improve = improve; }

        bool Kai => _key == "kai";
        bool Echo => _key.StartsWith("echo:");
        int Level => Progression.LevelOf(Save, _key);
        int Cap => Progression.LevelCapOf(Save, _key);
        bool CanTrain => !Kai && Level < Cap;
        /// <summary>The far end of the level bar: as far as the gold goes, and at least a few levels, so the cost to come shows too.</summary>
        int Far => Math.Min(Cap, Math.Max(Training.Reach(Save, _key), Level + 5));

        public override void Back()
        {
            if (_ask) { _ask = false; Refresh(); return; }
            if (_back != null) _back(); else App.Show(new RosterScreen());
        }

        protected override void Build()
        {
            _set = new GameObject("hunter-stage").transform;
            _set.SetParent(World, false);
            Aim();
            int place = HomeScreen.PlaceOf(Save);
            _arena = new Arena(_set, place, stage: 0, backdrop: Art.StageBackdrop(GameData.Districts[place].id, 0));
            Stand();
            CameraBackdrop.Live = new[] { Vector3.zero };
            var pad = Ui.Image(FullRoot, Art.Pixel, Color.clear, "turn-pad");
            pad.rectTransform.Fill();
            pad.raycastTarget = true;
            var cam = pad.gameObject.AddComponent<HomeCameraPad>();
            cam.Swing = dx => _hunter.Turned -= dx * 0.35f;
            cam.Zoom = k => { _near = Mathf.Clamp(_near * k, 0.45f, 1.1f); Aim(); };
            Ui.Image(FullRoot, Art.GradientV, Rift.Ink.WithA(0.8f), "shade-top").rectTransform.Strip(true, 0, 460);
            _ui = Ui.Rect(Root, "hunter-ui").Fill();
            _to = CanTrain ? Training.Suggest(Save, _key) : Level;
            // Back from a fight or a look: what was done before is no longer the thing to undo.
            _best = null; _said = null; _undo = null; _ask = false;
            Refresh();
            if (_improve) { _improve = false; Improve(); }
        }

        void Stand() => _hunter = new HunterStage(_set, _key, ModelHeight, Vector3.zero, 0, 2.4f) { Turned = _lastTurned };

        void Aim()
        {
            float tall = FullRoot.rect.height, low = Root.anchorMin.y * tall + Root.offsetMin.y, notch = (1 - Root.anchorMax.y) * tall - Root.offsetMax.y;
            // Feet above the line about sets and changes, when the phone is tall enough for both.
            float below = low + DockH + (Root.rect.height > 2050 ? 150 : 30);
            var (pos, rot) = HunterStage.Look(ModelHeight, tall, below, notch + Zone, _near, HFov);
            App.Camera3D(pos, pos + rot * Vector3.forward, HFov);
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _arena?.Tick(dt, Array.Empty<UnitView>());
            _hunter?.Tick(_t);
        }

        public override void Close()
        {
            CameraBackdrop.Live = null;
            if (_hunter != null) _lastTurned = _hunter.Turned;
        }

        /// <summary>Shows another hunter on the same page.</summary>
        void Turn(string key)
        {
            if (key == _key) return;
            _key = key;
            _said = null; _undo = null; _ask = false; _best = null; _lastTurned = 0;
            _hunter?.Remove();
            Stand();
            _to = CanTrain ? Training.Suggest(Save, _key) : Level;
            Refresh();
        }

        // ---------- the page ----------

        /// <summary>Draws everything over the model again after something changed. The model stays as it is.</summary>
        void Refresh()
        {
            Ui.Clear(_ui);
            var sub = Rift.Header(_ui, GameData.UnitName(_key), $"Rank {Chrome.KeyRank(_key, Save)}, {Save.gold:N0} gold", Back, 310);
            sub.rectTransform.offsetMax = new Vector2(-350, sub.rectTransform.offsetMax.y);
            var type = Icons.TypeBadgeFor(_ui, _key);
            if (type)
            {
                type.rectTransform.At(0, 1, 200, -122, 50, 50);
                sub.rectTransform.offsetMin += new Vector2(70, 0);
            }
            Arrow(-182, -1); Arrow(-32, 1);
            TeamStrip.Draw(_ui, Save, StripAt, StripH, _key, -1, _ask, TapTeam);
            GearPlaces();
            Panel();
        }

        void Arrow(float x, int step)
        {
            var keys = (_among ?? Save.team.Concat(Progression.RosterKeys(Save).OrderByDescending(k => Progression.Power(Save, k)))).Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList();
            if (keys.Count < 2) return;
            int at = keys.IndexOf(_key);
            Rift.Step(_ui, x, step, () => Turn(keys[(Math.Max(0, at) + step + keys.Count) % keys.Count]));
        }

        // ---------- the team ----------

        void TapTeam(int slot)
        {
            var key = Save.team[slot];
            if (_ask || string.IsNullOrEmpty(key) && !Save.team.Contains(_key)) { Join(slot); return; }
            if (string.IsNullOrEmpty(key)) { App.Show(new RosterScreen(slot)); return; } // they are in already: the list is where another one is picked
            Turn(key);
        }

        void Join(int slot)
        {
            if (Expeditions.Away(Save, _key)) { Chrome.Toast($"{Rift.First(_key)} is on a trip"); return; }
            string was = Save.team[slot];
            Said(TeamStrip.Put(Save, _key, slot), TeamStrip.InFor(_key, was));
        }

        void ToggleTeam()
        {
            int at = Save.team.IndexOf(_key), free = Save.team.IndexOf("");
            if (at >= 0) Said(TeamStrip.Put(Save, "", at), $"{Rift.First(_key)} is out");
            else if (free >= 0) Join(free);
            else { _ask = !_ask; _said = null; _undo = null; Refresh(); }
        }

        void Said(Action undo, string said)
        {
            if (undo == null) return;
            _ask = false; _said = said; _undo = undo;
            Refresh();
        }

        // ---------- gear, around the model ----------

        void GearPlaces()
        {
            var fit = new GearFit(Save, _key);
            float room = _ui.rect.height - DockH - Zone - 24, h = Mathf.Clamp((room - 3 * TileGap) / 4, 100, 230), w = Mathf.Clamp(h * 1.15f, 140, 210);
            for (int i = 0; i < Left.Length; i++) GearPlace(Left[i], fit, 0, i, w, h);
            for (int i = 0; i < Right.Length; i++) GearPlace(Right[i], fit, 1, i, w, h);

            var best = _best ?? (_best = Progression.BestGear(Save, _key));
            bool better = best.Any(g => g.equippedBy != _key), bare = best.Count == 0;
            var dress = Rift.Button(_ui, better ? "Wear\nbest" : bare ? "No gear" : "Best\nis on", Dress, 40, better ? Rift.Lift : Rift.Ink.WithA(0.8f), better ? Rift.Better : Rift.Dim);
            dress.Rt().At(1, 1, -32, -Zone - 3 * (h + TileGap), w, h);
            dress.gameObject.name = "best-gear";
            if (!better) dress.SetEnabled(false, bare ? "Fights drop gear" : "Nothing in your stash is better. Fights drop more");

            Between(fit, w);
        }

        void GearPlace(GearSlot slot, GearFit fit, int side, int row, float w, float h)
        {
            var it = fit.Worn(slot);
            var tile = Rift.Panel(_ui, Rift.Ink.WithA(0.8f), "place-" + slot);
            tile.rectTransform.At(side, 1, side == 0 ? 32 : -32, -Zone - row * (h + TileGap), w, h);
            tile.Tappable(() => new PickSheet(Save, _key, slot, Changed).Open());
            bool named = h >= 165; // a short phone has room for the picture only
            float size = h - (named ? 62 : 14);
            if (it != null)
            {
                Rift.GearIcon(tile.transform, it, size).rectTransform.At(0.5f, 1, 10, -7, size, size);
                Rift.Grade(tile.transform, ItemRank.Of(it), 0, 0, 50);
            }
            else
            {
                var none = Ui.Image(tile.transform, Art.Circle, Rift.Disc.WithA(0.45f), "empty");
                none.rectTransform.At(0.5f, 1, 10, -7, size, size);
                var ghost = Ui.Image(none.transform, Icons.Slot(slot), Color.white.WithA(0.6f), "icon");
                ghost.preserveAspect = true; ghost.rectTransform.Fill(12, 12, 12, 12);
            }
            if (named) Rift.Words(tile.transform, Gear.SlotName(slot), 36, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 6, 46, 4);
            bool any = false, better = false;
            foreach (var g in Save.inventory) if (!g.Equipped && g.slot == slot) { any = true; if (fit.Gain(g) > GearFit.Near) { better = true; break; } }
            if (it != null ? !better : !any) return;
            // An arrow: something better is waiting. A plus: the place is empty and something fits.
            var mark = Ui.Image(tile.transform, Art.Circle, it != null ? Rift.Better : Rift.Ask, it != null ? "better" : "add");
            mark.rectTransform.At(1, 1, -6, -6, 44, 44);
            if (it != null) Ui.Image(mark.transform, Art.Up, Rift.Ink, "up").rectTransform.Fill(10, 10, 10, 10);
            else Rift.Head(mark.transform, "+", 44, Rift.Ink, TextAnchor.MiddleCenter).rectTransform.Fill(0, 4, 0, 0);
        }

        /// <summary>At the model's feet: a question, what just happened with Undo, or the sets they wear.</summary>
        void Between(GearFit fit, float tile)
        {
            float w = 1080 - 2 * (32 + tile + 12);
            string text = _ask ? $"Who should {Rift.First(_key)} replace?" : _said, button = _ask ? "Cancel" : _undo != null ? "Undo" : null;
            bool sets = text == null;
            if (sets) text = string.Join("\n", fit.SetLines().Take(2).Select(x => x.text.Split(new[] { ". ", ": " }, StringSplitOptions.None)[0]));
            if (text == "") return;
            var box = Rift.Panel(_ui, Rift.Ink.WithA(0.85f), sets ? "sets" : "said", 0.7f);
            box.rectTransform.At(0.5f, 0, 0, DockH + 34, w, 108);
            Rift.Words(box.transform, text, sets ? 34 : 40, _ask ? Rift.Ask : sets ? Rift.Dim : Rift.Text, TextAnchor.MiddleCenter, !sets).Fits(28).rectTransform.Fill(16, 4, button != null ? 196 : 16, 4);
            if (sets) box.Tappable(Numbers);
            if (button != null) Rift.Button(box.transform, button, _ask ? (Action)Back : Undo, 40, Rift.Lift).Rt().At(1, 0.5f, 0, 0, 180, 108);
        }

        /// <summary>After a change made on a sheet over this page.</summary>
        void Changed(string said, WornGear undo)
        {
            _best = null; _said = said;
            _undo = undo == null ? (Action)null : () => undo.Restore(Save);
            Refresh();
        }

        void Undo()
        {
            var undo = _undo;
            if (undo == null || !Chrome.Try(undo)) return;
            _undo = null; _said = "Put back"; _best = null;
            Refresh();
        }

        /// <summary>The best free gear goes on at once: it costs nothing and Undo takes it back.</summary>
        void Dress()
        {
            var worn = new WornGear(Save);
            var set = _best;
            int n = set.Count(g => g.equippedBy != _key), was = Progression.Power(Save, _key);
            if (!Chrome.Try(() => Progression.AutoEquip(Save, _key, set))) return;
            Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
            _hunter?.Cheer();
            int now = Progression.Power(Save, _key);
            // Power leaves out crit and speed, so a better set can lower it: then only the pieces are counted.
            Changed((n == 1 ? "One new piece on" : $"{n} new pieces on") + (now > was ? $", power +{now - was:N0}" : ""), worn);
        }

        void Improve()
        {
            var worn = Progression.GearOf(Save, _key);
            var it = worn.FirstOrDefault(g => g.slot == GearSlot.Weapon) ?? worn.FirstOrDefault();
            if (it != null) new ImproveSheet(Save, it, () => Changed(null, null)).Open();
        }

        // ---------- the panel ----------

        void Panel()
        {
            _panel = Ui.Rect(Rift.Dock(_ui, DockH), "panel").Fill();
            var tap = Ui.Image(_panel, Art.Pixel, Color.clear, "numbers"); // where each number comes from
            tap.Tappable(Numbers);
            _numbers = tap.rectTransform.Strip(true, -44, 170);
            LevelBar(222); // right under the numbers it changes
            float y = 358;
            foreach (var s in HunterPeek.SkillsOf(Save, _key).Where(x => x.id <= SkillSlot.Ultimate)) { SkillRow(s, y); y += SkillH + 8; }
            Doors(726);
            _go = Ui.Rect(_panel, "go").Strip(true, -836, 150, Rift.Side);
            Pick(_to);
        }

        /// <summary>One skill: what the next level adds, and the button that buys it. The rest of the row opens the full text.</summary>
        void SkillRow(SkillInfo s, float y)
        {
            var slot = s.id;
            var row = Rift.Panel(_panel, Rift.Box, "skill:" + slot);
            row.rectTransform.Strip(true, -y, SkillH, Rift.Side);
            row.Tappable(Skills);
            var disc = Ui.Image(row.transform, Art.Circle, Color.Lerp(Rift.Box, Chrome.KeyColor(_key), 0.35f), "icon");
            disc.rectTransform.At(0, 0.5f, 12, 0, 88, 88);
            var pic = Ui.Image(disc.transform, Icons.Skill(s.name) ?? Art.S(Chrome.SkillIcon(s.fx, s.kind)), Color.white, "pic");
            pic.preserveAspect = true;
            pic.rectTransform.Fill(14, 14, 14, 14);

            string block = Progression.SkillUpgradeBlock(Save, _key, slot);
            bool max = block == "Max level", poor = block == "Not enough gold", book = poor && Progression.SkillUpgradeBlock(Save, _key, slot, useBook: true) == null;
            int cost = Progression.SkillUpgradeCost(Save, _key, slot);
            const float bw = 236;
            Rift.Words(row.transform, $"{s.name}  <size=34><color=#B9B2C8>Lv {s.level}</color></size>", 42, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, 116, -6, Rift.Wide - 116 - bw - 12, 54);
            Rift.Words(row.transform, max ? "Highest level" : Gain(UpgradePreview.Skill(Save, _key, slot)), 36, max ? Rift.Dim : Rift.Better, TextAnchor.MiddleLeft).Fits(30).rectTransform.At(0, 1, 116, -58, Rift.Wide - 116 - bw - 12, 46);
            if (max) return;
            bool can = block == null || book;
            var b = Rift.Button(row.transform, book ? "Upgrade\n1 book" : poor || block == null ? $"Upgrade\n{cost:N0} gold" : block.Replace("Needs Lv", "Needs\nlevel"), () => Upgrade(slot, book), 36, Rift.Lift, can ? Rift.Good : Rift.Dim);
            b.gameObject.name = "upgrade:" + slot;
            b.Rt().At(1, 0.5f, 0, 0, bw, SkillH);
            b.SetEnabled(can, poor ? $"Needs {cost - Save.gold:N0} more gold" : block?.Replace("Lv", "level"));
        }

        /// <summary>"Hit 778 to 871", short enough for the row. The full sentence is on the skills page.</summary>
        static string Gain(List<StatChange> change)
        {
            if (change.Count == 0) return "";
            var x = change.FirstOrDefault(c => c.label != "Power");
            if (x.label == null) x = change[0];
            string Of(string n) => n.TrimStart('≈').Replace(" max HP", "").Replace(" ATK", "");
            return $"{(x.label == "Hit on each enemy" ? "Hits all for" : x.label == "Hit" ? "Hits for" : x.label == "Heal" ? "Heals" : x.label == "Shield" ? "Shields" : x.label)} {Of(x.from)}, then {Of(x.to)}";
        }

        void Upgrade(SkillSlot slot, bool book)
        {
            if (!Chrome.Try(() => Progression.UpgradeSkill(Save, _key, slot, book))) return;
            Sfx.Play(Sfx.Ult, 0.25f, 1.4f);
            Haptics.Play(Buzz.Light);
            Refresh();
        }

        void LevelBar(float y)
        {
            const float step = 124;
            float inset = CanTrain ? step + 16 : 0, wide = Rift.Wide - 2 * inset;
            _title = Rift.Head(_panel, "", 52, Rift.Text, TextAnchor.MiddleLeft).Fits(36);
            _title.rectTransform.At(0, 1, Rift.Side + inset, -y, wide * 0.46f, 60);
            _power = Rift.Words(_panel, "", 38, Rift.Dim, TextAnchor.MiddleRight).Fits(28);
            _power.rectTransform.At(1, 1, -Rift.Side - inset, -y, wide * 0.54f, 60);
            var bar = Rift.Panel(_panel, Rift.Box, "level-bar", 0.5f);
            bar.rectTransform.At(0, 1, Rift.Side + inset, -y - 66, wide, 54);
            _fill = Ui.Image(bar.transform, Art.Pixel, CanTrain || Kai ? Rift.Good : Rift.Dim, "fill").rectTransform;
            if (!CanTrain) return;
            Rift.Button(_panel, "-1", () => Pick(_to - 1), 48).Rt().At(0, 1, Rift.Side, -y, step, step);
            Rift.Button(_panel, "+1", () => Pick(_to + 1), 48).Rt().At(1, 1, -Rift.Side, -y, step, step);
            // Tall enough to catch a thumb, drawn thinner.
            var pad = Ui.Image(_panel, Art.Pixel, Color.clear, "level-pad");
            pad.rectTransform.At(0, 1, Rift.Side + inset, -y, wide, step);
            pad.raycastTarget = true;
            pad.gameObject.AddComponent<SlidePad>().At = f => Pick(Level + 1 + Mathf.RoundToInt(f * (Far - Level - 1)));
        }

        /// <summary>What is needed less often.</summary>
        void Doors(float y)
        {
            int have = Progression.StashCount(Save);
            var all = new List<(string label, Action open, bool lit)>
            {
                (Kai ? "Points" : Echo ? "Rank" : "Stars", Grow, Kai && Save.kai.unspentPoints > 0 || !Echo && Save.sigils > 0 && Sigils.Block(Save, _key) == null),
                ("Stash", () => new StashSheet(Save, _key, Changed).Open(), have >= Progression.StashWarnAt),
                ("Story", () => Story(_key, null, null), false),
            };
            if (!Echo) all.Add(("Art", Looks, false));
            float w = (Rift.Wide - (all.Count - 1) * 16) / all.Count;
            for (int i = 0; i < all.Count; i++)
                Rift.Button(_panel, all[i].label, all[i].open, 42, null, all[i].lit ? Rift.Ask : (Color?)null).Rt().At(0, 1, Rift.Side + i * (w + 16), -y, w, 98);
        }

        /// <summary>Picks the level to train to, and shows what it gives and costs.</summary>
        void Pick(int to)
        {
            _to = CanTrain ? Mathf.Clamp(to, Level + 1, Far) : Level;
            Ui.Clear(_numbers);
            Rift.Stats(_numbers, Training.StatsAt(Save, _key, _to), CanTrain ? Progression.TotalStats(Save, _key) : (StatBlock?)null, 0, Rift.Side, Rift.Wide);
            _title.text = CanTrain ? $"Level {Level} to {_to}" : !Kai ? $"Level {Level}, the {(Echo ? "cap at this rank" : "highest")}" : $"Level {Level}";
            _power.text = Kai ? $"{Save.kai.xp:N0} of {GameData.XpToNext(Level):N0} XP" : $"Power {Progression.Power(Save, _key):N0}" + (CanTrain ? $" to {StatDetail.Power(Training.StatsAt(Save, _key, _to)):N0}" : "");
            float full = Kai ? Save.kai.xp / (float)GameData.XpToNext(Level) : CanTrain ? Far > Level + 1 ? (_to - Level) / (float)(Far - Level) : 1 : 1;
            _fill.anchorMin = Vector2.zero; _fill.anchorMax = new Vector2(Mathf.Clamp01(full), 1);
            _fill.offsetMin = new Vector2(8, 8); _fill.offsetMax = new Vector2(full > 0.02f ? -8 : 8, -8);
            Go();
        }

        /// <summary>The team button, and the one next step for this hunter.</summary>
        void Go()
        {
            Ui.Clear(_go);
            bool on = Save.team.Contains(_key), away = Expeditions.Away(Save, _key);
            var team = Rift.Button(_go, on ? "Leave team" : away ? "On a trip" : _ask ? "Cancel" : "Join team", ToggleTeam, 40);
            team.Rt().At(0, 0.5f, 0, 0, 260, 142);
            if (away) team.SetEnabled(false, $"{Rift.First(_key)} is on a trip");
            Button main;
            if (CanTrain)
            {
                int cost = Training.Cost(Save, _key, _to);
                bool can = cost <= Save.gold;
                main = Rift.Main(_go, $"Train to {_to}", Train, can ? $"{cost:N0} gold" : $"Needs {cost - Save.gold:N0} more gold", 72);
                if (!can) main.Off($"Costs {cost:N0} gold, you have {Save.gold:N0}");
            }
            else if (Kai && Save.kai.unspentPoints > 0) main = Rift.Main(_go, "Spend points", Grow, $"{Save.kai.unspentPoints} to spend", 72);
            else if (Echo && Save.EchoOf(_key.Substring(5)).tier < EchoRank.MaxTier) main = Rift.Main(_go, "Rank up", Grow, "Raises the level cap", 72);
            else if (HomeScreen.NextFight(Save, out int d, out int b, out var tier))
                main = Rift.Main(_go, "Next fight", () => App.Show(new FightScreen(d, b, tier, null, () => App.Show(this))), Kai ? "Kai levels up by fighting" : "Fights drop gear", 72);
            else main = Rift.Main(_go, "Open the map", () => App.Show(new WorldMapScreen()), "Fights drop gear", 72);
            main.Rt().At(1, 0.5f, 0, 0, Rift.Wide - 280, 150);
        }

        void Train()
        {
            int to = _to;
            if (!Chrome.Try(() => Training.To(Save, _key, to))) return;
            Sfx.Play(Sfx.Reveal, 0.6f, 1.3f);
            Haptics.Play(Buzz.Light);
            _hunter?.Cheer();
            _to = CanTrain ? Training.Suggest(Save, _key) : Level;
            _best = null; // what a percent is worth moves with the level
            _said = $"{Rift.First(_key)} is level {Level}"; _undo = null;
            Refresh();
        }
    }

    /// <summary>A strip the thumb slides along: says how far across it is, from 0 to 1.</summary>
    public sealed class SlidePad : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<float> At;
        public void OnPointerDown(PointerEventData e) => Say(e);
        public void OnDrag(PointerEventData e) => Say(e);

        void Say(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p))
                At?.Invoke(Mathf.InverseLerp(rt.rect.xMin, rt.rect.xMax, p.x));
        }
    }
}
