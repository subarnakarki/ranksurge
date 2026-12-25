using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// One hunter up close: their live model, turned and zoomed like on Home, their stats, and one button for the next step.
    /// Training picks the level first and shows its cost and gain. Skills, stars and the rest open over it (HunterSheets).
    /// </summary>
    public sealed partial class HunterScreen : GameScreen
    {
        readonly string _key;
        int _open;

        public override string Place => $"{base.Place} {_key}";
        /// <param name="open">1 opens on the skills.</param>
        public HunterScreen(string key, int open = 0) { _key = key; _open = open; }

        const float ModelHeight = 1.9f, HFov = 26f, DockH = 800;
        Transform _set;
        Arena _arena;
        HunterStage _hunter;
        RectTransform _panel, _numbers, _fill, _go;
        Text _title, _power;
        float _t, _near = 1, _lastTurned;
        /// <summary>The level picked for training.</summary>
        int _to;

        bool Kai => _key == "kai";
        bool Echo => _key.StartsWith("echo:");
        int Level => Progression.LevelOf(Save, _key);
        int Cap => Progression.LevelCapOf(Save, _key);
        bool CanTrain => !Kai && Level < Cap;
        /// <summary>The far end of the level bar: as far as the gold goes, and at least a few levels, so the cost to come shows too.</summary>
        int Far => Math.Min(Cap, Math.Max(Training.Reach(Save, _key), Level + 5));

        protected override void Build()
        {
            _set = new GameObject("hunter-stage").transform;
            _set.SetParent(World, false);
            Aim();
            int place = HomeScreen.PlaceOf(Save);
            _arena = new Arena(_set, place, stage: 0, backdrop: Art.StageBackdrop(GameData.Districts[place].id, 0));
            _hunter = new HunterStage(_set, _key, ModelHeight, Vector3.zero, 0, 2.4f) { Turned = _lastTurned };
            CameraBackdrop.Live = new[] { Vector3.zero };
            var pad = Ui.Image(FullRoot, Art.Pixel, Color.clear, "turn-pad");
            pad.rectTransform.Fill();
            pad.raycastTarget = true;
            var cam = pad.gameObject.AddComponent<HomeCameraPad>();
            cam.Swing = dx => _hunter.Turned -= dx * 0.35f;
            cam.Zoom = k => { _near = Mathf.Clamp(_near * k, 0.45f, 1.1f); Aim(); };
            Ui.Image(FullRoot, Art.GradientV, Rift.Ink.WithA(0.8f), "shade-top").rectTransform.Strip(true, 0, 460);

            string what = Echo ? "Boss echo" : GameData.Hunters[_key].weapon;
            var sub = Rift.Header(Root, GameData.UnitName(_key), $"{what}, rank {Chrome.KeyRank(_key, Save)}", Back, 230);
            var type = Icons.TypeBadgeFor(Root, _key);
            if (type)
            {
                type.rectTransform.At(0, 1, 200, -127, 50, 50);
                sub.rectTransform.offsetMin += new Vector2(70, 0);
            }
            if (!Echo) Rift.Button(Root, "Art", Looks, 44, Rift.Ink.WithA(0.72f)).Rt().At(1, 1, -32, -22, 200, 132);
            HomeScreen.TurnButtons(Root, DockH + 40, () => _hunter, () => { _near = _near < 0.5f ? 1 : _near - 0.25f; Aim(); });
            _panel = Ui.Rect(Rift.Dock(Root, DockH), "panel").Fill();
            _to = CanTrain ? Training.Suggest(Save, _key) : Level;
            Refresh();
            if (_open == 1) { _open = 0; Skills(); }
        }

        public override void Back() => App.Show(new RosterScreen());

        void Aim()
        {
            float tall = FullRoot.rect.height, low = Root.anchorMin.y * tall + Root.offsetMin.y;
            var (pos, rot) = HunterStage.Look(ModelHeight, tall, low + DockH + 40, 270, _near, HFov);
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

        // ---------- the panel ----------

        /// <summary>Draws the panel again after something changed. The model behind it stays as it is.</summary>
        void Refresh()
        {
            Ui.Clear(_panel);
            var tap = Ui.Image(_panel, Art.Pixel, Color.clear, "numbers"); // where each number comes from
            tap.Tappable(Numbers);
            _numbers = tap.rectTransform.Strip(true, -58, 190);
            _title = Rift.Head(_panel, "", 60, Rift.Text, TextAnchor.MiddleLeft).Fits(40);
            _title.rectTransform.At(0, 1, Rift.Side, -252, 520, 70);
            _power = Rift.Words(_panel, "", 40, Rift.Dim, TextAnchor.MiddleRight).Fits();
            _power.rectTransform.At(1, 1, -Rift.Side, -252, 440, 70);
            LevelBar();
            Doors();
            _go = Ui.Rect(_panel, "go").Strip(true, -616, 156, Rift.Side);
            Pick(_to);
        }

        void LevelBar()
        {
            const float step = 124;
            float inset = CanTrain ? step + 16 : 0;
            var bar = Rift.Panel(_panel, Rift.Box, "level-bar", 0.5f);
            bar.rectTransform.At(0, 1, Rift.Side + inset, Kai ? -336 : -356, Rift.Wide - 2 * inset, Kai ? 44 : 68);
            _fill = Ui.Image(bar.transform, Art.Pixel, CanTrain || Kai ? Rift.Good : Rift.Dim, "fill").rectTransform;
            if (Kai) Rift.Words(_panel, "Fights raise Kai's level", 38, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side, -394, Rift.Wide, 56);
            if (!CanTrain) return;
            Rift.Button(_panel, "-1", () => Pick(_to - 1), 48).Rt().At(0, 1, Rift.Side, -328, step, step);
            Rift.Button(_panel, "+1", () => Pick(_to + 1), 48).Rt().At(1, 1, -Rift.Side, -328, step, step);
            // Tall enough to catch a thumb, drawn thinner.
            var pad = Ui.Image(_panel, Art.Pixel, Color.clear, "level-pad");
            pad.rectTransform.At(0, 1, Rift.Side + inset, -328, Rift.Wide - 2 * inset, step);
            pad.raycastTarget = true;
            pad.gameObject.AddComponent<SlidePad>().At = f => Pick(Level + 1 + Mathf.RoundToInt(f * (Far - Level - 1)));
        }

        void Doors()
        {
            var all = new (string label, Action open, bool lit)[]
            {
                ("Skills", Skills, false), ("Gear", () => App.Show(new GearScreen(_key)), false),
                (Kai ? "Points" : Echo ? "Rank" : "Stars", Grow, Kai && Save.kai.unspentPoints > 0 || !Echo && Save.sigils > 0 && Sigils.Block(Save, _key) == null),
                ("Story", () => Story(_key, null, null), false),
            };
            float w = (Rift.Wide - 3 * 16) / 4;
            for (int i = 0; i < all.Length; i++)
                Rift.Button(_panel, all[i].label, all[i].open, 42, null, all[i].lit ? Rift.Ask : (Color?)null).Rt().At(0, 1, Rift.Side + i * (w + 16), -472, w, 124);
        }

        /// <summary>Picks the level to train to, and shows what it gives and costs.</summary>
        void Pick(int to)
        {
            _to = CanTrain ? Mathf.Clamp(to, Level + 1, Far) : Level;
            Ui.Clear(_numbers);
            Rift.Stats(_numbers, Training.StatsAt(Save, _key, _to), CanTrain ? Progression.TotalStats(Save, _key) : (StatBlock?)null, 0, Rift.Side, Rift.Wide);
            _title.text = CanTrain ? $"Level {Level} to {_to}" : !Kai ? $"Level {Level}, the {(Echo ? "cap at this rank" : "highest")}" : $"Level {Level}";
            _power.text = Kai ? $"{Save.kai.xp:N0} of {GameData.XpToNext(Level):N0} XP to level {Level + 1}" : $"Power {Progression.Power(Save, _key):N0}" + (CanTrain ? $" to {StatDetail.Power(Training.StatsAt(Save, _key, _to)):N0}" : "");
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
            var team = Rift.Button(_go, on ? "Leave team" : away ? "On a trip" : "Join team", ToggleTeam, 40);
            team.Rt().At(0, 0.5f, 0, 0, 260, 148);
            if (away) team.SetEnabled(false, $"{Rift.First(_key)} is on a trip");
            Button main;
            if (CanTrain)
            {
                int cost = Training.Cost(Save, _key, _to);
                bool can = cost <= Save.gold;
                main = Rift.Main(_go, $"Train to {_to}", Train, can ? $"{cost:N0} of {Save.gold:N0} gold" : $"Needs {cost - Save.gold:N0} more gold", 72);
                if (!can) main.Off($"Costs {cost:N0} gold, you have {Save.gold:N0}");
            }
            else if (Kai && Save.kai.unspentPoints > 0) main = Rift.Main(_go, "Spend points", Grow, $"{Save.kai.unspentPoints} to spend", 72);
            else if (Kai && HomeScreen.NextFight(Save, out int d, out int b, out var tier))
                main = Rift.Main(_go, "Next fight", () => App.Show(new FightScreen(d, b, tier, null, () => App.Show(new HunterScreen(_key)))), "Kai levels up by fighting", 72);
            else if (Echo && Save.EchoOf(_key.Substring(5)).tier < EchoRank.MaxTier) main = Rift.Main(_go, "Rank up", Grow, "Raises the level cap", 72);
            else main = Rift.Main(_go, "Gear", () => App.Show(new GearScreen(_key)));
            main.Rt().At(1, 0.5f, 0, 0, Rift.Wide - 280, 156);
        }

        void Train()
        {
            int to = _to;
            if (!Chrome.Try(() => Training.To(Save, _key, to))) return;
            Sfx.Play(Sfx.Reveal, 0.6f, 1.3f);
            Haptics.Play(Buzz.Light);
            _hunter?.Cheer();
            Chrome.Toast($"{Rift.First(_key)} is level {Level}", Rift.Good);
            _to = CanTrain ? Training.Suggest(Save, _key) : Level;
            Refresh();
        }

        void ToggleTeam()
        {
            var t = Save.team.ToList();
            int i = t.IndexOf(_key);
            if (i >= 0) t[i] = "";
            else
            {
                int free = t.FindIndex(string.IsNullOrEmpty);
                if (free < 0)
                {
                    // A full team asks who makes room, on the screen where the team is changed.
                    App.Show(new TeamScreen(null, () => App.Show(new HunterScreen(_key)), wants: _key));
                    return;
                }
                t[free] = _key;
            }
            if (!Chrome.Try(() => Progression.SetTeam(Save, t))) return;
            Chrome.Toast(i >= 0 ? $"{Rift.First(_key)} left the team" : $"{Rift.First(_key)} joined the team", Rift.Good);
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
