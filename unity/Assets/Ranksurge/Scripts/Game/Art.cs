using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Loads the painted art from Resources/Art and generates everything else in code:
    /// effect textures (glow, ring, spark, slash, chain, hex), UI shapes, crystalline Echo monsters
    /// for districts without painted art, and stand-in busts for hunters without art.
    /// </summary>
    public static class Art
    {
        public const float PixelsPerUnit = 100f;
        static readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        // ---------- painted art ----------

        public static Texture2D Tex(string name)
        {
            if (_tex.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Art/" + name);
            _tex[name] = t;
            return t;
        }

        /// <summary>
        /// Drops the lists' hold on paintings read from the build, so Unity can free the ones no screen shows. The
        /// next use reads them again. Art made in code (shapes, round portraits) stays: making it again is slower.
        /// </summary>
        public static void ForgetPainted()
        {
            foreach (var key in _tex.Keys.Where(k => !k.StartsWith("gen:")).ToList()) _tex.Remove(key);
            // Painted() keys end in "@pivot"; sprites of made textures are "tex:..." or a plain name.
            foreach (var key in _sprites.Keys.Where(k => k.Contains("@") && !k.StartsWith("tex:")).ToList()) _sprites.Remove(key);
        }

        public static Sprite Painted(string name, float pivotY = 0.5f)
        {
            string key = name + "@" + pivotY;
            if (_sprites.TryGetValue(key, out var s)) return s;
            var t = Tex(name);
            s = t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _sprites[key] = s;
            return s;
        }

        /// <summary>
        /// True when the hunter has a source portrait in Resources/Art. One-image convention
        /// (plans/2026-12-18-fullbody-portraits-one-image.md): the cut-in is the ONLY portrait file; the round
        /// card portrait and the awakened look are derived from it in code below, so no -round or -awakened
        /// files exist any more.
        /// </summary>
        static bool HasPaintedArt(string name) => Tex(name + "-cutin") != null;

        /// <summary>
        /// The look the player picked for a hunter they own ("" for the base look, "awakened" at 6 stars; skins
        /// plug in the same way later). Set by App; rival teams pass "" so they never wear the player's looks.
        /// </summary>
        public static Func<string, string> LookOf = _ => "";

        /// <summary>
        /// Art name for a hunter in a look. The awakened look is the base portrait plus a code-drawn gold
        /// treatment, so it resolves to the base name; any other look resolves to its own painted art when
        /// that exists ("haru-&lt;look&gt;"), otherwise the base name.
        /// </summary>
        static string ArtName(string hunterId, string look)
        {
            look = look ?? LookOf(hunterId) ?? "";
            if (look == "" || look == Ascension.AwakenedLook) return hunterId;
            return HasPaintedArt(hunterId + "-" + look) ? hunterId + "-" + look : hunterId;
        }

        static bool IsAwakened(string hunterId, string look) => (look ?? LookOf(hunterId) ?? "") == Ascension.AwakenedLook;

        /// <summary>
        /// The hunter's one source portrait (full length), used on the battlefield and in cut-ins. Pivot at
        /// the bottom. The awakened look is this same portrait with the gold grade applied in code.
        /// </summary>
        public static Sprite HeroBody(string hunterId, string look = null)
        {
            var name = ArtName(hunterId, look);
            if (!HasPaintedArt(name)) return Cached("bust-" + hunterId, () => MakeBust(hunterId), 0f);
            return IsAwakened(hunterId, look)
                ? Cached("body-" + name + "-awakened", () => GradeAwakened(Tex(name + "-cutin")), 0f)
                : Painted(name + "-cutin", 0f);
        }

        /// <summary>
        /// Round card portrait, cropped from the one source portrait at runtime (the framing of
        /// tools/art/frame_rounds.py: eyes 35% from the top of the circle, eye-to-chin 18% of its width, the
        /// same for everyone). The awakened look adds the gold grade and ring. Hunters without painted art
        /// keep the drawn round. The round is cut from the resolved portrait (Kai's rank S card from
        /// kai-s-cutin, a skin from its own art), cached per portrait.
        /// </summary>
        public static Sprite HeroRound(string hunterId, string look = null)
        {
            var name = ArtName(hunterId, look);
            if (!HasPaintedArt(name)) return Cached("round-" + hunterId, () => MakeRound(hunterId));
            return IsAwakened(hunterId, look)
                ? Cached("pround-" + name + "-awakened", () => AwakenedRound(name))
                : Cached("pround-" + name, () => MakePaintedRound(name));
        }

        /// <summary>
        /// A creature's full body. Painted art imported with tools/art/import_art.py wins: "&lt;id&gt;-boss" for a boss,
        /// "monster-&lt;id&gt;" otherwise. Each falls back to the other (the wolf has only boss art), then the drawn crystal creature.
        /// </summary>
        public static Sprite MonsterBody(string monsterId, bool boss)
        {
            var painted = boss
                ? Painted(monsterId + "-boss", 0f) ?? Painted("monster-" + monsterId, 0f)
                : Painted("monster-" + monsterId, 0f) ?? Painted(monsterId + "-boss", 0f);
            return painted ?? Cached("crystal-" + monsterId, () => MakeCrystalMonster(monsterId), 0f);
        }

        /// <summary>A creature's round badge, drawn from its body art (there are no painted round files any more).</summary>
        public static Sprite MonsterRound(string monsterId, bool boss) =>
            Cached("mround-" + monsterId + boss, () => MakeMonsterRound(monsterId, boss));

        /// <summary>A boss's cut-in: "&lt;id&gt;-boss-cutin" when painted, otherwise the boss body.</summary>
        public static Sprite BossCutin(string monsterId) =>
            Painted(monsterId + "-boss-cutin", 0f) ?? MonsterBody(monsterId, true);

        /// <summary>
        /// Backdrop for the menu screens: the stage 1 painting of the newest district the player has reached
        /// ("Backdrops/backdrop-&lt;district id&gt;-1"), stepping back to the last district that has one, and the Old Market in the end.
        /// </summary>
        public static string MenuBackdrop(PlayerSave s)
        {
            int d = s == null ? 0 : Mathf.Clamp(s.cleared / GameData.BreachesPerDistrict, 0, GameData.Districts.Length - 1);
            for (; d > 0; d--)
            {
                var name = StageBackdrop(GameData.Districts[d].id, 0);
                if (Tex(name) != null) return name;
            }
            return StageBackdrop(GameData.Districts[0].id, 0);
        }

        /// <summary>Painted battle backdrop for breach index b (0-3) of a district; stage b+1, stage 4 is the boss.</summary>
        public static string StageBackdrop(string district, int breach) =>
            "Backdrops/backdrop-" + district + "-" + (Mathf.Clamp(breach, 0, GameData.BreachesPerDistrict - 1) + 1);

        /// <summary>The paintings' usual floor line, for a backdrop with no measured one.</summary>
        public const float DefaultFloor = 0.62f;

        // How far down each battle backdrop (0 top, 1 bottom) its flat, open floor starts across the middle of
        // the painting, past ledges, steps, walls and railings. Re-measured on 2026-12-15 from an overlay grid of
        // every painting (plans/2026-12-15-battle-floor-fit.md); the 2026-12-14 lines sat on some ledges' tops.
        // The battle raises or zooms the painting until this line sits above the farthest fighter's feet, so
        // every fighter stands on the open floor.
        static readonly Dictionary<string, float> _floors = new Dictionary<string, float>
        {
            ["old-market-1"] = 0.56f, ["old-market-2"] = 0.61f, ["old-market-3"] = 0.67f, ["old-market-4"] = 0.65f,
            ["harbor-7-1"] = 0.66f, ["harbor-7-2"] = 0.56f, ["harbor-7-3"] = 0.52f, ["harbor-7-4"] = 0.51f,
            ["subway-9-1"] = 0.66f, ["subway-9-2"] = 0.69f, ["subway-9-3"] = 0.74f, ["subway-9-4"] = 0.70f,
            ["skyline-1"] = 0.71f, ["skyline-2"] = 0.67f, ["skyline-3"] = 0.74f, ["skyline-4"] = 0.73f,
            ["red-spire-1"] = 0.56f, ["red-spire-2"] = 0.68f, ["red-spire-3"] = 0.53f, ["red-spire-4"] = 0.63f,
            ["rift-core-1"] = 0.74f, ["rift-core-2"] = 0.74f, ["rift-core-3"] = 0.53f, ["rift-core-4"] = 0.67f,
            ["hollow-sun-1"] = 0.60f, ["hollow-sun-2"] = 0.61f, ["hollow-sun-3"] = 0.60f, ["hollow-sun-4"] = 0.655f,
        };

        static string FloorKey(string backdrop)
        {
            if (string.IsNullOrEmpty(backdrop)) return "";
            int slash = backdrop.LastIndexOf('/');
            string n = slash >= 0 ? backdrop.Substring(slash + 1) : backdrop;
            return n.StartsWith("backdrop-") ? n.Substring("backdrop-".Length) : n;
        }

        /// <summary>True when the backdrop's floor line has been measured.</summary>
        public static bool HasBackdropFloor(string backdrop) => _floors.ContainsKey(FloorKey(backdrop));

        /// <summary>Where a battle backdrop's open floor starts, as a fraction of its height from the top.</summary>
        public static float BackdropFloor(string backdrop) => _floors.TryGetValue(FloorKey(backdrop), out var f) ? f : DefaultFloor;

        /// <summary>Painted route map of a district ("Maps/map-&lt;id&gt;"), or the Kaelport world map for "kaelport".</summary>
        public static string MapArt(string id) => "Maps/map-" + id;

        /// <summary>Round badge for a status effect (tools/portraits/status_icons.py), or a plain disc if it is missing.</summary>
        public static Sprite StatusIcon(StatusId id) => Icons.Status(id) ?? Painted("status-" + id.ToString().ToLowerInvariant()) ?? Circle;

        public static Sprite UnitBody(UnitDefView u) => u.isHunter ? HeroBody(u.defId, u.look) : MonsterBody(u.defId, u.boss);
        public static Sprite UnitRound(UnitDefView u) => u.isHunter ? HeroRound(u.defId, u.look) : MonsterRound(u.defId, u.boss);

        // ---------- generated effect textures ----------

        public static Texture2D GlowTex => CachedTex("glow", () => Alpha(128, 128, (x, y) => { float r = Len(x, y); return Mathf.Pow(Mathf.Clamp01(1 - r), 2.2f); }));
        public static Texture2D SoftDotTex => CachedTex("softdot", () => Alpha(64, 64, (x, y) => Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.55f, 1f, Len(x, y)))));
        public static Texture2D RingTex => CachedTex("ring", () => Alpha(256, 256, (x, y) => { float r = Len(x, y); return Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.07f, 2)); }));
        /// <summary>The target mark: a thin crescent along the front (lower) half of a circle, thickest in the
        /// middle and tapering to nothing at the sides, with a faint halo. Its outer edge is at TargetArcEdge.</summary>
        public static Texture2D TargetArcTex => CachedTex("target-arc", () => Alpha(256, 256, (x, y) =>
        {
            float r = Len(x, y);
            if (y >= 0 || r < 0.01f) return 0;
            float front = -y / r, width = 0.13f * front, mid = TargetArcEdge - width * 0.5f;
            float line = Mathf.Clamp01((width * 0.5f - Mathf.Abs(r - mid)) / 0.02f + 0.5f) * Mathf.Clamp01(front * 5f);
            float halo = 0.22f * front * Mathf.Exp(-Mathf.Pow((r - mid) / 0.09f, 2));
            return Mathf.Max(line, halo) * Mathf.Clamp01((1 - r) * 12f);
        }));
        public const float TargetArcEdge = 0.84f;
        public static Texture2D SparkTex => CachedTex("spark", () => Alpha(128, 32, (x, y) => Mathf.Exp(-y * y * 9f) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(x)), 1.5f)));
        public static Texture2D BeamTex => CachedTex("beam", () => Alpha(32, 64, (x, y) => Mathf.Exp(-y * y * 6f) + 0.6f * Mathf.Exp(-y * y * 60f)));
        public static Texture2D ShardTex => CachedTex("shard", () => Alpha(64, 64, (x, y) => Mathf.Clamp01((1 - (Mathf.Abs(x) * 2.2f + Mathf.Abs(y))) * 4f)));
        public static Texture2D PetalTex => CachedTex("petal", () => Alpha(64, 64, (x, y) => { float d = x * x / 0.8f + y * y / 0.25f; return Mathf.Clamp01((1 - d) * 3f); }));
        public static Texture2D PlusTex => CachedTex("plus", () => Alpha(64, 64, (x, y) => (Mathf.Abs(x) < 0.22f && Mathf.Abs(y) < 0.8f) || (Mathf.Abs(y) < 0.22f && Mathf.Abs(x) < 0.8f) ? 1f : 0f));
        public static Texture2D SmokeTex => CachedTex("smoke", () => Alpha(128, 128, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - Len(x, y)), 1.4f) * (0.55f + 0.45f * Noise01(x * 3.1f + 7, y * 3.1f + 3))));

        /// <summary>Crescent sweep for blade hits. Bright leading edge, fading tail.</summary>
        public static Texture2D SlashTex => CachedTex("slash", () => Alpha(256, 256, (x, y) =>
        {
            float r = Len(x, y), ang = Mathf.Atan2(y, x); // -pi..pi
            float t = Mathf.InverseLerp(-2.4f, 1.2f, ang);
            if (t <= 0 || t >= 1) return 0;
            float width = 0.02f + 0.16f * Mathf.Sin(t * Mathf.PI);
            float band = Mathf.Exp(-Mathf.Pow((r - 0.72f) / width, 2));
            return band * Mathf.Pow(t, 0.7f);
        }));

        /// <summary>Hexagon cell outline, tiled for shields.</summary>
        public static Texture2D HexTex => CachedTex("hex", () => Alpha(256, 256, (x, y) =>
        {
            float r = Len(x, y);
            if (r > 1) return 0;
            // Distance to a hexagon edge in a 6-cell honeycomb.
            float best = 9;
            for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
            {
                float cx = (i + (j & 1) * 0.5f) * 0.42f, cy = j * 0.364f;
                float d = HexDist(x - cx, y - cy, 0.21f);
                best = Mathf.Min(best, Mathf.Abs(d));
            }
            float line = Mathf.Exp(-best * best * 4000f);
            float rim = Mathf.Exp(-Mathf.Pow((r - 0.95f) / 0.05f, 2));
            return Mathf.Clamp01(line * 0.9f + rim + 0.12f) * Mathf.SmoothStep(0, 1, (1 - r) * 8f);
        }));

        /// <summary>One chain link, tiled along a LineRenderer (u runs along the chain).</summary>
        public static Texture2D ChainTex => CachedTex("chain", () =>
        {
            var t = Alpha(64, 32, (x, y) =>
            {
                // Two interlocking ovals per tile, one seen face-on, one edge-on.
                float a = Mathf.Abs(Mathf.Sqrt(Sq((x + 0.45f) / 0.55f) + Sq(y / 0.75f)) - 1f) < 0.22f ? 1 : 0;
                float b = Mathf.Abs(x - 0.55f) < 0.38f && Mathf.Abs(y) < 0.18f ? 1 : 0;
                return Mathf.Max(a, b * 0.85f);
            });
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        });

        public static Texture2D NoiseTex => CachedTex("noise", () =>
        {
            var t = Paint(128, 128, (x, y) => { float n = Noise01(x * 4 + 11, y * 4 + 5) * 0.65f + Noise01(x * 11, y * 11) * 0.35f; return new Color(n, n, n, 1); });
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        });

        /// <summary>Jagged lightning strip, generated once and offset per bolt.</summary>
        public static Texture2D BoltTex => CachedTex("bolt", () =>
        {
            var t = Alpha(256, 32, (x, y) =>
            {
                float path = (Noise01(x * 6 + 1, 0.3f) - 0.5f) * 0.9f + (Noise01(x * 23 + 9, 0.7f) - 0.5f) * 0.35f;
                float d = Mathf.Abs(y - path);
                return Mathf.Exp(-d * d * 300f) + 0.35f * Mathf.Exp(-d * d * 18f);
            });
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        });

        public static Sprite S(Texture2D t) => SpriteFor(t, 0.5f);

        static Sprite SpriteFor(Texture2D t, float pivotY)
        {
            string key = "tex:" + t.GetInstanceID() + "@" + pivotY;
            if (_sprites.TryGetValue(key, out var s)) return s;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), Mathf.Max(t.width, t.height), 0, SpriteMeshType.FullRect);
            _sprites[key] = s; // 1 world unit wide
            return s;
        }

        // ---------- UI shapes ----------

        /// <summary>Rounded rectangle, 9-sliced (radius 24 px at 1x).</summary>
        public static Sprite Rounded => CachedSliced("rounded", 64, 24, (x, y, w, h) => RoundRectAlpha(x, y, w, h, 24, 1.5f));
        public static Sprite RoundedOutline => CachedSliced("rounded-outline", 64, 24, (x, y, w, h) =>
        {
            float outer = RoundRectAlpha(x, y, w, h, 24, 1.5f), inner = RoundRectAlpha(x - 4, y - 4, w - 8, h - 8, 20, 1.5f, 4);
            return Mathf.Clamp01(outer - inner);
        });
        // Moonlit Glass shapes (plan 1.8). White alpha only, tinted by the Image colour.

        /// <summary>Glass card: rounded rectangle, radius 28 px at 1x, 9-sliced.</summary>
        public static Sprite Glass => CachedSliced("glass", 96, 36, (x, y, w, h) => RoundRectAlpha(x, y, w, h, 28, 1.5f));
        /// <summary>The thin edge drawn over a glass card, with a brighter top highlight.</summary>
        public static Sprite GlassEdge => CachedSliced("glass-edge", 96, 36, (x, y, w, h) =>
        {
            float outer = RoundRectAlpha(x, y, w, h, 28, 1.5f), inner = RoundRectAlpha(x - 2, y - 2, w - 4, h - 4, 26, 1.5f, 2);
            float top = y >= h - 4 ? 0.35f : 0f; // a faint lit top edge
            return Mathf.Clamp01(outer - inner + top * outer);
        });
        /// <summary>Full pill (round ends), 9-sliced so it stretches to any width.</summary>
        public static Sprite Pill => CachedSliced("pill", 128, 63, (x, y, w, h) => RoundRectAlpha(x, y, w, h, 64, 1.5f));
        /// <summary>Outline of a pill, for glass buttons.</summary>
        public static Sprite PillEdge => CachedSliced("pill-edge", 128, 63, (x, y, w, h) =>
        {
            float outer = RoundRectAlpha(x, y, w, h, 64, 1.5f), inner = RoundRectAlpha(x - 3, y - 3, w - 6, h - 6, 61, 1.5f, 3);
            return Mathf.Clamp01(outer - inner);
        });
        /// <summary>Pill that fades from opaque at the top to clear at the bottom: the gold button's light.</summary>
        public static Sprite PillShine => CachedSliced("pill-shine", 128, 63, (x, y, w, h) => RoundRectAlpha(x, y, w, h, 64, 1.5f) * Mathf.SmoothStep(0, 1, (y + 0.5f) / h));

        /// <summary>Angled "blade" panel: cut corners, used for buttons and banners.</summary>
        public static Sprite Blade => CachedSliced("blade", 64, 20, (x, y, w, h) =>
        {
            float cut = 18;
            float a = 1;
            if (x + (h - 1 - y) < cut) a = 0; // top-left corner
            if ((w - 1 - x) + y < cut) a = 0; // bottom-right corner
            return a;
        });
        // Rift shapes (plans/2026-12-24-team-and-gear-build.md): the cut corner, the torn button and the torn edge between art and panel.

        /// <summary>A box with its lower right corner cut off, 9-sliced. The cut is 33 px at 1x.</summary>
        public static Sprite Cut => CachedSliced("cut", 96, 40, (x, y, w, h) => Mathf.Clamp01(((w - 1 - x) + y - 33) * 0.7f + 0.5f));
        /// <summary>The main button's torn ticket. Stretched, not sliced.</summary>
        public static Sprite Torn => Cached("torn", () => Alpha(1024, 192, (x, y) =>
        {
            float u = (x + 1) * 50, v = (1 - y) * 50; // percent from the left and from the top
            float left = Along(v, 0, 2f, 14, 1f, 28, 2.6f, 52, 0.3f, 70, 1.6f, 100, 0f), right = Along(v, 0, 100f, 24, 97.5f, 41, 99.2f, 66, 96f, 82, 98.4f, 100, 95f);
            return Mathf.Clamp01((u - left) * 10.24f) * Mathf.Clamp01((right - u) * 10.24f);
        }));
        /// <summary>The jagged top of a lower panel, 1080 x 56.</summary>
        public static Sprite TornEdge => Cached("torn-edge", () => Alpha(1080, 56, (x, y) =>
        {
            float top = Along((x + 1) * 50, 0, 39f, 7, 11f, 15, 42f, 24, 19f, 31, 50f, 42, 8f, 50, 36f, 58, 17f, 69, 53f, 77, 22f, 88, 44f, 95, 14f, 100, 39f);
            return Mathf.Clamp01((1 - y) * 28 - top + 0.5f);
        }));
        // The rip in the sky on Home: its top and bottom edges, as (percent across, percent down) pairs.
        static float TearTop(float u) => Along(u, 0, 60f, 8, 47f, 14, 54f, 25, 27f, 33, 35f, 46, 7f, 55, 18f, 69, 2f, 78, 20f, 89, 13f, 100, 29f);
        static float TearEnd(float u) => Along(u, 0, 70f, 10, 80f, 21, 75f, 30, 93f, 43, 85f, 53, 98f, 66, 71f, 75, 80f, 86, 48f, 92, 55f, 100, 47f);
        static float InTear(float x, float y) { float u = (x + 1) * 50, v = (1 - y) * 50; return Mathf.Min(v - TearTop(u), TearEnd(u) - v); }
        /// <summary>The shape of the rip, to cut a picture with (a Mask).</summary>
        public static Sprite Tear => Cached("tear", () => Alpha(512, 320, (x, y) => Mathf.Clamp01(InTear(x, y) * 2f)));
        /// <summary>Its burning edge, drawn over the cut.</summary>
        public static Sprite TearRim => Cached("tear-rim", () => Alpha(512, 320, (x, y) => { float d = InTear(x, y); return Mathf.Clamp01(d * 1.6f + 1f) * Mathf.Clamp01((2.6f - d) * 0.9f); }));
        // A paper lantern without its caps, fullest in the middle: 0 at the edge, more inside.
        static float InLantern(float x, float y) => 1 - Mathf.Pow(Mathf.Pow(Mathf.Abs(x) / (0.97f - 0.3f * y * y), 6f) + Mathf.Pow(Mathf.Abs(y) / 0.97f, 10f), 0.16f);
        public static Sprite Lantern => Cached("lantern", () => Alpha(128, 160, (x, y) => Mathf.Clamp01(InLantern(x, y) * 50f)));
        public static Sprite LanternRim => Cached("lantern-rim", () => Alpha(128, 160, (x, y) => { float d = InLantern(x, y); return Mathf.Clamp01(d * 50f) * Mathf.Clamp01((0.075f - d) * 50f); }));
        /// <summary>The ribs of the lantern's frame, drawn over the paper.</summary>
        public static Sprite LanternRibs => Cached("lantern-ribs", () => Alpha(128, 160, (x, y) => { float r = Mathf.Abs(Mathf.Repeat((y + 0.07f * x * x + 1) * 3f, 1) - 0.5f); return Mathf.Clamp01(InLantern(x, y) * 50f) * Mathf.Clamp01((0.06f - r) * 24f); }));
        /// <summary>Solid at the edge, clear inside: melts a picture's border away. Sliced.</summary>
        public static Sprite EdgeFade => CachedSliced("edge-fade", 128, 60, (x, y, w, h) => { float d = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y)) / 58f, k = Mathf.Clamp01(1 - d); return k * k * (3 - 2 * k); });
        /// <summary>A slack cord from the top left to the bottom right. Flip it for the other way.</summary>
        public static Sprite Cord => Cached("cord", () => Alpha(128, 128, (x, y) => Mathf.Clamp01((0.1f - Mathf.Abs(x + y + 0.28f * (1 - x * x))) * 26f)));
        /// <summary>A small up arrow: a better piece.</summary>
        public static Sprite Up => Cached("up", () => Alpha(64, 64, (x, y) => Mathf.Clamp01((0.8f - y - Mathf.Abs(x) * 1.7f) * 16f) * Mathf.Clamp01((y + 0.75f) * 32f)));

        /// <summary>The height of a zigzag at <paramref name="at"/>, from (place, height) pairs in order.</summary>
        static float Along(float at, params float[] p)
        {
            for (int i = 2; i < p.Length; i += 2)
                if (at <= p[i]) return Mathf.Lerp(p[i - 1], p[i + 1], Mathf.InverseLerp(p[i - 2], p[i], at));
            return p[p.Length - 1];
        }

        public static Sprite Circle => Cached("circle", () => Alpha(128, 128, (x, y) => Mathf.Clamp01((1 - Len(x, y)) * 64f)));
        public static Sprite CircleRing => Cached("circle-ring", () => Alpha(128, 128, (x, y) => { float r = Len(x, y); return Mathf.Clamp01((1 - r) * 64f) * Mathf.Clamp01((r - 0.86f) * 64f); }));
        public static Sprite Glow => Cached("glow-sprite", () => GlowTex);
        public static Sprite Diamond => Cached("diamond", () => Alpha(64, 64, (x, y) => Mathf.Clamp01((1 - Mathf.Abs(x) - Mathf.Abs(y)) * 32f)));
        public static Sprite GradientV => Cached("gradient-v", () => Alpha(4, 128, (x, y) => (y + 1) * 0.5f));
        public static Sprite Pixel => Cached("pixel", () => Alpha(4, 4, (x, y) => 1));

        /// <summary>Diagonal speed lines for ultimate cut-ins.</summary>
        public static Sprite SpeedLines => Cached("speed", () =>
        {
            var rnd = new System.Random(5);
            var rows = new float[64];
            for (int i = 0; i < rows.Length; i++) rows[i] = rnd.NextDouble() < 0.35 ? (float)rnd.NextDouble() : 0;
            return Alpha(512, 256, (x, y) =>
            {
                int row = Mathf.Clamp((int)((y + 1) * 32), 0, 63);
                float fade = Mathf.Clamp01(1 - Mathf.Abs(x)) * 1.2f;
                return rows[row] * fade;
            });
        });

        // ---------- materials ----------

        static Material _add, _sprite;
        public static Material Additive => _add != null ? _add : (_add = NewMat("Ranksurge/Additive", "Sprites/Default"));
        /// <summary>The same glow, hidden behind whatever stands in front of it: for rings on the ground.</summary>
        public static Material AdditiveGround
        {
            get
            {
                if (_addGround != null) return _addGround;
                _addGround = new Material(Additive) { name = "additive-ground" };
                if (_addGround.HasProperty("_ZTest")) _addGround.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                return _addGround;
            }
        }
        static Material _addGround;
        public static Material SpriteFx => _sprite != null ? _sprite : (_sprite = NewMat("Ranksurge/SpriteFx", "Sprites/Default"));

        static Material NewMat(string shader, string fallback)
        {
            var sh = Shader.Find(shader);
            if (sh == null) sh = Shader.Find(fallback);
            var m = new Material(sh) { name = shader };
            if (m.HasProperty("_NoiseTex")) m.SetTexture("_NoiseTex", NoiseTex);
            return m;
        }

        public static Material AdditiveWith(Texture2D tex)
        {
            string key = "mat:" + tex.GetInstanceID();
            if (_mats.TryGetValue(key, out var m)) return m;
            m = new Material(Additive) { mainTexture = tex };
            _mats[key] = m;
            return m;
        }
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        // ---------- procedural characters ----------

        static Texture2D MakeBust(string hunterId)
        {
            var h = GameData.Hunters[hunterId];
            var glow = Palette.Hex(h.glow);
            const int W = 512, H = 600;
            var mask = new float[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                float head = Ellipse(u - 0.5f, v - 0.70f, 0.115f, 0.135f);
                float hair = Ellipse(u - 0.5f, v - 0.74f, 0.135f, 0.13f);
                float neck = Mathf.Abs(u - 0.5f) < 0.05f && v > 0.5f && v < 0.62f ? 1 : 0;
                float sh = v < 0.55f ? Ellipse(u - 0.5f, v - 0.10f, 0.40f - (0.55f - v) * 0.02f, 0.48f) : 0;
                mask[y * W + x] = Mathf.Max(Mathf.Max(head, hair), Mathf.Max(neck, sh));
            }
            AddWeapon(mask, W, H, h.weapon);
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float m = mask[y * W + x];
                if (m <= 0) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                // Rim light from the upper left, glow colour from below (surge-lit).
                float rim = Mathf.Clamp01(m - Sample(mask, W, H, x + 6, y - 6));
                float under = Mathf.Clamp01(1 - y / (float)H * 1.6f);
                var c = Color.Lerp(Palette.Slate * 0.7f, Palette.VoidCarbon, y / (float)H);
                c = Color.Lerp(c, glow * 0.55f, under * 0.45f);
                c = Color.Lerp(c, glow, rim * 0.9f);
                c.a = m * Mathf.Clamp01(y / (H * 0.08f));
                px[y * W + x] = c;
            }
            // Eyes: two small glow points.
            Dot(px, W, H, (int)(W * 0.455f), (int)(H * 0.70f), 6, glow);
            Dot(px, W, H, (int)(W * 0.545f), (int)(H * 0.70f), 6, glow);
            t.SetPixels32(px);
            return Finish(t, keepReadable: true); // HeroRound samples this texture.
        }

        static void AddWeapon(float[] mask, int W, int H, string weapon)
        {
            string w = (weapon ?? "").ToLowerInvariant();
            Func<float, float, float> shape;
            if (w.Contains("bow")) shape = (u, v) => Mathf.Abs(Len((u - 0.12f) / 0.55f, (v - 0.45f) / 0.55f) - 0.9f) < 0.025f && u > 0.15f ? 1 : 0;
            else if (w.Contains("shield")) shape = (u, v) => HexDist(u - 0.78f, v - 0.28f, 0.2f) < 0 ? 1 : 0;
            else if (w.Contains("gauntlet")) shape = (u, v) => Mathf.Max(Ellipse(u - 0.2f, v - 0.18f, 0.09f, 0.08f), Ellipse(u - 0.8f, v - 0.18f, 0.09f, 0.08f));
            else // blades, staffs and lances: a long diagonal behind the shoulder
            {
                float thick = w.Contains("staff") || w.Contains("lance") ? 0.018f : 0.012f;
                shape = (u, v) => { float d = Mathf.Abs((u - 0.15f) * 0.8f - (v - 0.05f) * 0.6f); return d < thick && v > 0.05f && v < 0.98f ? 1 : 0; };
            }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float s = shape(x / (float)W, y / (float)H);
                if (s > 0) mask[y * W + x] = Mathf.Max(mask[y * W + x], s);
            }
        }

        static Texture2D MakeRound(string hunterId)
        {
            var h = GameData.Hunters[hunterId];
            var glow = Palette.Hex(h.glow);
            var bust = (Texture2D)HeroBody(hunterId).texture;
            bool readable = bust.isReadable; // An unreadable bust would throw and break every screen that shows this portrait.
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Len(u, v);
                float a = Mathf.Clamp01((1 - r) * S * 0.5f);
                var bg = Color.Lerp(glow * 0.6f, Palette.VoidCarbon, Mathf.Clamp01(r * 0.9f + (v + 1) * 0.15f));
                // Sample the bust's head and shoulders.
                float bu = 0.5f + u * 0.42f, bv = 0.56f + v * 0.36f;
                var b = readable ? bust.GetPixelBilinear(bu, bv) : Color.clear;
                var c = Color.Lerp(bg, b, b.a);
                c.a = a;
                px[y * S + x] = c;
            }
            t.SetPixels32(px);
            return Finish(t);
        }

        static Texture2D MakeMonsterRound(string monsterId, bool boss)
        {
            var body = MonsterBody(monsterId, boss);
            var glow = Palette.Hex(GameData.Monsters[monsterId].glow);
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            // A square of the card's upper part, in pixels: shares of width and height squash a card that isn't square.
            float half = Mathf.Min(body.texture.width * 0.45f, body.texture.height * 0.36f);
            float hu = half / body.texture.width, hv = half / body.texture.height;
            var crop = CropPixels(body.texture, new Rect(0.5f - hu, 0.98f - 2 * hv, 2 * hu, 2 * hv), S);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Len(u, v);
                float a = Mathf.Clamp01((1 - r) * S * 0.5f);
                var bg = Color.Lerp(glow * 0.45f, Palette.VoidCarbon, Mathf.Clamp01(r));
                Color b = crop[y * S + x];
                var c = Color.Lerp(bg, b, b.a);
                c.a = a;
                px[y * S + x] = c;
            }
            t.SetPixels32(px);
            return Finish(t);
        }

        // ---------- one-image derivations ----------
        // Every character ships ONE source portrait (the full-length <id>-cutin.png). The round card portrait
        // and the awakened look are derived from it here — ports of tools/art/frame_rounds.py and
        // tools/portraits/awaken.py, which used to bake them into files. See
        // plans/2026-12-18-fullbody-portraits-one-image.md. Adding a hunter takes the one image plus a
        // framing entry below (eyes + chin, measured on the portrait).

        struct Framing
        {
            public float EyeX, EyeY, ChinY; // fractions of the portrait's width / height, top-down
            public Framing(float x, float y, float chin) { EyeX = x; EyeY = y; ChinY = chin; }
        }

        // Ported from tools/art/framing.json; the portraits replaced on 2026-12-18 were re-measured on the
        // new full-length files (proof renders in the PR). Portraits with no entry use the default face box.
        static readonly Dictionary<string, Framing> _framing = new Dictionary<string, Framing>
        {
            // The 2026-12-20 hunters, measured on their full-length portraits (plans/2026-12-20-new-hunters-join.md).
            { "liv", new Framing(0.5000f, 0.2387f, 0.2804f) },
            { "estelle", new Framing(0.5521f, 0.1858f, 0.2335f) },
            { "nikolai", new Framing(0.5058f, 0.1589f, 0.2161f) },
            { "oren", new Framing(0.5035f, 0.1354f, 0.1797f) },
            { "tamsin", new Framing(0.4919f, 0.1710f, 0.2292f) },
            { "isolde", new Framing(0.5220f, 0.1918f, 0.2396f) },
            { "anton", new Framing(0.4861f, 0.1467f, 0.2014f) },
            { "jola", new Framing(0.5602f, 0.1858f, 0.2300f) },
            { "malik", new Framing(0.4884f, 0.1736f, 0.2274f) },
            { "rowan", new Framing(0.4907f, 0.1328f, 0.1866f) },
            { "brix", new Framing(0.5000f, 0.1632f, 0.2135f) },
            { "kiri", new Framing(0.5405f, 0.1780f, 0.2274f) },
            { "noelle", new Framing(0.5069f, 0.1736f, 0.2248f) },
            { "amara", new Framing(0.4993f, 0.1538f, 0.2238f) },
            { "anselm", new Framing(0.5098f, 0.1851f, 0.2678f) },
            { "aya", new Framing(0.4967f, 0.2218f, 0.2751f) },
            { "bao", new Framing(0.5621f, 0.2500f, 0.3389f) },
            { "brigid", new Framing(0.4941f, 0.1820f, 0.2385f) },
            { "calla", new Framing(0.5255f, 0.2322f, 0.3075f) },
            { "coralie", new Framing(0.4980f, 0.2207f, 0.2971f) },
            { "corvin", new Framing(0.4863f, 0.1475f, 0.2165f) },
            { "dex", new Framing(0.4235f, 0.1925f, 0.2678f) },
            { "diego", new Framing(0.4979f, 0.2385f, 0.2950f) },
            { "doha", new Framing(0.5359f, 0.1715f, 0.2385f) },
            { "eira", new Framing(0.4863f, 0.2155f, 0.2887f) },
            { "ezra", new Framing(0.4941f, 0.1684f, 0.2186f) },
            { "haru", new Framing(0.4732f, 0.2406f, 0.3075f) },
            { "hollis", new Framing(0.4941f, 0.2291f, 0.3222f) },
            { "ines", new Framing(0.5059f, 0.2385f, 0.3013f) },
            { "jax", new Framing(0.5035f, 0.1370f, 0.2082f) },
            { "juno", new Framing(0.5203f, 0.2113f, 0.2688f) },
            { "kai", new Framing(0.4853f, 0.1566f, 0.2152f) },
            { "kai-a", new Framing(0.4355f, 0.1423f, 0.1946f) },
            { "kai-b", new Framing(0.4161f, 0.1506f, 0.2061f) },
            { "kai-c", new Framing(0.4313f, 0.1527f, 0.2050f) },
            { "kai-d", new Framing(0.4244f, 0.1402f, 0.1904f) },
            { "kai-s", new Framing(0.4258f, 0.1454f, 0.1998f) },
            { "kofi", new Framing(0.4915f, 0.2343f, 0.2981f) },
            { "lio", new Framing(0.4875f, 0.1956f, 0.2803f) },
            { "lucien", new Framing(0.5137f, 0.1464f, 0.2082f) },
            { "mags", new Framing(0.5229f, 0.2218f, 0.2856f) },
            { "mina", new Framing(0.4810f, 0.1433f, 0.2071f) },
            { "mirelle", new Framing(0.5124f, 0.1883f, 0.2469f) },
            { "nadia", new Framing(0.4876f, 0.2019f, 0.2699f) },
            { "odette", new Framing(0.4719f, 0.2155f, 0.2950f) },
            { "pip", new Framing(0.5150f, 0.2197f, 0.2897f) },
            { "rin", new Framing(0.5090f, 0.1579f, 0.2123f) },
            { "sera", new Framing(0.5146f, 0.1579f, 0.1977f) },
            { "silas", new Framing(0.4837f, 0.2751f, 0.3389f) },
            { "suki", new Framing(0.4549f, 0.2322f, 0.2793f) },
            { "tavita", new Framing(0.4967f, 0.1538f, 0.2322f) },
            { "teo", new Framing(0.4784f, 0.2406f, 0.3211f) },
            { "toma", new Framing(0.4730f, 0.1339f, 0.2082f) },
            { "veyra", new Framing(0.5151f, 0.2019f, 0.2584f) },
            { "wren", new Framing(0.4235f, 0.2678f, 0.3211f) },
            { "yuna", new Framing(0.4979f, 0.1778f, 0.2228f) },
        };

        /// <summary>
        /// A readable copy of an imported texture. Imports are not readable, so sampling one directly would
        /// throw; blit it through a RenderTexture. The copy is temporary: the caller builds its sprite from
        /// it and hands it to <see cref="ReleaseCopy"/>, so full-size portrait copies (about 2.7 MB each) are
        /// not kept in memory for every hunter the player has looked at. Returns the source itself when it is
        /// already readable.
        /// </summary>
        static Texture2D ReadableCopy(Texture2D src)
        {
            if (src == null || src.isReadable) return src;
            var prev = RenderTexture.active; // before the blit, which makes rt the active target
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = src.name, wrapMode = TextureWrapMode.Clamp };
                copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                copy.Apply();
                return copy;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>Frees a copy made by <see cref="ReadableCopy"/> (does nothing when it was the source itself).</summary>
        static void ReleaseCopy(Texture2D copy, Texture2D src)
        {
            if (copy == null || copy == src) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(copy);
            else UnityEngine.Object.DestroyImmediate(copy);
        }

        /// <summary>
        /// The round portrait cropped from the hunter's one source portrait: circle side = eye-to-chin / 0.18,
        /// eyes 35% from the top, circular mask, samples clamped to the portrait's edges (frame_rounds.py).
        /// </summary>
        static Texture2D MakePaintedRound(string hunterId) => Finish(BuildRound(hunterId));

        static Texture2D BuildRound(string hunterId) => BuildRound(Tex(hunterId + "-cutin"), hunterId);

        /// <summary>The round's size in pixels: a little over the largest one on screen (240 of 1080 on a 1440 pixel phone).</summary>
        const int RoundSize = 320;

        /// <summary>Crops the round from a portrait, using <paramref name="hunterId"/>'s eye/chin entry.</summary>
        static Texture2D BuildRound(Texture2D src, string hunterId)
        {
            int w = src.width, h = src.height;
            float eyeX = w * 0.5f, eyeY = h * 0.24f, chinY = eyeY + h * 0.085f;
            if (_framing.TryGetValue(hunterId, out var f)) { eyeX = f.EyeX * w; eyeY = f.EyeY * h; chinY = f.ChinY * h; }
            float side = (chinY - eyeY) / 0.18f;
            float left = eyeX - side * 0.5f, top = eyeY - 0.35f * side; // top-down, like the framing table
            const int S = RoundSize;
            // Measured top-down, but texture rows run bottom-up: the crop's lower edge is top + side.
            var px = CropPixels(src, new Rect(left / w, 1 - (top + side) / h, side / w, side / h), S);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                float a = Mathf.Clamp01((1 - Len(u, v)) * S * 0.5f);
                if (a < 1) { int i = y * S + x; px[i].a = (byte)(px[i].a * a); }
            }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>
        /// The part of a hunter's portrait that shows the face and chest, for a card <paramref name="tall"/> times as high as
        /// it is wide: the portrait's texture and where to read it. False when there is no painted portrait.
        /// </summary>
        public static bool FaceCrop(string hunterId, float tall, out Texture tex, out Rect uv)
        {
            tex = null; uv = new Rect(0, 0, 1, 1);
            var name = ArtName(hunterId, null);
            if (!HasPaintedArt(name)) return false;
            var body = HeroBody(hunterId);
            if (body == null) return false;
            tex = body.texture;
            float w = tex.width, h = tex.height;
            float eyeX = w * 0.5f, eyeY = h * 0.24f, chinY = eyeY + h * 0.085f;
            if (_framing.TryGetValue(name, out var f)) { eyeX = f.EyeX * w; eyeY = f.EyeY * h; chinY = f.ChinY * h; }
            float cw = Mathf.Min((chinY - eyeY) / 0.15f, w), ch = Mathf.Min(cw * tall, h);
            cw = ch / tall;
            float left = Mathf.Clamp(eyeX - cw * 0.5f, 0, w - cw), top = Mathf.Clamp(eyeY - ch * 0.32f, 0, h - ch);
            uv = new Rect(left / w, 1 - (top + ch) / h, cw / w, ch / h);
            return true;
        }

        public const int PrintW = 904, PrintH = 860;

        /// <summary>
        /// A boss's painting as a newspaper picture: grey, light enough to read, and broken into ink dots. Made from the painting
        /// the game already has, so a new district needs nothing extra.
        /// </summary>
        public static Texture2D Newsprint(string monsterId) => CachedTex("newsprint-" + monsterId, () =>
        {
            const int S = 512;
            var src = BossCutin(monsterId).texture;
            // As wide as the painting, a little below its top, where the head is.
            float tall = Mathf.Min(1, (float)PrintH / PrintW * src.width / src.height);
            var from = CropPixels(src, new Rect(0, Mathf.Max(0, 1 - tall - 0.05f), 1, tall), S);
            var grey = new float[S * S];
            var count = new int[256];
            for (int i = 0; i < grey.Length; i++)
            {
                float a = from[i].a / 255f, g = Mathf.Lerp(0.55f, (from[i].r * 0.3f + from[i].g * 0.59f + from[i].b * 0.11f) / 255f, a);
                grey[i] = g; count[(int)(g * 255)]++;
            }
            // Night paintings are nearly black: stretch from the darkest to the brightest that covers any area.
            int lo = 0, hi = 255;
            for (int n = 0; lo < 254 && (n += count[lo]) < grey.Length * 0.02f; lo++) { }
            for (int n = 0; hi > lo + 1 && (n += count[hi]) < grey.Length * 0.02f; hi--) { }
            Color32 ink = new Color32(27, 24, 32, 255), paper = new Color32(217, 213, 209, 255);
            var px = new Color32[PrintW * PrintH];
            const float cell = 7f;
            for (int y = 0; y < PrintH; y++) for (int x = 0; x < PrintW; x++)
            {
                float g = grey[y * S / PrintH * S + x * S / PrintW];
                g = Mathf.Pow(Mathf.Clamp01((g * 255 - lo) / (hi - lo)), 0.55f);
                // Dots on a grid turned 45 degrees: 0 in a dot's middle, 1 between dots.
                float u = (x + y) / cell * 0.7071f, v = (x - y) / cell * 0.7071f;
                float dot = 0.5f - 0.25f * (Mathf.Cos(u * 2 * Mathf.PI) + Mathf.Cos(v * 2 * Mathf.PI));
                // Mostly tone and partly dots, so a face still reads at phone size.
                float light = Mathf.Lerp(g, Mathf.Clamp01((g - dot) * 3.5f + 0.5f), 0.45f);
                px[y * PrintW + x] = Color32.Lerp(ink, paper, light);
            }
            var t = new Texture2D(PrintW, PrintH, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            t.Apply();
            return t;
        });

        /// <summary>
        /// A square piece of a texture as size x size pixels, bottom row first; <paramref name="uv"/> may reach past
        /// the edges, which repeat. Imported art isn't readable, so the graphics chip cuts and scales it and only the
        /// small result is read back, not the whole portrait.
        /// </summary>
        static Color32[] CropPixels(Texture2D src, Rect uv, int size)
        {
            if (src.isReadable)
            {
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                    px[y * size + x] = src.GetPixelBilinear(Mathf.Clamp01(uv.x + (x + 0.5f) / size * uv.width), Mathf.Clamp01(uv.y + (y + 0.5f) / size * uv.height));
                return px;
            }
            var prev = RenderTexture.active;
            var wrap = src.wrapMode;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            var copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                src.wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(src, rt, uv.size, uv.position);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                return copy.GetPixels32();
            }
            finally
            {
                src.wrapMode = wrap;
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                ReleaseCopy(copy, src);
            }
        }

        /// <summary>The awakened round: the normal round plus awaken.py's gold grade, ring and sparkles.</summary>
        static Texture2D AwakenedRound(string hunterId)
        {
            var t = BuildRound(hunterId);
            int S = t.width;
            var px = t.GetPixels32();
            float R = S * 0.5f;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                int i = y * S + x;
                var c = px[i];
                if (c.a == 0) continue;
                float dx = (x + 0.5f - R) / R, dy = (y + 0.5f - R) / R;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                // Warm grade, blended like frame_rounds.py's awakened ring pass.
                float nr = Mathf.Clamp01(c.r / 255f * 1.06f), nb = Mathf.Clamp01(c.b / 255f * 0.92f);
                c.r = (byte)(Mathf.Lerp(c.r / 255f, nr, 0.35f) * 255);
                c.b = (byte)(Mathf.Lerp(c.b / 255f, nb, 0.35f) * 255);
                if (r > 0.965f) { c.r = 120; c.g = 84; c.b = 16; }
                else if (r > 0.94f) { c.r = 216; c.g = 164; c.b = 32; }
                px[i] = c;
            }
            StampSparkles(px, S, S, hunterId, 26, 255, 240, 200);
            t.SetPixels32(px);
            return Finish(t);
        }

        /// <summary>
        /// The awakened body treatment (tools/portraits/awaken.py): warm gold grade, light rays and sparkles
        /// from the top, and a gold frame — applied to the one source portrait.
        /// </summary>
        static Texture2D GradeAwakened(Texture2D src0)
        {
            var src = ReadableCopy(src0);
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            ReleaseCopy(src, src0);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                var c = px[i];
                float r0 = c.r / 255f, g0 = c.g / 255f, b0 = c.b / 255f;
                float wr = Mathf.Min(1f, r0 * 1.10f + 14 / 255f), wg = Mathf.Min(1f, g0 * 1.03f + 6 / 255f), wb = b0 * 0.88f;
                r0 = Mathf.Lerp(r0, wr, 0.16f); g0 = Mathf.Lerp(g0, wg, 0.16f); b0 = Mathf.Lerp(b0, wb, 0.16f);
                // Rays from a point just above the top edge (awaken.py works top-down; texture rows are bottom-up).
                float cx = (x + 0.5f) / w - 0.5f, cy = (h - 1 - y + 0.5f) / h - 0.06f;
                float rr = Mathf.Sqrt(cx * cx + cy * cy);
                float ang = Mathf.Atan2(cx, -cy);
                float ray = Mathf.Clamp01(1 - Mathf.Abs(Frac(ang * 7 + rr * 0.8f) - 0.5f) * 4)
                    * Mathf.Exp(-rr * 1.1f) * Mathf.Clamp01(1 - (h - 1 - y) / (h * 0.75f));
                r0 = Mathf.Clamp01(r0 + 0.10f * ray);
                g0 = Mathf.Clamp01(g0 + 0.10f * ray * 0.85f);
                b0 = Mathf.Clamp01(b0 + 0.10f * ray * 0.55f);
                px[i] = new Color32((byte)(r0 * 255), (byte)(g0 * 255), (byte)(b0 * 255), c.a);
            }
            StampSparkles(px, w, h, src0.name, 90, 255, 240, 200);
            int fw = Mathf.Max(4, Mathf.RoundToInt(w * 10f / 765f)), lw = Mathf.Max(2, Mathf.RoundToInt(w * 3f / 765f));
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                if (edge < fw) px[y * w + x] = new Color32(201, 150, 44, px[y * w + x].a);
                else if (edge < fw + lw) px[y * w + x] = new Color32(255, 214, 110, px[y * w + x].a);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            return Finish(t);
        }

        /// <summary>Deterministic gold sparkles over the opaque pixels (seeded by name, like awaken.py's seed).</summary>
        static void StampSparkles(Color32[] px, int w, int h, string seed, int count, byte r, byte g, byte b)
        {
            var rng = new System.Random(StableHash(seed));
            int rad = Mathf.Max(1, Mathf.RoundToInt(w * 2f / 765f));
            for (int n = 0; n < count; n++)
            {
                int sx = rng.Next(w), sy = rng.Next(h);
                for (int dy = -rad; dy <= rad; dy++) for (int dx = -rad; dx <= rad; dx++)
                {
                    if (dx * dx + dy * dy > rad * rad) continue;
                    int x = sx + dx, y = sy + dy;
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    int i = y * w + x;
                    if (px[i].a > 0) px[i] = new Color32(r, g, b, px[i].a);
                }
            }
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        static int StableHash(string s)
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char ch in s ?? "") { hash ^= ch; hash *= 16777619; }
                return hash;
            }
        }

        /// <summary>
        /// Crystalline Echo creatures for districts without painted art. Built from faceted shards so they
        /// read as breach crystal (the setting's monsters are made of it), each with its own silhouette.
        /// </summary>
        static Texture2D MakeCrystalMonster(string monsterId)
        {
            var glow = Palette.Hex(GameData.Monsters[monsterId].glow);
            const int W = 480, H = 480;
            var polys = CrystalShape(monsterId);
            var px = new Color32[W * H];
            var light = new Vector2(-0.6f, 0.8f).normalized;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                var p = new Vector2((x + 0.5f) / W, (y + 0.5f) / H);
                Color c = new Color(0, 0, 0, 0);
                for (int i = 0; i < polys.Count; i++)
                {
                    var poly = polys[i];
                    float edge = InsideDist(poly.pts, p);
                    if (edge < 0) continue;
                    // Facet shading: each shard is split along its long axis into a lit and a dark face.
                    var center = poly.Center;
                    var axis = poly.Axis;
                    float side = Mathf.Sign(Vector2.Dot(p - center, new Vector2(-axis.y, axis.x)));
                    float facing = Vector2.Dot(new Vector2(-axis.y, axis.x) * side, light);
                    float shade = 0.45f + 0.35f * facing + poly.tone;
                    var baseCol = Color.Lerp(Palette.VoidCarbon, glow, 0.35f + 0.25f * poly.tone);
                    var col = baseCol * shade;
                    float rim = Mathf.Clamp01(1 - edge * W / 3.5f);
                    col = Color.Lerp(col, Color.Lerp(glow, Color.white, 0.35f), rim * 0.85f);
                    // Inner glow along the shard spine.
                    float spine = Mathf.Abs(Vector2.Dot(p - center, new Vector2(-axis.y, axis.x)));
                    col += glow * Mathf.Exp(-spine * spine * 9000f) * 0.6f;
                    col.a = Mathf.Clamp01(edge * W);
                    c = Color.Lerp(c, col, col.a);
                    c.a = Mathf.Max(c.a, col.a);
                }
                px[y * W + x] = c;
            }
            foreach (var e in Eyes(monsterId)) Dot(px, W, H, (int)(e.x * W), (int)(e.y * H), 9, Color.Lerp(glow, Color.white, 0.6f));
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            return Finish(t, keepReadable: true);
        }

        struct Shard
        {
            public Vector2[] pts;
            public float tone;
            public Vector2 Center { get { var c = Vector2.zero; foreach (var p in pts) c += p; return c / pts.Length; } }
            public Vector2 Axis
            {
                get
                {
                    var best = Vector2.up; float bl = 0;
                    for (int i = 0; i < pts.Length; i++) for (int j = i + 1; j < pts.Length; j++)
                    { var d = pts[j] - pts[i]; if (d.sqrMagnitude > bl) { bl = d.sqrMagnitude; best = d.normalized; } }
                    return best;
                }
            }
        }

        static Shard Sh(float tone, params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new Shard { pts = pts, tone = tone };
        }

        static List<Shard> CrystalShape(string id)
        {
            switch (id)
            {
                case "ant": // low insectoid: abdomen, thorax, head, mandibles, legs
                    return new List<Shard>
                    {
                        Sh(0.0f, 0.08f, 0.30f, 0.30f, 0.18f, 0.42f, 0.36f, 0.22f, 0.50f),
                        Sh(0.1f, 0.38f, 0.24f, 0.58f, 0.20f, 0.64f, 0.38f, 0.44f, 0.44f),
                        Sh(0.2f, 0.62f, 0.30f, 0.82f, 0.32f, 0.86f, 0.50f, 0.66f, 0.50f),
                        Sh(0.3f, 0.84f, 0.40f, 0.98f, 0.30f, 0.90f, 0.46f),
                        Sh(0.3f, 0.84f, 0.48f, 0.97f, 0.56f, 0.88f, 0.44f),
                        Sh(-0.1f, 0.40f, 0.24f, 0.44f, 0.22f, 0.30f, 0.00f, 0.27f, 0.02f),
                        Sh(-0.1f, 0.50f, 0.22f, 0.54f, 0.22f, 0.58f, 0.00f, 0.54f, 0.00f),
                        Sh(-0.1f, 0.58f, 0.22f, 0.62f, 0.22f, 0.80f, 0.02f, 0.76f, 0.00f),
                        Sh(0.15f, 0.20f, 0.46f, 0.28f, 0.48f, 0.18f, 0.66f),
                    };
                case "golem": // massive blocky body
                    return new List<Shard>
                    {
                        Sh(0.0f, 0.28f, 0.00f, 0.44f, 0.00f, 0.42f, 0.30f, 0.30f, 0.30f),
                        Sh(0.0f, 0.56f, 0.00f, 0.72f, 0.00f, 0.70f, 0.30f, 0.58f, 0.30f),
                        Sh(0.1f, 0.22f, 0.28f, 0.78f, 0.28f, 0.84f, 0.70f, 0.16f, 0.70f),
                        Sh(0.25f, 0.38f, 0.68f, 0.62f, 0.68f, 0.58f, 0.88f, 0.42f, 0.88f),
                        Sh(-0.05f, 0.02f, 0.30f, 0.20f, 0.36f, 0.24f, 0.72f, 0.06f, 0.62f),
                        Sh(-0.05f, 0.98f, 0.30f, 0.80f, 0.36f, 0.76f, 0.72f, 0.94f, 0.62f),
                        Sh(0.3f, 0.30f, 0.62f, 0.40f, 0.94f, 0.46f, 0.64f),
                        Sh(0.3f, 0.70f, 0.62f, 0.60f, 0.98f, 0.54f, 0.64f),
                    };
                case "orc": // tall brute with shoulder spikes and a cleaver
                    return new List<Shard>
                    {
                        Sh(0.0f, 0.34f, 0.00f, 0.46f, 0.00f, 0.48f, 0.36f, 0.36f, 0.36f),
                        Sh(0.0f, 0.54f, 0.00f, 0.66f, 0.00f, 0.64f, 0.36f, 0.52f, 0.36f),
                        Sh(0.1f, 0.30f, 0.34f, 0.70f, 0.34f, 0.76f, 0.74f, 0.24f, 0.74f),
                        Sh(0.25f, 0.42f, 0.72f, 0.58f, 0.72f, 0.56f, 0.90f, 0.44f, 0.90f),
                        Sh(0.35f, 0.22f, 0.70f, 0.34f, 0.74f, 0.10f, 0.96f),
                        Sh(0.35f, 0.78f, 0.70f, 0.66f, 0.74f, 0.90f, 0.96f),
                        Sh(-0.1f, 0.10f, 0.40f, 0.26f, 0.44f, 0.30f, 0.72f, 0.18f, 0.70f),
                        Sh(0.2f, 0.80f, 0.20f, 0.98f, 0.30f, 0.88f, 0.86f, 0.78f, 0.80f),
                    };
                case "wraith": // hooded floating spectre with a ragged robe and long claws
                    return new List<Shard>
                    {
                        Sh(0.25f, 0.38f, 0.66f, 0.62f, 0.66f, 0.58f, 0.92f, 0.50f, 0.99f, 0.42f, 0.92f),
                        Sh(0.05f, 0.34f, 0.66f, 0.66f, 0.66f, 0.72f, 0.20f, 0.28f, 0.20f),
                        Sh(-0.1f, 0.28f, 0.22f, 0.40f, 0.22f, 0.34f, 0.00f),
                        Sh(-0.1f, 0.44f, 0.22f, 0.56f, 0.22f, 0.50f, 0.04f),
                        Sh(-0.1f, 0.60f, 0.22f, 0.72f, 0.22f, 0.68f, 0.02f),
                        Sh(0.15f, 0.32f, 0.60f, 0.20f, 0.56f, 0.04f, 0.34f, 0.10f, 0.32f),
                        Sh(0.15f, 0.68f, 0.60f, 0.80f, 0.56f, 0.96f, 0.34f, 0.90f, 0.32f),
                        Sh(0.35f, 0.04f, 0.34f, 0.00f, 0.24f, 0.10f, 0.32f),
                        Sh(0.35f, 0.96f, 0.34f, 1.00f, 0.24f, 0.90f, 0.32f),
                    };
                case "drake": // winged drake with a long neck and tail
                    return new List<Shard>
                    {
                        Sh(0.1f, 0.26f, 0.30f, 0.66f, 0.30f, 0.70f, 0.52f, 0.30f, 0.56f),
                        Sh(0.2f, 0.62f, 0.46f, 0.74f, 0.50f, 0.84f, 0.76f, 0.76f, 0.78f),
                        Sh(0.3f, 0.76f, 0.74f, 0.98f, 0.72f, 0.96f, 0.82f, 0.80f, 0.86f),
                        Sh(0.35f, 0.80f, 0.84f, 0.84f, 0.86f, 0.78f, 0.98f),
                        Sh(-0.15f, 0.34f, 0.54f, 0.02f, 0.98f, 0.12f, 0.70f, 0.00f, 0.62f, 0.30f, 0.46f),
                        Sh(-0.05f, 0.50f, 0.54f, 0.58f, 0.98f, 0.66f, 0.76f, 0.62f, 0.52f),
                        Sh(0.0f, 0.30f, 0.30f, 0.38f, 0.30f, 0.34f, 0.00f, 0.28f, 0.02f),
                        Sh(0.0f, 0.56f, 0.30f, 0.64f, 0.30f, 0.64f, 0.00f, 0.58f, 0.02f),
                        Sh(-0.1f, 0.28f, 0.36f, 0.30f, 0.44f, 0.00f, 0.20f, 0.02f, 0.14f),
                    };
                default: // demon: horned imp with shard wings
                    return new List<Shard>
                    {
                        Sh(0.0f, 0.40f, 0.00f, 0.48f, 0.00f, 0.48f, 0.34f, 0.40f, 0.34f),
                        Sh(0.0f, 0.52f, 0.00f, 0.60f, 0.00f, 0.60f, 0.34f, 0.52f, 0.34f),
                        Sh(0.1f, 0.36f, 0.32f, 0.64f, 0.32f, 0.68f, 0.64f, 0.32f, 0.64f),
                        Sh(0.2f, 0.40f, 0.62f, 0.60f, 0.62f, 0.58f, 0.80f, 0.42f, 0.80f),
                        Sh(0.35f, 0.42f, 0.78f, 0.46f, 0.80f, 0.30f, 0.98f),
                        Sh(0.35f, 0.58f, 0.78f, 0.54f, 0.80f, 0.70f, 0.98f),
                        Sh(-0.15f, 0.34f, 0.60f, 0.00f, 0.92f, 0.06f, 0.50f, 0.30f, 0.40f),
                        Sh(-0.15f, 0.66f, 0.60f, 1.00f, 0.92f, 0.94f, 0.50f, 0.70f, 0.40f),
                        Sh(0.3f, 0.66f, 0.30f, 0.86f, 0.10f, 0.70f, 0.38f),
                    };
            }
        }

        static Vector2[] Eyes(string id)
        {
            switch (id)
            {
                case "ant": return new[] { new Vector2(0.80f, 0.43f) };
                case "golem": return new[] { new Vector2(0.45f, 0.80f), new Vector2(0.55f, 0.80f) };
                case "orc": return new[] { new Vector2(0.46f, 0.82f), new Vector2(0.54f, 0.82f) };
                case "wraith": return new[] { new Vector2(0.45f, 0.80f), new Vector2(0.55f, 0.80f) };
                case "drake": return new[] { new Vector2(0.88f, 0.80f) };
                default: return new[] { new Vector2(0.46f, 0.72f), new Vector2(0.54f, 0.72f) };
            }
        }

        // ---------- helpers ----------

        static Sprite Cached(string key, Func<Texture2D> make, float pivotY = 0.5f)
        {
            if (_sprites.TryGetValue(key, out var s)) return s;
            var t = CachedTex(key, make);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _sprites[key] = s;
            return s;
        }

        static Sprite CachedSliced(string key, int size, int border, Func<int, int, int, int, float> alpha)
        {
            if (_sprites.TryGetValue(key, out var s)) return s;
            var t = CachedTex(key, () =>
            {
                var tx = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y, size, size)) * 255));
                tx.SetPixels32(px);
                return Finish(tx);
            });
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            _sprites[key] = s;
            return s;
        }

        static Texture2D CachedTex(string key, Func<Texture2D> make)
        {
            if (_tex.TryGetValue("gen:" + key, out var t) && t != null) return t;
            t = make();
            t.name = key;
            _tex["gen:" + key] = t;
            return t;
        }

        /// <summary>White texture with alpha from f(x, y), x and y in -1..1.</summary>
        /// <summary>The small shapes of the ultimates' own layers (SkillFx.UltLayers): note, flake, heart, star, wave, door, web.</summary>
        public static Texture2D ShapeTex(string shape) => CachedTex("shape-" + shape, () => Alpha(128, 128, (x, y) => ShapeAt(shape, x, y)));

        static float ShapeAt(string shape, float x, float y)
        {
            const float soft = 14f;
            float r = Len(x, y), ang = Mathf.Atan2(y, x);
            switch (shape)
            {
                case "note":
                    float head = 0.24f - Len((x + 0.2f) * 0.8f, y + 0.55f);
                    float stem = Mathf.Min(0.05f - Mathf.Abs(x - 0.06f), Mathf.Min(y + 0.55f, 0.75f - y));
                    float flag = Mathf.Min(0.09f - Mathf.Abs(y - 0.68f + (x - 0.06f) * 0.9f), Mathf.Min(x - 0.02f, 0.5f - x));
                    return Mathf.Clamp01(Mathf.Max(head, Mathf.Max(stem, flag)) * soft);
                case "flake":
                {
                    // Six arms, each with a pair of barbs.
                    float sector = Mathf.PI / 3f, a = Mathf.Abs(Mathf.Repeat(ang + sector * 0.5f, sector) - sector * 0.5f);
                    float along = r * Mathf.Cos(a), off = r * Mathf.Sin(a);
                    float arm = Mathf.Min(0.045f - off, 0.88f - along);
                    float barb = Mathf.Min(0.035f - Mathf.Abs(off - (along - 0.45f) * 0.8f) * 0.75f, Mathf.Min(along - 0.45f, 0.72f - along));
                    return Mathf.Clamp01(Mathf.Max(arm, barb) * 18f);
                }
                case "heart":
                {
                    float hx = x * 1.25f, hy = y * 1.25f + 0.1f, q = hx * hx + hy * hy - 0.75f;
                    return Mathf.Clamp01(-(q * q * q - hx * hx * hy * hy * hy) * 6f);
                }
                case "star":
                    return Mathf.Clamp01((0.32f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos((ang - Mathf.PI * 0.5f) * 5f), 3f) - r) * 8f);
                case "wave":
                {
                    // Three crests, one over another, fading at the ends.
                    float best = 0;
                    for (int i = 0; i < 3; i++)
                        best = Mathf.Max(best, Mathf.Exp(-Mathf.Pow((y - 0.42f + i * 0.4f - 0.14f * Mathf.Sin(x * 6f + i * 1.3f)) / 0.07f, 2)) * (1 - i * 0.25f));
                    return best * Mathf.Clamp01((1 - Mathf.Abs(x)) * 3f);
                }
                case "door":
                {
                    // An arched doorway with light in it.
                    float top = y > 0.25f ? Len(x / 0.5f, (y - 0.25f) / 0.6f) : Mathf.Abs(x) / 0.5f;
                    float inside = y < -0.9f ? 0 : Mathf.Clamp01((1 - top) * 10f);
                    float rim = Mathf.Exp(-Mathf.Pow((top - 0.93f) / 0.07f, 2)) * (y < -0.9f ? 0 : 1);
                    return Mathf.Clamp01(rim + inside * 0.3f);
                }
                case "web":
                {
                    float spoke = Mathf.PI / 4f, a = Mathf.Abs(Mathf.Repeat(ang + spoke * 0.5f, spoke) - spoke * 0.5f);
                    float line = Mathf.Exp(-Mathf.Pow(r * Mathf.Sin(a) / 0.018f, 2));
                    float ring = Mathf.Repeat(r * Mathf.Cos(spoke * 0.5f - a) * 4.2f, 1f) - 0.5f;
                    return Mathf.Max(line, Mathf.Exp(-ring * ring * 90f)) * Mathf.Clamp01((0.92f - r) * 8f);
                }
                default: return Mathf.Clamp01((1 - r) * soft);
            }
        }

        /// <summary>Clear at the top, dark below: hides a seam under a painting.</summary>
        public static Texture2D FadeDownTex => CachedTex("fade-down", () => Alpha(4, 64, (x, y) => Mathf.SmoothStep(0, 1, (1 - y) * 0.9f)));

        static Texture2D Alpha(int w, int h, Func<float, float, float> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(u, v)) * 255));
            }
            t.SetPixels32(px);
            return Finish(t);
        }

        static Texture2D Paint(int w, int h, Func<float, float, Color> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x / (float)w, y / (float)h);
            t.SetPixels32(px);
            return Finish(t);
        }

        static Texture2D Finish(Texture2D t, bool keepReadable = false)
        {
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.Apply(false, !keepReadable);
            return t;
        }

        static float RoundRectAlpha(int x, int y, int w, int h, float radius, float aa, int offset = 0)
        {
            float px = x + 0.5f - offset, py = y + 0.5f - offset;
            if (w <= 0 || h <= 0) return 0;
            float cx = Mathf.Clamp(px, radius, w - radius), cy = Mathf.Clamp(py, radius, h - radius);
            float d = Mathf.Sqrt(Sq(px - cx) + Sq(py - cy)) - radius;
            if (px < 0 || py < 0 || px > w || py > h) return 0;
            return Mathf.Clamp01(-d / aa + 0.5f);
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static float Sq(float x) => x * x;
        static float Ellipse(float x, float y, float rx, float ry) => Mathf.Clamp01((1 - (Sq(x / rx) + Sq(y / ry))) * 30f);

        static float HexDist(float x, float y, float r)
        {
            x = Mathf.Abs(x); y = Mathf.Abs(y);
            return Mathf.Max(x * 0.866025f + y * 0.5f, y) - r;
        }

        static float Sample(float[] m, int w, int h, int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : m[y * w + x];

        static void Dot(Color32[] px, int w, int h, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r * 2; y <= cy + r * 2; y++) for (int x = cx - r * 2; x <= cx + r * 2; x++)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                float d = Len(x - cx, y - cy) / r;
                float a = Mathf.Clamp01(1.2f - d) + Mathf.Exp(-d * d) * 0.6f;
                if (a <= 0) continue;
                Color baseC = px[y * w + x];
                var o = Color.Lerp(baseC, c, Mathf.Clamp01(a));
                o.a = Mathf.Max(baseC.a, Mathf.Clamp01(a));
                px[y * w + x] = o;
            }
        }

        /// <summary>Signed distance-ish value: positive inside a convex polygon (min distance to an edge).</summary>
        static float InsideDist(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            float sign = 0;
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Length];
                var e = b - a;
                float cross = e.x * (p.y - a.y) - e.y * (p.x - a.x);
                float s = Mathf.Sign(cross);
                if (sign == 0) sign = s; else if (s != sign && s != 0) return -1;
                best = Mathf.Min(best, Mathf.Abs(cross) / e.magnitude);
            }
            return best;
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Smooth value noise in 0..1.</summary>
        public static float Noise01(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }
    }

    /// <summary>What the art layer needs to know about a unit.</summary>
    public struct UnitDefView
    {
        public bool isHunter;
        public string defId;
        public bool boss;
        /// <summary>Null for the owner's chosen look, "" for the base look.</summary>
        public string look;
    }
}
