using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using EventType = Ranksurge.Core.EventType;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The turn-based fight: enemies at the top, the player's team at the bottom, a turn-order strip,
    /// skill buttons with cooldowns and charge, target picking, Auto and 2x speed. Rules come from Core.Battle;
    /// this screen only plays back the events it returns.
    /// </summary>
    public sealed class BattleScreen : GameScreen
    {
        /// <summary>Hunter unit height. Hunters stand 18% taller than a normal monster (2026-12-14
        /// playtest: they read small next to the golems). Every height is BattleLayout.HeightOf; where
        /// units stand is BattleLayout's placement over Arena's slots (plans/2026-12-21-universal-battle-layout.md).</summary>
        public const float EnemyHeight = BattleLayout.EnemyHeight, AllyHeight = BattleLayout.AllyHeight;

        readonly int _district, _breach;
        /// <summary>The story tier this breach is fought on (Normal for the prologue, tutorial and arena).</summary>
        readonly Difficulty _tier;
        readonly List<OathId> _oaths;
        /// <summary>Set for an arena fight against a rival guild instead of a breach.</summary>
        readonly Rival _rival;
        Battle _battle;
        /// <summary>Who fell and when, for the defeat page.</summary>
        FightReview _review;
        readonly Dictionary<string, UnitView> _views = new Dictionary<string, UnitView>();

        static bool _auto;
        /// <summary>Whether Auto is on for the next fight (kept between battles). The CI capture turns it on.</summary>
        public static bool Auto { get => _auto; set => _auto = value; }
        bool _guideOpen, _statusSeen;

        /// <summary>Set for the tutorial's prologue fight: pre-built Kai and Sera, guided casts, can't be lost.</summary>
        Tutorial.PrologueGuide _prologue;
        /// <summary>True for Old Market 1 played as the tutorial's Stage 1.</summary>
        bool _tutorialStage;
        /// <summary>The one skill the player may use this turn (a guided cast), or null.</summary>
        SkillSlot? _required;

        /// <summary>The tutorial's prologue fight at Old Market (plans/2026-12-14-first-10-minutes-tutorial.md).</summary>
        public static BattleScreen Prologue() => new BattleScreen(0, 0) { _prologue = new Tutorial.PrologueGuide() };

        /// <summary>Shows a battle tip once, when it is unlocked, and waits for the player to close it.</summary>
        IEnumerator BattleTip(string id)
        {
            var tip = Tips.Get(id);
            if (tip == null || Tips.Seen(Save, id) || !tip.unlocked(Save) || TutorialFlow.Active) yield break;
            _guideOpen = true;
            Guide.ShowTip(tip, true, () => _guideOpen = false);
            while (_guideOpen) yield return null;
        }
        /// <summary>Battle speed the player picked (1, 2 or 3). 3x is only offered on breaches already cleared.</summary>
        static int _speed = 1;
        /// <summary>True on a breach cleared before: offers 3x and Skip.</summary>
        bool _replay;
        bool _skip;
        Button _skipBtn;
        string _active;
        SkillSlot _selected = SkillSlot.Basic;
        BattleAction? _chosen;
        bool _awaiting;
        bool _over;

        RectTransform _hudLayer, _pillLayer, _popLayer, _turnStrip, _skillPanel, _cutinLayer;
        SkillButton[] _skillButtons;
        Text _hint, _activeName, _skillDesc;
        Image _activePortrait, _activeTypeBadge;
        Button _autoBtn, _speedBtn;
        float _emberTimer;

        // 3D arena and camera.
        Arena _arena;
        /// <summary>True when this battle stands in front of a painted stage backdrop (the capture test checks it).</summary>
        public bool PaintedStage => _arena != null && _arena.Painted;
        Vector3 _focus = Arena.BattleCamLook, _focusTarget = Arena.BattleCamLook;
        /// <summary>The camera fitted to this battle's field (BattleFraming), and the phone shape it was fitted for.</summary>
        Vector3 _camPos = Arena.BattleCamPos, _camLook = Arena.BattleCamLook;
        float _fitAspect, _fitFov, _fitAgain = 0.5f;
        float _push, _pushTarget, _camTime, _intro;

        public BattleScreen(int district, int breach, IEnumerable<OathId> oaths = null, Difficulty tier = Difficulty.Normal)
        {
            _district = district; _breach = breach; _tier = tier;
            _oaths = (oaths ?? Enumerable.Empty<OathId>()).ToList();
        }

        /// <summary>An arena fight, staged in the furthest district the player has opened.</summary>
        public BattleScreen(Rival rival)
        {
            _rival = rival;
            _district = Mathf.Clamp((App.I.Save?.cleared ?? 0) / GameData.BreachesPerDistrict, 0, GameData.Districts.Length - 1);
            _breach = 0;
            _oaths = new List<OathId>();
        }

        protected override void Build()
        {
            long seed = DateTime.Now.Ticks & 0x7fffffff;
            _replay = _rival == null && _prologue == null && Progression.IsBreachCleared(Save, _district, _breach, _tier);
            _tutorialStage = _prologue == null && _rival == null && _district == 0 && _breach == 0 && Tutorial.Step(Save) == TutorialStep.Stage1;
            if (!_replay && _speed > 2) _speed = 2;
            _battle = _prologue != null
                ? new Battle(Tutorial.PrologueSetup(TutorialFlow.Pacing, seed), Tutorial.PrologueOptions())
                : new Battle(_rival != null
                    ? Ladder.Setup(Save, _rival, seed, LoginCalendar.Today)
                    : Progression.TeamSetup(Save, _district, _breach, seed, _oaths, _tier));

            _review = new FightReview(_battle.Units);
            App.Camera3D(Arena.BattleCamPos, Arena.BattleCamLook, Arena.BattleHFov);
            // Breach battles stand in front of the district's painted stage (stage 4 is the boss); arena fights keep the 3D district.
            _arena = new Arena(World, _district, stage: _rival != null ? -1 : _breach,
                backdrop: _rival != null ? null : Art.StageBackdrop(GameData.Districts[Mathf.Clamp(_district, 0, GameData.Districts.Length - 1)].id, _breach));
            if (PaintedStage) App.Camera3D(Arena.BattleCamPos, Arena.BattlePaintedCamLook, Arena.BattleHFov);
            _hudLayer = Ui.Rect(FullRoot, "hud").Fill();
            // Plates and pop-ups move every frame: each layer is its own canvas, so the header and the skill tray are left alone.
            _hudLayer.OwnCanvas(touch: true);
            // A soft dark band at the bottom keeps the skill buttons readable over the arena.
            var shade = Ui.Image(_hudLayer, Art.GradientV, Palette.NavyDeep.WithA(0.8f), "bottom-shade");
            shade.raycastTarget = false;
            var srt = shade.rectTransform.Strip(false, 0, 620);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 310);
            srt.localScale = new Vector3(1, -1, 1);
            BuildUnits();
            FitField();
            BuildTop();
            BuildBossBar();
            BuildSkillPanel();
            // Status pills under, damage numbers over: a pill never hides a number.
            _pillLayer = Ui.Rect(FullRoot, "pills").Fill().OwnCanvas();
            _popLayer = Ui.Rect(FullRoot, "popups").Fill().OwnCanvas();
            _cutinLayer = Ui.Rect(FullRoot, "cutins").Fill().OwnCanvas();
            App.TimeScale = _speed;
            App.StartCoroutine(Flow());
            App.StartCoroutine(Fx.Prewarm());
        }

        public override Music.Track Song => _rival == null && _prologue == null && _breach == GameData.BreachesPerDistrict - 1 ? Music.Track.Boss : Music.Track.Battle;

        public override void Close()
        {
            CameraBackdrop.Live = null;
            base.Close();
        }

        public override void Back()
        {
            if (_over) return;
            if (_rival != null)
                PauseSheet.Open("Leave", "Leaving ends this fight. Your ticket is kept.", () => App.Show(new ArenaScreen()));
            else
                PauseSheet.Open("Retreat", "Retreating loses nothing, but wins nothing.", () => App.Show(new MapScreen(_district)));
        }

        // ---------- layout ----------

        void BuildUnits()
        {
            var units = _battle.Units;
            var enemies = units.Where(u => u.side == Side.Enemy).ToList();
            var allies = units.Where(u => u.side == Side.Ally).ToList();

            // The universal layout (plans/2026-12-21-universal-battle-layout.md). Allies keep the
            // staggered 2x2 of Arena's slots, filled by role: melee and the toughest in front,
            // healers, supports and ranged in the back pair, which stands 10% smaller.
            var members = allies.Select(u =>
            {
                GameData.Hunters.TryGetValue(u.defId ?? "", out var d);
                return new BattleLayout.Member(d != null && BattleLayout.Backline(d.weapon, d.role), d != null && BattleLayout.Carer(d.role), u.maxHp);
            }).ToList();
            var allySlot = BattleLayout.AllySlots(members);
            for (int i = 0; i < allies.Count; i++)
            {
                var u = allies[i];
                int slot = Mathf.Min(allySlot[i], Arena.AllySlots.Length - 1);
                var v = new UnitView(World, u, Arena.AllySlots[slot], BattleLayout.HeightOf(u), Fx.OrderUnits + 20);
                if (slot >= 2) v.SetDepthScale(BattleLayout.BackRowScale);
                _views[u.id] = v;
            }

            // Enemies are built first and measured, then packed by footprint: the biggest (the boss,
            // when there is one) takes the back-right corner, the smaller ones the forward slots whose
            // ground is clear of everyone already standing, so a wide boss never stands over its adds
            // or the team's front row.
            var foes = new List<UnitView>();
            foreach (var u in enemies)
            {
                var v = new UnitView(World, u, Arena.BossSlot, BattleLayout.HeightOf(u), Fx.OrderUnits);
                _views[u.id] = v;
                foes.Add(v);
            }
            var placed = _views.Values.Where(v => !v.IsEnemy).Select(v => (Arena.ToFormation(v.Home), v.CoreRadius)).ToList();
            var spots = BattleLayout.PackEnemies(foes.Select(v => v.CoreRadius).ToList(), Arena.ToFormation(Arena.BossSlot),
                Arena.AddSlots.Select(Arena.ToFormation).ToList(), placed);
            for (int i = 0; i < foes.Count; i++)
            {
                foes[i].Relocate(Arena.FromFormation(spots[i]));
                // Adds that end up past the field's middle are the enemy's back row.
                if (!foes[i].Boss && spots[i].away >= 1f) foes[i].SetDepthScale(BattleLayout.BackRowScale);
            }

            foreach (var u in units)
            {
                var v = _views[u.id];
                v.FitFootprint(v.FootRadius);
                v.BuildHud(_hudLayer, u.side == Side.Ally);
                v.SetName(u.level);
                v.SetHp(u.hp, u.shield, u.maxHp, true);
                v.SetUlt(u.ultCharge);
                v.SetStatuses(u.statuses);
                string id = u.id;
                v.Tap.onClick.AddListener(() => { if (!LongPress.Consume()) OnUnitTapped(id); });
                v.Hold.Held += () => { var st = _battle.GetUnit(id); if (st != null && st.alive) { Sfx.Play(Sfx.Click); UnitSheet.Show(st, true); } };
                v.SetTurnMeter(u.turnMeter, true);
                v.SetVisible(0);
                if (v.Boss) Art.BossCutin(v.DefId); // loaded while the battle opens, not as the cut-in starts
                v.Tint(Color.Lerp(Color.white, _arena.UnitTint, 0.6f));
            }
        }

        /// <summary>
        /// Fits the camera to every unit's bounds (BattleFraming, the safe box in BattleLayout), keys the
        /// painted floor to the real feet, and sets each unit's sprite order from where its feet land on
        /// screen. Runs at wave start and again when the phone's shape changes.
        /// </summary>
        void FitField()
        {
            var cam = App.Cam;
            if (cam == null) return;
            var baseLook = PaintedStage ? Arena.BattlePaintedCamLook : Arena.BattleCamLook;
            var boxes = _views.Values.Select(v => v.CoreColumn()).ToList();
            BattleFraming.Fit(cam, Arena.BattleCamPos, baseLook, boxes, out _camPos, out _camLook);
            _fitAspect = cam.aspect; _fitFov = cam.fieldOfView;
            if (_focusTarget == _focus && _pushTarget == 0) _focus = _focusTarget = _camLook;
            if (PaintedStage) App.SetCameraPose(_camPos, Quaternion.LookRotation(_camLook - _camPos, Vector3.up));
            CameraBackdrop.Live = _views.Values.Select(v => v.Home).ToList();
            // Sorting follows the feet: the lower a unit's feet on screen, the nearer, the later it draws.
            var was = cam.transform.position; var wasRot = cam.transform.rotation;
            cam.transform.SetPositionAndRotation(_camPos, Quaternion.LookRotation(_camLook - _camPos, Vector3.up));
            foreach (var v in _views.Values)
                v.SetSortOrder(Fx.OrderUnits + 10 + Mathf.RoundToInt((1f - cam.WorldToViewportPoint(v.Home).y) * 40f));
            cam.transform.SetPositionAndRotation(was, wasRot);
        }

        void BuildTop()
        {
            var top = Ui.Rect(Root, "top").Strip(true, 0, 260);
            var shade = Ui.Image(top, Art.GradientV, Palette.NavyDeep.WithA(0.7f), "shade");
            shade.rectTransform.Fill();

            _turnStrip = Ui.Rect(top, "turns").Strip(true, -14, 130, 20);

            var d = GameData.Districts[_district];
            var label = Ui.Text(top, _rival != null ? $"Arena  vs {_rival.name}" : $"{d.name}  {_district + 1}-{_breach + 1} · {(_tier == Difficulty.Normal ? Arena.StageName(_district, _breach) : Difficulties.Name(_tier))}", 32, Palette.TextDim, TextAnchor.MiddleLeft, true).Shadowed();
            // One line, always: the title shrinks until it fits before the leftmost top button.
            float titleW = (_replay ? 552f : 684f) - 28f - 16f;
            label.rectTransform.At(0, 1, 28, -160, titleW, 60);
            OneLine(label, titleW, 32, 18);
            if (_oaths.Count > 0)
            {
                var o = Ui.Text(top, string.Join("  ", _oaths.Select(x => Oaths.All[x].name)), 24, Palette.Hex("#FCA5A5"), TextAnchor.MiddleLeft);
                o.rectTransform.At(0, 1, 28, -205, 700, 40);
            }

            // The stats hint sits in a dark pill under the buttons (it was bare text over the painted
            // header), and only for a player's first few battles.
            int hintSeen = PlayerPrefs.GetInt(StatsHintKey, 0);
            if (hintSeen < StatsHintBattles)
            {
                // The guided prologue fight doesn't use up a showing; the player isn't free to try it there.
                if (_prologue == null && !TutorialFlow.Active) PlayerPrefs.SetInt(StatsHintKey, hintSeen + 1);
                var hint = Ui.Text(top, "Hold a unit for its full stats", 26, Palette.TextMain.WithA(0.92f), TextAnchor.MiddleCenter);
                hint.horizontalOverflow = HorizontalWrapMode.Overflow;
                float hw = hint.preferredWidth + 36f;
                var pill = Ui.Image(top, Art.Pill, Palette.NavyDeep.WithA(0.72f), "hint-pill");
                pill.type = Image.Type.Sliced;
                pill.raycastTarget = false;
                pill.rectTransform.At(1, 1, -24, -232, hw, 42);
                hint.transform.SetParent(pill.transform, false);
                hint.rectTransform.Fill();
                hint.raycastTarget = false;
            }

            _speedBtn = Ui.Button(top, _speed + "x", ToggleSpeed, Ui.Style.Secondary, 34);
            _speedBtn.GetComponent<RectTransform>().At(1, 1, -150, -150, 110, 76);
            _autoBtn = Ui.Button(top, "Auto", ToggleAuto, _auto ? Ui.Style.Primary : Ui.Style.Secondary, 32);
            _autoBtn.GetComponent<RectTransform>().At(1, 1, -276, -150, 120, 76);
            if (_replay)
            {
                // Cleared before: the result can be settled straight away on Auto.
                _skipBtn = Ui.Button(top, "Skip", Skip, Ui.Style.Secondary, 32);
                _skipBtn.GetComponent<RectTransform>().At(1, 1, -408, -150, 120, 76);
            }
            var exit = Ui.Button(top, "II", Back, Ui.Style.Ghost, 34);
            exit.GetComponent<RectTransform>().At(1, 1, -24, -150, 110, 76);
            // Button labels are inset 24px a side, which leaves "Auto" 72px at font 32: it wrapped
            // to "Aut/o" on device (Subarna, 2026-12-14). The top-bar labels never wrap.
            foreach (var b in new[] { _speedBtn, _autoBtn, _skipBtn, exit })
                if (b != null) b.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            // Guided fights have one way forward: no retreat, and the prologue's casts are the player's own.
            if (TutorialFlow.Active) exit.gameObject.SetActive(false);
            if (_prologue != null) _autoBtn.gameObject.SetActive(false);
        }

        /// <summary>The stats hint shows for this many battles (counted on this phone).</summary>
        public const int StatsHintBattles = 3;
        public const string StatsHintKey = "rs.battle.stats-hint";

        /// <summary>Shrinks a label's font, from max down to min, until it fits on one line in maxWidth.</summary>
        static void OneLine(Text t, float maxWidth, int max, int min)
        {
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            for (int size = max; size >= min; size--)
            {
                t.fontSize = size;
                if (t.preferredWidth <= maxWidth) return;
            }
        }

        // ---------- boss bar: a named health bar across the top, and whether its Echo can be taken ----------

        string _bossId;
        Bar _bossHp;
        Text _bossHpText;
        RectTransform _bossBar;

        void BuildBossBar()
        {
            var boss = _battle.Units.FirstOrDefault(u => u.boss && u.side == Side.Enemy);
            if (boss == null) return;
            _bossId = boss.id;
            _bossBar = Ui.Rect(Root, "boss-bar");
            _bossBar.At(0.5f, 1, 0, -270, 820, 128);
            _bossBar.pivot = new Vector2(0.5f, 1);
            var bg = Ui.Panel(_bossBar, new Color(0.08f, 0.03f, 0.04f, 0.82f), "bg");
            bg.rectTransform.Fill();
            bg.raycastTarget = false;

            var tag = Ui.Panel(_bossBar, Palette.HpEnemy, "boss-tag");
            tag.rectTransform.At(0, 1, 16, -12, 96, 36);
            tag.raycastTarget = false;
            var tagText = Ui.Text(tag.transform, "Boss", 22, Palette.TextMain, TextAnchor.MiddleCenter, true);
            tagText.rectTransform.Fill();
            bool bossTyped = GameData.AffinityOf.ContainsKey(boss.defId);
            if (bossTyped)
            {
                var bb = Icons.TypeBadge(_bossBar, boss.affinity, "type");
                bb.rectTransform.At(0, 1, 124, -6, 40, 40);
            }
            var name = Ui.Text(_bossBar, boss.name, 30, Palette.TextMain, TextAnchor.MiddleLeft, true).Shadowed();
            name.rectTransform.At(0, 1, bossTyped ? 176 : 124, -8, bossTyped ? 388 : 440, 44);
            var lv = Ui.Text(_bossBar, "Lv " + boss.level + "  ·  " + Affinities.Name(boss.affinity), 22, Palette.TextDim, TextAnchor.MiddleRight);
            lv.rectTransform.At(1, 1, -18, -12, 260, 36);

            _bossHp = Bar.Make(_bossBar, Palette.HpEnemy, new Color(0, 0, 0, 0.6f), true);
            _bossHp.GetComponent<RectTransform>().At(0, 1, 16, -56, 788, 30);
            _bossHpText = Ui.Text(_bossHp.transform, "", 20, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            _bossHpText.rectTransform.Fill();
            _bossHpText.raycastTarget = false;

            string echo;
            Color echoColor;
            if (_rival != null) { echo = ""; echoColor = Palette.TextDim; }
            else
            {
                var d = GameData.Districts[_district];
                if (boss.defId != d.bossMonsterId) { echo = ""; echoColor = Palette.TextDim; }
                else if (Save.EchoOf(d.bossMonsterId) != null) { echo = "Echo already bound to Kai"; echoColor = Palette.TextDim; }
                else if (Progression.FirstBindTry(Save, d.bossMonsterId)) { echo = "Win to bind its Echo"; echoColor = Palette.Gold; }
                else { echo = $"Win to try binding its Echo ({Mathf.RoundToInt((float)Breach.EchoBindChance * 100)}% chance)"; echoColor = Palette.Gold; }
            }
            if (echo != "")
            {
                var chip = Ui.Text(_bossBar, "◆ " + echo, 22, echoColor, TextAnchor.MiddleLeft, true);
                chip.rectTransform.At(0, 1, 18, -90, 780, 32);
                chip.raycastTarget = false;
            }
            else _bossBar.sizeDelta = new Vector2(820, 96);
            // The card shows the boss's name and health, so its own plate over its head hides them.
            if (_views.TryGetValue(_bossId, out var bossView)) bossView.SetHeaderOwned(true);
            RefreshBossBar(true);
        }

        void RefreshBossBar(bool instant = false, double? hp = null, double? shield = null)
        {
            if (_bossId == null || _bossBar == null) return;
            var u = _battle.GetUnit(_bossId);
            if (u == null) return;
            double h = hp ?? u.hp, sh = shield ?? u.shield;
            _bossHp.Set((float)(h / u.maxHp), instant, (float)(sh / u.maxHp));
            _bossHpText.text = sh > 0 ? $"{JsMath.Round(h)} / {JsMath.Round(u.maxHp)}  +{JsMath.Round(sh)}" : $"{JsMath.Round(h)} / {JsMath.Round(u.maxHp)}";
            if (!u.alive || h <= 0) _bossBar.gameObject.SetActive(false);
        }

        void ToggleSpeed()
        {
            _speed = _speed >= (_replay ? 3 : 2) ? 1 : _speed + 1;
            App.TimeScale = _speed;
            _speedBtn.SetLabel(_speed + "x");
        }

        /// <summary>Settles a cleared breach at once: the rest of the fight runs on Auto with no animation.</summary>
        void Skip()
        {
            if (_skip || _over) return;
            _skip = true;
            Sfx.Play(Sfx.Click);
            _skipBtn.interactable = false;
            if (_awaiting && _active != null) _chosen = _battle.AutoAction(_active);
        }

        IEnumerator SkipToEnd()
        {
            HideSkills();
            HideTargeting();
            string id;
            int guard = 0;
            var start = new List<BattleEvent>();
            while (_battle.Outcome == null && (id = _battle.NextActor(start)) != null && guard++ < 5000)
            {
                _review.Note(start, _battle.Turn); start.Clear();
                _review.Note(_battle.Act(_battle.AutoAction(id)), _battle.Turn);
            }
            _review.Note(start, _battle.Turn);
            _active = null;
            RefreshUnits();
            RefreshTurnStrip();
            foreach (var u in _battle.Units)
                if (!u.alive && _views.TryGetValue(u.id, out var v) && !v.Dead) App.StartCoroutine(v.Die());
            yield return new WaitForSeconds(0.6f);
        }

        void ToggleAuto()
        {
            _auto = !_auto;
            var img = _autoBtn.GetComponent<Image>();
            img.color = _auto ? Palette.GoldDeep : Palette.Glass.WithA(0.75f);
            _autoBtn.GetComponentInChildren<Text>().color = _auto ? Palette.GoldInk : Palette.TextMain;
            if (_auto && _awaiting && _active != null) _chosen = _battle.AutoAction(_active);
            else if (!_awaiting && _hint) _hint.text = AutoHint();
        }

        void BuildSkillPanel()
        {
            _skillPanel = Ui.Rect(Root, "skills").Strip(false, 0, 380);
            var shade = Ui.Image(_skillPanel, Art.GradientV, Palette.NavyDeep.WithA(0.0f), "shade");
            shade.rectTransform.Fill();

            _activePortrait = Ui.Image(_skillPanel, null, Color.white, "portrait");
            _activePortrait.rectTransform.At(0, 0, 30, 200, 130, 130);
            _activePortrait.preserveAspect = true;
            var ring = Ui.Image(_activePortrait.transform, Art.CircleRing, Palette.Gold, "ring");
            ring.rectTransform.Fill(-6, -6, -6, -6);
            // The acting unit's type badge on the portrait's bottom-right (owner's battle mock);
            // ShowSkills re-points it at each unit. Surge is the placeholder until the first call.
            _activeTypeBadge = Icons.TypeBadge(_skillPanel, Affinity.Surge, "type");
            _activeTypeBadge.rectTransform.AtC(0, 0, 141, 219, 52, 52);
            _activeName = Ui.Text(_skillPanel, "", 34, Palette.GoldLight, TextAnchor.MiddleLeft, true).Shadowed();
            _activeName.rectTransform.At(0, 0, 175, 270, 360, 50);
            _skillDesc = Ui.Text(_skillPanel, "", 28, Palette.TextMain, TextAnchor.UpperLeft).Shadowed(2, 0.9f);
            _skillDesc.resizeTextForBestFit = true; _skillDesc.resizeTextMinSize = 24; _skillDesc.resizeTextMaxSize = 28;
            _skillDesc.rectTransform.At(0, 0, 175, 108, 340, 156);
            _hint = Ui.Text(_skillPanel, "", 28, Palette.Gold, TextAnchor.MiddleLeft, true).Shadowed();
            _hint.rectTransform.At(0, 0, 30, 50, 500, 50);

            _skillButtons = new SkillButton[8];
            for (int i = 0; i < 3; i++)
            {
                var slot = (SkillSlot)i;
                float x = -40 - (2 - i) * 190;
                _skillButtons[i] = new SkillButton(_skillPanel, new Vector2(x, 120), i == 2 ? 190 : 165, () => OnSkillTapped(slot));
            }
            // The worn Relic's skill sits above the ultimate, smaller, and shows only when a Relic is worn.
            _skillButtons[3] = new SkillButton(_skillPanel, new Vector2(-70, 372), 130, () => OnSkillTapped(SkillSlot.Relic));
            // Kai's inherited skills (KaiKit), smaller, in a row beside the Relic. Each shows only once he has learned it.
            for (int i = 4; i < 8; i++)
            {
                var slot = (SkillSlot)i;
                _skillButtons[i] = new SkillButton(_skillPanel, new Vector2(-205 - (i - 4) * 125, 372), 110, () => OnSkillTapped(slot));
            }
            _skillPanel.gameObject.SetActive(false);
        }

        // ---------- the fight ----------

        IEnumerator Flow()
        {
            yield return Intro();
            if (_tutorialStage)
            {
                // Stage 1 of the guide: the player's own team, and one line about Auto.
                _guideOpen = true;
                TutorialPrompt.Show("kai", "Our team now. Tap AUTO any time to let them fight on their own.", _autoBtn.GetComponent<RectTransform>(), () => _guideOpen = false);
                while (_guideOpen) yield return null;
            }
            // First battle ever: explain the controls before anyone moves.
            bool reading = Guide.Once(Guide.BattleIntro, "Your first fight",
                "When one of your hunters glows, it's their turn. Tap a skill at the bottom, then tap an enemy. " +
                "Fill the gold bar to unlock an ultimate. Tap AUTO any time to let the team fight on its own, " +
                "and tap an enemy while on AUTO to make your hunters focus it.",
                top: true, done: () => _guideOpen = false);
            _guideOpen = reading;
            while (_guideOpen) yield return null;
            if (!reading) yield return BattleTip(Tips.TurnBar);
            while (_battle.Outcome == null)
            {
                while (App.Paused) yield return null;
                if (_skip) { yield return SkipToEnd(); break; }
                if (_statusSeen) { _statusSeen = false; yield return BattleTip(Tips.Statuses); }
                var start = new List<BattleEvent>();
                var actor = _battle.NextActor(start);
                _review.Note(start, _battle.Turn);
                if (start.Count > 0) yield return PlayStartEvents(start);
                if (actor == null) break;
                _active = actor;
                RefreshTurnStrip();
                var u = _battle.GetUnit(actor);

                BattleAction action;
                if (u.side == Side.Ally && (!_auto || _prologue != null))
                {
                    _required = _prologue?.Required(u);
                    ShowSkills(u, true);
                    Sfx.Play(Sfx.Turn, 0.7f);
                    _chosen = null;
                    if (_required.HasValue) yield return GuidedCast(u, _required.Value);
                    else if (_prologue != null && TutorialFlow.AutoPlay) App.StartCoroutine(AutoPick(actor, null));
                    _awaiting = true;
                    while (_chosen == null) yield return null;
                    _awaiting = false;
                    action = _chosen.Value;
                    if (_required.HasValue) TutorialPrompt.ClearRing(_skillButtons[(int)_required.Value].Rt);
                    _required = null;
                    _prologue?.Note(u, action.skill);
                }
                else
                {
                    if (u.side == Side.Ally) ShowSkills(u, false); else HideSkills();
                    yield return new WaitForSeconds(u.side == Side.Enemy ? 0.35f : 0.25f);
                    action = _battle.AutoAction(actor);
                }
                HideTargeting();
                var events = _battle.Act(action);
                _review.Note(events, _battle.Turn);
                yield return Animate(events);
                _active = null;
                RefreshUnits();
            }
            yield return Finish();
        }

        /// <summary>One line pointing at the skill the prologue wants cast now; only that skill can be pressed.</summary>
        IEnumerator GuidedCast(UnitState u, SkillSlot slot)
        {
            bool ult = slot == SkillSlot.Ultimate;
            string speaker = u.defId == "sera" ? "sera" : "kai";
            var info = u.skills.FirstOrDefault(x => x.id == slot);
            string then = info.kind == SkillKind.Single ? "then tap a goblin" : "then tap it again";
            string line = ult ? $"My ultimate is charged. Tap it, {then}." : $"Watch this. Tap my skill, {then}.";
            _guideOpen = true;
            TutorialPrompt.Show(speaker, line, _skillButtons[(int)slot].Rt, () => _guideOpen = false, top: true);
            while (_guideOpen) yield return null;
            if (TutorialFlow.AutoPlay) App.StartCoroutine(AutoPick(u.id, slot));
        }

        /// <summary>AutoPlay (the capture test): makes the guided tap for the player after a short look.</summary>
        IEnumerator AutoPick(string actor, SkillSlot? slot)
        {
            yield return new WaitForSeconds(0.6f);
            if (_chosen != null || _active != actor || _over) yield break;
            _chosen = slot.HasValue ? new BattleAction(actor, slot.Value) : _battle.AutoAction(actor);
        }

        IEnumerator Intro()
        {
            var enemyViews = _views.Values.Where(v => v.IsEnemy).ToList();
            var allyViews = _views.Values.Where(v => !v.IsEnemy).ToList();
            foreach (var v in enemyViews) v.Root.position = v.Home + Vector3.up * 3f;
            foreach (var v in allyViews) v.Root.position = v.Home + Vector3.back * 3f;
            _intro = 0;
            foreach (var h in _views.Values) if (h.Hud) h.Hud.gameObject.SetActive(false);

            var boss = enemyViews.FirstOrDefault(v => v.Boss);
            if (_prologue != null) yield return Banner("Prologue", GameData.Districts[_district].name, Palette.SurgeGold, 0.9f);
            else if (_rival != null) yield return Banner("Arena", _rival.name, Palette.SurgeGold, 0.9f);
            else yield return Banner($"Breach {_district + 1}-{_breach + 1}", GameData.Districts[_district].name + (_tier == Difficulty.Normal ? "" : " · " + Difficulties.Name(_tier)), Palette.SurgeGold, 0.9f);

            foreach (var v in allyViews)
            {
                var vv = v;
                App.StartCoroutine(Tween.Value(0.35f, k => vv.SetVisible(k), Ease.OutQuad));
                App.StartCoroutine(Tween.Move(v.Root, v.Home, 0.4f, Ease.OutBack));
                Fx.Burst(Fx.Kind.Glow, v.Feet, v.Glow, 10, 2f, 0.5f, 0.6f, 90, 120, 0.8f);
                yield return new WaitForSeconds(0.08f);
            }
            Sfx.Play(Sfx.Whoosh, 0.6f);
            yield return new WaitForSeconds(0.25f);
            foreach (var v in enemyViews)
            {
                var vv = v;
                App.StartCoroutine(Tween.Value(0.3f, k => vv.SetVisible(k), Ease.OutQuad));
                App.StartCoroutine(Tween.Move(v.Root, v.Home, 0.32f, Ease.InCubic));
            }
            yield return new WaitForSeconds(0.32f);
            foreach (var v in enemyViews)
                Fx.Burst(Fx.Kind.Smoke, v.Feet, new Color(0.2f, 0.18f, 0.16f, 0.7f), 8, 1.6f, 1.2f, 0.8f, 90, 170, 0.6f);
            Fx.Shake(0.35f);
            Sfx.Play(Sfx.HeavyHit, 0.6f, 0.8f);
            foreach (var h in _views.Values) if (h.Hud) h.Hud.gameObject.SetActive(true);
            if (boss != null)
            {
                yield return new WaitForSeconds(0.2f);
                yield return Cutin(Art.BossCutin(boss.DefId), boss.Name, "Boss", Palette.HpEnemy, true);
            }
        }

        IEnumerator PlayStartEvents(List<BattleEvent> evs)
        {
            foreach (var e in evs)
            {
                if (!_views.TryGetValue(e.unitId ?? "", out var v)) continue;
                switch (e.type)
                {
                    case EventType.StatusTick:
                    {
                        bool psn = e.status == StatusId.Poison;
                        var tc = Palette.Hex(UnitView.StatusHex(psn ? StatusId.Poison : StatusId.Burn));
                        Fx.Burst(Fx.Kind.Ember, v.Center, tc, 24, 3f, 0.25f, 0.8f, 90, 120, 0.6f);
                        Sfx.Play(psn ? Sfx.Poison : Sfx.Fire, 0.5f);
                        v.Hit(tc, BattleFeel.Basic.Knock);
                        Popup(v, "-" + e.amount, tc, 52);
                        StatusPopup(v, psn ? StatusId.Poison : StatusId.Burn, psn ? (e.stacks > 1 ? $"Poison x{e.stacks}" : "Poison") : "Burn", $"-{e.amount} health");
                        SyncHp(v, e.hp, e.shield);
                        yield return new WaitForSeconds(0.45f);
                        break;
                    }
                    case EventType.Stunned:
                    {
                        bool charm = e.status == StatusId.Charm;
                        StatusPopup(v, charm ? StatusId.Charm : StatusId.Stun, charm ? "Charmed" : "Stunned", "turn skipped");
                        Fx.Flash(Art.RingTex, v.Top, Palette.Hex(UnitView.StatusHex(charm ? StatusId.Charm : StatusId.Stun)), 0.6f, 1.6f, 0.5f, 0, 2.5f);
                        Sfx.Play(Sfx.Stun, 0.6f);
                        yield return new WaitForSeconds(0.55f);
                        break;
                    }
                    case EventType.StatusExpired:
                        StatusPopup(v, e.status, UnitView.StatusName(e.status), "wore off", true);
                        RefreshStatuses(v);
                        break;
                    case EventType.Death:
                        KnockOut(v);
                        yield return HoldForFall(v);
                        break;
                }
            }
            RefreshUnits();
        }

        /// <summary>Effect keys that strike up close: a 3D hunter steps in for these (unless its clip shoots or casts).</summary>
        public static readonly HashSet<string> MeleeFx = new HashSet<string> { "slash", "crimson-arc", "claw", "punch", "meteor-fist", "slam", "chain", "surge-hook", "star-thrust", "coal-iron", "nine-lives", "topper-nova" };
        /// <summary>Hit-stop on an ordinary skill's contact, in seconds. Lighter and heavier hits are in BattleFeel.</summary>
        public const float HitStop = 0.075f;
        /// <summary>Melee lunge: at most this far, stopping this far short of the target's feet.</summary>
        public const float LungeMax = BattleLayout.LungeMax, LungeStop = BattleLayout.LungeStopMin;
        /// <summary>Lean back before a strike, back-off distance for a shot or cast, and the walk home.</summary>
        /// <summary>Seconds the field holds on the winners' Victory clips before the results open.</summary>
        public const float VictoryHold = 1.1f;
        public const float LeanBack = 0.25f, LeanTime = 0.12f, LungeMinTime = 0.3f, ReturnTime = 0.3f;

        /// <summary>
        /// Moves a 3D hunter in time with its clip: a short lean back (anticipation), then for a melee
        /// strike a lunge toward the target (the middle of the group for a sweep) that arrives on the
        /// clip's contact frame, turning to face it. A shot or cast only leans back and turns.
        /// </summary>
        IEnumerator Lunge(UnitView a, List<IFxUnit> targets, bool melee, float arrive)
        {
            var aim = Vector3.zero;
            foreach (var t in targets) aim += t.Feet;
            aim /= targets.Count;
            var dir = aim - a.Home; dir.y = 0;
            float dist = dir.magnitude;
            dir = dist > 0.01f ? dir / dist : Vector3.forward;
            float lean = Mathf.Min(LeanTime, arrive * 0.4f);
            yield return a.StepTo(a.Home - dir * (melee ? LeanBack : LeanBack * 0.6f), lean, Ease.OutQuad, aim);
            // Edge to edge: stop at the widest target's edge plus the attacker's own radius (a big boss
            // is never walked into, and a boss's lunge never shoves through the front row).
            float targetRadius = 0f;
            // The target's whole footprint (a wyrm's wings included), so nobody swings from inside it.
            foreach (var t in targets) if (t is UnitView tv) targetRadius = Mathf.Max(targetRadius, tv.FootRadius);
            float step = BattleLayout.LungeStep(dist, targetRadius, a.CoreRadius, a.Reach);
            if (!melee || step < 0.1f)
            {
                yield return new WaitForSeconds(arrive - lean);
                yield break;
            }
            Sfx.Play(Sfx.Whoosh, 0.6f);
            yield return a.StepTo(a.Home + dir * step, arrive - lean, Ease.InCubic, aim);
        }

        bool _goodHeard, _badHeard;
        /// <summary>Hunters whose ultimate has already been announced as ready.</summary>
        readonly HashSet<string> _ultReady = new HashSet<string>();

        IEnumerator Animate(List<BattleEvent> events)
        {
            _goodHeard = _badHeard = false;
            int si = events.FindIndex(e => e.type == EventType.Skill);
            if (si < 0) yield break;
            var skill = events[si];
            bool ult = events.Any(e => e.type == EventType.Ultimate);
            var actor = _views[skill.unitId];
            var state = _battle.GetUnit(skill.unitId);

            if (ult)
            {
                bool awake = actor.IsHunter && !actor.IsEnemy && Save.Hunter(actor.DefId) is HunterProgress hp && Ascension.Awakened(hp.stars);
                yield return Cutin(actor.IsHunter ? Art.HeroBody(actor.DefId, actor.IsEnemy ? "" : null) : Art.BossCutin(actor.DefId), skill.skillName,
                    awake ? "Awakened ultimate" : "Ultimate", awake ? Palette.SurgeGold : actor.Glow, false, awake);
            }
            else if (actor.Boss && skill.skill != SkillSlot.Basic)
                yield return Cutin(Art.BossCutin(actor.DefId), skill.skillName, "", Palette.HpEnemy, true);
            else
                SkillName(actor, skill.skillName);

            var pending = events.Skip(si + 1).Where(e => e.type != EventType.End).ToList();
            var applied = new HashSet<BattleEvent>();
            var targetViews = skill.targetIds.Where(_views.ContainsKey).Select(id => (IFxUnit)_views[id]).ToList();
            // Who this action knocks out. Taken from the rules' Death events, not from health, so a unit that
            // can't die (the prologue's) never falls.
            var dying = new HashSet<string>(pending.Where(e => e.type == EventType.Death).Select(e => e.unitId));
            var fallen = new List<UnitView>();
            float stopped = 0;
            bool buzzed = false;

            BattleFeel.Weight WeightOf(BattleEvent e) =>
                BattleFeel.Of(skill.skill == SkillSlot.Basic && !ult, e.matchup > 0, e.crit, ult, dying.Contains(e.targetId));

            void Fall(string id)
            {
                if (!_views.TryGetValue(id, out var v) || v.Dead) return;
                KnockOut(v);
                fallen.Add(v);
            }

            void ApplyFor(int i)
            {
                if (i < 0 || i >= skill.targetIds.Count) return;
                string id = skill.targetIds[i];
                // The attacker can be among its own targets; it falls after it is home, not in mid-swing.
                bool falls = dying.Contains(id) && id != actor.Id;
                var last = falls ? pending.LastOrDefault(e => e.type == EventType.Damage && e.targetId == id && !e.miss) : null;
                foreach (var e in pending)
                {
                    if (applied.Contains(e)) continue;
                    bool mine = e.targetId == id || (e.unitId == id && e.type != EventType.Death);
                    if (!mine) continue;
                    applied.Add(e);
                    bool landed = e.type == EventType.Damage && !e.miss;
                    var w = landed ? WeightOf(e) : default;
                    ApplyEvent(e, actor, w.Knock, last != null && e == last);
                    if (!landed) continue;
                    Fx.Shake(w.Shake);
                    // Hit-stop: the whole field freezes for a moment on the first contact of the action, and again
                    // only for a stronger hit after it.
                    if (w.Stop > stopped)
                    {
                        stopped = w.Stop;
                        App.StartCoroutine(Fx.HitStop(w.Stop));
                    }
                    if (!buzzed)
                    {
                        // One vibration for the whole action, as strong as its strongest hit. On Auto, only big moments.
                        buzzed = true;
                        var buzz = pending.Where(x => x.type == EventType.Damage && !x.miss).Max(x => WeightOf(x).Buzz);
                        if (!_auto || buzz >= Buzz.Medium) Haptics.Play(buzz);
                    }
                }
                // The body starts to fall on the blow that felled it.
                if (falls) Fall(id);
            }

            var slot = ult ? SkillSlot.Ultimate : skill.skill;
            // 3D hunters attack in time with their clip: the screen moves them (lean back, then a
            // lunge on melee hits that arrives on the contact frame), and SkillFx plays only effects.
            bool staged = (actor.HasHunterModel || actor.HasRigModel) && targetViews.Count > 0 && !actor.Dead;
            bool melee = staged && targetViews[0].IsEnemy != actor.IsEnemy && MeleeFx.Contains(skill.fx) && !actor.RangedClip(slot);
            actor.PlaySkillAnim(slot, melee);
            FocusOn(actor, targetViews, ult);
            // 3D models: let the swing, shot or cast reach its impact frame before effects and damage.
            float windup = actor.SkillImpactDelay(slot);
            if (staged)
            {
                actor.Staged = true;
                float arrive = Mathf.Clamp(windup, melee ? LungeMinTime : 0.05f, 0.8f);
                float lead = BattleFeel.Lead(skill.fx, skill.kind);
                if (melee && lead > 0)
                {
                    // The effect starts while the lunge is still arriving; the lunge is over long before the effect is.
                    App.StartCoroutine(Lunge(actor, targetViews, true, arrive));
                    yield return new WaitForSeconds(Mathf.Max(0.05f, arrive - lead));
                }
                else yield return Lunge(actor, targetViews, melee, Mathf.Max(0.05f, arrive - lead));
            }
            else if (windup > 0.05f) yield return new WaitForSeconds(Mathf.Min(windup, 0.8f));
            if (targetViews.Count > 0)
            {
                SkillFx.Field = () => _views.Values.Where(v => !v.Dead).Cast<IFxUnit>();
                Action<int> hit = ApplyFor;
                if (ult && !actor.IsEnemy) hit = SkillFx.WithLayer(actor.DefId, targetViews, actor.Glow, hit);
                var swings = pending.Where(e => e.type == EventType.Damage).ToList();
                Fx.Misses(targetViews.OfType<UnitView>().Where(v => swings.Any(e => e.targetId == v.Id) && swings.All(e => e.targetId != v.Id || e.miss)),
                    swings.Count > 0 && swings.All(e => e.miss));
                yield return SkillFx.Play(skill.fx, skill.kind, ult, actor, targetViews, actor.Glow, hit);
                Fx.Misses();
            }
            if (staged)
            {
                // Back to the exact home spot, facing the enemy line, before anything else moves.
                yield return actor.ReturnHome(ReturnTime);
                actor.Staged = false;
            }

            foreach (var e in pending)
            {
                if (applied.Contains(e) || e.type == EventType.Death) continue;
                applied.Add(e);
                ApplyEvent(e, actor, BattleFeel.Basic.Knock, false);
                if (e.type == EventType.StatusAdded) yield return new WaitForSeconds(0.12f);
            }
            // Anyone still standing that the rules have down: the attacker itself, or a target its effect never touched.
            foreach (var id in dying) Fall(id);
            if (fallen.Count > 0) yield return HoldForFall(fallen.ToArray());
            ResetFocus();
            yield return new WaitForSeconds(fallen.Count > 0 ? 0f : 0.2f);
        }

        /// <summary>Starts a unit's fall and greys it out in the turn strip.</summary>
        void KnockOut(UnitView v)
        {
            MarkKnockedOut(v.Id);
            App.StartCoroutine(v.Die());
        }

        /// <summary>
        /// Regular units finish falling while the next turn starts. A boss, and whoever ends the battle, gets the
        /// field to itself until it is gone.
        /// </summary>
        IEnumerator HoldForFall(params UnitView[] fallen)
        {
            yield return new WaitForSeconds(BattleFeel.KnockOutGap);
            if (_battle.Outcome == null && !fallen.Any(v => v.Boss)) yield break;
            while (fallen.Any(v => v.Falling)) yield return null;
            yield return new WaitForSeconds(0.2f);
        }

        void ApplyEvent(BattleEvent e, UnitView actor, float knock, bool last)
        {
            UnitView v;
            switch (e.type)
            {
                case EventType.Damage:
                    if (!_views.TryGetValue(e.targetId, out v)) return;
                    if (e.miss)
                    {
                        Popup(v, "Miss", Palette.Hex(UnitView.StatusHex(StatusId.Blind)), 52);
                        v.Dodge();
                        break;
                    }
                    v.Hit(actor.Glow, knock, last, struck: true, heavy: e.crit);
                    string typeLabel = e.matchup > 0 ? "Strong" : e.matchup < 0 ? "Weak" : null;
                    if (e.crit)
                    {
                        Popup(v, e.amount.ToString("N0"), Palette.Crit, 78, typeLabel == null ? "Critical" : "Critical  " + typeLabel);
                        Fx.Flash(Art.SparkTex, v.Center, Palette.Crit, 3f, 4.5f, 0.2f, 35, 3.5f);
                        Sfx.Play(Sfx.Crit, 0.9f);
                    }
                    else if (e.matchup > 0)
                    {
                        Popup(v, e.amount.ToString("N0"), Palette.Hex("#BEF264"), 66, "Strong");
                        Fx.Flash(Art.SparkTex, v.Center, Palette.Hex("#BEF264"), 2.2f, 3f, 0.15f, 18, 2.5f);
                    }
                    else if (e.matchup < 0) Popup(v, e.amount.ToString("N0"), Palette.Hex("#A8A29E"), 48, "Weak");
                    else Popup(v, e.amount.ToString("N0"), Color.white, 58);
                    if (e.absorbed > 0) Sfx.Play(Sfx.Soak, 0.8f);
                    if (e.absorbed > 0) Popup(v, "-" + Math.Round(e.absorbed), Palette.Shield, 34, null, 60);
                    SyncHp(v, e.hp, e.shield);
                    break;
                case EventType.Heal:
                    if (!_views.TryGetValue(e.targetId, out v)) return;
                    Popup(v, "+" + e.amount.ToString("N0"), Palette.Heal, 54);
                    v.Glint(Palette.Heal);
                    SyncHp(v, e.hp, null);
                    break;
                case EventType.Shield:
                    if (!_views.TryGetValue(e.targetId, out v)) return;
                    Popup(v, "+" + e.amount.ToString("N0"), Palette.Shield, 46, "Shield");
                    v.Glint(Palette.Shield);
                    SyncHp(v, null, e.shield);
                    break;
                case EventType.TurnMeterPush:
                    if (!_views.TryGetValue(e.targetId, out v)) return;
                    if (e.amountF < 0) Popup(v, "Turn meter ▲", Palette.SurgeGold, 30, null, -70);
                    else Popup(v, "TURN METER ▼", Palette.Hex("#C4B5FD"), 30, null, -70);
                    v.SetTurnMeter(e.turnMeter);
                    break;
                case EventType.StatusAdded:
                    if (!_views.TryGetValue(e.unitId, out v)) return;
                    if (!Tips.Seen(Save, Tips.Statuses)) _statusSeen = true;
                    StatusPopup(v, e.status, UnitView.StatusName(e.status), $"{UnitView.StatusEffect(e.status)}{(e.status == StatusId.Poison && e.stacks > 1 ? $" · x{e.stacks}" : "")} · {e.turns} {(e.turns == 1 ? "turn" : "turns")}");
                    // One rising or falling tone for each kind an action adds, however many it hits.
                    bool good = UnitView.IsBuff(e.status);
                    if (good ? !_goodHeard : !_badHeard) Sfx.Play(good ? Sfx.Good : Sfx.Bad, 0.7f);
                    if (good) _goodHeard = true; else _badHeard = true;
                    if (e.status == StatusId.Stun) Fx.Flash(Art.RingTex, v.Top, Palette.Hex("#93C5FD"), 0.6f, 1.6f, 0.5f, 0, 2.5f);
                    if (e.status == StatusId.Charm) Fx.Burst(Fx.Kind.Ember, v.Top, Palette.Hex("#F472B6"), 14, 2.5f, 0.2f, 0.9f, 90, 60, 0.8f);
                    if (e.status == StatusId.Poison) Fx.Burst(Fx.Kind.Ember, v.Center, Palette.Hex("#84CC16"), 16, 2.5f, 0.2f, 0.9f, 90, 40, 0.8f);
                    if (e.status == StatusId.AtkUp) Fx.Burst(Fx.Kind.Ember, v.Feet, Palette.Hex("#FCD34D"), 16, 3f, 0.22f, 0.9f, 90, 40, 0.8f);
                    if (e.status == StatusId.DefDown) Fx.Flash(Art.HexTex, v.Center, Palette.Hex("#C4B5FD"), 2.6f, 1.2f, 0.4f, 0, 2f);
                    if (e.status == StatusId.Blind) Fx.Flash(Art.RingTex, v.Top, Palette.Hex(UnitView.StatusHex(StatusId.Blind)), 0.8f, 1.8f, 0.4f, 0, 2.5f);
                    if (e.status == StatusId.Mark) Fx.Flash(Art.HexTex, v.Center, Palette.Hex(UnitView.StatusHex(StatusId.Mark)), 2.4f, 1.2f, 0.4f, 0, 2f);
                    RefreshStatuses(v);
                    break;
                case EventType.StatusExpired:
                    if (!_views.TryGetValue(e.unitId, out v)) return;
                    StatusPopup(v, e.status, UnitView.StatusName(e.status), "wore off", true);
                    RefreshStatuses(v);
                    break;
            }
        }

        void SyncHp(UnitView v, double? hp, double? shield)
        {
            var u = _battle.GetUnit(v.Id);
            v.SetHp(hp ?? u.hp, shield ?? u.shield, u.maxHp);
            if (v.Id == _bossId) RefreshBossBar(false, hp, shield);
        }

        void RefreshStatuses(UnitView v) => v.SetStatuses(_battle.GetUnit(v.Id).statuses);

        void RefreshUnits()
        {
            foreach (var u in _battle.Units)
            {
                if (!_views.TryGetValue(u.id, out var v) || v.Dead) continue;
                v.SetHp(u.hp, u.shield, u.maxHp);
                v.SetUlt(u.ultCharge);
                if (u.ultCharge < 1) _ultReady.Remove(u.id);
                else if (u.side == Side.Ally && _ultReady.Add(u.id)) Sfx.Play(Sfx.Ready, 0.6f);
                v.SetTurnMeter(u.turnMeter);
                v.SetStatuses(u.statuses);
            }
            RefreshFocus();
            RefreshBossBar();
        }

        // ---------- player input ----------

        void ShowSkills(UnitState u, bool interactive)
        {
            _skillPanel.gameObject.SetActive(true);
            var v = _views[u.id];
            _activePortrait.sprite = Art.UnitRound(new UnitDefView { isHunter = v.IsHunter, defId = v.DefId, boss = v.Boss, look = v.IsEnemy ? "" : null });
            Icons.SetTypeBadge(_activeTypeBadge, v.Type);
            _activeName.text = u.name;
            _activeName.color = v.Glow;
            for (int i = 0; i < _skillButtons.Length; i++)
            {
                var info = u.skills.FirstOrDefault(s => (int)s.id == i);
                bool has = u.skills.Any(s => (int)s.id == i);
                _skillButtons[i].Show(has ? info : (SkillInfo?)null, u.ultCharge, v.Glow, interactive);
            }
            _selected = SkillSlot.Basic;
            if (interactive && _required.HasValue)
            {
                // A guided cast: only that skill can be pressed, and it starts selected.
                for (int i = 0; i < _skillButtons.Length; i++) _skillButtons[i].SetInteractable(i == (int)_required.Value);
                _selected = _required.Value;
            }
            else if (interactive)
            {
                // Pre-select the strongest ready skill, like a seasoned player would.
                foreach (var s in Battle.AutoOrder)
                {
                    var info = u.skills.FirstOrDefault(x => x.id == s);
                    if (u.skills.Any(x => x.id == s) && info.blockedBy == BlockedBy.None) { _selected = s; break; }
                }
            }
            UpdateSelection(u);
        }

        void HideSkills() { _skillPanel.gameObject.SetActive(false); }

        void UpdateSelection(UnitState u)
        {
            var info = u.skills.FirstOrDefault(s => s.id == _selected);
            for (int i = 0; i < _skillButtons.Length; i++) _skillButtons[i].SetSelected(i == (int)_selected);
            _skillDesc.text = $"<b>{info.name}</b>\n{info.description}";
            _hint.text = !_awaiting ? AutoHint()
                : info.picksEnemy ? (_battle.Focus != null ? "Tap an enemy, or the skill again for your focus" : "Tap an enemy")
                : "Tap the skill again or any enemy";
        }

        void OnSkillTapped(SkillSlot slot)
        {
            if (!_awaiting || _active == null) return;
            var u = _battle.GetUnit(_active);
            var info = u.skills.FirstOrDefault(s => s.id == slot);
            if (!u.skills.Any(s => s.id == slot)) return;
            if (_required.HasValue && slot != _required.Value) { Chrome.Toast("Use the glowing skill"); return; }
            if (info.blockedBy != BlockedBy.None)
            {
                string why = info.blockedBy == BlockedBy.Cooldown ? $"Ready in {info.cooldownLeft} turns" : info.blockedBy == BlockedBy.Charge ? "Ultimate still charging" : info.blockedBy == BlockedBy.Oath ? "Your oath forbids it" : "Stunned";
                Chrome.Toast(why);
                return;
            }
            if (_selected == slot && !info.picksEnemy) { _chosen = new BattleAction(_active, slot); return; }
            if (_selected == slot && _battle.Focus != null) { _chosen = new BattleAction(_active, slot, _battle.Focus); return; }
            _selected = slot;
            UpdateSelection(u);
        }

        void OnUnitTapped(string id)
        {
            var target = _battle.GetUnit(id);
            if (target == null || !target.alive) return;
            if (!_awaiting || _active == null)
            {
                // Between the player's own picks (Auto, or an enemy's turn), tapping an enemy marks or clears the focus.
                if (target.side == Side.Enemy) ToggleFocus(id);
                return;
            }
            var u = _battle.GetUnit(_active);
            var info = u.skills.FirstOrDefault(s => s.id == _selected);
            if (info.picksEnemy)
            {
                if (target.side != Side.Enemy) { Chrome.Toast("Pick an enemy"); return; }
                _chosen = new BattleAction(_active, _selected, id);
            }
            else _chosen = new BattleAction(_active, _selected);
        }

        /// <summary>Marks an enemy for the team to focus, or clears the mark when it is tapped again.</summary>
        void ToggleFocus(string id)
        {
            bool clear = _battle.Focus == id;
            _battle.Focus = clear ? null : id;
            Sfx.Play(Sfx.Click);
            Chrome.Toast(clear ? "Focus cleared" : $"Hunters will focus {_battle.GetUnit(id).name}");
            RefreshFocus();
        }

        /// <summary>Shows the FOCUS tag on the marked enemy, and keeps the Auto hint in step.</summary>
        void RefreshFocus()
        {
            string f = _battle.Focus;
            foreach (var v in _views.Values) v.SetFocused(v.Id == f);
            if (!_awaiting && _hint) _hint.text = AutoHint();
        }

        string AutoHint()
        {
            if (!_auto) return "";
            string f = _battle.Focus;
            return f != null ? $"Auto · focus {_battle.GetUnit(f).name}" : "Auto · tap an enemy to focus";
        }

        void HideTargeting()
        {
            _hint.text = "";
            for (int i = 0; i < _skillButtons.Length; i++) _skillButtons[i].SetSelected(false);
        }

        public override void Tick(float dt)
        {
            bool targeting = _awaiting && _active != null;
            SkillKind kind = SkillKind.Single;
            bool picks = true;
            if (targeting)
            {
                var u = _battle.GetUnit(_active);
                foreach (var s in u.skills)
                {
                    if (s.id != _selected) continue;
                    kind = s.kind;
                    picks = s.picksEnemy;
                    break;
                }
            }
            var cam = App.Cam;
            if (_fitAgain > 0) _fitAgain -= dt;
            if (cam != null && (Mathf.Abs(cam.aspect - _fitAspect) > 0.001f || Mathf.Abs(cam.fieldOfView - _fitFov) > 0.01f || _fitAgain < 0))
            {
                _fitAgain = 0;
                FitField();
            }
            UpdateCamera(dt);
            foreach (var v in _views.Values)
                v.Tick(dt, v.Id == _active, targeting && v.IsEnemy && (picks || kind == SkillKind.All));
            SeparatePlates();
            _arena?.Tick(dt, _views.Values);

            _emberTimer -= dt;
            if (_emberTimer <= 0)
            {
                _emberTimer = 0.12f;
                var p = new Vector3(UnityEngine.Random.Range(-8f, 8f), 0.2f, UnityEngine.Random.Range(-2f, 16f));
                Fx.Burst(Fx.Kind.Ember, p, Color.Lerp(Palette.Amber, _arena != null ? _arena.FogColor * 3f : Palette.Amber, 0.3f).WithA(0.8f), 1, 0.9f, 0.12f, 4f, 90, 30, 0.2f);
            }
        }

        readonly List<UnitView> _plateViews = new List<UnitView>();
        ScreenLayout.Box[] _placed;
        readonly List<ScreenLayout.Box> _plateBoxes = new List<ScreenLayout.Box>();

        /// <summary>How far down from the top of the screen the header reaches: the turn bar and buttons,
        /// and the boss card while it shows. Plates and combat text stay below it.</summary>
        float HeaderReserve => _bossBar != null && _bossBar.gameObject.activeSelf ? 410f : 270f;

        /// <summary>
        /// Keeps the overhead plates apart (ScreenLayout.SeparateVertical): plates that would stack are
        /// pushed up and down, and every plate stays between the header (and the boss card) and the
        /// skill tray. Runs every frame after the units have placed their plates.
        /// </summary>
        void SeparatePlates()
        {
            if (_hudLayer == null) return;
            _plateViews.Clear();
            foreach (var v in _views.Values) if (v.PlateCollides) _plateViews.Add(v);
            var shown = _plateViews;
            if (shown.Count == 0) return;
            var rect = _hudLayer.rect;
            float topReserve = HeaderReserve, bottomReserve = 380f;
            float top = rect.height * 0.5f - topReserve, bottom = -rect.height * 0.5f + bottomReserve;
            var bounds = new ScreenLayout.Box(0, (top + bottom) * 0.5f, rect.width, Mathf.Max(100f, top - bottom));
            _plateBoxes.Clear();
            foreach (var v in shown)
            {
                var e = v.PlateExtent;
                _plateBoxes.Add(new ScreenLayout.Box(v.PlateTarget.x, v.PlateTarget.y - e.drop, v.PlateSize.x, e.height));
            }
            var o = _placed = ScreenLayout.SeparateVertical(_plateBoxes, bounds, into: _placed);
            for (int i = 0; i < shown.Count; i++)
            {
                var at = new Vector2(o[i].x, o[i].y + shown[i].PlateExtent.drop);
                shown[i].PlateNudge = at - shown[i].PlateTarget;
                UnitView.Move(shown[i].Hud, at);
            }
        }

        // ---------- camera ----------

        /// <summary>
        /// The battle camera: sweeps in at the start, drifts slowly while idle, and leans toward
        /// the fight whenever someone acts. Shake from Fx is added on top by App.
        /// </summary>
        void UpdateCamera(float dt)
        {
            _camTime += dt;
            _intro = Mathf.MoveTowards(_intro, 1f, dt / 1.6f);
            float k = 1 - Mathf.Exp(-dt * 3.2f);
            _focus = Vector3.Lerp(_focus, _focusTarget, k);
            _push = Mathf.Lerp(_push, _pushTarget, k);

            // A painted stage keeps the camera still (shake aside): any drift, lean or sweep would slide
            // the fighters across the painted floor.
            if (PaintedStage)
            {
                App.SetCameraPose(_camPos, Quaternion.LookRotation(_camLook - _camPos, Vector3.up));
                return;
            }

            var look = Vector3.Lerp(_camLook, _focus, 0.45f);
            var lean = _focus - _camLook; lean.y = 0;
            var pos = _camPos
                + new Vector3(Mathf.Sin(_camTime * 0.23f) * 0.55f, Mathf.Sin(_camTime * 0.17f) * 0.25f, 0)
                + lean * 0.3f;
            pos += (look - pos).normalized * (_push * 1.8f);

            // Opening sweep: from high above the arena down to the battle view.
            float e = Ease.OutCubic(_intro);
            var introPos = new Vector3(-6f, 17f, -18f);
            var introLook = new Vector3(0, 0, Arena.EnemyZ + 4);
            pos = Vector3.Lerp(introPos, pos, e);
            look = Vector3.Lerp(introLook, look, e);
            App.SetCameraPose(pos, Quaternion.LookRotation(look - pos, Vector3.up));
        }

        /// <summary>Leans the camera toward an exchange between an attacker and its targets.</summary>
        void FocusOn(UnitView actor, List<IFxUnit> targets, bool big)
        {
            var p = actor.Center;
            if (targets.Count > 0)
            {
                var c = Vector3.zero;
                foreach (var t in targets) c += t.Center;
                c /= targets.Count;
                p = Vector3.Lerp(p, c, 0.6f);
            }
            _focusTarget = p;
            _pushTarget = big ? 1.4f : 0.8f;
        }

        void ResetFocus()
        {
            _focusTarget = _camLook;
            _pushTarget = 0;
        }

        // ---------- turn order ----------

        /// <summary>The portraits on the turn bar, by unit, so a knock-out can dim its own at once.</summary>
        readonly List<TurnSlot> _strip = new List<TurnSlot>();
        sealed class TurnSlot { public string id; public Image frame, pic, badge, glow; public CanvasGroup badgeFade; }

        /// <summary>
        /// Dims and greys a knocked-out unit's portraits on the turn bar the moment it falls; the next
        /// refresh drops it from the order (the rules only predict living units).
        /// </summary>
        void MarkKnockedOut(string id)
        {
            foreach (var s in _strip)
            {
                if (s.id != id) continue;
                s.frame.color = new Color(0.35f, 0.35f, 0.38f, 0.6f);
                s.pic.color = new Color(0.32f, 0.32f, 0.35f, 0.55f);
                s.badgeFade.alpha = 0.35f;
                if (s.glow) s.glow.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Fills the turn bar. The portraits are made once and then change what they show; making eight anew each turn cost
        /// a small stop.
        /// </summary>
        void RefreshTurnStrip()
        {
            var order = _battle.TurnOrder(8);
            float x = 0;
            int used = 0;
            foreach (var id in order)
            {
                if (!_views.TryGetValue(id, out var v)) continue;
                if (used == _strip.Count) _strip.Add(NewTurnSlot(used));
                var slot = _strip[used];
                bool first = used == 0;
                float size = first ? 120 : 88;
                slot.id = v.Id;
                slot.frame.gameObject.SetActive(true);
                slot.frame.rectTransform.At(0, 0.5f, x, first ? 0 : 10, size, size);
                slot.frame.color = v.IsEnemy ? Palette.HpEnemy : first ? Palette.Gold : Palette.Info;
                slot.pic.sprite = Art.UnitRound(new UnitDefView { isHunter = v.IsHunter, defId = v.DefId, boss = v.Boss, look = v.IsEnemy ? "" : null });
                slot.pic.color = Color.white;
                Icons.SetTypeBadge(slot.badge, v.Type);
                slot.badgeFade.alpha = 1;
                if (slot.glow)
                {
                    slot.glow.gameObject.SetActive(true);
                    slot.glow.color = (v.IsEnemy ? Palette.HpEnemy : Palette.Gold).WithA(0.5f);
                }
                used++;
                x += size + 14;
            }
            for (int i = used; i < _strip.Count; i++) { _strip[i].id = null; _strip[i].frame.gameObject.SetActive(false); }
            foreach (var v in _views.Values) if (v.Dead) MarkKnockedOut(v.Id);
        }

        /// <summary>One portrait on the turn bar. The first is larger and glows: that unit acts now.</summary>
        TurnSlot NewTurnSlot(int i)
        {
            float size = i == 0 ? 120 : 88;
            var s = new TurnSlot { frame = Ui.Image(_turnStrip, Art.Circle, Palette.Info, "t" + i) };
            if (i == 0)
            {
                s.glow = Ui.Image(s.frame.transform, Art.Glow, Palette.Gold.WithA(0.5f), "glow");
                s.glow.rectTransform.Fill(-40, -40, -40, -40);
            }
            s.pic = Ui.Image(s.frame.transform, Art.Circle, Color.white, "pic");
            s.pic.rectTransform.Fill(5, 5, 5, 5);
            s.pic.preserveAspect = true;
            float bs = size * 0.42f;
            s.badge = Icons.TypeBadge(s.frame.transform, default, "type");
            s.badge.rectTransform.AtC(0.5f, 0.5f, size * 0.354f, -size * 0.354f, bs, bs);
            s.badgeFade = s.badge.gameObject.AddComponent<CanvasGroup>();
            return s;
        }

        // ---------- presentation helpers ----------

        /// <summary>Where combat text starts: above the unit's head (it used to pop at chest height, over
        /// faces), kept below the header.</summary>
        Vector2 PopAt(UnitView v, float dy)
        {
            App.WorldToRect(v.Top + Vector3.up * 0.2f, _popLayer, out var pos);
            pos.y += dy + 20f;
            pos.y = Mathf.Min(pos.y, PopCeiling);
            return pos;
        }

        /// <summary>The highest combat text may start, just under the header.</summary>
        float PopCeiling => _popLayer.rect.height * 0.5f - HeaderReserve - 60f;

        /// <summary>When each unit's last number popped, and the pills still up over it.</summary>
        readonly Dictionary<string, float> _numberAt = new Dictionary<string, float>();
        readonly Dictionary<string, RectTransform[]> _pills = new Dictionary<string, RectTransform[]>();

        /// <summary>
        /// Combat text runs on real time, so a hit-stop does not freeze it and 3x does not cut it to a blink
        /// (BattleFeel.TextSeconds). A capture that steps the game's clock steps the text with it.
        /// </summary>
        static IEnumerator TextTween(float seconds, Action<float> step)
        {
            for (float t = 0; ; t += Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.1f))
            {
                step(Mathf.Clamp01(t / seconds));
                if (t >= seconds) yield break;
                yield return null;
            }
        }

        void Popup(UnitView v, string text, Color color, int size, string label = null, float dy = 0)
        {
            var pos = PopAt(v, dy);
            _numberAt[v.Id] = Time.unscaledTime;
            var pop = _popPool.Count > 0 ? _popPool.Pop() : NewPop();
            pop.rt.gameObject.SetActive(true);
            pop.rt.SetAsLastSibling();
            pop.rt.AtC(0.5f, 0.5f, pos.x + UnityEngine.Random.Range(-30f, 30f), pos.y, 600, 200);
            pop.number.text = text; pop.number.fontSize = size; pop.number.color = color;
            pop.label.gameObject.SetActive(label != null);
            if (label != null) { pop.label.text = label; pop.label.color = color; }
            pop.group.alpha = 1;
            App.StartCoroutine(PopupRoutine(pop));
        }

        /// <summary>A damage number that is used again when it has faded. Every field is set each time one is shown.</summary>
        sealed class Pop { public RectTransform rt; public Text number, label; public CanvasGroup group; }
        readonly Stack<Pop> _popPool = new Stack<Pop>();

        Pop NewPop()
        {
            var p = new Pop { rt = Ui.Rect(_popLayer, "pop") };
            p.number = Ui.Text(p.rt, "", 60, Color.white, TextAnchor.MiddleCenter, true).Outlined(new Color(0, 0, 0, 0.9f), 3);
            p.number.rectTransform.Fill();
            p.label = Ui.Text(p.rt, "", 26, Color.white, TextAnchor.MiddleCenter, true).Outlined(new Color(0, 0, 0, 0.9f), 2);
            p.label.rectTransform.Strip(true, 10, 40);
            p.group = p.rt.gameObject.AddComponent<CanvasGroup>();
            p.group.blocksRaycasts = false;
            return p;
        }

        /// <summary>
        /// A pill with the status icon, its name and what it does, so the player sees which effect landed, ticked
        /// or ended. Buffs get a green edge, debuffs red; an ending effect is dimmed.
        /// </summary>
        void StatusPopup(UnitView v, StatusId id, string title, string detail, bool ended = false)
        {
            // Each pill takes the first free place over its unit, 104 px apart. Where the header leaves no room
            // above, they go under the number instead.
            if (!_pills.TryGetValue(v.Id, out var up)) _pills[v.Id] = up = new RectTransform[4];
            int place = Mathf.Max(0, Array.FindIndex(up, x => !x));
            var pos = PopAt(v, 0);
            pos.y += pos.y + 45f + place * 104f <= PopCeiling ? 45f + place * 104f : -150f - place * 104f;
            var color = Palette.Hex(UnitView.StatusHex(id));
            var rt = up[place] = Ui.Rect(_pillLayer, "status-pop");
            rt.AtC(0.5f, 0.5f, pos.x, pos.y, 470, 96);
            var bg = Ui.Panel(rt, new Color(0.05f, 0.045f, 0.07f, ended ? 0.7f : 0.88f), "bg");
            bg.rectTransform.Fill();
            var edge = Ui.Image(rt, Art.GlassEdge, (UnitView.IsBuff(id) ? Palette.Hex("#4ADE80") : Palette.Hex("#F87171")).WithA(ended ? 0.35f : 0.9f), "edge");
            edge.rectTransform.Fill(-2, -2, -2, -2);
            var icon = Ui.Image(rt, Art.StatusIcon(id), Color.white.WithA(ended ? 0.55f : 1f), "icon");
            icon.rectTransform.At(0, 0.5f, 8, 0, 84, 84);
            icon.preserveAspect = true;
            var t = Ui.Text(rt, ended ? $"<color=#A7ADC4>{title}</color>" : title, 34, color, TextAnchor.UpperLeft, true).Outlined(new Color(0, 0, 0, 0.9f), 2);
            t.rectTransform.Fill(104, 40, 12, 6);
            var d = Ui.Text(rt, detail, 25, ended ? Palette.TextDim : Palette.TextMain, TextAnchor.LowerLeft, true);
            d.rectTransform.Fill(104, 8, 12, 50);
            d.resizeTextForBestFit = true; d.resizeTextMinSize = 16; d.resizeTextMaxSize = 25;
            foreach (var gfx in rt.GetComponentsInChildren<Graphic>()) gfx.raycastTarget = false;
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            // The number reads first.
            float wait = _numberAt.TryGetValue(v.Id, out var at) ? Mathf.Clamp(at + BattleFeel.PillDelay - Time.unscaledTime, 0, BattleFeel.PillDelay) : 0;
            App.StartCoroutine(StatusPopupRoutine(rt, g, ended, wait));
        }

        IEnumerator StatusPopupRoutine(RectTransform rt, CanvasGroup g, bool ended, float wait)
        {
            var start = rt.anchoredPosition;
            g.alpha = 0;
            if (wait > 0) yield return TextTween(wait, _ => { });
            yield return TextTween(BattleFeel.TextSeconds(ended ? BattleFeel.PillEndedSeconds : BattleFeel.PillSeconds, App.TimeScale), k =>
            {
                if (!rt) return;
                // pops in, holds long enough to read, then drifts up and fades
                rt.localScale = Vector3.one * (k < 0.12f ? Mathf.Lerp(ended ? 0.8f : 1.5f, 1f, Ease.OutCubic(k / 0.12f)) : 1f);
                rt.anchoredPosition = start + Vector2.up * (k > 0.65f ? (k - 0.65f) / 0.35f * 60f : 0);
                g.alpha = k < 0.08f ? k / 0.08f : k < 0.7f ? 1 : 1 - (k - 0.7f) / 0.3f;
            });
            if (rt) UnityEngine.Object.Destroy(rt.gameObject);
        }

        IEnumerator PopupRoutine(Pop pop)
        {
            var rt = pop.rt; var g = pop.group;
            var start = rt.anchoredPosition;
            rt.localScale = Vector3.one * 1.6f;
            yield return TextTween(BattleFeel.TextSeconds(BattleFeel.NumberSeconds, App.TimeScale), k =>
            {
                if (!rt) return;
                rt.anchoredPosition = start + Vector2.up * (Ease.OutCubic(k) * 150f);
                float s = k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f;
                rt.localScale = Vector3.one * s;
                g.alpha = k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f;
            });
            if (!rt) yield break;
            rt.gameObject.SetActive(false);
            _popPool.Push(pop);
        }

        void SkillName(UnitView v, string name)
        {
            var anchor = v.IsEnemy ? v.Top + Vector3.up * 0.9f : v.Top + Vector3.up * 0.35f;
            App.WorldToRect(anchor, _popLayer, out var ap);
            var rt = Ui.Rect(_popLayer, "skill-name");
            rt.AtC(0.5f, 0.5f, ap.x, ap.y, 520, 70);
            var bg = Ui.Image(rt, Art.Pill, Palette.NavyDeep.WithA(0.7f), "bg");
            bg.rectTransform.Fill();
            var t = Ui.Text(rt, name, 32, v.Glow, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.Fill();
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            App.StartCoroutine(Tween.Then(Tween.Delay(0.9f, () => { }), () => { if (rt) App.StartCoroutine(FadeOut(rt, g)); }));
        }

        static IEnumerator FadeOut(RectTransform rt, CanvasGroup g)
        {
            yield return Tween.Value(0.25f, k => { if (g) g.alpha = 1 - k; }, Ease.Linear);
            if (rt) UnityEngine.Object.Destroy(rt.gameObject);
        }

        /// <summary>Banner across the middle of the screen with a title and a subtitle.</summary>
        IEnumerator Banner(string title, string sub, Color color, float hold)
        {
            var rt = Ui.Rect(_cutinLayer, "banner");
            rt.AtC(0.5f, 0.5f, 0, 150, 1200, 260);
            var band = Ui.Image(rt, Art.Pixel, Palette.NavyDeep.WithA(0.75f), "band");
            band.rectTransform.Fill(0, 40, 0, 40);
            var line1 = Ui.Image(rt, Art.Pixel, color.WithA(0.9f), "l1"); line1.rectTransform.Strip(true, -36, 4);
            var line2 = Ui.Image(rt, Art.Pixel, color.WithA(0.9f), "l2"); line2.rectTransform.Strip(false, 36, 4);
            var t = Ui.Text(rt, title, 84, color, TextAnchor.MiddleCenter, true).Outlined(new Color(0, 0, 0, 0.8f), 3);
            t.rectTransform.Fill(0, 90, 0, 40);
            var s = Ui.Text(rt, sub, 36, Palette.TextMain, TextAnchor.MiddleCenter, true);
            s.rectTransform.Fill(0, 40, 0, 150);
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0;
            rt.localScale = new Vector3(1, 0.2f, 1);
            Sfx.Play(Sfx.Reveal, 0.5f);
            yield return Tween.Value(0.22f, k => { if (!rt) return; g.alpha = k; rt.localScale = new Vector3(1, Mathf.Lerp(0.2f, 1f, k), 1); }, Ease.OutBack);
            yield return new WaitForSeconds(hold);
            yield return Tween.Value(0.2f, k => { if (!rt) return; g.alpha = 1 - k; rt.localScale = new Vector3(1 + k * 0.1f, 1 - k * 0.8f, 1); }, Ease.InQuad);
            if (rt) UnityEngine.Object.Destroy(rt.gameObject);
        }

        /// <summary>Full-width cut-in for ultimates and boss moves: speed lines, the character sliding in, the move's name.</summary>
        /// <summary>Moves whose cut-in has been shown in full in this battle.</summary>
        readonly HashSet<(string move, bool enemy)> _cutinsSeen = new HashSet<(string, bool)>();

        IEnumerator Cutin(Sprite art, string name, string tag, Color color, bool enemy, bool awakened = false)
        {
            var time = BattleFeel.Cutin(_cutinsSeen.Add((name, enemy)));
            float total = time.open + time.hold + time.close;
            var rt = Ui.Rect(_cutinLayer, "cutin");
            rt.AtC(0.5f, 0.5f, 0, enemy ? 380 : -60, 1400, 640);
            rt.localRotation = Quaternion.Euler(0, 0, enemy ? 4 : -4);
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            var band = Ui.Image(rt, Art.Pixel, new Color(0.03f, 0.02f, 0.03f, 0.88f), "band");
            band.rectTransform.Fill(0, 60, 0, 60);
            var lines = Ui.Image(rt, Art.SpeedLines, color.WithA(0.55f), "lines");
            lines.rectTransform.Fill(0, 60, 0, 60);
            var edge1 = Ui.Image(rt, Art.Pixel, color, "e1"); edge1.rectTransform.Strip(true, -56, 8);
            var edge2 = Ui.Image(rt, Art.Pixel, color, "e2"); edge2.rectTransform.Strip(false, 56, 8);
            var glow = Ui.Image(rt, Art.Glow, color.WithA(0.6f), "glow");
            glow.rectTransform.AtC(enemy ? 1 : 0, 0.5f, enemy ? -330 : 330, 0, 900, 900);
            if (awakened)
            {
                // An awakened hunter's ultimate: a turning sunburst behind the art and a gold flare on the field.
                var rays = Ui.Image(rt, Art.S(Art.SlashTex), Palette.Gold.WithA(0.5f), "rays");
                rays.material = Art.Additive;
                rays.rectTransform.AtC(0, 0.5f, 330, 0, 1100, 1100);
                rays.gameObject.AddComponent<Pulse>();
                App.StartCoroutine(Tween.Value(1.2f, k => { if (rays) rays.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 * k); }));
                Fx.Flash(Art.RingTex, Vector3.zero, Palette.SurgeGold, 2f, 22f, 0.8f, 0, 3f);
                Fx.Burst(Fx.Kind.Spark, Vector3.zero, Palette.SurgeGold, 40, 9f, 0.25f, 0.8f);
            }
            var pic = Ui.Image(rt, art, Color.white, "art");
            pic.preserveAspect = true;
            float ax = enemy ? 1 : 0;
            pic.rectTransform.At(ax, 0, enemy ? 40 : -40, 60, 720, 720);
            var tagT = Ui.Text(rt, tag, 40, color, TextAnchor.MiddleCenter, true).Outlined(new Color(0, 0, 0, 0.9f), 2);
            tagT.rectTransform.AtC(enemy ? 0 : 1, 0.5f, enemy ? 330 : -330, 80, 600, 60);
            var nameT = Ui.Text(rt, name, 74, Color.white, TextAnchor.MiddleCenter, true).Outlined(color, 3).Shadowed(5, 0.8f);
            nameT.rectTransform.AtC(enemy ? 0 : 1, 0.5f, enemy ? 330 : -330, 0, 640, 110);

            var picStart = pic.rectTransform.anchoredPosition + new Vector2(enemy ? 600 : -600, 0);
            var picEnd = pic.rectTransform.anchoredPosition;
            pic.rectTransform.anchoredPosition = picStart;
            g.alpha = 0;
            Sfx.Play(Sfx.Ult, 0.8f, enemy ? 0.7f : 1f);
            Music.Dip(this, 0.5f);
            App.StartCoroutine(PostFx.Pulse(2.5f, total * 0.7f));
            float t = 0;
            yield return Tween.Value(time.open, k => { if (!rt) return; g.alpha = k; rt.localScale = new Vector3(1, k, 1); }, Ease.OutCubic);
            App.StartCoroutine(Tween.Value(Mathf.Min(0.28f, time.hold * 0.6f), k => { if (pic) pic.rectTransform.anchoredPosition = Vector2.LerpUnclamped(picStart, picEnd, k); }, Ease.OutBack));
            while (t < time.hold)
            {
                t += Time.deltaTime;
                if (lines && !FeelSettings.ReduceFlashing) lines.rectTransform.anchoredPosition = new Vector2((enemy ? 1 : -1) * ((t * 2400f) % 300f), 0);
                if (pic) pic.rectTransform.anchoredPosition += new Vector2(enemy ? -18 : 18, 0) * Time.deltaTime;
                yield return null;
            }
            Fx.Shake(0.2f);
            Music.Release(this);
            yield return Tween.Value(time.close, k => { if (!rt) return; g.alpha = 1 - k; rt.localScale = new Vector3(1 + k * 0.2f, 1 - k, 1); }, Ease.InQuad);
            if (rt) UnityEngine.Object.Destroy(rt.gameObject);
        }

        // ---------- the end ----------

        IEnumerator Finish()
        {
            _over = true;
            Music.Release(this);
            Music.Hush();
            HideSkills();
            var winner = _battle.Outcome ?? Side.Enemy;
            var rng = new Rng(DateTime.Now.Ticks & 0x7fffffff);
            var arena = _rival != null ? Ladder.Finish(Save, _rival, winner, LoginCalendar.Today) : null;
            var outcome = _rival != null || _prologue != null ? null : Progression.FinishBreach(Save, _district, _breach, winner, rng, DateTime.Now.ToString("yyyy-MM-dd"), 0, _tier);
            if (outcome != null && outcome.won && outcome.firstClear && _breach == GameData.BreachesPerDistrict - 1)
                NightPostPage.Note(_district, _tier, _review.LastBlow, _review.Turns);
            // The guide's steps move on in the same save as the fight's rewards, so a kill now can't split them.
            if (_prologue != null && winner == Side.Ally) Tutorial.WinPrologue(Save, TutorialFlow.Now);
            if (_tutorialStage) Tutorial.FinishStage1(Save, TutorialFlow.Pacing, winner, TutorialFlow.Now);
            App.Persist();
            App.TimeScale = 1f;
            Time.timeScale = 1f;
            // Anyone the battle has down but the field still shows standing (a skipped battle, or a
            // last tick) falls now, so every battle ends with the losers' Death clips.
            var falling = _views.Where(kv => !kv.Value.Dead && _battle.GetUnit(kv.Key) is UnitState u && !u.alive)
                .Select(kv => kv.Value.Die()).ToArray();
            if (falling.Length > 0) yield return Tween.All(falling);
            // Falls a skip already started are still going: let them land before the results.
            while (_views.Values.Any(v => v.Falling)) yield return null;
            yield return new WaitForSeconds(0.4f);

            // The winning side's 3D hunters play Victory, and the results wait a moment so it shows.
            bool cheer = false;
            foreach (var v in _views.Values.Where(x => !x.Dead && x.CanCheer && x.IsEnemy == (winner == Side.Enemy)))
            {
                v.PlayVictory();
                cheer = true;
            }
            if (winner == Side.Ally)
            {
                Sfx.Play(Sfx.Victory, 0.9f);
                _focusTarget = Arena.AllyAnchor + Vector3.up * 2.2f;
                _pushTarget = 1.2f;
                foreach (var v in _views.Values.Where(x => !x.IsEnemy && !x.Dead))
                {
                    Fx.Burst(Fx.Kind.Ember, v.Center, v.Glow, 30, 4f, 0.22f, 1.4f, 90, 120, 0.8f);
                    if (!v.CanCheer) App.StartCoroutine(Tween.Punch(v.Root, 0.12f, 0.4f));
                }
            }
            else Sfx.Play(Sfx.Defeat, 0.9f);
            // The tune plays alone, then the calm loop comes in under the results.
            Music.AfterBattle(App, winner == Side.Ally ? 1.6f : 1.4f);
            if (cheer) yield return new WaitForSeconds(VictoryHold);
            if (_prologue != null)
                TutorialPrompt.Show("sera", winner == Side.Ally ? "Not bad for an E rank. The rift left a free summon behind. Let's see who answers."
                    : "Again. Stay on your feet this time.", null, TutorialFlow.Go);
            else if (_rival != null) ArenaResult.Open(Root, _rival, arena);
            else new ResultPanel(Root, Save, _district, _breach, outcome, _oaths, _review).Open();
        }
    }

    /// <summary>One round skill button: icon, cooldown sweep, ultimate charge ring and name.</summary>
    sealed class SkillButton
    {
        readonly Image _bg, _icon, _sweep, _charge, _select;
        readonly Text _name, _cd;
        readonly RectTransform _rt;
        readonly Button _button;
        /// <summary>The button's rect, for the tutorial's ring.</summary>
        public RectTransform Rt => _rt;

        public SkillButton(RectTransform parent, Vector2 pos, float size, Action onTap)
        {
            _rt = Ui.Rect(parent, "skill");
            _rt.At(1, 0, pos.x, pos.y, size, size);
            _select = Ui.Image(_rt, Art.Glow, Palette.Gold.WithA(0), "select");
            _select.rectTransform.Fill(-50, -50, -50, -50);
            _charge = Ui.Image(_rt, Art.CircleRing, Palette.Ult, "charge");
            _charge.rectTransform.Fill(-10, -10, -10, -10);
            _charge.type = Image.Type.Filled; _charge.fillMethod = Image.FillMethod.Radial360; _charge.fillOrigin = 2;
            _bg = Ui.Image(_rt, Art.Circle, Palette.Glass, "bg");
            _bg.rectTransform.Fill();
            var inner = Ui.Image(_rt, Art.Circle, Palette.Navy.WithA(0.7f), "inner");
            inner.rectTransform.Fill(8, 8, 8, 8);
            // Moonlit medallion: a thin gold ring around every skill.
            var rim = Ui.Image(_rt, Art.CircleRing, Palette.Gold.WithA(0.85f), "rim");
            rim.rectTransform.Fill();
            _icon = Ui.Image(_rt, null, Color.white, "icon");
            _icon.rectTransform.Fill(size * 0.18f, size * 0.18f, size * 0.18f, size * 0.18f);
            _icon.preserveAspect = true;
            _sweep = Ui.Image(_rt, Art.Circle, Palette.NavyDeep.WithA(0.75f), "cooldown");
            _sweep.rectTransform.Fill();
            _sweep.type = Image.Type.Filled; _sweep.fillMethod = Image.FillMethod.Radial360; _sweep.fillOrigin = 2; _sweep.fillClockwise = false;
            _cd = Ui.Text(_rt, "", 64, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            _cd.rectTransform.Fill();
            _name = Ui.Text(_rt, "", 24, Palette.TextMain, TextAnchor.UpperCenter, true).Shadowed(2, 0.9f);
            _name.rectTransform.AtC(0.5f, 0, 0, -26, size + 40, 40);
            _button = _bg.Tappable(onTap);
            _bg.raycastTarget = true;
        }

        public void Show(SkillInfo? s, double ultCharge, Color glow, bool interactive)
        {
            _rt.gameObject.SetActive(s.HasValue);
            if (!s.HasValue) return;
            var info = s.Value;
            _icon.sprite = Icons.Skill(info.name) ?? Art.S(Chrome.SkillIcon(info.fx, info.kind));
            _icon.color = Color.white;
            _name.text = info.name;
            _bg.color = Color.Lerp(Palette.Glass, glow, 0.35f);
            bool isUlt = info.id == SkillSlot.Ultimate;
            _charge.gameObject.SetActive(isUlt);
            if (isUlt) _charge.fillAmount = (float)(ultCharge / 100.0);
            float sweep = info.blockedBy == BlockedBy.Cooldown && info.cooldown > 0 ? info.cooldownLeft / (float)info.cooldown
                : info.blockedBy == BlockedBy.Charge ? 1 - (float)(ultCharge / 100.0)
                : info.blockedBy != BlockedBy.None ? 1 : 0;
            _sweep.fillAmount = sweep;
            _cd.text = info.blockedBy == BlockedBy.Cooldown ? info.cooldownLeft.ToString() : info.blockedBy == BlockedBy.Oath ? "✕" : "";
            _button.interactable = interactive;
            if (isUlt && info.blockedBy == BlockedBy.None) App.I.StartCoroutine(Tween.Punch(_rt, 0.12f, 0.35f));
        }

        public void SetInteractable(bool on) => _button.interactable = on;

        public void SetSelected(bool on)
        {
            _select.color = Palette.Gold.WithA(on ? 0.65f : 0);
            _rt.localScale = Vector3.one * (on ? 1.08f : 1f);
        }
    }
}
