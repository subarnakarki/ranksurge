using System.Collections;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// A unit on the battlefield: painted body with the SpriteFx material (hit flash, rim light, dissolve),
    /// a contact shadow, and a small HUD (name, health and shield, ultimate charge, statuses) in screen space.
    /// </summary>
    public sealed class UnitView : IFxUnit
    {
        public readonly string Id;
        public readonly Side Side;
        public readonly bool Boss;
        public readonly bool IsHunter;
        public readonly string DefId;
        public readonly Color Glow;
        public readonly Affinity Type;
        public string Name;
        public readonly Transform Root;
        readonly Transform _bodyTr;
        readonly SpriteRenderer _body, _shadow, _arc;
        readonly float _height;
        /// <summary>The back-row size (BattleLayout.BackRowScale) or 1; the whole unit is scaled by it.</summary>
        float _depthScale = 1f;
        readonly Vector3 _bodyScale;
        public Vector3 Home;
        public bool Dead;
        /// <summary>Extra world-space height for this unit's HUD anchor, set by the battle screen
        /// for back-row units so their nameplates clear the front row's (layout tuning,
        /// plans/2026-12-14-battle-layout-tuning.md).</summary>
        public float PlateLift;
        /// <summary>True from the start of Die until the unit has fallen and dissolved.</summary>
        public bool Falling { get; private set; }
        /// <summary>
        /// True while the battle screen moves this unit itself, in time with its 3D clip (lean,
        /// lunge, return). SkillFx then leaves the unit where it is and plays only its effects.
        /// </summary>
        public bool Staged;
        Quaternion _homeFacing = Quaternion.identity;
        readonly bool _3d;
        readonly float _shadowA;
        float _vis = 1f;
        RectTransform _layer;
        /// <summary>A real 3D creature in the arena, used in place of the painted body for some monsters.</summary>
        readonly Monster3D _model;
        readonly MonsterModel3D _rig;
        /// <summary>A real 3D hunter in the arena, used in place of the painted body for hunters with a model.</summary>
        readonly Hunter3D _hunter;
        bool HasModel => _model != null || _rig != null || _hunter != null;
        float _energy;
        /// <summary>The hunter's star layers (aura, rune, sparks, halo, wings); null below 2 stars.</summary>
        readonly RankLook _rank;
        readonly float _rimBoost = 1;
        /// <summary>How faded an Echo's boss gear is: 1 hidden (rank 1), 0.45 faded (rank 2), 0 solid.</summary>
        readonly float _gearFade;
        MaterialPropertyBlock _gearMpb;

        // HUD
        public RectTransform Hud;
        Bar _hp, _ult, _tm;
        Text _nameText, _hpText;
        /// <summary>The type badge before the name (owner's battle mock); null for a def with no defined type, which keeps the old coloured dot.</summary>
        Image _typeBadge;
        /// <summary>How far the nameplate badge sticks out past the plate's left edge; the on-screen clamp reserves this much extra room.</summary>
        float _badgeOverhang;
        /// <summary>An Echo (a bound boss on the player's side) keeps its gold ghost edge.</summary>
        readonly bool _echo;
        RectTransform _statusRow;
        readonly HashSet<StatusId> _shownStatuses = new HashSet<StatusId>();
        Image _hitArea;
        RectTransform _focusTag;
        public Button Tap;
        /// <summary>Press and hold on the unit (opens its stats sheet in battle).</summary>
        public LongPress Hold;

        static MaterialPropertyBlock _mpb;
        static readonly int FlashId = Shader.PropertyToID("_Flash"), RimId = Shader.PropertyToID("_Rim"),
            DissolveId = Shader.PropertyToID("_Dissolve"), EdgeId = Shader.PropertyToID("_EdgeColor");
        /// <summary>The look last handed to the renderers, so a unit standing still costs nothing.</summary>
        (Color flash, Color rim, float dissolve, float gear, int parts) _applied = (default, default, -1, -1, -1);
        Color _nameTint = Palette.TextMain;
        float _flash, _rim, _dissolve;
        Color _flashColor = Color.white, _rimColor;
        const float QuickFade = 6f, StruckFade = 2.6f;
        float _flashFade = QuickFade;
        float _phase;

        public Vector3 Center => Root.position + Vector3.up * Height * 0.48f;
        public Vector3 Top => Root.position + Vector3.up * Height;
        public Vector3 Feet => Root.position;
        public Transform Body => Root;
        public bool IsEnemy => Side == Side.Enemy;
        public float Height => _height * _depthScale;
        /// <summary>How dark this unit's shadow on the 3D ground is (fades in, and out on death).</summary>
        public float ShadowStrength => _vis;

        public UnitView(Transform parent, UnitState u, Vector3 feet, float height, int order)
        {
            Id = u.id; Side = u.side; Boss = u.boss; Name = u.name;
            IsHunter = u.kind == UnitKind.Hunter;
            DefId = u.defId;
            Type = u.affinity;
            Glow = Chrome.UnitColor(DefId, IsHunter);
            Home = feet;
            _phase = Random.value * 10f;
            _3d = App.I != null && App.I.Is3D;
            _shadowA = _3d ? 0.35f : 0.65f;

            Root = new GameObject("unit-" + u.id).transform;
            Root.SetParent(parent, false);
            Root.position = feet;

            var shadowGo = new GameObject("shadow");
            shadowGo.transform.SetParent(Root, false);
            _shadow = shadowGo.AddComponent<SpriteRenderer>();
            _shadow.sprite = Art.S(Art.GlowTex);
            _shadow.color = new Color(0, 0, 0, _shadowA);
            _shadow.sortingOrder = order - 2;
            shadowGo.transform.localScale = new Vector3(height * 0.75f, height * 0.18f, 1);
            if (_3d)
            {
                // Lie flat on the arena floor; the perspective does the squashing.
                shadowGo.transform.localRotation = Quaternion.Euler(90, 0, 0);
                shadowGo.transform.localPosition = Vector3.up * 0.03f;
                shadowGo.transform.localScale = new Vector3(height * 0.5f, height * 0.36f, 1);
            }

            // The focus mark: one thin pale-gold arc on the floor in front of the feet, under the enemy the
            // player tapped. Attacks draw no mark: the hit itself shows it (plans/2026-12-23-subtle-target-marker.md).
            var arcGo = new GameObject("target-arc");
            arcGo.transform.SetParent(Root, false);
            _arc = arcGo.AddComponent<SpriteRenderer>();
            _arc.sprite = Art.S(Art.TargetArcTex);
            _arc.sharedMaterial = Art.Additive;
            _arc.color = ArcColor.WithA(0);
            _arc.sortingOrder = order - 1;
            _arc.enabled = false;
            arcGo.transform.localScale = new Vector3(height * 0.8f, height * 0.24f, 1);
            if (_3d)
            {
                arcGo.transform.localRotation = Quaternion.Euler(90, 0, 0);
                arcGo.transform.localPosition = Vector3.up * 0.05f;
                arcGo.transform.localScale = new Vector3(height * 0.62f, height * 0.62f, 1);
            }

            var bodyGo = new GameObject("body");
            _bodyTr = bodyGo.transform;
            _bodyTr.SetParent(Root, false);
            _body = bodyGo.AddComponent<SpriteRenderer>();
            var view = new UnitDefView { isHunter = IsHunter, defId = DefId, boss = Boss, look = IsEnemy ? "" : null };
            if (u.kind == UnitKind.Echo) view.boss = true;
            _body.sprite = Art.UnitBody(view);
            _body.sharedMaterial = Art.SpriteFx;
            _body.sortingOrder = order;
            float h = _body.sprite != null ? _body.sprite.bounds.size.y : 1f;
            float s = height / Mathf.Max(0.01f, h);
            _bodyScale = new Vector3(s, s, 1);
            _bodyTr.localScale = _bodyScale;
            _height = height;
            _rimColor = Glow;
            _rim = IsEnemy ? 0.35f : 0.55f;
            bool echo = u.kind == UnitKind.Echo;
            _echo = echo;
            int look = echo ? RankLook.EchoStars(u.stars) : DefId == "kai" ? RankLook.KaiStars(GameData.RankOf(u.level)) : IsHunter ? u.stars : 0;
            // On the 3D battlefield hunters get no star layers (aura, rune ring, motes, halo, wings): their
            // gold glow washed the models out (Subarna, 2026-12-15). Painted cards keep them.
            if (look >= 2 && !_3d)
            {
                var lookColor = echo ? Palette.SurgeGold : Glow;
                _rank = RankLook.Attach(Root, look, lookColor, height, order, _3d);
                _rimBoost = RankLook.RimBoost(look);
                if (look >= 6) _rimColor = Color.Lerp(Glow, Palette.SurgeCore, 0.5f);
            }
            if (echo)
            {
                // A fresh Echo is a ghost of the boss in gold; each ten levels makes its edge brighter.
                _rimColor = Color.Lerp(Glow, Palette.SurgeGold, u.stars <= 1 ? 0.75f : 0.45f);
                _rimBoost *= (u.stars <= 1 ? 1.6f : 1f) * (1 + 0.08f * Mathf.Floor(u.level / 10f));
                _gearFade = u.stars <= 1 ? 1f : u.stars == 2 ? 0.45f : 0f;
            }
            string monsterKey = _3d && !IsHunter ? MonsterModels.KeyFor(DefId, view.boss) : null;
            // A model whose prefab wasn't generated falls back to the code-built body instead of failing the battle.
            if (monsterKey != null && Resources.Load<GameObject>(MonsterModels.ResourcePath(monsterKey)) == null)
            {
                Debug.LogWarning("Ranksurge: monster prefab missing for " + monsterKey + "; using the built body.");
                monsterKey = null;
            }
            if (monsterKey != null)
            {
                _rig = new MonsterModel3D(Root, monsterKey, Glow, height);
                // Real models face local +Z like the hunters (the Meshy export), not -Z like
                // the code-built bodies, so they take the hunters' stance call.
                _rig.Root.rotation = _homeFacing = Arena.StanceFacing(feet, IsEnemy, false);
                _body.enabled = false;
                _rim = 0.2f;
            }
            else if (_3d && !IsHunter && Monster3D.Has(DefId))
            {
                _model = new Monster3D(Root, DefId, view.boss, Glow, height);
                // The 3/4 stance, turned round: monster models face local -Z (Arena.StanceFacing).
                _model.Root.rotation = Arena.StanceFacing(feet, IsEnemy, true);
                _body.enabled = false;
                _rim = 0.2f;
            }
            else if (_3d && IsHunter && Hunter3D.Has(DefId))
            {
                _hunter = new Hunter3D(Root, DefId, Glow, height);
                var skin = IsEnemy ? null : Skins.Get(Art.LookOf(DefId));
                if (skin != null)
                {
                    _hunter.Wear(skin);
                    if (!string.IsNullOrEmpty(skin.glow)) _rimColor = Color.Lerp(_rimColor, Palette.Hex(skin.glow), 0.6f);
                }
                // Home is the 3/4 stance: facing the enemy side, yawed toward the camera, so the
                // fronts show (Arena.StanceFacing). Attacks turn from here and return to it.
                _hunter.Root.rotation = _homeFacing = Arena.StanceFacing(feet, IsEnemy, false);
                _body.enabled = false;
                _rim = echo ? 0.2f : 0f;
            }
            Apply();
        }

        // ---------- placement (plans/2026-12-21-universal-battle-layout.md) ----------

        /// <summary>Moves the unit's home to new feet and turns it to the 3/4 stance from there.</summary>
        public void Relocate(Vector3 feet)
        {
            Home = feet;
            Root.position = feet;
            if (_hunter != null) _hunter.Root.rotation = _homeFacing = Arena.StanceFacing(feet, IsEnemy, false);
            if (_rig != null) _rig.Root.rotation = _homeFacing = Arena.StanceFacing(feet, IsEnemy, false);
            if (_model != null) _model.Root.rotation = Arena.StanceFacing(feet, IsEnemy, true);
        }

        /// <summary>Draws the whole unit (model, shadow, target arc) at this size: BattleLayout.BackRowScale for the back row.</summary>
        public void SetDepthScale(float k)
        {
            _depthScale = Mathf.Max(0.1f, k);
            Root.localScale = Vector3.one * _depthScale;
        }

        /// <summary>
        /// The world box the unit's model fills (every body, gear and prop renderer), standing on its
        /// feet. A painted card uses its sprite; anything without usable bounds falls back to a box of
        /// its height. The height is capped at 1.5x the unit's height, since skinned bounds can bloat.
        /// </summary>
        public Bounds ModelBounds()
        {
            var b = new Bounds(Home + Vector3.up * Height * 0.5f, new Vector3(Height * 0.4f, Height, Height * 0.4f));
            bool any = false;
            void Add(IEnumerable<Renderer> rs)
            {
                if (rs == null) return;
                foreach (var r in rs)
                {
                    if (!r) continue;
                    var rb = r.bounds;
                    if (rb.size.sqrMagnitude < 1e-6f) continue;
                    if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
                }
            }
            if (_hunter != null) { Add(_hunter.Renderers); Add(_hunter.GearRenderers); }
            if (_rig != null) { Add(_rig.Renderers); Add(_rig.PropRenderers); }
            if (_model != null) { Add(_model.Renderers); Add(_model.GearRenderers); }
            if (!any && _body && _body.enabled && _body.sprite != null) { b = _body.bounds; any = b.size.sqrMagnitude > 1e-6f; }
            if (!any) return new Bounds(Home + Vector3.up * Height * 0.5f, new Vector3(Height * 0.4f, Height, Height * 0.4f));
            // Measured where the unit stands at home, not where it is right now: the intro drops enemies
            // in from above and walks the team in, and a lunge or knock moves it for a moment.
            b.center += Home - Root.position;
            // Stand it on the feet, and keep a bloated skinned box from reaching into the sky.
            float top = Mathf.Min(b.max.y, Home.y + Height * 1.5f), bottom = Home.y;
            var min = new Vector3(b.min.x, bottom, b.min.z);
            var max = new Vector3(b.max.x, Mathf.Max(top, bottom + Height * 0.5f), b.max.z);
            b.SetMinMax(min, max);
            return b;
        }

        /// <summary>The unit's footprint radius on the ground: half its bounds' widest horizontal side, kept between 0.35 m and 0.9x its height.</summary>
        public float FootRadius
        {
            get
            {
                var b = ModelBounds();
                return Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.35f, Height * 0.9f);
            }
        }

        /// <summary>The fighter's body as a slim column standing on its home spot: its core radius
        /// (BattleLayout.CoreRadius) and its bounds' height. Wings, robes and tails spread far
        /// past a body's middle, so framing and packing go by this, not the whole model box.</summary>
        public BattleFraming.Column CoreColumn() => new BattleFraming.Column(Home, CoreRadius, ModelBounds().size.y);

        /// <summary>The core radius used for packing and framing.</summary>
        public float CoreRadius => BattleLayout.CoreRadius(FootRadius, Height);

        /// <summary>Sizes the soft contact shadow to the footprint (radius in world units), and the target arc to the
        /// body alone: wings and robes would sweep it under the neighbours' feet.</summary>
        public void FitFootprint(float radius)
        {
            float k = 1f / _depthScale;
            if (_3d)
            {
                _shadow.transform.localScale = new Vector3(radius * 2.4f, radius * 1.9f, 1) * k;
                float arc = CoreRadius * ArcReach * 2f / Art.TargetArcEdge;
                _arc.transform.localScale = new Vector3(arc, arc, 1) * k;
            }
        }

        /// <summary>Sprite draw order (painted card, shadow, target arc), set from where the feet sit on screen: lower feet draw in front.</summary>
        public void SetSortOrder(int order)
        {
            _body.sortingOrder = order;
            _shadow.sortingOrder = order - 2;
            _arc.sortingOrder = order - 1;
        }

        static readonly Color ArcColor = Color.Lerp(Palette.Gold, Color.white, 0.45f);
        /// <summary>The arc's radius over the body's core radius: just clear of the feet.</summary>
        const float ArcReach = 1.15f;
        const float ArcFadeIn = 0.12f, ArcFadeOut = 0.35f;
        float _arcA;

        void TickArc(float dt)
        {
            bool on = _focused && !Dead && _vis > 0.5f;
            _arcA = Mathf.MoveTowards(_arcA, on ? 1f : 0f, dt / (on ? ArcFadeIn : ArcFadeOut));
            _arc.enabled = _arcA > 0;
            if (!_arc.enabled) return;
            _arc.color = ArcColor.WithA(0.75f * _arcA);
            if (_3d && App.I != null)
            {
                // Flat on the floor, its curve on the camera's side of the feet.
                var away = Root.position - App.I.Cam.transform.position;
                away.y = 0;
                if (away.sqrMagnitude > 1e-4f) _arc.transform.rotation = Quaternion.LookRotation(Vector3.down, away);
            }
        }

        // ---------- HUD ----------

        public void BuildHud(RectTransform layer, bool showUlt)
        {
            _layer = layer;
            Hud = Ui.Rect(layer, "hud-" + Id);
            float w = Boss ? 300 : 150;
            Hud.AtC(0.5f, 0.5f, 0, 0, w, 90);

            _nameText = Ui.Text(Hud, "", 28, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed(2, 0.9f);
            _nameText.rectTransform.Strip(true, 0, 34);
            // The type icon sits immediately before the name text (SetName measures the text and
            // parks the badge at its left edge). A def with no AffinityOf entry gets no badge.
            if (GameData.AffinityOf.ContainsKey(DefId))
            {
                _typeBadge = Icons.TypeBadge(_nameText.rectTransform, Type, "type");
                _typeBadge.rectTransform.AtC(0.5f, 0.5f, 0, 0, 30, 30);
            }
            // Long names ("Lv 13 Hive Soldier") wrapped onto the HP bar; keep them on one line.
            _nameText.verticalOverflow = VerticalWrapMode.Truncate;
            _nameText.resizeTextForBestFit = true; _nameText.resizeTextMinSize = 20; _nameText.resizeTextMaxSize = 28;
            _hp = Bar.Make(Hud, IsEnemy ? Palette.HpEnemy : Palette.Hp, Palette.NavyDeep.WithA(0.8f), true);
            _hp.GetComponent<RectTransform>().Strip(true, -34, 30);
            // Health as numbers on the bar.
            _hpText = Ui.Text(_hp.transform, "", 24, Color.white, TextAnchor.MiddleCenter, true).Outlined(new Color(0, 0, 0, 0.85f), 2);
            _hpText.rectTransform.Fill();
            _hpText.resizeTextForBestFit = true; _hpText.resizeTextMinSize = 18; _hpText.resizeTextMaxSize = 24;
            _hpText.raycastTarget = false;
            float y = -66;
            if (showUlt)
            {
                _ult = Bar.Make(Hud, Palette.Gold, Palette.NavyDeep.WithA(0.75f));
                _ult.GetComponent<RectTransform>().Strip(true, y, 10, 20);
                y -= 12;
            }
            // Turn meter: fills toward this unit's next turn, for allies and enemies alike.
            _tm = Bar.Make(Hud, TurnMeterColor, Palette.NavyDeep.WithA(0.75f));
            _tm.GetComponent<RectTransform>().Strip(true, y, 8, 20);
            y -= 12;
            // One icon per status under the bars, each with the turns it has left.
            _statusRow = Ui.Rect(Hud, "statuses").Strip(true, y, 50);

            // The focus target is marked by the arc at its feet (SetFocused), not a tag
            // over the plate (plans/2026-12-21-universal-battle-layout.md).

            // Invisible tap area over the body, for picking targets.
            _hitArea = Ui.Image(layer, Art.Pixel, new Color(0, 0, 0, 0), "tap-" + Id);
            _hitArea.rectTransform.AtC(0.5f, 0.5f, 0, 0, Height * 60f, Height * 100f);
            Tap = _hitArea.Tappable(null);
            Hold = _hitArea.gameObject.AddComponent<LongPress>();
            PlaceHud();
        }

        /// <summary>
        /// Moves a plate only when it has somewhere to go: any write, however small, makes Unity put the whole
        /// layer together again. A quarter of a UI unit can't be seen.
        /// </summary>
        public static void Move(RectTransform rt, Vector2 at)
        {
            if ((rt.anchoredPosition - at).sqrMagnitude > 0.0625f) rt.anchoredPosition = at;
        }

        /// <summary>Keeps the name, bars and tap area on the unit as the camera moves.</summary>
        public void PlaceHud()
        {
            if (_layer == null || App.I == null) return;
            // Every plate rides above its unit's head (allies used to anchor at their feet, where
            // the whole team's plates piled onto the same line); back-row units add PlateLift.
            var anchor = Home + Vector3.up * (Height + 0.25f + PlateLift);
            if (App.I.WorldToRect(anchor, _layer, out var p) && Hud)
            {
                // The framing-v3 camera puts the outer units near the frame edges; keep the whole
                // plate on screen instead of letting it overhang (the front-left ally's plate
                // stuck out ~55px at 1080 wide before this clamp).
                float halfW = Mathf.Max(0f, _layer.rect.width * 0.5f - PlateSize.x * 0.5f - _badgeOverhang * _plateScale - 6f);
                p.x = Mathf.Clamp(p.x, -halfW, halfW);
                PlateTarget = p + new Vector2(0, 30);
                // The battle screen pushes stacked plates apart after every unit has placed its own
                // (BattleScreen.SeparatePlates); until then a plate sits on its target.
                Move(Hud, PlateTarget + PlateNudge);
            }
            if (!_hitArea) return;
            var body = Root.position;
            if (App.I.WorldToRect(body, _layer, out var foot) && App.I.WorldToRect(body + Vector3.up * Height, _layer, out var head))
            {
                float h = Mathf.Max(60f, head.y - foot.y);
                var rt = _hitArea.rectTransform;
                Move(rt, (foot + head) * 0.5f);
                var size = new Vector2(Mathf.Max(120f, h * 0.6f), h);
                if ((rt.sizeDelta - size).sqrMagnitude > 1f) rt.sizeDelta = size;
            }
        }

        /// <summary>Shows or hides the target arc that marks the focused enemy.</summary>
        public void SetFocused(bool on) { _focused = on && !Dead; }
        bool _focused;

        // ---------- plates: idle size, Lv, the boss card, separation ----------

        /// <summary>Where this unit's plate wants to sit (layer-centred UI units), before separation.</summary>
        public Vector2 PlateTarget { get; private set; }
        /// <summary>The battle screen's vertical nudge, so stacked plates stand apart.</summary>
        public Vector2 PlateNudge;
        /// <summary>The plate's drawn size (its rect times its current scale).</summary>
        public Vector2 PlateSize => Hud ? Hud.rect.size * _plateScale : Vector2.zero;
        /// <summary>
        /// The plate as drawn, for keeping plates apart: its full height including the bars and the
        /// status row that hang below the 90 px rect, and how far that box's centre sits below the
        /// rect's centre. Scaled like the plate.
        /// </summary>
        public (float height, float drop) PlateExtent
        {
            get
            {
                if (!Hud) return (0, 0);
                float h = Hud.rect.height;
                bool statuses = _statusRow && _statusRow.childCount > 0;
                float bottom = statuses ? (_ult ? 136f : 124f) : h;
                bottom = Mathf.Max(bottom, h);
                return (bottom * _plateScale, (bottom - h) * 0.5f * _plateScale);
            }
        }
        /// <summary>True while the plate is visible and should be kept apart from the others.</summary>
        public bool PlateShown => Hud && Hud.gameObject.activeInHierarchy && !Dead;
        /// <summary>True when the plate takes part in separation: shown, and not reduced to statuses under the boss card.</summary>
        public bool PlateCollides => PlateShown && !_headerOwned;
        float _plateScale = 1f;
        bool _emph = true, _headerOwned;
        int _level;

        /// <summary>
        /// While the boss card at the top shows this unit, its own name and health bar over its head
        /// hide (the card already shows them); statuses stay.
        /// </summary>
        public void SetHeaderOwned(bool on)
        {
            _headerOwned = on;
            if (_nameText) _nameText.gameObject.SetActive(!on);
            if (_hp) _hp.gameObject.SetActive(!on);
            if (_tm) _tm.gameObject.SetActive(!on);
            if (_ult) _ult.gameObject.SetActive(!on);
        }

        /// <summary>
        /// A plate is emphasised (full size, "Lv X Name") while its unit acts, can be targeted or is the
        /// focus; otherwise it is drawn at BattleLayout.IdlePlateScale with the name alone.
        /// </summary>
        void SetEmphasis(bool on, float dt)
        {
            _plateScale = Mathf.MoveTowards(_plateScale, on ? 1f : BattleLayout.IdlePlateScale, dt * 2.5f);
            if (Hud && Hud.localScale.x != _plateScale) Hud.localScale = new Vector3(_plateScale, _plateScale, 1);
            if (on == _emph) return;
            _emph = on;
            WriteName();
        }

        public void SetName(int level)
        {
            _level = level;
            WriteName();
        }

        void WriteName()
        {
            if (!_nameText) return;
            // With a badge the dot is redundant (the mock's nameplates have the icon instead);
            // without one it stays as the type signal. Idle plates leave the level off; it shows
            // while the unit acts, is targetable or is the focus, and on the hold-for-stats sheet.
            string lv = _emph ? $"<color=#B9B2A6>Lv {_level}</color> " : "";
            _nameText.text = _typeBadge
                ? $"{lv}{Name}"
                : $"<color={Affinities.Hex(Type)}>●</color> {lv}{Name}";
            if (_typeBadge)
            {
                float half = Mathf.Min(_nameText.preferredWidth, Hud.rect.width) / 2f;
                _typeBadge.rectTransform.anchoredPosition = new Vector2(-half - 21f, 0);
                // Badge centre sits 21px left of the text start with a 15px radius, so when
                // the text fills the plate the badge overhangs the plate edge by this much.
                _badgeOverhang = Mathf.Max(0f, half + 36f - Hud.rect.width / 2f);
            }
        }

        public void SetHp(double hp, double shield, int maxHp, bool instant = false)
        {
            // A fighter at 0 health is down: its plate goes at once, not after its fall.
            if (hp <= 0 && Hud) Hud.gameObject.SetActive(false);
            if (_hp) _hp.Set((float)(hp / maxHp), instant, (float)(shield / maxHp));
            if (_hpText) _hpText.text = shield >= 1 ? $"{Mathf.CeilToInt((float)hp):N0} +{Mathf.CeilToInt((float)shield):N0}" : $"{Mathf.CeilToInt((float)hp):N0} / {maxHp:N0}";
        }

        public static readonly Color TurnMeterColor = new Color(0.36f, 0.85f, 0.95f);

        /// <summary>How close this unit is to its next turn (0 to 1).</summary>
        public void SetTurnMeter(double meter, bool instant = false) { if (_tm) _tm.Set(Mathf.Clamp01((float)meter), instant); }

        public void SetUlt(double charge) { if (_ult) _ult.Set((float)(charge / 100.0), false); }

        readonly List<(StatusId id, int turns)> _chips = new List<(StatusId, int)>();

        public void SetStatuses(List<StatusState> statuses)
        {
            if (!_statusRow) return;
            // Called after every action for every unit: nothing to do when the chips already say this.
            bool same = statuses.Count == _chips.Count;
            for (int i = 0; same && i < statuses.Count; i++) same = _chips[i] == (statuses[i].id, statuses[i].turns);
            if (same) return;
            _chips.Clear();
            foreach (var st in statuses) _chips.Add((st.id, st.turns));
            Ui.Clear(_statusRow);
            const float Size = 50, Gap = 6;
            float start = -(statuses.Count * (Size + Gap) - Gap) / 2 + Size / 2;
            var now = new HashSet<StatusId>();
            for (int i = 0; i < statuses.Count; i++)
            {
                var st = statuses[i];
                now.Add(st.id);
                var chip = Ui.Rect(_statusRow, "status-" + st.id);
                chip.AtC(0.5f, 0.5f, start + i * (Size + Gap), 0, Size, Size);
                var icon = Ui.Image(chip, Art.StatusIcon(st.id), Color.white, "icon");
                icon.rectTransform.Fill();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var n = Ui.Text(chip, st.turns.ToString(), 22, Color.white, TextAnchor.LowerLeft, true).Outlined(Color.black, 2);
                n.rectTransform.Fill(-4, -6, 0, 0);
                n.raycastTarget = false;
                // A status that just landed pops in so the eye catches it.
                if (!_shownStatuses.Contains(st.id) && App.I != null)
                {
                    chip.localScale = Vector3.one * 1.8f;
                    App.I.StartCoroutine(Tween.Scale(chip, Vector3.one, 0.35f, Ease.OutBack));
                }
            }
            _shownStatuses.Clear();
            _shownStatuses.UnionWith(now);
        }

        public static string StatusHex(StatusId id) => id == StatusId.AtkUp ? "#FCD34D" : id == StatusId.DefDown ? "#C4B5FD" : id == StatusId.Burn ? "#FB923C"
            : id == StatusId.Charm ? "#F472B6" : id == StatusId.Poison ? "#84CC16"
            : id == StatusId.Blind ? "#FEF3C7" : id == StatusId.Mark ? "#818CF8" : "#93C5FD";
        public static string StatusShort(StatusId id) => id == StatusId.AtkUp ? "ATK▲" : id == StatusId.DefDown ? "DEF▼" : id == StatusId.Burn ? "Burn"
            : id == StatusId.Charm ? "Charm" : id == StatusId.Poison ? "PSN"
            : id == StatusId.Blind ? "Blind" : id == StatusId.Mark ? "Mark" : "Stun";
        /// <summary>What the status does, for the pop-up when it lands.</summary>
        public static string StatusEffect(StatusId id) => id == StatusId.AtkUp ? $"+{Battle.Rules.AtkUp * 100:0}% attack"
            : id == StatusId.DefDown ? $"-{Battle.Rules.DefDown * 100:0}% defense"
            : id == StatusId.Burn ? $"loses {Battle.Rules.BurnShare * 100:0}% health each turn"
            : id == StatusId.Poison ? $"loses {Battle.Rules.PoisonShare * 100:0}% health per stack each turn"
            : id == StatusId.Charm ? "charmed, skips a turn"
            : id == StatusId.Blind ? $"{Battle.Rules.BlindMiss * 100:0}% chance each hit misses"
            : id == StatusId.Mark ? $"takes {Battle.Rules.MarkTaken * 100:0}% more damage" : "skips a turn";
        public static bool IsBuff(StatusId id) => id == StatusId.AtkUp;
        public static string StatusName(StatusId id) => id == StatusId.AtkUp ? "Attack up" : id == StatusId.DefDown ? "Defense down" : id == StatusId.Burn ? "Burn"
            : id == StatusId.Charm ? "Charm" : id == StatusId.Poison ? "Poison"
            : id == StatusId.Blind ? "Blind" : id == StatusId.Mark ? "Mark" : "Stun";
        public static string StatusLong(StatusId id) => id == StatusId.AtkUp ? "Attack up" : id == StatusId.DefDown ? "Defense down" : id == StatusId.Burn ? "Burning"
            : id == StatusId.Charm ? "Charmed" : id == StatusId.Poison ? "Poisoned"
            : id == StatusId.Blind ? "Blinded" : id == StatusId.Mark ? "Marked" : "Stunned";

        // ---------- per-frame look ----------

        float _auraTimer;

        public void Tick(float dt, bool active, bool targetable)
        {
            if (Dead) return;
            float t = Time.time + _phase;
            float breathe = 1 + Mathf.Sin(t * 2.1f) * (Boss ? 0.018f : 0.012f);
            // In the 3D arena the painted body always faces the camera, standing on its feet.
            if (_3d) _bodyTr.rotation = App.I.Cam.transform.rotation;
            if (HasModel)
            {
                _energy = Mathf.MoveTowards(_energy, active ? 1 : 0, dt * 3f);
                _model?.Tick(t, _energy);
                _rig?.Tick(t, _energy);
                _hunter?.Tick(t, _energy);
            }
            // S-rank signature auras: sparse motes only, never a glow over the body (SkillFx.Signature.cs).
            if (IsHunter) SkillFx.Aura(DefId, this, dt, ref _auraTimer);
            SetEmphasis(active || targetable || _focused, dt);
            PlaceHud();
            TickArc(dt);
            _bodyTr.localScale = new Vector3(_bodyScale.x * (2 - breathe), _bodyScale.y * breathe, 1);
            _flash = Mathf.MoveTowards(_flash, 0, dt * _flashFade);
            // The turn and the targets show on the name, not as a ring on the floor: the acting unit's
            // name glows gold, targetable enemies' names pulse red.
            if (_nameText)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (targetable ? 8f : 6f));
                var nc = active ? Color.Lerp(Palette.TextMain, Palette.SurgeGold, 0.6f + 0.4f * pulse)
                    : targetable ? Color.Lerp(Palette.TextMain, Palette.HpEnemy, 0.35f + 0.65f * pulse) : Palette.TextMain;
                _nameTint = Color.Lerp(_nameTint, nc, 1 - Mathf.Exp(-dt * 14f));
                // The letters stay white and the renderer tints them: a new text colour would draw every letter again.
                _nameText.color = Color.white;
                _nameText.canvasRenderer.SetColor(_nameTint);
            }
            float rimTarget = (active ? 1.1f : HasModel ? 0.2f : IsEnemy ? 0.35f : 0.55f) * _rimBoost;
            // No rim glow on 3D hunters at all (Subarna, 2026-12-15: "remove the yellow glow around
            // all the hunters"), so their textures pop. Echoes keep their gold ghost edge.
            if (_3d && IsHunter && !_echo) rimTarget = 0;
            _rank?.Tick(t, _vis, _3d ? App.I.Cam.transform.rotation : (Quaternion?)null);
            _rim = Mathf.MoveTowards(_rim, rimTarget, dt * 3f);
            Apply();
        }

        void Apply()
        {
            var flash = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flash);
            var rim = new Color(_rimColor.r, _rimColor.g, _rimColor.b, _rim);
            // Counted, so a part that joins later (a weapon swapped in) gets the look too.
            int parts = (_model != null ? _model.Renderers.Count + _model.GearRenderers.Count : 0)
                + (_rig != null ? _rig.Renderers.Count + _rig.PropRenderers.Count : 0)
                + (_hunter != null ? _hunter.Renderers.Count + _hunter.GearRenderers.Count : 0);
            var look = (flash, rim, _dissolve, _gearFade, parts);
            if (look.Equals(_applied)) return;
            _applied = look;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (HasModel)
            {
                SetDissolving(_dissolve > 0 || _gearFade > 0);
                _mpb.Clear();
                SetFx(_mpb);
                if (_model != null) foreach (var r in _model.Renderers) if (r) r.SetPropertyBlock(_mpb);
                if (_rig != null) foreach (var r in _rig.Renderers) if (r) r.SetPropertyBlock(_mpb);
                if (_rig != null) ApplyGear(_rig.PropRenderers);
                if (_hunter != null) { foreach (var r in _hunter.Renderers) if (r) r.SetPropertyBlock(_mpb); ApplyGear(_hunter.GearRenderers); }
                if (_gearFade > 0 && _model != null && _model.GearRenderers.Count > 0)
                {
                    if (_gearMpb == null) _gearMpb = new MaterialPropertyBlock();
                    _gearMpb.Clear();
                    SetFx(_gearMpb);
                    _gearMpb.SetFloat(DissolveId, Mathf.Max(_dissolve, _gearFade));
                    foreach (var r in _model.GearRenderers) if (r) { r.SetPropertyBlock(_gearMpb); r.enabled = _gearFade < 1; }
                }
                return;
            }
            _body.GetPropertyBlock(_mpb);
            SetFx(_mpb);
            _body.SetPropertyBlock(_mpb);
        }

        /// <summary>
        /// Weapons dissolve with their owner. A part whose shader can't (Kai's plain chain links, a missing
        /// prop's stand-in) appears and goes when the body is half formed, so nothing hangs in the air alone.
        /// </summary>
        void ApplyGear(List<Renderer> gear)
        {
            foreach (var r in gear)
            {
                if (!r) continue;
                r.SetPropertyBlock(_mpb);
                if (!r.sharedMaterial || !r.sharedMaterial.HasProperty(DissolveId)) r.enabled = _dissolve < 0.5f;
            }
        }

        /// <summary>
        /// Switches the unit's materials to the shader version that can break up, only while it forms or dies.
        /// Weapon and block-built materials can be shared between units, so those stay on it: one unit standing up mustn't
        /// stop another's weapon from breaking up.
        /// </summary>
        void SetDissolving(bool on)
        {
            if (_model != null) Dissolving(_model.Renderers, on, false);
            if (_model != null) Dissolving(_model.GearRenderers, on, false);
            if (_rig != null) Dissolving(_rig.Renderers, on, true);
            if (_rig != null) Dissolving(_rig.PropRenderers, on, false);
            if (_hunter != null) Dissolving(_hunter.Renderers, on, true);
            if (_hunter != null) Dissolving(_hunter.GearRenderers, on, false);
        }

        static void Dissolving(List<Renderer> parts, bool on, bool own)
        {
            foreach (var r in parts)
            {
                var m = r ? r.sharedMaterial : null;
                if (!m) continue;
                if (on) m.EnableKeyword("RS_DISSOLVE");
                else if (own) m.DisableKeyword("RS_DISSOLVE");
            }
        }

        void SetFx(MaterialPropertyBlock b)
        {
            b.SetColor(FlashId, new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flash));
            b.SetColor(RimId, new Color(_rimColor.r, _rimColor.g, _rimColor.b, _rim));
            b.SetFloat(DissolveId, _dissolve);
            b.SetColor(EdgeId, Glow.Hdr(2f));
        }

        // ---------- reactions ----------

        /// <summary>Plays the 3D model's attack clip when this unit acts (no-op for painted bodies).</summary>
        public void PlayAttackAnim() { _hunter?.PlayAttack(); _rig?.PlayAttack(); }
        public void PlayUltimateAnim() { _hunter?.PlayUltimate(); _rig?.PlayUltimate(); }
        /// <summary>Plays the 3D model's clip for this skill slot; painted cards ignore it. A melee swing lights the hunter's weapon trail on its contact frames.</summary>
        public void PlaySkillAnim(SkillSlot slot, bool swing = false) { _hunter?.PlaySkill(slot, swing); _rig?.PlaySkill(slot); }
        /// <summary>True for a 3D hunter, whose moves the battle screen times to the clip.</summary>
        public bool HasHunterModel => _hunter != null;

        /// <summary>True for a real monster model (MonsterModel3D), which stages like a hunter.</summary>
        public bool HasRigModel => _rig != null;
        /// <summary>True when the hunter's clip for the slot is a shot or a cast.</summary>
        public bool RangedClip(SkillSlot slot) => _hunter != null && _hunter.RangedClip(slot);
        public void PlayVictory() { _hunter?.PlayVictory(); _rig?.PlayVictory(); }
        /// <summary>True for a 3D model whose controller has a Victory clip.</summary>
        public bool CanCheer => (_hunter != null && _hunter.CanCheer) || (_rig != null && _rig.CanCheer);

        /// <summary>The 3D body that turns with the unit: a hunter's or a monster's, or null.</summary>
        Transform Turning => _hunter != null ? _hunter.Root : _rig != null ? _rig.Root : null;

        /// <summary>How far in front of its feet a monster strikes, in metres (0 for hunters, who use the common stop).</summary>
        public float Reach => _rig != null ? MonsterModels.Reach(_rig.Key) * Height : 0f;

        /// <summary>Turns the 3D body from its home facing toward a point, by k (0 home, 1 facing it).</summary>
        public void Face(Vector3 point, float k)
        {
            if (Turning == null) return;
            var d = point - Root.position; d.y = 0;
            var to = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : _homeFacing;
            Turning.rotation = Quaternion.Slerp(_homeFacing, to, Mathf.Clamp01(k));
        }

        /// <summary>Moves the unit's feet to a point, turning toward <paramref name="faceAt"/> on the way.</summary>
        public IEnumerator StepTo(Vector3 feet, float duration, System.Func<float, float> ease, Vector3? faceAt = null)
        {
            var from = Root.position;
            float k0 = faceAt.HasValue && Turning != null ? FacingK(faceAt.Value) : 0f;
            yield return Tween.Value(duration, k =>
            {
                if (!Root) return;
                Root.position = Vector3.LerpUnclamped(from, feet, k);
                if (faceAt.HasValue) Face(faceAt.Value, Mathf.Lerp(k0, 1f, Mathf.Clamp01(k)));
            }, ease);
        }

        float FacingK(Vector3 point)
        {
            var d = point - Root.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return 0f;
            float full = Quaternion.Angle(_homeFacing, Quaternion.LookRotation(d));
            return full < 0.5f ? 1f : 1f - Quaternion.Angle(Turning.rotation, Quaternion.LookRotation(d)) / full;
        }

        /// <summary>Back to the exact home spot and home facing (toward the enemy line).</summary>
        public IEnumerator ReturnHome(float duration)
        {
            var from = Root.position;
            var turn = Turning != null ? Turning.rotation : _homeFacing;
            yield return Tween.Value(duration, k =>
            {
                if (!Root) return;
                Root.position = Vector3.Lerp(from, Home, k);
                if (Turning != null) Turning.rotation = Quaternion.Slerp(turn, _homeFacing, k);
            }, Ease.OutCubic);
            if (Root) Root.position = Home;
            if (Turning != null) Turning.rotation = _homeFacing;
        }
        /// <summary>Seconds until the 3D clip's hit lands, so effects and damage can wait for it.</summary>
        public float SkillImpactDelay(SkillSlot slot) =>
            _hunter != null ? _hunter.ImpactDelay(slot) : _rig != null ? _rig.ImpactDelay(slot) : 0f;

        /// <summary>Set by a hook just before its hit lands: the next hit pulls the body toward this point instead of
        /// pushing it away, so only one of the two moves it.</summary>
        public Vector3? PullToward;

        /// <summary>
        /// A hit lands: flash, hit clip and a push of <paramref name="knock"/> metres (BattleFeel) that shakes the body.
        /// An attack's hit (<paramref name="struck"/>) flashes red and throws red sparks, more when <paramref name="heavy"/>;
        /// burn and poison ticks keep the quick pale flash. The killing hit (<paramref name="last"/>) skips the hit clip
        /// and leaves the body where it was pushed; Die follows at once.
        /// </summary>
        public void Hit(Color by, float knock, bool last = false, bool struck = false, bool heavy = false)
        {
            if (Dead) return;
            if (!last)
            {
                _hunter?.PlayHit();
                _rig?.PlayHit();
            }
            _flash = Mathf.Min(struck ? 0.8f : 1f, FeelSettings.FlashCap);
            _flashColor = struck ? Palette.HpEnemy : Color.Lerp(Color.white, by, 0.2f);
            _flashFade = struck ? StruckFade : QuickFade;
            Apply();
            if (struck)
            {
                Fx.Burst(Fx.Kind.Spark, Center, Palette.HpEnemy, heavy ? 20 : 12, heavy ? 8f : 6f, 0.3f, 0.4f);
                Fx.Burst(Fx.Kind.Glow, Center, Palette.HpEnemy, heavy ? 6 : 3, 2f, 0.5f, 0.4f);
            }
            var dir = _3d ? (IsEnemy ? Arena.FormationSide : -Arena.FormationSide) : (IsEnemy ? Vector3.up : Vector3.down);
            // 3D models take a bigger knock so the hit reaction reads across the field (2026-12-14 playtest).
            if (_hunter == null && _rig == null) knock *= _3d ? 0.7f : 0.43f;
            _knock++;    // any shake still running from an earlier hit stops here
            if (PullToward.HasValue && !last) App.I.StartCoroutine(Pull(PullToward.Value));
            else App.I.StartCoroutine(last ? Tween.Move(Root, Root.position + dir * knock, 0.18f, Ease.OutQuad) : Knock(dir * knock));
        }

        /// <summary>The attack goes past: a quick step aside and back.</summary>
        public void Dodge()
        {
            if (Dead || Staged) return;
            var side = _3d ? Vector3.Cross(Vector3.up, Arena.FormationSide).normalized : Vector3.right;
            int mine = ++_knock; // a shake still running stops, and a hit during the step takes over
            App.I.StartCoroutine(Step());
            IEnumerator Step()
            {
                yield return Tween.Move(Root, Home + side * (_3d ? 0.4f : 0.2f), 0.08f, Ease.OutQuad);
                if (!Dead && mine == _knock) yield return Tween.Move(Root, Home, 0.12f, Ease.OutCubic);
            }
        }

        int _knock;

        /// <summary>Rattles the unit side to side along the push until it settles on its home spot. The quick ramp-in hides
        /// most of the first swing, so the first big move is toward the attacker (the owner liked this look, 2026-12-23).</summary>
        IEnumerator Knock(Vector3 push)
        {
            const float Seconds = 0.45f, Shakes = 5f;
            // The newest hit owns the body, so fast multi-hits restart the shake and never drift.
            int mine = ++_knock;
            bool staged = Staged;
            var from = Root.position;
            var rest = staged ? from : Home;
            // The Screen shake setting calms the rattle too: at Off the body is pushed once and eases back.
            float rattle = FeelSettings.ShakeScale;
            for (float t = 0; t < Seconds; t += Time.deltaTime)
            {
                // The unit is down, the battle screen has started moving it, or a newer hit has landed.
                if (Dead || mine != _knock || Staged != staged) yield break;
                float k = t / Seconds, fade = (1 - k) * (1 - k), start = Mathf.Clamp01(t / 0.05f);
                float swing = Mathf.Lerp(1f, Mathf.Cos(k * Shakes * 2f * Mathf.PI), rattle);
                Root.position = Vector3.Lerp(from, rest + push * (swing * fade), start);
                yield return null;
            }
            if (!Dead && mine == _knock && Staged == staged) Root.position = rest;
        }

        /// <summary>Hooked: yanked 0.8 m toward the attacker, held a moment, then back home.</summary>
        IEnumerator Pull(Vector3 toward)
        {
            var from = Root.position;
            var dir = toward - from; dir.y = 0;
            yield return Tween.Move(Root, from + dir.normalized * 0.8f, 0.12f, Ease.OutQuad);
            yield return new WaitForSeconds(0.12f);
            if (!Dead) yield return Tween.Move(Root, Staged ? from : Home, 0.25f, Ease.OutBack);
        }

        /// <summary>The body's hit flash fades while it falls (Tick has stopped by then).</summary>
        IEnumerator FadeFlash()
        {
            float from = _flash;
            yield return Tween.Value(0.17f, k => { _flash = from * (1 - k); Apply(); }, Ease.Linear);
        }

        public void Glint(Color c) { if (Dead) return; _flash = Mathf.Min(0.7f, FeelSettings.FlashCap); _flashColor = c; _flashFade = QuickFade; Apply(); }

        /// <summary>Seconds a 3D hunter's Dead clip plays before the dissolve starts.</summary>
        public const float DeathFall = 1.4f;

        public IEnumerator Die()
        {
            if (Dead) yield break;
            Dead = true;
            Falling = true;
            _hunter?.PlayDeath();
            _rig?.PlayDeath();
            if (_rig != null) App.I.StartCoroutine(SkillFx.Death(_rig, Glow, _height));    // timed to the clip
            // The focus arc may still be lit, and nothing updates it once the unit is down.
            _arc.enabled = false; _arcA = 0;
            if (_rig != null || _hunter != null) App.I.StartCoroutine(FadeFlash());
            if (IsEnemy) Sfx.Play(Sfx.Boom, 0.7f, 1.3f); else Sfx.Play(Sfx.Fallen, 0.7f);
            Fx.Burst(Fx.Kind.Ember, Center, Glow, 30, 3f, 0.25f, 1.2f, 90, 140, _height * 0.3f);
            // 3D models fall first: a hunter's Dead clip has it down at about 1.3 s (frame 62 of 89 at
            // 1.6x speed), so the dissolve waits until it's on the ground (2026-12-14 playtest).
            // Monsters' deaths are all their own, and a boss's plays at full length (MonsterModels.DeathSpeed).
            if (_rig != null) yield return new WaitForSeconds(_rig.DeathFall);
            else if (_hunter != null) yield return new WaitForSeconds(DeathFall);
            yield return Tween.Value(0.9f, k =>
            {
                _dissolve = k; _flash = 0.3f * (1 - k); _vis = 1 - k;
                if (_shadow) _shadow.color = new Color(0, 0, 0, _shadowA * (1 - k));
                _rank?.Tick(Time.time + _phase, _vis);
                Apply();
            }, Ease.InQuad);
            if (Hud) Hud.gameObject.SetActive(false);
            if (_hitArea) _hitArea.gameObject.SetActive(false);
            _body.enabled = false;
            _model?.SetActive(false);
            _rig?.SetActive(false);
            _hunter?.SetActive(false);
            _vis = 0;
            _rank?.Tick(Time.time + _phase, 0);
            Falling = false;
        }

        /// <summary>Tints the painted body to sit in the arena's light.</summary>
        public void Tint(Color c) { c.a = _body.color.a; _body.color = c; }  // 3D models are lit by the arena itself

        public void SetVisible(float alpha)
        {
            var c = _body.color; c.a = alpha; _body.color = c;
            if (HasModel)
            {
                // Solid models can't fade, so they form out of glowing blocks instead.
                _dissolve = 1 - Mathf.Clamp01(alpha);
                Apply();
            }
            _shadow.color = new Color(0, 0, 0, _shadowA * alpha);
            _vis = alpha;
        }
    }
}
