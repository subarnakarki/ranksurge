using System.Linq;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The 3D battle arena for each district: a textured ground, props, a distant skyline and sky with the
    /// breach rift, coloured fog, a key light, lamps and character shadows. Everything is built in code from
    /// Unity's primitive meshes and generated textures, and drawn with the Ranksurge/Arena shader.
    /// The characters stay painted anime art, standing in the arena as camera-facing cut-outs.
    /// </summary>
    public sealed partial class Arena
    {
        // Layout. Allies stand near the camera, enemies across the arena.
        public const float AllyZ = 0f, EnemyZ = 10f;
        /// <summary>The middle enemy of three stands this far back; the farthest feet on the field.</summary>
        public const float EnemyBackZ = EnemyZ + 1.4f;
        // Battle camera. 2026-12-14 polish pass: a little closer and lower than (0, 9, -10) so the
        // bigger hunters read with the golems' presence; HunterModelTests keeps the back row below the enemies' feet.
        // This stays the shared arena camera (cutscenes stage on it); battles use the 3/4 side view below.
        public static readonly Vector3 CamPos = new Vector3(0, 8.5f, -8.9f);
        public static readonly Vector3 CamLook = new Vector3(0, 1f, 6f);
        /// <summary>
        /// On a painted stage the camera looks a little higher, so the whole field sits lower on screen
        /// where the paintings have their floor, and it holds still: a moving camera would slide the
        /// fighters across the painted floor.
        /// </summary>
        public static readonly Vector3 PaintedCamLook = new Vector3(0, 2f, 6f);
        /// <summary>Horizontal field of view, so the team fits across every phone.</summary>
        public const float HFov = 43f;
        /// <summary>The battle camera's own horizontal field of view (framing v3,
        /// plans/2026-12-14-battle-framing-v3.md): a touch narrower than the shared one, with the
        /// camera dollied in, so the fighters fill more of the frame.</summary>
        public const float BattleHFov = 42f;

        // ---------- battle layout: the 3/4 side view (plans/2026-12-14-battle-layout-three-quarter.md) ----------

        /// <summary>The battle camera: south-east of the field, looking north-west across it, so the
        /// player's team reads on the left with its fronts showing instead of its backs. Dollied in
        /// from (9.0, 6.5, -3.8) by the framing pass (plans/2026-12-14-battle-framing-v3.md) so the
        /// fighters fill more of the frame.</summary>
        public static readonly Vector3 BattleCamPos = new Vector3(7.6f, 5.7f, -2.3f);
        public static readonly Vector3 BattleCamLook = new Vector3(-0.45f, 1.65f, 5.7f);
        /// <summary>The painted-stage battle view: same camera, looking higher (see PaintedCamLook), so the
        /// fighters sit lower, deeper into each painting's open floor (plans/2026-12-15-battle-floor-fit.md).</summary>
        public static readonly Vector3 BattlePaintedCamLook = new Vector3(-0.45f, 2.5f, 5.7f);

        /// <summary>Ground axis pointing screen-right from the battle camera (north-east).</summary>
        public static readonly Vector3 FormationSide = new Vector3(0.7071f, 0, 0.7071f);
        /// <summary>Ground axis pointing away from the battle camera (north-west): farther along it reads higher and smaller.</summary>
        public static readonly Vector3 FormationAway = new Vector3(-0.7071f, 0, 0.7071f);
        /// <summary>The middle of the battle field, between the old ally and enemy lines.</summary>
        public static readonly Vector3 FormationCenter = new Vector3(0, 0, 5f);

        static Vector3 Slot(float side, float away) => FormationCenter + FormationSide * side + FormationAway * away;
        /// <summary>A slot of the table, its side-to-side offset pulled in by BattleLayout.FormationSpread.</summary>
        static Vector3 Spread(float side, float away) => Slot(side * BattleLayout.FormationSpread, away);

        /// <summary>The four player slots: front pair first (nearer the camera, lower-left), then the back
        /// pair up the diagonal. Exactly four — the team size. Positions solved 2026-12-15
        /// (plans/2026-12-15-battle-placement.md) so each slot's feet project onto the ground
        /// points Subarna marked on a device screenshot: the field drops into the lower two-thirds
        /// of the screen, the team descending the left diagonal, front slots riding negative away
        /// (toward the camera) so they read bigger. The two left slots moved in a little on
        /// 2026-12-21 (universal layout v2) so the front-left hunter clears the left edge.</summary>
        public static readonly Vector3[] AllySlots = { Spread(-2.6f, -1.6f), Spread(-1.52f, -3.58f), Spread(-3.3f, 3.9f), Spread(-1.19f, 1.13f) };
        /// <summary>Enemy slots, the ally diagonal mirrored: front pair first, then the back slots.
        /// The outer pair sits on Subarna's right-side marks; the inner pair extends the diagonal.</summary>
        public static readonly Vector3[] EnemySlots = { Spread(1.97f, -3.53f), Spread(3.06f, -1.18f), Spread(1.44f, 2.11f), Spread(2.86f, 3.12f) };
        /// <summary>Where the biggest enemy of a wave stands (the boss, when there is one): right of centre
        /// on the enemy side, just behind framing v3's boss slot, so it stays big while its adds stand in
        /// front of it (version 2, after Subarna's phone check of 7-4; version 1 put it in the far corner).
        /// Bodies wider than an ordinary unit grow straight back from here (BattleLayout.PackEnemies).
        /// It replaced framing v3's front-centre boss slot (plans/2026-12-21-universal-battle-layout.md).</summary>
        public static readonly Vector3 BossSlot = Spread(2.4f, 0.4f);
        /// <summary>Where smaller enemies of a wave stand, best first: in front of the boss spot (the front
        /// slot, then lower-centre), then beside it, then the back pair (BattleLayout.PackEnemies takes the first whose footprint is clear).</summary>
        public static readonly Vector3[] AddSlots = { EnemySlots[0], Spread(1.3f, -1.6f), EnemySlots[1], EnemySlots[2], EnemySlots[3] };

        /// <summary>A ground point in formation axes (side, away), for BattleLayout's maths.</summary>
        public static BattleLayout.P2 ToFormation(Vector3 p)
        {
            var d = p - FormationCenter;
            return new BattleLayout.P2(Vector3.Dot(d, FormationSide), Vector3.Dot(d, FormationAway));
        }
        /// <summary>Back from formation axes to a ground point.</summary>
        public static Vector3 FromFormation(BattleLayout.P2 p) => Slot(p.side, p.away);
        /// <summary>The middle of the player's formation, for camera focus.</summary>
        public static readonly Vector3 AllyAnchor = Slot(-2.33f, 0f);

        /// <summary>How far a unit's home facing turns from the enemy line toward the battle camera (degrees).</summary>
        public const float StanceYaw = 30f;

        /// <summary>
        /// A unit's home facing in the 3/4 view: facing the enemy side, yawed StanceYaw toward the
        /// camera, so fronts read three-quarter instead of profile or backs. Monster models face
        /// local -Z (their fronts point opposite their root), so theirs is turned round.
        /// </summary>
        public static Quaternion StanceFacing(Vector3 feet, bool enemy, bool modelFacesAway)
        {
            var toward = enemy ? -FormationSide : FormationSide;
            var toCam = BattleCamPos - feet; toCam.y = 0;
            if (toCam.sqrMagnitude < 0.01f) toCam = -FormationAway;
            toCam.Normalize();
            float ang = Vector3.SignedAngle(toward, toCam, Vector3.up);
            var dir = Quaternion.AngleAxis(Mathf.Sign(ang) * Mathf.Min(Mathf.Abs(ang), StanceYaw), Vector3.up) * toward;
            if (modelFacesAway) dir = -dir;
            return Quaternion.LookRotation(dir);
        }

        const int MaxPoints = 8, MaxShadows = 8;

        sealed class Lamp
        {
            public Vector3 pos; public float range; public Color color;
            public float flicker, pulse, phase;
            public Renderer glow; public Color glowColor;
        }

        sealed class Spinner { public Transform t; public Vector3 axis; public float speed; public float bob; public Vector3 home; public float phase; }

        readonly Transform _root;
        readonly Theme _theme;
        readonly List<Lamp> _lamps = new List<Lamp>();
        readonly List<Spinner> _spinners = new List<Spinner>();
        readonly Vector4[] _pointPos = new Vector4[MaxPoints], _pointCol = new Vector4[MaxPoints], _shadows = new Vector4[MaxShadows];
        readonly System.Random _rnd;
        /// <summary>Built as the district map seen from above, not as a battlefield.</summary>
        readonly bool _map;
        /// <summary>Built as the Lantern House street, the hometown.</summary>
        readonly bool _home;

        /// <summary>Hotspots of the hometown (building name to a point above its door), for labels on screen.</summary>
        public readonly Dictionary<string, Vector3> Spots = new Dictionary<string, Vector3>();

        /// <summary>The Lantern House street. More lanterns, banners and rebuilt stalls appear as districts are cleared.</summary>
        public static Arena Hometown(Transform parent, int districtsCleared) => new Arena(parent, districtsCleared);

        Arena(Transform parent, int districtsCleared)
        {
            _home = true;
            Stage = -1;
            _rnd = new System.Random(4242);
            _theme = Theme.For(0);
            _theme.key = "home";
            _theme.fogStart = 18; _theme.fogEnd = 90;
            _theme.riftX = 22;
            // The Lantern Plaza (plans/2026-12-17-lantern-plaza-3d.md) when its baked assets are in the build.
            var plaza = LoadPlaza();
            if (plaza != null) _theme = PlazaTheme();
            _root = new GameObject("hometown").transform;
            _root.SetParent(parent, false);
            if (plaza != null)
            {
                BuildPlaza(plaza, Mathf.Clamp(districtsCleared, 0, GameData.Districts.Length));
                ApplyGlobals(0);
                return;
            }
            BuildSky();
            BuildGround(80f);
            Hometown(Mathf.Clamp(districtsCleared, 0, GameData.Districts.Length));
            HometownDetail();
            ApplyGlobals(0);
        }
        static Shader _shader;
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();

        public Color UnitTint => _theme.unitTint;
        public Color FogColor => _theme.fog;

        /// <summary>Which breach of the district this arena stages (0 to 3), or -1 for the plain district (map, scenes).</summary>
        public readonly int Stage;

        /// <summary>
        /// Staged in front of a painted backdrop (Art.StageBackdrop): no 3D sky, scenery or stage
        /// dressing, just an invisible floor that keeps the character shadows and the battle ring.
        /// </summary>
        public readonly bool Painted;

        /// <param name="backdrop">A painted battle backdrop to stand in front of instead of the 3D
        /// district; ignored (3D district as before) when the painting isn't in the build.</param>
        public Arena(Transform parent, int district, bool map = false, int stage = -1, string backdrop = null)
        {
            _map = map;
            Painted = !map && backdrop != null && Art.Tex(backdrop) != null;
            Stage = map ? -1 : Mathf.Clamp(stage, -1, GameData.BreachesPerDistrict - 1);
            // Stage 0 keeps the district's own layout; later stages reshuffle it and add their own dressing.
            _rnd = new System.Random(1000 + district * 77 + Mathf.Max(0, Stage) * 7919);
            _theme = Theme.ForStage(district, Stage);
            _root = new GameObject("arena").transform;
            _root.SetParent(parent, false);

            if (Painted)
            {
                BuildPainted(backdrop);
                ArenaWeather.Build(_root, district);
                PostFx.Mood(Mathf.Clamp(district, 0, 6));
                ApplyGlobals(0);
                return;
            }
            BuildSky();
            BuildGround(district == 1 ? 21.6f : 80f);
            switch (Mathf.Clamp(district, 0, 6))
            {
                case 0: OldMarket(); break;
                case 1: Harbor(); break;
                case 2: Subway(); break;
                case 3: Skyline(); break;
                case 4: RedSpire(); break;
                case 5: RiftCore(); break;
                default: HollowSun(); break;
            }
            if (Stage > 0) DressStage(district, Stage);
            ApplyGlobals(0);
        }

        // ---------- per-frame ----------

        /// <summary>Lamps flicker, the rift pulses, debris drifts; shadows follow the characters.</summary>
        public void Tick(float dt, IEnumerable<UnitView> units)
        {
            ApplyGlobals(Time.time);
            for (int i = 0; i < MaxShadows; i++) _shadows[i] = Vector4.zero;
            int n = 0;
            foreach (var u in units)
            {
                if (n >= MaxShadows) break;
                float s = u.ShadowStrength;
                if (s <= 0.01f) continue;
                var f = u.Feet;
                _shadows[n++] = new Vector4(f.x, f.z, u.Height, s);
            }
            Shader.SetGlobalVectorArray(ShadowId, _shadows);
            Shader.SetGlobalFloat(ShadowCountId, n);

            float t = Time.time;
            foreach (var sp in _spinners)
            {
                if (!sp.t) continue;
                sp.t.Rotate(sp.axis, sp.speed * dt, Space.World);
                if (sp.bob > 0) sp.t.position = sp.home + Vector3.up * Mathf.Sin(t * 0.8f + sp.phase) * sp.bob;
            }
        }

        static readonly int ShadowId = Shader.PropertyToID("_ArenaShadow"), ShadowCountId = Shader.PropertyToID("_ArenaShadowCount"),
            PointPosId = Shader.PropertyToID("_ArenaPointPos"), PointColorId = Shader.PropertyToID("_ArenaPointColor"),
            PointCountId = Shader.PropertyToID("_ArenaPointCount");

        /// <summary>Gives an object a material of its own that is freed with it (destroying the object alone would leave it).</summary>
        static void OwnMaterial(GameObject go, Material m)
        {
            go.GetComponent<Renderer>().sharedMaterial = m;
            var owner = go.GetComponent<OwnedMaterial>();
            if (owner == null) owner = go.AddComponent<OwnedMaterial>();
            else if (owner.Material != null) Object.Destroy(owner.Material);
            owner.Material = m;
        }

        void ApplyGlobals(float t)
        {
            var th = _theme;
            Shader.SetGlobalVector("_ArenaSunDir", th.sunDir.normalized);
            // SetGlobalColor passes these as they are, without the change to linear colour that a material's
            // colour gets. Every district was tuned to that, so don't "correct" it here.
            Shader.SetGlobalColor("_ArenaSunColor", th.sun);
            Shader.SetGlobalColor("_ArenaSkyColor", th.ambientSky);
            Shader.SetGlobalColor("_ArenaGroundColor", th.ambientGround);
            Shader.SetGlobalColor("_ArenaFogColor", th.fog);
            Shader.SetGlobalVector("_ArenaFog", new Vector4(th.fogStart, th.fogEnd, th.fogMax, 2.5f));
            var sd = new Vector2(th.sunDir.x, th.sunDir.z).normalized;
            Shader.SetGlobalVector("_ArenaShadowDir", new Vector4(sd.x, sd.y, 0.95f, 0));

            for (int i = 0; i < MaxPoints; i++)
            {
                if (i >= _lamps.Count) { _pointPos[i] = Vector4.zero; _pointCol[i] = Vector4.zero; continue; }
                var l = _lamps[i];
                float k = 1f;
                if (l.flicker > 0)
                {
                    float f = Mathf.PerlinNoise(t * 7f + l.phase, l.phase) * 2 - 1;
                    k += f * l.flicker;
                }
                if (l.pulse > 0) k *= 1 + Mathf.Sin(t * l.pulse + l.phase) * 0.25f;
                _pointPos[i] = new Vector4(l.pos.x, l.pos.y, l.pos.z, l.range);
                var c = l.color * k;
                _pointCol[i] = new Vector4(c.r, c.g, c.b, 1);
                if (l.glow) l.glow.sharedMaterial.SetColor("_Emission", new Color(l.glowColor.r, l.glowColor.g, l.glowColor.b, l.glowColor.a * k));
            }
            Shader.SetGlobalVectorArray(PointPosId, _pointPos);
            Shader.SetGlobalVectorArray(PointColorId, _pointCol);
            // Lit lamps fill the slots from the first, so the shaders stop there instead of testing all eight per pixel.
            Shader.SetGlobalFloat(PointCountId, Mathf.Min(_lamps.Count, MaxPoints));
        }

        // ---------- sky, skyline, ground ----------

        void BuildSky()
        {
            var sky = Quad("sky", new Vector3(0, 22, 95), new Vector3(210, 90, 1), Vector3.zero);
            var m = Mat("sky-" + _theme.key, SkyTex(), Color.white);
            m.SetFloat("_Unlit", 1);
            sky.GetComponent<Renderer>().sharedMaterial = m;
            // The breach: a glowing tear in the sky that lights the whole arena.
            // Drawn as glow only (Ranksurge/RiftGlow): on the opaque Arena shader everything around
            // the tear showed as a flat white slab (Subarna's home screen, 2026-12-15).
            var rift = Quad("rift", new Vector3(_theme.riftX, 30, 90), new Vector3(16, 48, 1), new Vector3(0, 0, _theme.riftTilt));
            var rm = RiftMat("rift-" + _theme.key);
            rm.SetColor("_Emission", new Color(_theme.rift.r, _theme.rift.g, _theme.rift.b, 2.2f));
            rift.GetComponent<Renderer>().sharedMaterial = rm;
            // Tall phones see past the top of the sky quad: clear to the sky's top colour, not near-black.
            if (App.I != null) App.I.SkyColor(_theme.skyTop);
            _lamps.Add(new Lamp { pos = new Vector3(_theme.riftX * 0.4f, 26, 50), range = 95, color = _theme.rift * 0.55f, pulse = 1.3f, phase = 0.5f, glow = rift.GetComponent<Renderer>(), glowColor = new Color(_theme.rift.r, _theme.rift.g, _theme.rift.b, 2.2f) });
        }

        // ---------- painted backdrop ----------

        static Material _shadowMat;

        /// <summary>
        /// The painted stage: the backdrop fills the camera's view behind everything (cropped to fill,
        /// never stretched), an invisible floor takes the fighters' shadows, and lamps in the theme's
        /// colours light the 3D hunters the way the district's own lamps did.
        /// </summary>
        void BuildPainted(string backdrop)
        {
            var go = new GameObject("backdrop");
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Painted(backdrop);
            sr.sortingOrder = Fx.OrderBack - 20;
            go.AddComponent<CameraBackdrop>().SetUp(Art.BackdropFloor(backdrop));

            const float nearZ = -30f, farZ = 40f, width = 110f;
            var floor = Quad("shadow-floor", new Vector3(0, 0.01f, (nearZ + farZ) * 0.5f), new Vector3(width, farZ - nearZ, 1), new Vector3(90, 0, 0));
            if (_shadowMat == null)
            {
                var sh = Shader.Find("Ranksurge/ArenaShadow");
                _shadowMat = sh != null ? new Material(sh) { name = "arena-shadow" } : null;
            }
            var fr = floor.GetComponent<Renderer>();
            if (_shadowMat != null) { fr.sharedMaterial = _shadowMat; fr.sortingOrder = Fx.OrderBack - 10; }
            else fr.enabled = false;

            // No battle circle: Subarna asked for no glowing rings on the floor (2026-12-15).

            var lamp = _theme.lamp.a > 0 ? _theme.lamp : _theme.rift;
            // The breach light from above and two side lamps, so the fighters keep their district light.
            _lamps.Add(new Lamp { pos = new Vector3(_theme.riftX * 0.4f, 26, 50), range = 95, color = lamp * 0.55f, pulse = 1.3f, phase = 0.5f });
            _lamps.Add(new Lamp { pos = new Vector3(-7, 5, AllyZ + 2), range = 16, color = lamp * 0.35f, flicker = 0.05f, phase = 1.7f });
            _lamps.Add(new Lamp { pos = new Vector3(7, 5, EnemyZ - 2), range = 16, color = lamp * 0.35f, flicker = 0.05f, phase = 3.1f });
        }

        void BuildGround(float farZ)
        {
            const float nearZ = -30f, width = 110f;
            float depth = farZ - nearZ;
            var g = Quad("ground", new Vector3(0, 0, (nearZ + farZ) * 0.5f), new Vector3(width, depth, 1), new Vector3(90, 0, 0));
            var m = Mat("ground-" + _theme.key, GroundTex(_theme.ground), _theme.groundTint);
            m.mainTextureScale = new Vector2(width / _theme.tileSize, depth / _theme.tileSize);
            m.SetFloat("_Wet", _theme.wet);
            if (_theme.groundGlow.a > 0)
            {
                m.SetFloat("_EmitMask", 1);
                m.SetColor("_Emission", _theme.groundGlow);
            }
            g.GetComponent<Renderer>().sharedMaterial = m;

            // No battle circle on the 3D ground either (2026-12-15, plans/2026-12-15-battle-floor-fit.md).
        }

        void Skyline(float zFrom, float zTo, int count, float minH, float maxH, Color body, Color windows, float spread = 70f)
        {
            var wt = WindowTex();
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-spread, spread, (i + R(0.1f, 0.9f)) / count);
                if (Mathf.Abs(x) < 6 && zFrom < 40) x += Mathf.Sign(x + 0.01f) * 8;
                float z = R(zFrom, zTo);
                float h = R(minH, maxH), w = R(5, 10), d = R(5, 9);
                var b = Box("tower", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), new Vector3(0, R(-8, 8), 0));
                var m = new Material(Mat("tower-" + _theme.key, wt, body)) { name = "tower" };
                m.mainTextureScale = new Vector2(Mathf.Round(w / 2.5f), Mathf.Round(h / 3f));
                m.SetFloat("_EmitMask", 1);
                m.SetColor("_Emission", new Color(windows.r, windows.g, windows.b, R(0.8f, 1.8f)));
                OwnMaterial(b, m);
                if (R(0, 1) < 0.35f)
                {
                    var beacon = Sphere("beacon", new Vector3(x, h + 0.4f, z), 0.5f);
                    Glow(beacon, Palette.HpEnemy, 3f);
                }
            }
        }

        // ---------- districts ----------

        void OldMarket()
        {
            // Night bazaar: stalls with striped awnings and paper lanterns on both sides, a canal at the back.
            var awnings = new[] { Palette.Hex("#B4452F"), Palette.Hex("#2F6F8F"), Palette.Hex("#C08A2E"), Palette.Hex("#6B4C9A") };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -1 + i * 5.5f + (side > 0 ? 2.2f : 0);
                    float x = side * (8.2f + R(0, 1.2f) + i * 0.6f);
                    Stall(new Vector3(x, 0, z), side, awnings[(i + (side > 0 ? 1 : 0)) % awnings.Length]);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -12 + i * 4f + R(-0.6f, 0.6f);
                LanternString(new Vector3(x, 5.6f, 15.5f), new Vector3(x + 4, 5.2f + R(-0.3f, 0.3f), 15.5f));
            }
            // Canal: a dark wet strip with a stone lip.
            var water = Quad("canal", new Vector3(0, 0.03f, 24), new Vector3(120, 7, 1), new Vector3(90, 0, 0));
            var wm = Mat("canal", Art.NoiseTex, Palette.Hex("#0E1A24"));
            wm.SetFloat("_Wet", 1f);
            water.GetComponent<Renderer>().sharedMaterial = wm;
            Box("canal-lip", new Vector3(0, 0.15f, 20.4f), new Vector3(120, 0.3f, 0.6f), Vector3.zero, Palette.Hex("#5A4E44"));
            Box("canal-lip-far", new Vector3(0, 0.15f, 27.6f), new Vector3(120, 0.3f, 0.6f), Vector3.zero, Palette.Hex("#4A403A"));
            for (int i = 0; i < 6; i++) Crate(new Vector3(R(-14, 14), 0, R(28.5f, 33)), R(0.8f, 1.4f));
            Skyline(36, 60, 16, 6, 18, Palette.Hex("#2A2224"), Palette.Hex("#FFC46B"));
            Debris(10, Palette.Hex("#6B5B4E"));
        }

        void Harbor()
        {
            // Container stacks, bollards and cranes on a wet pier, with open water behind.
            var cols = new[] { Palette.Hex("#1F5F8B"), Palette.Hex("#9A3B2C"), Palette.Hex("#3E7D4F"), Palette.Hex("#B07A28"), Palette.Hex("#5B5F6B") };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = 1 + i * 7f + (side > 0 ? 2.5f : 0);
                    int stack = 1 + _rnd.Next(3);
                    for (int s = 0; s < stack; s++)
                        Container(new Vector3(side * (9.5f + R(0, 1.5f)), 1.3f + s * 2.6f, z + R(-0.4f, 0.4f)), cols[_rnd.Next(cols.Length)], 90 + R(-5, 5));
                }
                for (int i = 0; i < 4; i++) Bollard(new Vector3(side * 6.5f, 0, -1 + i * 4.5f));
            }
            // Pier edge and water.
            Box("pier-edge", new Vector3(0, -0.4f, 21), new Vector3(120, 0.8f, 1.2f), Vector3.zero, Palette.Hex("#3A3F45"));
            var sea = Quad("sea", new Vector3(0, -1.2f, 55), new Vector3(240, 68, 1), new Vector3(90, 0, 0));
            var sm = Mat("sea", Art.NoiseTex, Palette.Hex("#0B1D2B"));
            sm.mainTextureScale = new Vector2(20, 6);
            sm.SetFloat("_Wet", 1f);
            sea.GetComponent<Renderer>().sharedMaterial = sm;
            Crane(new Vector3(-14, 0, 18), 1);
            Crane(new Vector3(15, 0, 15), -1);
            for (int i = 0; i < 4; i++) LampPost(new Vector3(-10.5f + i * 7f, 0, 20f), Palette.Hex("#9FD8FF"), 4.2f);
            Skyline(70, 90, 12, 8, 24, Palette.Hex("#141C26"), Palette.Hex("#9FD8FF"), 90);
            Debris(8, Palette.Hex("#4B5560"));
        }

        void Subway()
        {
            // An underground platform: tiled walls, pillars, a rail trench and buzzing strip lights.
            var wall = Palette.Hex("#3B4A3E");
            for (int side = -1; side <= 1; side += 2)
            {
                Box("wall", new Vector3(side * 11.5f, 5, 14), new Vector3(1, 10, 50), Vector3.zero, wall);
                for (int i = 0; i < 6; i++)
                {
                    var p = new Vector3(side * 7.5f, 3.5f, -2 + i * 5f);
                    var pillar = Box("pillar", p, new Vector3(1.1f, 7, 1.1f), Vector3.zero, Palette.Hex("#8C8A7A"));
                    Box("pillar-band", p + Vector3.up * 1.2f, new Vector3(1.2f, 0.5f, 1.2f), Vector3.zero, Palette.Hex("#2F7D5B"));
                }
            }
            // Seen from above on the map, the roof and its lights are left off so the platform shows.
            if (!_map) Box("ceiling", new Vector3(0, 9.5f, 14), new Vector3(26, 0.6f, 50), Vector3.zero, Palette.Hex("#22261F"));
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(0, 9.1f, -2 + i * 5.5f);
                Renderer glow = null;
                if (!_map)
                {
                    var strip = Box("strip-light", p, new Vector3(6, 0.15f, 0.4f), Vector3.zero, Color.white);
                    Glow(strip, Palette.Hex("#D9FBE3"), 2.6f);
                    glow = strip.GetComponent<Renderer>();
                }
                if (i % 2 == 0) AddLamp(p + Vector3.down * 1.5f, 16, Palette.Hex("#C8F5D6") * 0.9f, i == 2 ? 0.5f : 0.08f, glow, Palette.Hex("#D9FBE3").WithA(2.6f));
            }
            // Rail trench beyond the enemies, with a tunnel mouth.
            Box("trench", new Vector3(0, -0.88f, 21), new Vector3(30, 1.8f, 5), Vector3.zero, Palette.Hex("#15140F"));
            for (int r = -1; r <= 1; r += 2) Box("rail", new Vector3(r * 1.2f, 0.08f, 21), new Vector3(30, 0.12f, 0.15f), Vector3.zero, Palette.Hex("#9CA3AF"));
            Box("tunnel-wall", new Vector3(0, 5, 26), new Vector3(30, 10, 1), Vector3.zero, Palette.Hex("#1B1F1A"));
            var mouth = Box("tunnel-mouth", new Vector3(0, 2.6f, 25.4f), new Vector3(7, 5.2f, 0.2f), Vector3.zero, Palette.Hex("#050605"));
            Glow(mouth, Palette.Hex("#A3E635"), 0.35f);
            AddLamp(new Vector3(0, 2.5f, 24), 14, Palette.Hex("#A3E635") * 1.3f, 0.2f, null, default);
            for (int i = 0; i < 5; i++) Bench(new Vector3(-9 + i * 4.5f, 0, 16.5f));
            Debris(12, Palette.Hex("#55584C"));
        }

        void Skyline()
        {
            // A rooftop high above the city: vents, AC units, an antenna mast and glass rails.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(side * (8.5f + R(0, 2)), 0, 1 + i * 6.5f + (side > 0 ? 2 : 0));
                    Box("ac-unit", p + Vector3.up * 1f, new Vector3(2.4f, 2, 2.4f), new Vector3(0, R(-10, 10), 0), Palette.Hex("#9AA3AD"));
                    var fan = Cylinder("fan", p + Vector3.up * 2.05f, new Vector3(1.8f, 0.05f, 1.8f), Palette.Hex("#2A3038"));
                    _spinners.Add(new Spinner { t = fan.transform, axis = Vector3.up, speed = 180 });
                }
                Box("rail-glass", new Vector3(side * 12f, 1f, 12), new Vector3(0.15f, 2, 40), Vector3.zero, Palette.Hex("#6FA8C9"));
            }
            Box("roof-edge", new Vector3(0, 0.5f, 21), new Vector3(40, 1, 0.8f), Vector3.zero, Palette.Hex("#5C6570"));
            var mast = Cylinder("antenna", new Vector3(13, 9, 17), new Vector3(0.35f, 9, 0.35f), Palette.Hex("#3A4049"));
            var tip = Sphere("antenna-tip", new Vector3(13, 18.2f, 17), 0.6f);
            Glow(tip, Palette.HpEnemy, 4f);
            AddLamp(new Vector3(13, 18, 17), 10, Palette.HpEnemy * 0.8f, 0, null, default, 3.2f);
            Skyline(30, 80, 26, 12, 46, Palette.Hex("#1A2230"), Palette.Hex("#DDE8FF"), 85);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-10 + i * 7f, 3.2f, 19);
                LampPost(p - Vector3.up * 3.2f, Palette.Hex("#E2E8F0"), 3.2f);
            }
            Debris(6, Palette.Hex("#6B7280"));
        }

        void RedSpire()
        {
            // Volcanic rock torn up by the breach: obsidian spikes, glowing cracks and a spire on the horizon.
            for (int i = 0; i < 16; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(side * R(7.5f, 14), 0, R(-2, 26));
                float h = R(2.5f, 7);
                var spike = Cylinder("obsidian", p + Vector3.up * h * 0.4f, new Vector3(R(0.8f, 1.6f), h * 0.5f, R(0.8f, 1.6f)), Palette.Hex("#1C1214"));
                spike.transform.rotation = Quaternion.Euler(R(-14, 14), R(0, 360), R(-14, 14));
            }
            var spire = Cylinder("red-spire", new Vector3(-6, 18, 70), new Vector3(5, 18, 5), Palette.Hex("#2A0F12"));
            spire.transform.localScale = new Vector3(4, 22, 4);
            Glow(spire, Palette.Hex("#F87171"), 0.6f);
            for (int i = 0; i < 5; i++)
                AddLamp(new Vector3(R(-10, 10), 0.6f, R(2, 22)), R(7, 11), Palette.Hex("#FF5A2C") * 1.2f, 0.25f, null, default, 1.6f);
            for (int i = 0; i < 9; i++)
            {
                var rock = Sphere("floating-rock", new Vector3(R(-18, 18), R(6, 14), R(18, 40)), R(0.8f, 2.2f));
                rock.GetComponent<Renderer>().sharedMaterial = Mat("rock-red", null, Palette.Hex("#3A2224"));
                Spin(rock, R(5, 20), R(0.2f, 0.6f));
            }
            Debris(14, Palette.Hex("#3B2526"));
        }

        void RiftCore()
        {
            // Inside the breach: floating platforms, crystal clusters and the open rift overhead.
            for (int i = 0; i < 14; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(side * R(7.5f, 13), 0, R(-2, 24));
                CrystalCluster(p, R(1.5f, 4.5f));
            }
            for (int i = 0; i < 8; i++)
            {
                var plat = Cylinder("platform", new Vector3(R(-26, 26), R(-3, 10), R(22, 55)), new Vector3(R(3, 7), 0.5f, R(3, 7)), Palette.Hex("#2A1B33"));
                Spin(plat, R(3, 9), R(0.4f, 1.0f));
                if (i % 2 == 0) CrystalCluster(plat.transform.position + Vector3.up * 0.4f, R(1, 2.5f));
            }
            for (int i = 0; i < 4; i++)
                AddLamp(new Vector3(R(-9, 9), 1.5f, R(0, 20)), 12, Palette.Hex("#E879F9") * 1.1f, 0, null, default, 1.2f + i * 0.3f);
            Debris(16, Palette.Hex("#4C2D5B"));
        }

        void HollowSun()
        {
            // A ruined observatory plaza under a black sun: broken marble columns, a cracked dome,
            // a telescope aimed at the eclipse, cold braziers and stones drifting upward.
            var marble = Palette.Hex("#B7BCC8");
            var marbleDark = Palette.Hex("#6B7080");
            var frost = Palette.Hex("#BAE6FD");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3(side * (8.4f + R(0, 1)), 0, -1 + i * 5.2f + (side > 0 ? 1.8f : 0));
                    bool broken = (i + (side > 0 ? 1 : 0)) % 2 == 1;
                    float h = broken ? R(2, 4.5f) : 7.5f;
                    Cylinder("column-base", p + Vector3.up * 0.25f, new Vector3(1.5f, 0.25f, 1.5f), marbleDark);
                    Cylinder("column", p + Vector3.up * (0.5f + h * 0.5f), new Vector3(1f, h * 0.5f, 1f), marble);
                    if (!broken) Box("column-cap", p + Vector3.up * (0.65f + h), new Vector3(1.6f, 0.3f, 1.6f), Vector3.zero, marbleDark);
                    else Box("column-drum", p + new Vector3(-side * R(1.2f, 2), 0.45f, R(-1, 1)), new Vector3(0.9f, 0.9f, 0.9f), new Vector3(R(0, 30), R(0, 90), 90), marble);
                }
            }
            // Cracked dome halves sunk into the ground at the back.
            for (int k = -1; k <= 1; k += 2)
            {
                var dome = Sphere("dome", new Vector3(k * 11, -2.5f, 28 + k * 2), 7f);
                dome.GetComponent<Renderer>().sharedMaterial = Mat("dome", null, marbleDark);
                dome.transform.localScale = new Vector3(14, 11, 14);
                Box("dome-rib", new Vector3(k * 11, 3.4f, 28 + k * 2), new Vector3(0.5f, 0.5f, 14), new Vector3(k * 25, 0, 0), marble);
            }
            // The telescope on its plinth, aimed at the black sun.
            Box("plinth", new Vector3(0, 1.2f, 24), new Vector3(5, 2.4f, 5), Vector3.zero, marbleDark);
            var tube = Cylinder("telescope", new Vector3(-1.2f, 5.2f, 25.5f), new Vector3(1.3f, 4.2f, 1.3f), Palette.Hex("#8C7A5B"));
            tube.transform.rotation = Quaternion.Euler(-35, 0, 28);
            var lens = Cylinder("lens", new Vector3(-3.1f, 8.6f, 27.9f), new Vector3(1.5f, 0.08f, 1.5f), frost);
            lens.transform.rotation = Quaternion.Euler(-35, 0, 28);
            Glow(lens, frost, 2.2f);
            // The black sun: a dark disc in front of a burning corona.
            var sunPos = new Vector3(-22, 36, 86);
            var corona = new GameObject("corona");
            corona.transform.SetParent(_root, false);
            corona.transform.position = sunPos + Vector3.forward * 2;
            corona.transform.localScale = Vector3.one * (_map ? 34 : 30);
            var cr = corona.AddComponent<SpriteRenderer>();
            cr.sprite = Art.Glow;
            cr.sharedMaterial = Art.Additive;
            cr.color = Palette.Hex("#FDE68A").WithA(0.95f);
            _spinners.Add(new Spinner { t = corona.transform, axis = Vector3.forward, speed = 4 });
            var black = Sphere("black-sun", sunPos, 7.5f);
            var bm = Mat("black-sun", null, Palette.Hex("#030304"));
            bm.SetFloat("_Unlit", 1);
            black.GetComponent<Renderer>().sharedMaterial = bm;
            // Cold braziers light the plaza.
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(i % 2 == 0 ? -6.2f : 6.2f, 0, 2 + (i / 2) * 11f);
                Cylinder("brazier-stand", p + Vector3.up * 0.7f, new Vector3(0.3f, 0.7f, 0.3f), marbleDark);
                Cylinder("brazier-bowl", p + Vector3.up * 1.5f, new Vector3(1.1f, 0.18f, 1.1f), Palette.Hex("#3A3F4C"));
                var fire = Sphere("brazier-fire", p + Vector3.up * 1.85f, 0.42f);
                Glow(fire, frost, 3.2f);
                AddLamp(p + Vector3.up * 2.2f, 10, frost * 1.1f, 0.22f, fire.GetComponent<Renderer>(), frost.WithA(3.2f));
            }
            AddLamp(new Vector3(-6, 14, 40), 40, Palette.Hex("#FDE68A") * 0.5f, 0, null, default, 0.8f);
            // Stones lifting off the ground toward the eclipse.
            for (int i = 0; i < 10; i++)
            {
                var rock = Box("rising-stone", new Vector3(R(-18, 18), R(4, 15), R(14, 40)), Vector3.one * R(0.6f, 1.8f), new Vector3(R(0, 90), R(0, 90), R(0, 90)), marbleDark);
                Spin(rock, R(6, 18), R(0.3f, 0.8f));
            }
            Skyline(48, 80, 14, 8, 26, Palette.Hex("#141826"), Palette.Hex("#93C5FD"), 90);
            Debris(14, marbleDark);
        }

        // ---------- stages ----------

        static readonly string[][] StageNames =
        {
            new[] { "Lantern Row", "Canal Steps", "Night Bazaar", "Warlord's Den" },
            new[] { "Pier 3", "Container Maze", "Crane Yard", "Moonfang's Hollow" },
            new[] { "Platform 9", "Flooded Tunnel", "Maintenance Bay", "The Hive Throne" },
            new[] { "Rooftop Garden", "Sky Bridge", "Antenna Deck", "Colossus Forge" },
            new[] { "Ash Gate", "Lava Steps", "Spire Bridge", "Warlord's Pit" },
            new[] { "Crystal Field", "Fractured Hall", "Void Bridge", "Sovereign's Throne" },
            new[] { "Moon Plaza", "Star Gallery", "Eclipse Stair", "Wyrm's Nest" },
        };

        /// <summary>The name of a breach's arena, shown on the map and in battle.</summary>
        public static string StageName(int district, int stage)
        {
            var names = StageNames[Mathf.Clamp(district, 0, StageNames.Length - 1)];
            return names[Mathf.Clamp(stage, 0, names.Length - 1)];
        }

        void DressStage(int district, int stage)
        {
            switch (stage)
            {
                case 1: Barricades(); break;
                case 2: Corruption(); break;
                default: Lair(GameData.Districts[Mathf.Clamp(district, 0, GameData.Districts.Length - 1)].bossMonsterId); break;
            }
        }

        /// <summary>Stage 2: the hunters' guild held the line here. Striped barricades and sandbags on both flanks, warning lamps.</summary>
        void Barricades()
        {
            var amber = Palette.Hex("#F59E0B");
            var sand = Palette.Hex("#8A7A5C");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    var at = new Vector3(side * R(5.4f, 6.4f), 0, 2 + i * 7 + R(-1, 1));
                    float yaw = side * R(10, 25);
                    var board = Box("barricade", at + Vector3.up * 0.75f, new Vector3(0.15f, 0.45f, 2.6f), new Vector3(0, yaw, 0), Color.white);
                    board.GetComponent<Renderer>().sharedMaterial = Mat("barricade", StripeTex(), amber);
                    for (int k = -1; k <= 1; k += 2)
                        Box("trestle", at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.38f, k * 1.1f), new Vector3(0.12f, 0.76f, 0.12f), new Vector3(0, yaw, side * 12), Palette.Hex("#3A3530"));
                    var light = Sphere("warning", at + Vector3.up * 1.15f + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 1.2f), 0.16f);
                    Glow(light, amber, 3.5f);
                    if (i == 0) AddLamp(light.transform.position, 6, amber * 1.1f, 0.6f, light.GetComponent<Renderer>(), amber.WithA(3.5f), 0, true);
                }
                // Sandbag wall: two staggered rows.
                float z0 = R(12, 15);
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 5 - row; k++)
                        Box("sandbag", new Vector3(side * (7.2f + R(-0.1f, 0.1f)), 0.22f + row * 0.4f, z0 + k * 0.9f + row * 0.45f), new Vector3(1.1f, 0.42f, 0.85f), new Vector3(R(-4, 4), R(-8, 8), R(-4, 4)), sand);
            }
            // Spent flares on the ground.
            for (int i = 0; i < 3; i++)
            {
                var f = Cylinder("flare", new Vector3(R(-4, 4), 0.06f, R(4, 15)), new Vector3(0.1f, 0.18f, 0.1f), Palette.HpEnemy);
                f.transform.rotation = Quaternion.Euler(90, R(0, 360), 0);
                Glow(f, Palette.HpEnemy, 2.5f);
            }
        }

        /// <summary>Stage 3: deeper in, the breach grows into the street. Crystals in its colour, torn ground, stones drifting up.</summary>
        void Corruption()
        {
            var c = _theme.rift;
            var dark = Color.Lerp(Palette.Hex("#141018"), c, 0.15f);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                    RiftCrystals(new Vector3(side * R(5.5f, 8.5f), 0, R(-1, 18)), R(1.2f, 2.4f), c, dark);
            // Cracks across the ground, glowing.
            for (int i = 0; i < 6; i++)
            {
                var crack = Box("crack", new Vector3(R(-6, 6), 0.02f, R(1, 16)), new Vector3(R(1.5f, 4), 0.02f, 0.12f), new Vector3(0, R(0, 180), 0), dark);
                Glow(crack, c, R(1.5f, 2.6f));
            }
            for (int i = 0; i < 8; i++)
            {
                var rock = Box("drift-stone", new Vector3(Flip(i) * R(4, 12), R(2, 7), R(4, 24)), Vector3.one * R(0.3f, 0.9f), new Vector3(R(0, 90), R(0, 90), R(0, 90)), dark);
                Glow(rock, c, 0.6f);
                Spin(rock, R(8, 24), R(0.2f, 0.5f));
            }
            var heart = Sphere("rift-glow", new Vector3(0, 3, 24), 1.2f);
            Glow(heart, c, 4f);
            AddLamp(heart.transform.position, 18, c * 1.2f, 0, heart.GetComponent<Renderer>(), c.WithA(4f), 1.6f, true);
        }

        static float Flip(int i) => i % 2 == 0 ? -1 : 1;

        void RiftCrystals(Vector3 at, float size, Color glow, Color body)
        {
            for (int k = 0; k < 4; k++)
            {
                float h = size * R(0.5f, 1.2f);
                var shard = Box("rift-crystal", at + Vector3.up * h * 0.45f + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f)) * size * 0.5f,
                    new Vector3(size * 0.22f, h, size * 0.22f), new Vector3(R(-25, 25), R(0, 90), R(-25, 25)), body);
                Glow(shard, glow, R(0.8f, 1.8f));
            }
        }

        /// <summary>The boss stage: a lair, not a street. A rune circle under the boss, a gate behind it with the boss's sigil,
        /// pillars with fire, its banners and chains, and dressing that belongs to this boss.</summary>
        void Lair(string boss)
        {
            var c = _theme.rift;
            var stone = Color.Lerp(Palette.Hex("#2A2629"), _theme.groundTint * 0.4f, 0.5f);
            var stoneDark = stone * 0.6f; stoneDark.a = 1;

            // Rune circles under the boss, turning against each other.
            for (int k = 0; k < 2; k++)
            {
                var ring = new GameObject("lair-ring");
                ring.transform.SetParent(_root, false);
                ring.transform.position = new Vector3(0, 0.03f + k * 0.01f, EnemyZ);
                ring.transform.rotation = Quaternion.Euler(90, 0, 0);
                ring.transform.localScale = Vector3.one * (k == 0 ? 15 : 10);
                var sr = ring.AddComponent<SpriteRenderer>();
                sr.sprite = Art.S(Art.RingTex);
                sr.sharedMaterial = Art.Additive;
                sr.color = c.WithA(k == 0 ? 0.55f : 0.4f);
                sr.sortingOrder = Fx.OrderBack;
                _spinners.Add(new Spinner { t = ring.transform, axis = Vector3.up, speed = k == 0 ? 8 : -14 });
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2;
                var rune = Box("lair-rune", new Vector3(Mathf.Sin(a) * 6.6f, 0.03f, EnemyZ + Mathf.Cos(a) * 6.6f), new Vector3(0.5f, 0.02f, 0.9f), new Vector3(0, a * Mathf.Rad2Deg, 0), stoneDark);
                Glow(rune, c, 2.2f);
            }

            // The gate behind the boss: two great pillars, a lintel and the boss's sigil burning between them.
            float gz = EnemyZ + 8;
            for (int k = -1; k <= 1; k += 2)
            {
                Box("gate-pillar", new Vector3(k * 5, 5, gz), new Vector3(1.8f, 10, 1.8f), Vector3.zero, stone);
                Box("gate-cap", new Vector3(k * 5, 10.3f, gz), new Vector3(2.4f, 0.6f, 2.4f), Vector3.zero, stoneDark);
            }
            Box("gate-lintel", new Vector3(0, 10.9f, gz), new Vector3(12.5f, 1.2f, 2.2f), Vector3.zero, stoneDark);
            var sigil = new GameObject("sigil");
            sigil.transform.SetParent(_root, false);
            sigil.transform.position = new Vector3(0, 6, gz - 0.2f);
            sigil.transform.localScale = Vector3.one * 9;
            var ss = sigil.AddComponent<SpriteRenderer>();
            ss.sprite = Art.S(Art.RingTex);
            ss.sharedMaterial = Art.Additive;
            ss.color = c.WithA(0.9f);
            _spinners.Add(new Spinner { t = sigil.transform, axis = Vector3.forward, speed = 10 });
            var core = Box("sigil-core", new Vector3(0, 6, gz - 0.3f), new Vector3(1.6f, 1.6f, 0.2f), new Vector3(0, 0, 45), stoneDark);
            Glow(core, c, 4f);
            Spin(core, 0, 0.4f);
            Box("gate-shadow", new Vector3(0, 5, gz + 1.1f), new Vector3(8.2f, 10, 0.3f), Vector3.zero, Palette.Hex("#050407"));

            // Two rows of pillars with fire, banners and chains between them.
            var banner = Color.Lerp(Palette.Hex("#3B0D12"), c, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(side * 7.6f, 0, 2 + i * 5f);
                    float h = 6 + i * 0.6f;
                    Box("lair-pillar", p + Vector3.up * h * 0.5f, new Vector3(1.1f, h, 1.1f), new Vector3(0, 45, 0), stone);
                    Cylinder("lair-bowl", p + Vector3.up * (h + 0.2f), new Vector3(1.4f, 0.2f, 1.4f), stoneDark);
                    var fire = Sphere("lair-fire", p + Vector3.up * (h + 0.6f), 0.5f);
                    Glow(fire, Color.Lerp(c, Palette.Hex("#FF8A3D"), 0.45f), 3.6f);
                    if (i == 2) AddLamp(fire.transform.position, 12, Color.Lerp(c, Palette.Hex("#FF8A3D"), 0.45f) * 1.3f, 0.3f, fire.GetComponent<Renderer>(), c.WithA(3.6f), 0, true);
                    if (i < 2)
                    {
                        var flag = Box("lair-banner", p + new Vector3(-side * 0.1f, h - 2.2f, 2.5f), new Vector3(0.05f, 3.6f, 1.6f), Vector3.zero, banner);
                        var stripe = Box("lair-banner-mark", p + new Vector3(-side * 0.14f, h - 2.0f, 2.5f), new Vector3(0.03f, 0.5f, 0.5f), new Vector3(45, 0, 0), banner);
                        Glow(stripe, c, 2.4f);
                        var a = p + Vector3.up * (h - 0.4f);
                        var b = p + new Vector3(0, h - 0.6f, 5f);
                        Chain(a, b, 0.8f);
                    }
                }
                // Bones near the walls.
                for (int k = 0; k < 4; k++)
                {
                    var bp = new Vector3(side * R(5, 6.8f), 0.12f, R(3, 15));
                    Cylinder("bone", bp, new Vector3(0.12f, R(0.3f, 0.5f), 0.12f), Palette.Hex("#D6CFC0")).transform.rotation = Quaternion.Euler(90, R(0, 180), 0);
                    if (R(0, 1) < 0.5f) Sphere("skull", bp + new Vector3(R(-0.4f, 0.4f), 0.12f, R(-0.4f, 0.4f)), 0.2f);
                }
            }

            // What makes it this boss's home.
            switch (boss)
            {
                case "goblin": // a palisade of stakes and the warlord's loot
                    for (int i = 0; i < 16; i++)
                        Box("stake", new Vector3(-9 + i * 1.2f, 1.3f, gz + 2.6f + R(-0.3f, 0.3f)), new Vector3(0.3f, 2.6f + R(0, 1), 0.3f), new Vector3(R(-12, 12), 0, R(-8, 8)), Palette.Hex("#4A3426"));
                    for (int i = 0; i < 14; i++) { var g = Sphere("loot", new Vector3(R(-3.5f, 3.5f), R(0.1f, 0.5f), gz - R(1.5f, 3)), R(0.18f, 0.35f)); Glow(g, Palette.SurgeGold, 1.4f); }
                    break;
                case "wolf": // a moon low in the sky over a den of bones
                    var moon = Sphere("moon", new Vector3(12, 26, 80), 9f);
                    var mm = Mat("lair-moon", null, Palette.Hex("#DCE7F5")); mm.SetFloat("_Unlit", 1); moon.GetComponent<Renderer>().sharedMaterial = mm;
                    for (int i = 0; i < 18; i++)
                        Cylinder("den-bone", new Vector3(R(-5, 5), 0.15f, gz - R(1, 3)), new Vector3(0.14f, R(0.4f, 0.8f), 0.14f), Palette.Hex("#D6CFC0")).transform.rotation = Quaternion.Euler(R(60, 120), R(0, 180), 0);
                    break;
                case "ant": // hive mounds with glowing mouths
                    for (int i = 0; i < 5; i++)
                    {
                        var at = new Vector3(-8 + i * 4, 0, gz + R(-1, 1.5f));
                        var mound = Sphere("hive", at, 2.2f);
                        mound.transform.localScale = new Vector3(4.4f, R(3, 5), 4.4f);
                        mound.GetComponent<Renderer>().sharedMaterial = Mat("hive", BandTex(), Palette.Hex("#5C4A2E"));
                        var mouth = Sphere("hive-mouth", at + new Vector3(0, 0.9f, -1.9f), 0.45f);
                        Glow(mouth, c, 3f);
                    }
                    break;
                case "golem": // a forge: anvils and channels of molten metal
                    var molten = Palette.Hex("#FF7A1A");
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Box("anvil", new Vector3(k * 3.6f, 0.5f, gz - 2.5f), new Vector3(1.6f, 1, 0.8f), Vector3.zero, Palette.Hex("#2E3138"));
                        var ch = Box("molten", new Vector3(k * 4.2f, 0.03f, EnemyZ - 2), new Vector3(0.6f, 0.02f, 14), Vector3.zero, Palette.Hex("#3A1A0A"));
                        Glow(ch, molten, 3.2f);
                    }
                    break;
                case "orc": // war drums and weapon racks
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Cylinder("drum", new Vector3(k * 3.4f, 0.8f, gz - 2.2f), new Vector3(1.6f, 0.8f, 1.6f), Palette.Hex("#6B2A1E"));
                        Cylinder("drum-skin", new Vector3(k * 3.4f, 1.62f, gz - 2.2f), new Vector3(1.5f, 0.02f, 1.5f), Palette.Hex("#D8C3A0"));
                        for (int i = 0; i < 4; i++)
                            Box("rack-blade", new Vector3(k * (5.6f + i * 0.4f), 1.4f, gz - 0.6f), new Vector3(0.12f, 2.8f, 0.3f), new Vector3(0, 0, k * 10), Palette.Hex("#9CA3AF"));
                    }
                    break;
                case "demon": // shards of the rift orbiting the throne
                    for (int i = 0; i < 10; i++)
                    {
                        var sh = Box("throne-shard", new Vector3(R(-6, 6), R(3, 10), gz + R(-2, 2)), new Vector3(0.4f, R(1.2f, 2.6f), 0.4f), new Vector3(R(-30, 30), R(0, 90), R(-30, 30)), stoneDark);
                        Glow(sh, c, 2f);
                        Spin(sh, R(10, 30), R(0.4f, 1f));
                    }
                    break;
                case "drake": // a nest of broken stone with glowing eggs
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2;
                        Box("nest-stone", new Vector3(Mathf.Sin(a) * 4, 0.5f, gz - 2 + Mathf.Cos(a) * 1.8f), Vector3.one * R(0.7f, 1.3f), new Vector3(R(0, 40), R(0, 90), R(0, 40)), stone);
                    }
                    for (int i = 0; i < 3; i++) { var egg = Sphere("egg", new Vector3(-1.2f + i * 1.2f, 0.6f, gz - 2), 0.55f); egg.transform.localScale = new Vector3(1, 1.4f, 1); Glow(egg, Palette.Hex("#FDE68A"), 1.8f); }
                    break;
            }
        }

        /// <summary>A sagging chain of dark links between two points.</summary>
        void Chain(Vector3 a, Vector3 b, float sag)
        {
            const int links = 10;
            for (int i = 0; i < links; i++)
            {
                float t = (i + 0.5f) / links;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
                Box("chain-link", p, new Vector3(0.12f, 0.12f, 0.32f), new Vector3(0, 0, i % 2 == 0 ? 0 : 90), Palette.Hex("#3A3D44"));
            }
        }

        // ---------- hometown ----------

        void Hometown(int cleared)
        {
            var wood = Palette.Hex("#5B3A28");
            var woodDark = Palette.Hex("#3A2418");
            var warm = Palette.Hex("#FFB547");
            var stone = Palette.Hex("#6B6460");
            var stoneDark = Palette.Hex("#4A4442");
            var wt = WindowTex();

            // Houses along both sides of the street.
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    float z = -2 + i * 7.5f, h = R(5, 9), w = R(5, 6.5f);
                    var x = side * (15 + R(0, 1.5f));
                    var b = Box("house", new Vector3(x, h * 0.5f, z), new Vector3(w, h, 6.5f), Vector3.zero, Color.white);
                    var m = new Material(Mat("home-house", wt, Palette.Hex("#3A3034"))) { name = "house" };
                    m.mainTextureScale = new Vector2(2, Mathf.Round(h / 2.6f));
                    m.SetFloat("_EmitMask", 1);
                    m.SetColor("_Emission", new Color(warm.r, warm.g, warm.b, R(0.5f, 1.3f)));
                    OwnMaterial(b, m);
                    Box("roof", new Vector3(x, h + 0.6f, z), new Vector3(w + 0.8f, 1.2f, 7.2f), new Vector3(0, 0, side * 8), woodDark);
                }

            // The south row closes the square, so the 360° home orbit (plans/2026-12-15-home-360-camera.md)
            // never looks down an empty street: four houses across the south end, same recipe.
            for (int i = 0; i < 4; i++)
            {
                float x = -11.25f + i * 7.5f, h = R(5, 9), w = R(5, 6.5f);
                var b = Box("house", new Vector3(x, h * 0.5f, -22), new Vector3(w, h, 6.5f), Vector3.zero, Color.white);
                var m = new Material(Mat("home-house", wt, Palette.Hex("#3A3034"))) { name = "house" };
                m.mainTextureScale = new Vector2(2, Mathf.Round(h / 2.6f));
                m.SetFloat("_EmitMask", 1);
                m.SetColor("_Emission", new Color(warm.r, warm.g, warm.b, R(0.5f, 1.3f)));
                OwnMaterial(b, m);
                Box("roof", new Vector3(x, h + 0.6f, -22), new Vector3(w + 0.8f, 1.2f, 7.2f), new Vector3(-8, 0, 0), woodDark);
            }
            Skyline(48, 75, 14, 8, 22, Palette.Hex("#22191C"), warm, 80);

            // The Lantern House: the guild hall at the end of the street.
            var house = new Vector3(0, 0, 22);
            Box("hall", house + Vector3.up * 4, new Vector3(13, 8, 6), Vector3.zero, wood);
            Box("hall-base", house + new Vector3(0, 0.4f, -0.2f), new Vector3(13.6f, 0.8f, 6.6f), Vector3.zero, stoneDark);
            Box("hall-roof", house + new Vector3(0, 9, 0), new Vector3(14.5f, 2.2f, 7.5f), Vector3.zero, woodDark);
            Box("hall-roof-ridge", house + new Vector3(0, 10.5f, 0), new Vector3(15, 0.5f, 2), Vector3.zero, Palette.Hex("#2A1810"));
            for (int k = -2; k <= 2; k++)
            {
                if (k == 0) continue;
                var win = Box("hall-window", house + new Vector3(k * 2.6f, 5.4f, -3.05f), new Vector3(1.3f, 1.6f, 0.1f), Vector3.zero, woodDark);
                Glow(win, warm, 2.2f);
            }
            var door = Box("hall-door", house + new Vector3(0, 1.9f, -3.05f), new Vector3(2.6f, 3.4f, 0.1f), Vector3.zero, woodDark);
            Glow(door, warm, 1.6f);
            var sign = Sphere("hall-lantern", house + new Vector3(0, 6.2f, -3.6f), 0.9f);
            sign.transform.localScale = new Vector3(1.6f, 2.2f, 1.6f);
            Glow(sign, Palette.Hex("#FF7A45"), 3.2f);
            AddLamp(house + new Vector3(0, 4, -5), 16, warm * 1.4f, 0.12f, sign.GetComponent<Renderer>(), Palette.Hex("#FF7A45").WithA(3.2f));
            // A banner for every district the guild has cleared.
            for (int d = 0; d < cleared; d++)
            {
                float bx = (d - (cleared - 1) * 0.5f) * 1.6f;
                var c = Chrome.DistrictColor(d);
                var flag = Box("guild-banner", house + new Vector3(bx, 7.0f, -3.15f), new Vector3(1.1f, 2.2f, 0.05f), Vector3.zero, Color.Lerp(Palette.Hex("#3B0D12"), c, 0.35f));
                var mark = Box("guild-banner-mark", house + new Vector3(bx, 7.2f, -3.2f), new Vector3(0.45f, 0.45f, 0.03f), new Vector3(0, 0, 45), c);
                Glow(mark, c, 1.6f);
            }
            Spots["house"] = house + new Vector3(0, 11.5f, -3);

            // The Gatehouse: an arch with the breaches glowing beyond it.
            var gate = new Vector3(-8.5f, 0, 13);
            for (int k = -1; k <= 1; k += 2) Box("gate-pillar", gate + new Vector3(k * 1.8f, 2.6f, 0), new Vector3(0.9f, 5.2f, 0.9f), Vector3.zero, stone);
            Box("gate-arch", gate + new Vector3(0, 5.5f, 0), new Vector3(4.8f, 0.9f, 1.1f), Vector3.zero, stoneDark);
            var portal = Box("gate-glow", gate + new Vector3(0, 2.5f, 0.3f), new Vector3(2.7f, 5, 0.1f), Vector3.zero, Palette.Hex("#1A1408"));
            Glow(portal, _theme.rift, 2.4f);
            AddLamp(gate + new Vector3(0, 2.5f, -1.5f), 9, _theme.rift * 1.2f, 0, portal.GetComponent<Renderer>(), _theme.rift.WithA(2.4f), 1.4f);
            Spots["gate"] = gate + Vector3.up * 7.2f;

            // The Summoning Gate: a ring of standing stones around a turning light.
            var summon = new Vector3(8.5f, 0, 13);
            var blue = Palette.Hex("#7DD3FC");
            var ring = new GameObject("summon-ring");
            ring.transform.SetParent(_root, false);
            ring.transform.position = summon + Vector3.up * 3;
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2;
                var st = Box("summon-stone", summon + new Vector3(Mathf.Cos(a) * 2.4f, 3 + Mathf.Sin(a) * 2.4f, 0), new Vector3(0.5f, 0.9f, 0.5f), new Vector3(0, 0, a * Mathf.Rad2Deg + 90), stoneDark);
                Glow(st, blue, 0.9f);
                st.transform.SetParent(ring.transform, true);
            }
            _spinners.Add(new Spinner { t = ring.transform, axis = Vector3.forward, speed = 14 });
            var heart = Sphere("summon-heart", summon + Vector3.up * 3, 1.1f);
            Glow(heart, blue, 3.4f);
            Spin(heart, 0, 0.25f);
            AddLamp(summon + new Vector3(0, 3, -1.5f), 10, blue * 1.3f, 0, heart.GetComponent<Renderer>(), blue.WithA(3.4f), 2.2f);
            Box("summon-plinth", summon + Vector3.up * 0.2f, new Vector3(4, 0.4f, 1.8f), Vector3.zero, stoneDark);
            Spots["summon"] = summon + Vector3.up * 6.6f;

            // The Barracks: a long low hall with a weapon rack.
            var barracks = new Vector3(-9.5f, 0, 4);
            Box("barracks", barracks + Vector3.up * 1.7f, new Vector3(4.5f, 3.4f, 4.5f), Vector3.zero, Palette.Hex("#4A3A30"));
            Box("barracks-roof", barracks + Vector3.up * 3.7f, new Vector3(5.2f, 0.6f, 5.2f), new Vector3(0, 0, -10), woodDark);
            for (int i = 0; i < 4; i++)
                Box("rack-blade", barracks + new Vector3(2.5f, 1.1f, -1.4f + i * 0.5f), new Vector3(0.1f, 2, 0.25f), new Vector3(0, 0, -8), Palette.Hex("#A8B0BA"));
            var bLamp = Sphere("barracks-lamp", barracks + new Vector3(2.4f, 2.8f, -2.4f), 0.3f);
            Glow(bLamp, warm, 2.6f);
            Spots["barracks"] = barracks + Vector3.up * 5;

            // The notice board, papers pinned all over it.
            var board = new Vector3(6.8f, 0, 3.5f);
            for (int k = -1; k <= 1; k += 2) Box("board-post", board + new Vector3(k * 1.3f, 1.3f, 0), new Vector3(0.18f, 2.6f, 0.18f), Vector3.zero, woodDark);
            Box("board", board + new Vector3(0, 1.7f, 0), new Vector3(2.7f, 1.6f, 0.12f), new Vector3(0, -15, 0), wood);
            Box("board-roof", board + new Vector3(0, 2.75f, 0), new Vector3(3.1f, 0.15f, 0.7f), new Vector3(15, -15, 0), woodDark);
            for (int i = 0; i < 6; i++)
                Box("notice", board + new Vector3(R(-1.1f, 1.1f), R(1.1f, 2.3f), -0.1f), new Vector3(R(0.35f, 0.55f), R(0.45f, 0.6f), 0.02f), new Vector3(0, -15, R(-8, 8)), Palette.Hex("#E8DFC8"));
            Spots["board"] = board + Vector3.up * 3.6f;

            // The Arena hall: a round tower further down the street.
            var arena = new Vector3(13, 0, 28);
            Cylinder("arena-tower", arena + Vector3.up * 5, new Vector3(5, 5, 5), stone);
            Cylinder("arena-crown", arena + Vector3.up * 10.3f, new Vector3(5.6f, 0.3f, 5.6f), stoneDark);
            for (int i = 0; i < 3; i++)
            {
                var flag = Box("arena-flag", arena + new Vector3(-2 + i * 2, 11.5f, -1.8f), new Vector3(0.9f, 1.4f, 0.04f), Vector3.zero, Palette.HpEnemy);
                Glow(flag, Palette.HpEnemy, 0.6f);
            }
            Spots["arena"] = arena + Vector3.up * 13;

            // Lanterns over the street: more light up with each district cleared.
            int strings = 5, lit = Mathf.Min(strings, 1 + cleared);
            for (int i = 0; i < strings; i++)
            {
                float z = 1 + i * 4.2f;
                var a = new Vector3(-12, 6.2f, z); var b = new Vector3(12, 6.2f, z);
                var line = Cylinder("rope", (a + b) * 0.5f, new Vector3(0.03f, (b - a).magnitude * 0.5f, 0.03f), Palette.Hex("#2A2420"));
                line.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
                var cols = new[] { Palette.Hex("#FF6B6B"), Palette.Hex("#FFC857"), Palette.Hex("#FF9F43") };
                for (int k = 1; k < 8; k++)
                {
                    float t = k / 8f;
                    var p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.9f;
                    var l = Sphere("street-lantern", p, 0.26f);
                    if (i < lit) Glow(l, cols[(k + i) % cols.Length], 2.2f);
                    else l.GetComponent<Renderer>().sharedMaterial = Mat("solid-3A3034", GrainTex(), Palette.Hex("#3A3034"));
                }
            }

            // Stalls reopen along the street as the city is made safe; the rest stay boarded up.
            var awnings = new[] { Palette.Hex("#B4452F"), Palette.Hex("#2F6F8F"), Palette.Hex("#C08A2E"), Palette.Hex("#6B4C9A"), Palette.Hex("#3E7D4F"), Palette.Hex("#9A3B2C"), Palette.Hex("#5B5F6B") };
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var at = new Vector3(side * 11.2f, 0, 9 + (i / 2) * 5.5f + (side > 0 ? 1.5f : 0));
                if (i < cleared) Stall(at, side, awnings[i % awnings.Length]);
                else
                {
                    for (int k = 0; k < 3; k++) Box("boards", at + new Vector3(0, 0.6f + k * 0.7f, 0), new Vector3(0.15f, 0.5f, 3.2f), new Vector3(R(-6, 6), 0, 0), woodDark);
                    Crate(at + new Vector3(-side * 1.2f, 0, R(-1, 1)), R(0.6f, 0.9f));
                }
            }
            Debris(4, Palette.Hex("#6B5B4E"));
        }

        // ---------- hometown detail (home redesign build 5) ----------

        /// <summary>
        /// Which surface each hometown part gets, by the part's name. New map art replaces these parts; a part
        /// that isn't named here, or that already glows or has its own texture, keeps its look.
        /// </summary>
        static readonly Dictionary<string, string> HomeSurface = new Dictionary<string, string>
        {
            ["hall"] = "planks", ["barracks"] = "planks", ["counter"] = "planks", ["board"] = "planks",
            ["board-post"] = "planks", ["post"] = "planks", ["post-back"] = "planks", ["boards"] = "planks", ["barrel"] = "planks",
            ["hall-base"] = "blocks", ["gate-pillar"] = "blocks", ["gate-arch"] = "blocks", ["summon-plinth"] = "blocks",
            ["arena-tower"] = "blocks", ["arena-crown"] = "blocks", ["step"] = "blocks",
            ["hall-roof"] = "lacquer", ["hall-roof-ridge"] = "lacquer", ["barracks-roof"] = "lacquer", ["roof"] = "lacquer", ["board-roof"] = "lacquer",
            ["guild-banner"] = "cloth", ["house-banner"] = "cloth",
        };

        /// <summary>
        /// The detail pass over the Lantern House street: cobbles and puddles, banners on the houses, crates
        /// and barrels, a cat, textured wood, stone, lacquer and cloth, then one batching step so the extra
        /// parts cost few draw calls. It has its own random seed, so the street layout above stays the same.
        /// </summary>
        void HometownDetail()
        {
            var rnd = new System.Random(7177);
            float Rd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            // Cobbles down the middle of the street, with a wet sheen that catches the lanterns.
            // They run south to the closing row of houses (the 360° orbit sees the whole square).
            var cob = Quad("cobbles", new Vector3(0, 0.012f, 1.5f), new Vector3(20, 51, 1), new Vector3(90, 0, 0));
            var cm = Mat("home-cobbles", CobbleTex(), Palette.Hex("#6E6874"));
            cm.mainTextureScale = new Vector2(5, 12.75f);
            cm.SetFloat("_Wet", 0.4f);
            cob.GetComponent<Renderer>().sharedMaterial = cm;
            // Puddles: dark, fully wet discs that mirror the lamp light.
            var pm = Mat("home-puddle", GrainTex(), Palette.Hex("#141A26"));
            pm.SetFloat("_Wet", 1);
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(Rd(-8.5f, 8.5f), 0.02f, Rd(-14, 20));
                if (Mathf.Abs(at.x) < 5.5f && at.z > 5 && at.z < 10) at.x = Mathf.Sign(at.x + 0.01f) * Rd(5.5f, 8.5f); // keep the team's spot dry
                var pd = Cylinder("puddle", at, new Vector3(Rd(1.2f, 2.6f), 0.004f, Rd(0.8f, 1.7f)), Color.white);
                pd.transform.rotation = Quaternion.Euler(0, Rd(0, 180), 0);
                pd.GetComponent<Renderer>().sharedMaterial = pm;
            }

            // Cloth banners on the house fronts facing the street.
            var cloth = new[] { Palette.Hex("#7A2A2E"), Palette.Hex("#23466A"), Palette.Hex("#8C6A24"), Palette.Hex("#4D3470") };
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    if (rnd.NextDouble() < 0.35) continue;
                    float z = -2 + i * 7.5f + Rd(-1.5f, 1.5f);
                    var col = cloth[(i + (side > 0 ? 1 : 0)) % cloth.Length];
                    Box("house-banner", new Vector3(side * 12.05f, Rd(3.6f, 4.6f), z), new Vector3(0.06f, 2.4f, 1.1f), new Vector3(0, 0, 0), col);
                    Box("house-banner-rod", new Vector3(side * 12.0f, 4.9f, z), new Vector3(0.6f, 0.08f, 1.4f), Vector3.zero, Palette.Hex("#2A1810"));
                }

            // Crates and barrels by the stalls, the barracks and the notice board.
            var stacks = new[] { new Vector3(-10.4f, 0, 6.5f), new Vector3(10.6f, 0, 7.8f), new Vector3(-6.6f, 0, 2.4f), new Vector3(9.2f, 0, 18.5f), new Vector3(-10.8f, 0, 16.5f) };
            foreach (var st in stacks)
            {
                float s1 = Rd(0.7f, 0.95f);
                Crate(st, s1);
                if (rnd.NextDouble() < 0.6) Crate(st + new Vector3(Rd(-0.15f, 0.15f), s1, Rd(-0.15f, 0.15f)), s1 * 0.75f);
                Barrel(st + new Vector3(Rd(0.9f, 1.3f) * Mathf.Sign(-st.x), 0, Rd(-0.6f, 0.6f)));
            }
            // Stone steps up to the hall door.
            for (int k = 0; k < 3; k++)
            {
                float h = 0.6f - k * 0.2f;
                Box("step", new Vector3(0, h * 0.5f, 18.2f - k * 0.5f), new Vector3(4.2f, h, 0.5f), Vector3.zero, Palette.Hex("#5A5452"));
            }

            // A ring of lantern posts around the team plaza, so the team is framed from every
            // orbit angle (the 360° home camera), and strings of lanterns sagging across the
            // street — a lit canopy from behind, the night-market look from the front.
            var lampWarm = Palette.Hex("#FFB547");
            var lampOrange = Palette.Hex("#FF7A45");
            var postWood = Palette.Hex("#2A1810");
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2 + Mathf.PI / 8;
                var at = new Vector3(Mathf.Cos(a) * 6f, 0, 7.2f + Mathf.Sin(a) * 6f);
                Cylinder("plaza-post", at + Vector3.up * 1.1f, new Vector3(0.09f, 1.1f, 0.09f), postWood);
                var bulb = Sphere("plaza-lantern", at + Vector3.up * 2.35f, 0.17f);
                Glow(bulb, i % 2 == 0 ? lampWarm : lampOrange, 2.4f);
            }
            foreach (float sz in new[] { 0.5f, 8.5f, 16.5f })
                for (int i = 0; i <= 12; i++)
                {
                    float x = -12f + i * 2f, k = Mathf.Abs(x) / 12f;
                    var bulb = Sphere("string-lantern", new Vector3(x, 6.1f + 1.3f * k * k, sz), 0.11f);
                    Glow(bulb, i % 2 == 0 ? lampWarm : lampOrange, 1.8f);
                }

            // The guild cat, on a crate by the notice board.
            Crate(new Vector3(5.0f, 0, 2.3f), 0.8f);
            Cat(new Vector3(5.0f, 0.8f, 2.3f), 200);

            // Wood, stone, lacquer and cloth textures on the named parts.
            foreach (var r in _root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!HomeSurface.TryGetValue(r.gameObject.name, out var kind)) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.name.StartsWith("solid-")) continue;
                r.sharedMaterial = SurfaceMat(kind, m.GetColor("_Color"), r.transform.lossyScale);
            }

            // Everything that never moves is merged into a few big meshes (one per material) to keep the
            // draw calls down on phones. Spinning and bobbing parts stay separate.
            var moving = new HashSet<Transform>();
            foreach (var sp in _spinners) if (sp.t) moving.Add(sp.t);
            var still = new List<GameObject>();
            foreach (var r in _root.GetComponentsInChildren<MeshRenderer>())
            {
                bool moves = false;
                for (var t = r.transform; t != null && t != _root; t = t.parent)
                    if (moving.Contains(t)) { moves = true; break; }
                if (!moves) still.Add(r.gameObject);
            }
            if (still.Count > 1)
            {
                StaticBatchingUtility.Combine(still.ToArray(), _root.gameObject);
                // The merged meshes outlive their objects, so the street frees them when it goes.
                var owner = _root.gameObject.AddComponent<MeshOwner>();
                foreach (var go in still)
                {
                    var mf = go.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh && mf.sharedMesh.name.StartsWith("Combined Mesh") && !owner.meshes.Contains(mf.sharedMesh))
                        owner.meshes.Add(mf.sharedMesh);
                }
            }
        }


        /// <summary>A textured surface in the given colour. Tiling follows the part's size in a few steps, so parts share materials.</summary>
        static Material SurfaceMat(string kind, Color color, Vector3 size)
        {
            int tx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(size.x, size.z) / 2f), 1, 6);
            int ty = Mathf.Clamp(Mathf.RoundToInt(size.y / 2f), 1, 6);
            var tex = kind == "planks" ? PlankTex() : kind == "blocks" ? BlockTex() : kind == "lacquer" ? LacquerTex() : ClothTex();
            var m = Mat($"surf-{kind}-{ColorUtility.ToHtmlStringRGB(color)}-{tx}x{ty}", tex, Color.Lerp(color, Color.white, kind == "blocks" ? 0.15f : 0.05f));
            m.mainTextureScale = new Vector2(tx, ty);
            if (kind == "lacquer") m.SetFloat("_Wet", 0.55f);
            return m;
        }

        void Barrel(Vector3 at)
        {
            var b = Cylinder("barrel", at + Vector3.up * 0.55f, new Vector3(0.8f, 0.55f, 0.8f), Palette.Hex("#6B4A30"));
            for (int k = -1; k <= 1; k += 2)
                Cylinder("barrel-hoop", at + Vector3.up * (0.55f + k * 0.32f), new Vector3(0.84f, 0.04f, 0.84f), Palette.Hex("#2C2A2E"));
        }

        /// <summary>A small black cat sitting up, tail curled round, eyes catching the light.</summary>
        void Cat(Vector3 at, float yaw)
        {
            var fur = Palette.Hex("#26242C");
            var cat = new GameObject("cat").transform;
            cat.SetParent(_root, false);
            cat.position = at;
            GameObject Part(GameObject go) { go.transform.SetParent(cat, true); return go; }
            var body = Part(Sphere("cat-body", at + new Vector3(0, 0.26f, 0), 0.24f));
            body.transform.localScale = new Vector3(0.42f, 0.55f, 0.5f);
            body.GetComponent<Renderer>().sharedMaterial = Solid(fur);
            var head = Part(Sphere("cat-head", at + new Vector3(0, 0.62f, 0.1f), 0.16f));
            head.GetComponent<Renderer>().sharedMaterial = Solid(fur);
            for (int k = -1; k <= 1; k += 2)
            {
                Part(Box("cat-ear", at + new Vector3(k * 0.09f, 0.77f, 0.08f), new Vector3(0.08f, 0.1f, 0.04f), new Vector3(0, 0, k * -20), fur));
                var eye = Part(Sphere("cat-eye", at + new Vector3(k * 0.06f, 0.64f, 0.245f), 0.025f));
                Glow(eye, Palette.Hex("#B8F06A"), 2.4f);
            }
            var tail = Part(Cylinder("cat-tail", at + new Vector3(0.2f, 0.06f, 0.05f), new Vector3(0.05f, 0.2f, 0.05f), fur));
            tail.transform.rotation = Quaternion.Euler(0, 0, 80);
            var tip = Part(Cylinder("cat-tail-tip", at + new Vector3(0.36f, 0.14f, 0.18f), new Vector3(0.045f, 0.12f, 0.045f), fur));
            tip.transform.rotation = Quaternion.Euler(40, 0, 20);
            cat.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------- prop builders ----------

        void Stall(Vector3 at, int side, Color awning)
        {
            var wood = Palette.Hex("#4A3426");
            Box("counter", at + Vector3.up * 0.55f, new Vector3(1.6f, 1.1f, 3.2f), new Vector3(0, 0, 0), Palette.Hex("#5B4030"));
            for (int k = -1; k <= 1; k += 2)
            {
                Box("post", at + new Vector3(-side * 0.9f, 1.6f, k * 1.5f), new Vector3(0.14f, 3.2f, 0.14f), Vector3.zero, wood);
                Box("post-back", at + new Vector3(side * 0.9f, 1.8f, k * 1.5f), new Vector3(0.14f, 3.6f, 0.14f), Vector3.zero, wood);
            }
            var aw = Box("awning", at + new Vector3(0, 3.45f, 0), new Vector3(2.6f, 0.08f, 3.5f), new Vector3(0, 0, side * 16), Color.white);
            var m = new Material(Mat("awning", StripeTex(), awning)) { name = "awning" };
            OwnMaterial(aw, m);
            for (int k = 0; k < 3; k++)
                Crate(at + new Vector3(-side * 0.2f + R(-0.4f, 0.4f), 1.1f, -1 + k * 1.0f), R(0.35f, 0.55f));
            var lantern = Sphere("lantern", at + new Vector3(-side * 1.1f, 2.7f, R(-1, 1)), 0.38f);
            var col = Palette.Hex("#FFB547");
            Glow(lantern, col, 2.6f);
            AddLamp(lantern.transform.position, 7.5f, col * 1.25f, 0.18f, lantern.GetComponent<Renderer>(), col.WithA(2.6f));
        }

        void LanternString(Vector3 a, Vector3 b)
        {
            var line = Cylinder("rope", (a + b) * 0.5f, new Vector3(0.03f, (b - a).magnitude * 0.5f, 0.03f), Palette.Hex("#2A2420"));
            line.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            var cols = new[] { Palette.Hex("#FF6B6B"), Palette.Hex("#FFC857"), Palette.Hex("#FF9F43") };
            for (int i = 1; i < 4; i++)
            {
                var p = Vector3.Lerp(a, b, i / 4f) + Vector3.down * (0.25f + Mathf.Sin(i / 4f * Mathf.PI) * 0.3f);
                var l = Sphere("paper-lantern", p, 0.28f);
                Glow(l, cols[i % cols.Length], 2.2f);
            }
        }

        void Crate(Vector3 at, float size)
        {
            var c = Box("crate", at + Vector3.up * size * 0.5f, Vector3.one * size, new Vector3(0, R(0, 40), 0), Color.white);
            c.GetComponent<Renderer>().sharedMaterial = Mat("crate", CrateTex(), Palette.Hex("#A2774E"));
        }

        void Container(Vector3 center, Color color, float yaw)
        {
            var c = Box("container", center, new Vector3(6, 2.6f, 2.5f), new Vector3(0, yaw, 0), Color.white);
            c.GetComponent<Renderer>().sharedMaterial = Mat("container-" + ColorUtility.ToHtmlStringRGB(color), RibTex(), color);
        }

        void Bollard(Vector3 at)
        {
            Cylinder("bollard", at + Vector3.up * 0.45f, new Vector3(0.6f, 0.45f, 0.6f), Palette.Hex("#2B2F33"));
            Cylinder("bollard-cap", at + Vector3.up * 0.95f, new Vector3(0.8f, 0.06f, 0.8f), Palette.Hex("#2B2F33"));
        }

        void Crane(Vector3 at, int dir)
        {
            var steel = Palette.Hex("#C2662D");
            for (int k = -1; k <= 1; k += 2)
            {
                Box("crane-leg", at + new Vector3(k * 3, 9, 0), new Vector3(0.6f, 18, 0.6f), Vector3.zero, steel);
                Box("crane-leg", at + new Vector3(k * 3, 9, 4), new Vector3(0.6f, 18, 0.6f), Vector3.zero, steel);
            }
            Box("crane-beam", at + new Vector3(dir * 6, 18.5f, 2), new Vector3(22, 1.2f, 1.2f), Vector3.zero, steel);
            Box("crane-cab", at + new Vector3(0, 16.5f, 2), new Vector3(3.5f, 2.5f, 3), Vector3.zero, Palette.Hex("#3A3F45"));
            var light = Sphere("crane-light", at + new Vector3(dir * 16, 18, 2), 0.5f);
            Glow(light, Palette.HpEnemy, 4f);
        }

        void LampPost(Vector3 foot, Color color, float h)
        {
            Cylinder("lamp-post", foot + Vector3.up * h * 0.5f, new Vector3(0.18f, h * 0.5f, 0.18f), Palette.Hex("#2B2F36"));
            var head = Box("lamp-head", foot + Vector3.up * (h + 0.15f), new Vector3(0.8f, 0.25f, 0.4f), Vector3.zero, Color.white);
            Glow(head, color, 3f);
            AddLamp(foot + Vector3.up * (h - 0.3f), 9, color * 0.9f, 0.05f, head.GetComponent<Renderer>(), color.WithA(3f));
        }

        void Bench(Vector3 at)
        {
            Box("bench", at + Vector3.up * 0.5f, new Vector3(2.6f, 0.15f, 0.7f), Vector3.zero, Palette.Hex("#6B5A3E"));
            Box("bench-leg", at + new Vector3(-1.1f, 0.25f, 0), new Vector3(0.12f, 0.5f, 0.6f), Vector3.zero, Palette.Hex("#30332C"));
            Box("bench-leg", at + new Vector3(1.1f, 0.25f, 0), new Vector3(0.12f, 0.5f, 0.6f), Vector3.zero, Palette.Hex("#30332C"));
        }

        void CrystalCluster(Vector3 at, float size)
        {
            var c = Palette.Hex("#E879F9");
            for (int k = 0; k < 4; k++)
            {
                float h = size * R(0.5f, 1.1f);
                var shard = Box("crystal", at + Vector3.up * h * 0.45f + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f)) * size * 0.4f,
                    new Vector3(size * 0.22f, h, size * 0.22f), new Vector3(R(-20, 20), R(0, 90), R(-20, 20)), Palette.Hex("#5B2A6E"));
                Glow(shard, c, R(0.5f, 1.4f));
            }
        }

        /// <summary>Rubble and broken pavement scattered at the edges of the fight.</summary>
        void Debris(int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(side * R(5.2f, 9), 0, R(-2, 17));
                float s = R(0.25f, 0.7f);
                Box("rubble", p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.6f, s * R(0.7f, 1.3f)), new Vector3(R(-15, 15), R(0, 90), R(-15, 15)), color);
            }
        }

        // ---------- primitives ----------

        GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        GameObject Quad(string name, Vector3 pos, Vector3 scale, Vector3 euler) => Prim(PrimitiveType.Quad, name, pos, scale, euler);

        GameObject Box(string name, Vector3 pos, Vector3 scale, Vector3 euler, Color? color = null)
        {
            var go = Prim(PrimitiveType.Cube, name, pos, scale, euler);
            go.GetComponent<Renderer>().sharedMaterial = Mat("solid-" + ColorUtility.ToHtmlStringRGB(color ?? Color.white), GrainTex(), color ?? Color.white);
            return go;
        }

        GameObject Cylinder(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = Prim(PrimitiveType.Cylinder, name, pos, scale, Vector3.zero);
            go.GetComponent<Renderer>().sharedMaterial = Mat("solid-" + ColorUtility.ToHtmlStringRGB(color), GrainTex(), color);
            return go;
        }

        GameObject Sphere(string name, Vector3 pos, float radius)
        {
            var go = Prim(PrimitiveType.Sphere, name, pos, Vector3.one * radius * 2, Vector3.zero);
            go.GetComponent<Renderer>().sharedMaterial = Mat("solid-FFFFFF", GrainTex(), Color.white);
            return go;
        }

        void Glow(GameObject go, Color color, float strength)
        {
            var r = go.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial) { name = "glow" };
            m.SetColor("_Color", Color.Lerp(m.GetColor("_Color"), color, 0.5f));
            m.SetColor("_Emission", new Color(color.r, color.g, color.b, strength));
            OwnMaterial(go, m);
        }

        void Spin(GameObject go, float speed, float bob) =>
            _spinners.Add(new Spinner { t = go.transform, axis = Vector3.up, speed = speed, bob = bob, home = go.transform.position, phase = R(0, 6) });

        // ---------- map markers ----------

        /// <summary>A pillar of light standing on a breach, with a glowing base and a light of its own.</summary>
        public Transform Beacon(Vector3 pos, Color color, float strength, bool light, float height = 3f)
        {
            var pillar = Cylinder("beacon", pos + Vector3.up * height * 0.5f, new Vector3(0.14f, height * 0.5f, 0.14f), color);
            Glow(pillar, color, strength);
            var disc = Cylinder("beacon-base", pos + Vector3.up * 0.03f, new Vector3(1.5f, 0.03f, 1.5f), Palette.Hex("#1A1A1E"));
            Glow(disc, color, strength * 0.35f);
            if (light) AddLamp(pos + Vector3.up * 1.4f, 7f, color * 1.6f, 0, null, default, 2.2f, true);
            return pillar.transform;
        }

        /// <summary>A small disc on the ground marking the route between breaches.</summary>
        public void PathDot(Vector3 pos, Color color, float glow)
        {
            var d = Cylinder("path", pos + Vector3.up * 0.025f, new Vector3(0.26f, 0.012f, 0.26f), color);
            if (glow > 0) Glow(d, color, glow);
        }

        void AddLamp(Vector3 pos, float range, Color color, float flicker, Renderer glow, Color glowColor, float pulse = 0, bool first = false)
        {
            if (first)
            {
                // Map beacons push scenery lamps out when the eight slots are full.
                if (_lamps.Count >= MaxPoints) _lamps.RemoveAt(_lamps.Count - 1);
                _lamps.Insert(0, new Lamp { pos = pos, range = range, color = color, flicker = flicker, pulse = pulse, phase = R(0, 10), glow = glow, glowColor = glowColor });
                return;
            }
            if (_lamps.Count >= MaxPoints) return;
            _lamps.Add(new Lamp { pos = pos, range = range, color = color, flicker = flicker, pulse = pulse, phase = R(0, 10), glow = glow, glowColor = glowColor });
        }

        float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

        /// <summary>A plain lit surface in the arena's light (shared, cached by colour).</summary>
        internal static Material Solid(Color c) => Mat("solid-" + ColorUtility.ToHtmlStringRGB(c), GrainTex(), c);

        /// <summary>A lit surface that also glows. With <paramref name="masked"/> it glows only in the texture's cracks or bands.</summary>
        internal static Material Emissive(Color c, Color glow, float strength, Texture2D tex = null, bool masked = false)
        {
            var key = "emit-" + ColorUtility.ToHtmlStringRGB(c) + ColorUtility.ToHtmlStringRGB(glow) + strength.ToString("0.00") + (tex != null ? tex.name : "") + masked;
            var m = Mat(key, tex != null ? tex : GrainTex(), c);
            m.SetColor("_Emission", new Color(glow.r, glow.g, glow.b, strength));
            m.SetFloat("_EmitMask", masked ? 1 : 0);
            return m;
        }

        internal static Material Textured(string texKey, Texture2D tex, Color c) => Mat("tex-" + texKey + ColorUtility.ToHtmlStringRGB(c), tex, c);

        /// <summary>Rock with glowing cracks: the cracks are low alpha, which the shader's emission mask lights up.</summary>
        internal static Texture2D StoneTex() => Tex("stone-cracks", 128, 128, true, (u, v) =>
        {
            float e = VoronoiEdge(u, v, 4, 31);
            float k = 0.78f + TNoise(u * 8, v * 8, 8, 32) * 0.22f;
            bool crack = e < 0.014f;
            return crack ? new Color(0.25f, 0.22f, 0.2f, 0) : new Color(k, k * 0.98f, k * 0.95f, 1);
        });

        /// <summary>Chitin with glowing bands running round it (v goes pole to pole on a sphere).</summary>
        internal static Texture2D BandTex() => Tex("chitin-bands", 32, 128, true, (u, v) =>
        {
            float band = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 7));
            float k = 0.8f + TNoise(u * 4, v * 16, 4, 41) * 0.2f;
            return band < 0.16f ? new Color(0.3f, 0.3f, 0.3f, 0) : new Color(k, k, k, 1);
        });

        /// <summary>The rift's glow-only material; falls back to the old emissive Arena look if the shader is missing.</summary>
        static Material RiftMat(string key)
        {
            if (_mats.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Ranksurge/RiftGlow");
            if (sh == null)
            {
                m = Mat(key, RiftTex(), Color.white);
                m.SetFloat("_Unlit", 1);
                m.SetFloat("_EmitMask", 1);
                return m;
            }
            m = new Material(sh) { name = key, mainTexture = RiftTex() };
            _mats[key] = m;
            return m;
        }

        static Material Mat(string key, Texture tex, Color color)
        {
            if (_mats.TryGetValue(key, out var m) && m != null) return m;
            if (_shader == null) _shader = Shader.Find("Ranksurge/Arena");
            m = new Material(_shader != null ? _shader : Shader.Find("Sprites/Default")) { name = key };
            if (tex != null) m.mainTexture = tex;
            m.SetColor("_Color", color);
            _mats[key] = m;
            return m;
        }

        // ---------- generated textures ----------

        Texture2D SkyTex() => Tex("sky-" + _theme.key, 64, 256, false, (u, v) =>
        {
            var c = Color.Lerp(_theme.skyHorizon, _theme.skyTop, Mathf.Pow(Mathf.Clamp01((v - 0.3f) / 0.7f), 0.7f));
            if (v < 0.3f) c = Color.Lerp(_theme.fog, _theme.skyHorizon, v / 0.3f);
            float star = Hash(Mathf.FloorToInt(u * 64), Mathf.FloorToInt(v * 256), 9) > 0.985f && v > 0.5f ? 0.6f : 0;
            c += Color.white * star * (v - 0.5f);
            c.a = 1;
            return c;
        });

        static Texture2D RiftTex() => Tex("rift", 64, 256, false, (u, v) =>
        {
            // A jagged vertical tear: bright core, soft halo. Alpha low = emissive.
            float x = u * 2 - 1;
            float wobble = (Mathf.PerlinNoise(v * 6f, 0.3f) - 0.5f) * 0.5f + (Mathf.PerlinNoise(v * 22f, 4f) - 0.5f) * 0.15f;
            float taper = Mathf.Sin(v * Mathf.PI);
            float d = Mathf.Abs(x - wobble) / Mathf.Max(0.02f, 0.08f * taper);
            float core = Mathf.Clamp01(1 - d);
            float halo = Mathf.Clamp01(1 - Mathf.Abs(x - wobble) / (0.9f * taper + 0.01f));
            float glow = Mathf.Clamp01(core + halo * halo * 0.35f);
            return new Color(1, 1, 1, 1 - glow);
        });

        static Texture2D WindowTex() => Tex("windows", 64, 64, true, (u, v) =>
        {
            int cx = Mathf.FloorToInt(u * 4), cy = Mathf.FloorToInt(v * 4);
            float fx = u * 4 - cx, fy = v * 4 - cy;
            bool win = fx > 0.2f && fx < 0.8f && fy > 0.25f && fy < 0.75f;
            bool lit = win && Hash(cx, cy, 3) > 0.55f;
            float shade = 0.85f + Hash(cx, cy, 5) * 0.15f;
            var c = win ? new Color(0.25f, 0.28f, 0.33f) : new Color(shade, shade, shade);
            c.a = lit ? 0 : 1;
            return c;
        });

        static Texture2D StripeTex() => Tex("stripes", 64, 16, true, (u, v) =>
        {
            float s = Mathf.Floor(u * 6) % 2 == 0 ? 1f : 0.82f;
            return new Color(s, s * 0.97f, s * 0.92f, 1);
        });

        static Texture2D CrateTex() => Tex("crate", 64, 64, true, (u, v) =>
        {
            float plank = Mathf.Floor(v * 4);
            float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            float grain = 0.85f + Mathf.PerlinNoise(u * 30, plank * 3.1f) * 0.2f;
            float seam = Mathf.Abs(v * 4 - Mathf.Round(v * 4)) < 0.06f ? 0.6f : 1f;
            float frame = edge < 0.1f ? 0.75f : 1f;
            float k = grain * seam * frame;
            return new Color(k, k, k, 1);
        });

        static Texture2D RibTex() => Tex("ribs", 128, 32, true, (u, v) =>
        {
            float rib = 0.82f + 0.18f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 24));
            float rust = Mathf.PerlinNoise(u * 12, v * 4) > 0.68f ? 0.75f : 1f;
            float k = rib * rust;
            return new Color(k, k * 0.97f, k * 0.95f, 1);
        });

        /// <summary>Wood planks: horizontal boards with seams, grain and a few knots.</summary>
        static Texture2D PlankTex() => Tex("planks", 128, 128, true, (u, v) =>
        {
            float rows = 6, rv = v * rows;
            int row = Mathf.FloorToInt(rv);
            float shift = Hash(row, 1, 61);
            float seamV = Mathf.Abs(rv - Mathf.Round(rv)) < 0.05f ? 0.55f : 1f;
            float uu = u * 2 + shift;
            float seamU = Mathf.Abs(uu - Mathf.Round(uu)) < 0.012f ? 0.6f : 1f;
            float grain = 0.82f + 0.12f * Mathf.Sin((u * 40 + TNoise(u * 4, rv, 4, 62) * 6) * Mathf.PI) * 0.5f + Hash(row, 2, 63) * 0.1f;
            float k = grain * seamV * seamU;
            return new Color(k, k * 0.96f, k * 0.92f, 1);
        });

        /// <summary>Dressed stone blocks in offset rows with darker mortar.</summary>
        static Texture2D BlockTex() => Tex("blocks", 128, 128, true, (u, v) =>
        {
            float rows = 4, rv = v * rows;
            int row = Mathf.FloorToInt(rv);
            float uu = u * 2 + (row % 2) * 0.5f;
            int col = Mathf.FloorToInt(uu);
            bool mortar = Mathf.Abs(rv - Mathf.Round(rv)) < 0.04f || Mathf.Abs(uu - Mathf.Round(uu)) < 0.025f;
            float k = 0.8f + Hash(row, col, 71) * 0.14f + TNoise(u * 16, v * 16, 16, 72) * 0.08f;
            return mortar ? new Color(0.5f, 0.48f, 0.46f, 1) : new Color(k, k * 0.98f, k * 0.95f, 1);
        });

        /// <summary>Glazed roof tiles: rows of rounded tiles, light on top of each curve.</summary>
        static Texture2D LacquerTex() => Tex("lacquer", 128, 64, true, (u, v) =>
        {
            float curve = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8));
            float rowEdge = Mathf.Repeat(v * 4, 1) < 0.1f ? 0.6f : 1f;
            float k = (0.7f + curve * 0.3f) * rowEdge;
            return new Color(k, k, k, 1);
        });

        /// <summary>Woven cloth: a fine cross weave with soft folds.</summary>
        static Texture2D ClothTex() => Tex("cloth", 64, 64, true, (u, v) =>
        {
            float weave = (Mathf.Sin(u * Mathf.PI * 64) * Mathf.Sin(v * Mathf.PI * 64)) * 0.05f;
            float fold = 0.88f + 0.12f * Mathf.Sin(u * Mathf.PI * 3);
            float k = fold + weave;
            return new Color(k, k, k, 1);
        });

        /// <summary>Rounded cobbles with dark gaps between them.</summary>
        static Texture2D CobbleTex() => Tex("cobbles", 256, 256, true, (u, v) =>
        {
            float e = VoronoiEdge(u, v, 8, 81);
            float gap = Mathf.Clamp01(e * 8 / 0.3f);
            float k = (0.55f + 0.35f * Mathf.Sqrt(gap)) * (0.9f + TNoise(u * 8, v * 8, 8, 82) * 0.1f);
            return new Color(k, k * 0.98f, k * 0.96f, 1);
        });

        static Texture2D GrainTex() => Tex("grain", 64, 64, true, (u, v) =>
        {
            float k = 0.88f + TNoise(u * 8, v * 8, 8, 2) * 0.12f + (Hash(Mathf.FloorToInt(u * 64), Mathf.FloorToInt(v * 64), 4) - 0.5f) * 0.05f;
            return new Color(k, k, k, 1);
        });

        static Texture2D GroundTex(GroundKind kind) => Tex("ground-" + kind, 512, 512, true, (u, v) =>
        {
            float grime = TNoise(u * 4, v * 4, 4, 11) * 0.6f + TNoise(u * 16, v * 16, 16, 12) * 0.4f;
            float speck = (Hash(Mathf.FloorToInt(u * 512), Mathf.FloorToInt(v * 512), 13) - 0.5f) * 0.08f;
            switch (kind)
            {
                case GroundKind.Pavers:
                {
                    float rows = 8, rv = v * rows;
                    int row = Mathf.FloorToInt(rv);
                    float cols = 5 + (row % 3);
                    float cu = u * cols + Hash(row, 0, 21) * 3.7f;
                    int col = Mathf.FloorToInt(cu);
                    float fx = cu - col, fy = rv - row;
                    float edge = Mathf.Min(Mathf.Min(fx, 1 - fx) / cols * 8, Mathf.Min(fy, 1 - fy));
                    float stone = 0.62f + Hash(col % (int)cols, row, 22) * 0.3f;
                    float bevel = Mathf.Clamp01(edge / 0.09f);
                    float k = Mathf.Lerp(0.18f, stone * (0.8f + grime * 0.35f), bevel) + speck;
                    var c = new Color(k * 1.02f, k * 0.95f, k * 0.88f, 1);
                    return c;
                }
                case GroundKind.Concrete:
                {
                    float seamU = Mathf.Abs(u * 2 - Mathf.Round(u * 2)), seamV = Mathf.Abs(v * 2 - Mathf.Round(v * 2));
                    float seam = Mathf.Min(seamU, seamV) < 0.008f ? 0.45f : 1f;
                    float stain = TNoise(u * 3, v * 3, 3, 14);
                    float k = (0.55f + grime * 0.25f - Mathf.Clamp01(stain - 0.55f) * 0.6f) * seam + speck;
                    float paint = Mathf.Abs(u - 0.25f) < 0.012f && (v * 6) % 1 < 0.6f ? 1 : 0;
                    var c = new Color(k, k * 1.01f, k * 1.04f, 1);
                    return Color.Lerp(c, new Color(0.85f, 0.7f, 0.2f, 1), paint * 0.8f);
                }
                case GroundKind.Tiles:
                {
                    float n = 16;
                    float fx = u * n % 1, fy = v * n % 1;
                    int tx = Mathf.FloorToInt(u * n), ty = Mathf.FloorToInt(v * n);
                    bool grout = fx < 0.07f || fy < 0.07f;
                    float tile = 0.7f + Hash(tx, ty, 31) * 0.15f;
                    bool stripe = ty % 8 == 0;
                    float k = grout ? 0.25f : tile * (0.75f + grime * 0.3f);
                    var c = stripe && !grout ? new Color(k * 0.95f, k * 0.85f, k * 0.25f, 1) : new Color(k * 0.95f, k, k * 0.9f, 1);
                    return c;
                }
                case GroundKind.Basalt:
                {
                    float e = VoronoiEdge(u, v, 6, 41);
                    float crack = Mathf.Clamp01(1 - e / 0.035f);
                    float k = 0.22f + grime * 0.18f + speck;
                    var c = new Color(k * 1.1f, k * 0.85f, k * 0.82f, 1);
                    c = Color.Lerp(c, new Color(1f, 0.45f, 0.15f, 1), crack);
                    c.a = 1 - crack * 0.9f;
                    return c;
                }
                default:
                {
                    float e = VoronoiEdge(u, v, 5, 51);
                    float vein = Mathf.Clamp01(1 - e / 0.03f);
                    float k = 0.2f + grime * 0.2f + speck;
                    var c = new Color(k * 0.85f, k * 0.7f, k * 1.1f, 1);
                    c = Color.Lerp(c, new Color(0.95f, 0.55f, 1f, 1), vein);
                    c.a = 1 - vein * 0.9f;
                    return c;
                }
            }
        });

        static Texture2D Tex(string key, int w, int h, bool repeat, System.Func<float, float, Color> f)
        {
            if (_tex.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, repeat) { name = key };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            t.SetPixels32(px);
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = repeat ? FilterMode.Trilinear : FilterMode.Bilinear;
            t.anisoLevel = repeat ? 4 : 1;
            t.Apply(repeat, true);
            _tex[key] = t;
            return t;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>Value noise that wraps every <paramref name="period"/> cells, so textures tile.</summary>
        static float TNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int Wrap(int a) => ((a % period) + period) % period;
            float a00 = Hash(Wrap(x0), Wrap(y0), seed), a10 = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float a01 = Hash(Wrap(x0), Wrap(y0 + 1), seed), a11 = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a00, a10, fx), Mathf.Lerp(a01, a11, fx), fy);
        }

        /// <summary>Distance to the nearest cell border of a tiling Voronoi pattern (cracks, veins).</summary>
        static float VoronoiEdge(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float d1 = 9, d2 = 9;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = ((gx % cells) + cells) % cells, wy = ((gy % cells) + cells) % cells;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 1);
                float d = (px - x) * (px - x) + (py - y) * (py - y);
                if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
            }
            return (Mathf.Sqrt(d2) - Mathf.Sqrt(d1)) / cells;
        }

        // ---------- themes ----------

        enum GroundKind { Pavers, Concrete, Tiles, Basalt, Crystal }

        struct Theme
        {
            public string key;
            public GroundKind ground;
            public float tileSize, wet;
            public Color groundTint, groundGlow;
            /// <summary>Lamp colour in front of the district's paintings, where it isn't the rift's.</summary>
            public Color lamp;
            public Color fog, skyTop, skyHorizon, rift, sun, ambientSky, ambientGround, unitTint;
            public Vector3 sunDir;
            public float fogStart, fogEnd, fogMax;
            public float riftX, riftTilt;

            /// <summary>The district's look, shifted for later stages: rain and nearer fog, then the breach's colour
            /// bleeding into the ground, then the lair, lit mostly by the rift.</summary>
            public static Theme ForStage(int d, int stage)
            {
                var t = For(d);
                if (stage <= 0) return t;
                t.key += "-s" + stage;
                switch (stage)
                {
                    case 1:
                        t.wet = Mathf.Min(1, t.wet + 0.35f);
                        t.fogStart = Mathf.Max(6, t.fogStart - 4);
                        t.skyHorizon = Color.Lerp(t.skyHorizon, t.fog, 0.4f);
                        t.sunDir = new Vector3(-t.sunDir.x, t.sunDir.y, t.sunDir.z);
                        break;
                    case 2:
                        t.riftX = -t.riftX;
                        t.riftTilt = -t.riftTilt;
                        t.sun = Color.Lerp(t.sun, t.rift, 0.3f);
                        t.skyHorizon = Color.Lerp(t.skyHorizon, t.rift, 0.25f);
                        if (t.groundGlow.a <= 0) t.groundGlow = new Color(t.rift.r, t.rift.g, t.rift.b, 0.55f);
                        break;
                    default:
                        t.sun *= 0.7f;
                        t.fog = Color.Lerp(t.fog, t.rift, 0.25f) * 0.8f;
                        t.fogEnd *= 0.8f;
                        t.skyHorizon = Color.Lerp(t.skyHorizon, t.rift, 0.5f);
                        t.ambientSky = Color.Lerp(t.ambientSky, t.rift, 0.2f);
                        t.groundGlow = new Color(t.rift.r, t.rift.g, t.rift.b, Mathf.Max(t.groundGlow.a, 0.9f));
                        t.riftX *= 0.35f;
                        t.sun.a = 1; t.fog.a = 1;
                        break;
                }
                return t;
            }

            public static Theme For(int d)
            {
                switch (Mathf.Clamp(d, 0, 6))
                {
                    case 0: return new Theme
                    {
                        key = "market", ground = GroundKind.Pavers, tileSize = 5, wet = 0.25f,
                        groundTint = Palette.Hex("#B8A892"), fog = Palette.Hex("#2A1E2E"), skyTop = Palette.Hex("#0B0A16"), skyHorizon = Palette.Hex("#4A2A3A"),
                        rift = Palette.Hex("#F5B83D"), sun = Palette.Hex("#8E7AB0") * 0.9f, ambientSky = Palette.Hex("#3A3150"), ambientGround = Palette.Hex("#2A1C18"),
                        unitTint = Palette.Hex("#FFF1E0"), sunDir = new Vector3(0.35f, -0.75f, -0.55f), fogStart = 14, fogEnd = 70, fogMax = 0.85f, riftX = 14, riftTilt = 12,
                    };
                    case 1: return new Theme
                    {
                        key = "harbor", ground = GroundKind.Concrete, tileSize = 8, wet = 0.75f,
                        groundTint = Palette.Hex("#8E99A4"), fog = Palette.Hex("#13202C"), skyTop = Palette.Hex("#060B14"), skyHorizon = Palette.Hex("#1E3448"),
                        rift = Palette.Hex("#7DD3FC"), lamp = Palette.Hex("#FFA25C"), sun = Palette.Hex("#7FA8D6") * 0.9f, ambientSky = Palette.Hex("#2A3A50"), ambientGround = Palette.Hex("#121A22"),
                        unitTint = Palette.Hex("#E6F2FF"), sunDir = new Vector3(-0.3f, -0.7f, -0.6f), fogStart = 16, fogEnd = 85, fogMax = 0.85f, riftX = -18, riftTilt = -10,
                    };
                    case 2: return new Theme
                    {
                        key = "subway", ground = GroundKind.Tiles, tileSize = 4, wet = 0.35f,
                        groundTint = Palette.Hex("#B9BFA8"), fog = Palette.Hex("#0E140F"), skyTop = Palette.Hex("#050805"), skyHorizon = Palette.Hex("#0E140F"),
                        rift = Palette.Hex("#A3E635"), sun = Palette.Hex("#BFD8B8") * 0.55f, ambientSky = Palette.Hex("#2E3A2E"), ambientGround = Palette.Hex("#151A14"),
                        unitTint = Palette.Hex("#EEFFF0"), sunDir = new Vector3(0.1f, -0.95f, -0.25f), fogStart = 10, fogEnd = 40, fogMax = 0.9f, riftX = 0, riftTilt = 0,
                    };
                    case 3: return new Theme
                    {
                        key = "skyline", ground = GroundKind.Concrete, tileSize = 6, wet = 0.15f,
                        groundTint = Palette.Hex("#A5ACB5"), fog = Palette.Hex("#2B3348"), skyTop = Palette.Hex("#0D1022"), skyHorizon = Palette.Hex("#5A4A78"),
                        rift = Palette.Hex("#CBD5E1"), lamp = Palette.Hex("#6FA0FF"), sun = Palette.Hex("#C8C2E8"), ambientSky = Palette.Hex("#3F4766"), ambientGround = Palette.Hex("#1F2230"),
                        unitTint = Palette.Hex("#F3F0FF"), sunDir = new Vector3(0.45f, -0.6f, -0.65f), fogStart = 20, fogEnd = 110, fogMax = 0.8f, riftX = 20, riftTilt = 18,
                    };
                    case 4: return new Theme
                    {
                        key = "spire", ground = GroundKind.Basalt, tileSize = 7, wet = 0.1f,
                        groundTint = Palette.Hex("#9A8A88"), groundGlow = new Color(1f, 0.4f, 0.12f, 1.6f), fog = Palette.Hex("#3A1214"), skyTop = Palette.Hex("#12060A"), skyHorizon = Palette.Hex("#6E1A1C"),
                        rift = Palette.Hex("#F87171"), sun = Palette.Hex("#E08A6A") * 0.9f, ambientSky = Palette.Hex("#4A2226"), ambientGround = Palette.Hex("#2A0E0C"),
                        unitTint = Palette.Hex("#FFE6DE"), sunDir = new Vector3(-0.4f, -0.65f, -0.6f), fogStart = 12, fogEnd = 65, fogMax = 0.85f, riftX = -12, riftTilt = -8,
                    };
                    case 5: return new Theme
                    {
                        key = "rift", ground = GroundKind.Crystal, tileSize = 7, wet = 0.4f,
                        groundTint = Palette.Hex("#A493B8"), groundGlow = new Color(0.95f, 0.45f, 1f, 1.4f), fog = Palette.Hex("#1E0F2A"), skyTop = Palette.Hex("#07030C"), skyHorizon = Palette.Hex("#4A1F63"),
                        rift = Palette.Hex("#E879F9"), sun = Palette.Hex("#B98AE8"), ambientSky = Palette.Hex("#3A2452"), ambientGround = Palette.Hex("#170A20"),
                        unitTint = Palette.Hex("#FBEFFF"), sunDir = new Vector3(0.2f, -0.7f, -0.7f), fogStart = 14, fogEnd = 80, fogMax = 0.85f, riftX = 0, riftTilt = 4,
                    };
                    default: return new Theme
                    {
                        key = "hollow-sun", ground = GroundKind.Pavers, tileSize = 6, wet = 0.3f,
                        groundTint = Palette.Hex("#9AA2B4"), fog = Palette.Hex("#12182A"), skyTop = Palette.Hex("#030409"), skyHorizon = Palette.Hex("#3A3350"),
                        rift = Palette.Hex("#FDE68A"), sun = Palette.Hex("#A9B8E0") * 0.85f, ambientSky = Palette.Hex("#2C3452"), ambientGround = Palette.Hex("#12141E"),
                        unitTint = Palette.Hex("#EEF4FF"), sunDir = new Vector3(-0.35f, -0.7f, -0.6f), fogStart = 14, fogEnd = 80, fogMax = 0.85f, riftX = 18, riftTilt = -14,
                    };
                }
            }
        }
    }

    /// <summary>Destroys meshes made at runtime when the scene part that made them goes away.</summary>
    public sealed class MeshOwner : MonoBehaviour
    {
        public readonly List<Mesh> meshes = new List<Mesh>();
        void OnDestroy() { foreach (var m in meshes) if (m) Object.Destroy(m); }
    }

    /// <summary>
    /// Keeps a painted backdrop filling the camera's view far behind the arena: it faces the camera and
    /// follows it (shake included), never stretched. It is raised, and zoomed only as far as it must be,
    /// until the painting's floor line sits just above the farthest fighter's feet (FeetPoints), so every
    /// fighter stands on the painted open floor. A mirrored copy fills the strip a raised painting leaves at the bottom, behind
    /// the skill bar.
    /// </summary>
    public sealed class CameraBackdrop : MonoBehaviour
    {
        /// <summary>How far in front of the camera the painting hangs: behind everything, inside the far plane.</summary>
        public const float Distance = 140f;
        /// <summary>Most the painting is raised off the bottom of the screen, in screen heights.</summary>
        public const float MaxLift = 0.15f;
        /// <summary>Most the painting is zoomed past filling the screen, so it stays sharp enough.</summary>
        public const float MaxZoom = 1.5f;
        /// <summary>How far above the farthest feet the painted floor line sits, in screen heights.</summary>
        public const float FloorMargin = 0.025f;

        /// <summary>Where the painting's floor starts, from its top (Art.BackdropFloor).</summary>
        public float Floor { get; private set; } = Art.DefaultFloor;
        /// <summary>Every fighter's feet: the four ally slots, the four enemy slots and the boss slot. The
        /// painted floor line is keyed to whichever projects highest on screen (the farthest back), so the
        /// back row stands on the open floor too, not on the paintings' ledges and walls behind it. It used
        /// to be keyed to the boss alone (plans/2026-12-15-battle-floor-fit.md).</summary>
        public static readonly Vector3[] FeetPoints = Arena.AllySlots.Concat(Arena.EnemySlots).Concat(new[] { Arena.BossSlot }).ToArray();

        /// <summary>The highest of FeetPoints in a camera's viewport (0 bottom, 1 top).</summary>
        public static float FarthestFeet(Camera cam)
        {
            float y = 0;
            var feet = Live ?? FeetPoints;
            for (int i = 0; i < feet.Count; i++) y = Mathf.Max(y, cam.WorldToViewportPoint(feet[i]).y);
            return y;
        }

        /// <summary>The feet actually on the field in the battle that is showing (the battle screen sets
        /// them once its units are placed, and clears them when it closes); null means the slot table.</summary>
        public static IList<Vector3> Live;

        /// <summary>The painting is drawn this much bigger, scaled about its floor line, so its edges stay hidden while it shakes.</summary>
        public const float ShakeRoom = 0.03f;
        /// <summary>Most the painting moves with a shake, in screen widths and heights.</summary>
        public const float ShakeMax = 0.015f;

        SpriteRenderer _sr;

        void Awake() => _sr = GetComponent<SpriteRenderer>();

        /// <summary>Sets the floor line and adds the mirrored copy under the painting.</summary>
        public void SetUp(float floor)
        {
            Floor = Mathf.Clamp(floor, 0.3f, 0.95f);
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null || _sr.sprite == null) return;
            var go = new GameObject("backdrop-mirror");
            go.transform.SetParent(transform, false);
            var b = _sr.sprite.bounds;
            // Art.Painted pivots in the middle, so one painting height down puts the copy's top on the painting's bottom.
            go.transform.localPosition = new Vector3(0, -b.size.y, 0);
            var m = go.AddComponent<SpriteRenderer>();
            m.sprite = _sr.sprite;
            m.flipY = true;
            m.sortingOrder = _sr.sortingOrder;
            m.sharedMaterial = _sr.sharedMaterial;
            // The copy is upside down, so lamps and doorways would stand on their heads: a short dark fade
            // from the painting's last strip of floor covers it.
            var fade = new GameObject("backdrop-fade");
            fade.transform.SetParent(transform, false);
            var f = fade.AddComponent<SpriteRenderer>();
            f.sprite = Art.S(Art.FadeDownTex);
            f.color = new Color(0.02f, 0.02f, 0.04f, 0.85f);
            f.sortingOrder = _sr.sortingOrder + 1;
            var fb = f.sprite.bounds.size;
            const float above = 0.03f, tall = 0.3f;
            fade.transform.localScale = new Vector3(b.size.x * 1.02f / fb.x, b.size.y * tall / fb.y, 1);
            fade.transform.localPosition = new Vector3(0, -b.size.y * (0.5f + tall * 0.5f - above), 0);
        }

        /// <summary>
        /// Where the painting goes, in screen heights with 0 at the bottom of the screen: x is its height,
        /// y its bottom edge. It always covers the screen's width and top; it is raised by up to MaxLift and
        /// then zoomed (up to MaxZoom) until its floor line is FloorMargin above feetY, the viewport height
        /// of the farthest feet (FarthestFeet). With room to spare it stays centred as before.
        /// </summary>
        public static Vector2 Place(float screenAspect, float paintingAspect, float floor, float feetY)
        {
            float target = feetY + FloorMargin, below = Mathf.Max(0.01f, 1 - floor);
            float cover = Mathf.Max(1f, screenAspect / Mathf.Max(0.01f, paintingAspect));
            float h = Mathf.Max(cover, Mathf.Min((target - MaxLift) / below, MaxZoom));
            float bottom = Mathf.Clamp(Mathf.Max((1 - h) * 0.5f, target - h * below), 1 - h, MaxLift);
            return new Vector2(h, bottom);
        }

        /// <summary>How far in front of the camera the fighters stand, on average.</summary>
        static float FightersDepth(Transform cam)
        {
            var feet = Live ?? FeetPoints;
            float sum = 0;
            for (int i = 0; i < feet.Count; i++) sum += Vector3.Dot(feet[i] - cam.position, cam.forward);
            return feet.Count > 0 ? Mathf.Max(4f, sum / feet.Count) : 12f;
        }

        void LateUpdate()
        {
            var cam = App.I != null ? App.I.Cam : Camera.main;
            if (cam == null || _sr == null || _sr.sprite == null) return;
            var t = cam.transform;
            float fh = 2f * Distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var size = _sr.sprite.bounds.size;
            // Laid out from where the camera rests, not from where a shake has pushed it, so the floor line holds still.
            var shake = App.I != null ? App.I.Shake : Vector3.zero;
            var shaken = t.position;
            t.position = shaken - t.rotation * shake;
            float feet = FarthestFeet(cam);
            float depth = FightersDepth(t);
            t.position = shaken;
            var p = Place(cam.aspect, size.x / size.y, Floor, feet);
            float floorLine = p.y + p.x * (1 - Floor);
            p = new Vector2(p.x * (1 + ShakeRoom), floorLine - p.x * (1 + ShakeRoom) * (1 - Floor));
            // The fighters slide across the screen by shake / depth. Slide the painting by the same amount,
            // or they skate over a floor that stands still.
            float k0 = Distance / depth, down = Mathf.Min(ShakeMax, ShakeRoom * p.x * Floor / (1 + ShakeRoom));
            var slide = new Vector2(Mathf.Clamp(-shake.x * k0, -ShakeMax * fh * cam.aspect, ShakeMax * fh * cam.aspect),
                Mathf.Clamp(-shake.y * k0, -down * fh, ShakeMax * fh));
            // A hair over, so no seam shows at the screen's edges.
            float k = p.x * fh / size.y * 1.004f;
            float centre = (p.y + p.x * 0.5f - 0.5f) * fh;
            transform.SetPositionAndRotation(t.position + t.forward * Distance + t.up * (centre + slide.y) + t.right * slide.x, t.rotation);
            transform.localScale = new Vector3(k, k, 1);
        }
    }
}
