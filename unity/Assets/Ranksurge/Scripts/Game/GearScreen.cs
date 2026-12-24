using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// One hunter's gear: their 3D model in the middle (drag to turn, pinch to come closer) with the seven places around it.
    /// Tap a place to pick what goes there. "Wear better gear" shows what would change before anything does.
    /// </summary>
    public sealed class GearScreen : GameScreen
    {
        const float ModelHeight = 3.3f, HFov = 26f, Away = 8.9f, Pitch = 4f, DockH = 770, Head = 196, SetH = 160;
        static readonly GearSlot[] Left = { GearSlot.Weapon, GearSlot.Helm, GearSlot.Armor, GearSlot.Boots }, Right = { GearSlot.Accessory, GearSlot.Ring, GearSlot.Relic };

        string _key;
        readonly Action _back;
        Arena _arena;
        Transform _set;
        Hunter3D _model;
        Transform _body;
        bool _card;
        float _t, _turn, _near = 1;
        RectTransform _ui;
        string _said;
        WornGear _undo;
        /// <summary>The better gear being looked at before it goes on. Null when nothing is being tried.</summary>
        List<GearItem> _try;
        /// <summary>The best set in the stash, looked for again only after the gear or the hunter changed.</summary>
        List<GearItem> _best;

        /// <param name="back">Where Back goes. Left out, the hunter's own page.</param>
        public GearScreen(string key, Action back = null) { _key = key; _back = back; }

        public override void Back()
        {
            if (_try != null) { _try = null; Refresh(); return; }
            if (_back != null) _back(); else App.Show(new HunterScreen(_key));
        }

        protected override void Build()
        {
            _set = new GameObject("gear-stage").transform;
            _set.SetParent(World, false);
            Aim();
            _arena = new Arena(_set, 3, stage: 0, backdrop: Art.StageBackdrop(GameData.Districts[3].id, 0));
            Stand();
            var pad = Ui.Image(FullRoot, Art.Pixel, Color.clear, "turn-pad");
            pad.rectTransform.Fill();
            pad.raycastTarget = true;
            var cam = pad.gameObject.AddComponent<HomeCameraPad>();
            cam.Swing = dx => _turn -= dx * 0.35f;
            cam.Zoom = k => { _near = Mathf.Clamp(_near * k, 0.55f, 1.15f); Aim(); };
            _ui = Ui.Rect(Root, "gear-ui").Fill();
            Refresh();
        }

        /// <summary>Puts the hunter in the middle of the room between the title and the panel, on any phone shape.</summary>
        void Aim()
        {
            float unit = 2 * Away * Mathf.Tan(HFov * 0.5f * Mathf.Deg2Rad) / 1080f, tall = Root.rect.height;
            float up = tall / 2 - (Head + (tall - DockH - Head) / 2);
            // Closer means a look at the face and chest, not the belt.
            float at = Mathf.Lerp(ModelHeight * 0.78f, ModelHeight * 0.5f, Mathf.InverseLerp(0.55f, 1f, _near));
            var look = new Vector3(0, at - up * unit * _near, 0);
            var rot = Quaternion.Euler(Pitch, 0, 0);
            App.Camera3D(look - rot * Vector3.forward * Away * _near, look, HFov);
        }

        void Stand()
        {
            if (_body) UnityEngine.Object.Destroy(_body.gameObject);
            _model = null; _turn = 0;
            _body = new GameObject("body").transform;
            _body.SetParent(_set, false);
            _card = _key.StartsWith("echo:") || !Hunter3D.Has(_key);
            if (!_card)
            {
                _model = new Hunter3D(_body, _key, Chrome.KeyColor(_key), ModelHeight);
                var skin = Skins.Get(Art.LookOf(_key));
                if (skin != null) _model.Wear(skin);
            }
            else
            {
                var sr = _body.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = Chrome.KeyBody(_key);
                float h = sr.sprite != null ? sr.sprite.bounds.size.y : 1;
                _body.localScale = Vector3.one * (h > 0.01f ? ModelHeight / h : 1);
            }
            Turn();
        }

        // A model faces +z and the camera stands at -z; a painted card already faces the camera.
        void Turn() { if (_body) _body.rotation = Quaternion.Euler(0, (_card ? 0 : 180) + (_card ? Mathf.Clamp(_turn, -30, 30) : _turn), 0); }

        public override void Tick(float dt)
        {
            _t += dt;
            _arena?.Tick(dt, Array.Empty<UnitView>());
            _model?.Tick(_t, 0);
            Turn();
        }

        // ---------- the page ----------

        /// <summary>After a change made on a sheet over this screen.</summary>
        void Changed(string said, WornGear undo) { _said = said; _undo = undo; _try = null; _best = null; Refresh(); }

        void Refresh()
        {
            Ui.Clear(_ui);
            Rift.Header(_ui, Rift.Whose(_key) + " gear", null, Back, 300);
            Arrow(-182, -1); Arrow(-32, 1);
            var fit = new GearFit(Save, _key);
            float room = _ui.rect.height - DockH - Head - 14, h = Mathf.Min(275, (room - 3 * 14) / 4);
            for (int i = 0; i < Left.Length; i++) Place(Left[i], fit, 0, 32, i, h);
            for (int i = 0; i < Right.Length; i++) Place(Right[i], fit, 1, -32, i, h);
            Panel(fit);
        }

        /// <summary>The teammates in turn, or everyone when this hunter isn't in the team.</summary>
        void Arrow(float x, int step)
        {
            var keys = Save.team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            if (!keys.Contains(_key)) keys = Progression.RosterKeys(Save).OrderByDescending(k => Progression.Power(Save, k)).ToList();
            if (keys.Count < 2) return;
            Rift.Step(_ui, x, step, () =>
            {
                _key = keys[(keys.IndexOf(_key) + step + keys.Count) % keys.Count];
                _said = null; _undo = null; _try = null; _best = null;
                Stand(); Refresh();
            });
        }

        void Place(GearSlot slot, GearFit fit, int side, float x, int row, float h)
        {
            var worn = fit.Worn(slot);
            var next = _try != null ? _try.FirstOrDefault(g => g.slot == slot) : null;
            bool changes = _try != null && next != worn;
            var it = changes ? next : worn;
            var tile = Rift.Panel(_ui, Rift.Ink.WithA(0.8f), "place-" + slot);
            tile.rectTransform.At(side, 1, x, -Head - row * (h + 14), 244, h);
            tile.Tappable(() => { if (_try == null) new PickSheet(Save, _key, slot, Changed).Open(); });
            float size = h - 114;
            if (it != null)
            {
                Rift.GearIcon(tile.transform, it, size).rectTransform.At(0.5f, 1, 14, -10, size, size);
                Rift.Grade(tile.transform, ItemRank.Of(it), 0, 0, 66);
            }
            else
            {
                var none = Ui.Image(tile.transform, Art.Circle, Rift.Disc.WithA(0.45f), "empty");
                none.rectTransform.At(0.5f, 1, 14, -10, size, size);
                var ghost = Ui.Image(none.transform, Icons.Slot(slot), Color.white.WithA(0.6f), "icon");
                ghost.preserveAspect = true; ghost.rectTransform.Fill(14, 14, 14, 14);
            }
            Rift.Words(tile.transform, Gear.SlotName(slot), 38, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 52, 48, 6);
            string hint = ""; Color c = Rift.Better;
            if (changes) { hint = "Changes"; c = Rift.Ask; }
            else if (_try == null)
            {
                bool any = false, better = false;
                foreach (var g in Save.inventory) if (!g.Equipped && g.slot == slot) { any = true; if (fit.Gain(g) > GearFit.Near) { better = true; break; } }
                if (worn != null) { hint = better ? "Better one" : Rift.LevelOf(worn); if (!better) c = Rift.Dim; }
                else if (any) { hint = "Add one"; c = Rift.Ask; }
                else { hint = slot == GearSlot.Relic ? "From bosses" : "Empty"; c = Rift.Dim; }
            }
            Rift.Words(tile.transform, hint, Rift.Small, c, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 10, 44, 6);
            if (changes) Rift.Outline(tile.transform, Rift.Ask, 6);
        }

        void Panel(GearFit fit)
        {
            var dock = Rift.Dock(_ui, DockH);
            var now = Progression.TotalStats(Save, _key);
            Rift.Stats(dock, _try != null ? StatDetail.WithGear(Save, _key, _try) : now, _try != null ? now : (StatBlock?)null, 58, Rift.Side, Rift.Wide);
            var sets = (_try != null ? new GearFit(_try) : fit).SetLines();
            if (_try == null && _said != null)
            {
                Rift.Head(dock, _said, 52, Rift.Text, TextAnchor.MiddleLeft).Fits(34).rectTransform.At(0, 1, Rift.Side, -228, Rift.Wide - (_undo != null ? 210 : 0), 116);
                if (_undo != null) Rift.Button(dock, "Undo", Undo).Rt().At(1, 1, -Rift.Side, -228, 190, 116);
            }
            else
            {
                float at = _try != null ? 248 : 228;
                for (int i = 0; i < sets.Count; i++)
                {
                    // A finished set says what it does, over two lines.
                    float each = sets.Count == 1 ? SetH : sets[i].complete ? 102 : Mathf.Min(58, SetH / sets.Count);
                    Rift.Words(dock, sets[i].text, sets.Count > 1 ? 36 : 38, sets[i].complete ? Rift.Better : i == 0 ? Rift.Ask : Rift.Text, sets.Count > 1 ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft).Fits()
                        .rectTransform.Strip(true, -at, each, Rift.Side);
                    at += each;
                }
            }

            float half = Rift.Wide / 2 - 10;
            if (_try != null)
            {
                int n = Changes(fit);
                Rift.Button(dock, "Keep what is on", Back).Rt().Strip(false, 226, 132, Rift.Side);
                Rift.Main(dock, n == 1 ? "Wear it" : $"Wear these {n}", WearTried, Why(fit), 68).Rt().Strip(false, 40, 164, Rift.Side);
                return;
            }
            var any = Progression.GearOf(Save, _key).FirstOrDefault(g => g.slot == GearSlot.Weapon) ?? Progression.GearOf(Save, _key).FirstOrDefault();
            var up = Rift.Button(dock, "Improve", () => new ImproveSheet(Save, any, () => Changed(null, null)).Open());
            up.Rt().At(0, 0, Rift.Side, 226, half * 0.8f, 132);
            up.SetEnabled(any != null, "Put something on first");
            int have = Progression.StashCount(Save);
            Rift.Button(dock, $"Stash, {have} of {Progression.StashLimit}", () => new StashSheet(Save, _key, Changed).Open(), 40, null, have >= Progression.StashWarnAt ? Rift.Ask : (Color?)null)
                .Rt().At(1, 0, -Rift.Side, 226, half * 1.2f, 132);
            var best = _best ?? (_best = Progression.BestGear(Save, _key));
            bool better = best.Any(g => g.equippedBy != _key);
            string key = _key;
            var main = better ? Rift.Main(dock, "Wear better gear", () => { _try = best; _said = null; _undo = null; Refresh(); }, "Won't take gear from other hunters", 68)
                : HomeScreen.NextFight(Save, out int d, out int b, out var tier)
                    ? Rift.Main(dock, "Next fight", () => App.Show(new FightScreen(d, b, tier, null, () => App.Show(new GearScreen(key)))), any == null ? "Fights drop gear" : "Best gear is on. Fights drop more", 68)
                    : Rift.Main(dock, "Open the map", () => App.Show(new WorldMapScreen()), "Fights drop gear", 68);
            main.Rt().Strip(false, 40, 164, Rift.Side);
        }

        string Why(GearFit fit) => fit.Why(_try) is string why ? $"Better for {Rift.First(_key)}: {why}" : $"Best overall for {Rift.First(_key)}";

        int Changes(GearFit fit) => Gear.Slots.Count(x => fit.Worn(x) != _try.FirstOrDefault(g => g.slot == x));

        void WearTried()
        {
            var undo = new WornGear(Save);
            int n = Changes(new GearFit(Save, _key));
            var set = _try;
            if (!Chrome.Try(() => Progression.AutoEquip(Save, _key, set))) return;
            Cheer();
            Changed(n == 1 ? "One new piece on" : $"{n} new pieces on", undo);
        }

        void Undo()
        {
            var u = _undo;
            if (Chrome.Try(() => u.Restore(Save))) Changed("Put back", null);
        }

        void Cheer() { Sfx.Play(Sfx.Shield, 0.5f, 1.2f); _model?.PlayVictory(); }
    }
}
