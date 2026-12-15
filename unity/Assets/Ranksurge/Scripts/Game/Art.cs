using System;
using System.Collections.Generic;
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

        public static Sprite Painted(string name, float pivotY = 0.5f)
        {
            string key = name + "@" + pivotY;
            if (_sprites.TryGetValue(key, out var s)) return s;
            var t = Tex(name);
            s = t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _sprites[key] = s;
            return s;
        }

        /// <summary>True when the hunter has a portrait in Resources/Art (painted, or drawn by tools/portraits).</summary>
        static bool HasPaintedArt(string name) => Tex(name + "-cutin") != null && Tex(name + "-round") != null;

        /// <summary>
        /// The look the player picked for a hunter they own ("" for the base look, "awakened" at 6 stars; skins
        /// plug in the same way later). Set by App; rival teams pass "" so they never wear the player's looks.
        /// </summary>
        public static Func<string, string> LookOf = _ => "";

        /// <summary>Art name for a hunter in a look: "haru-awakened" when that art exists, otherwise "haru".</summary>
        static string ArtName(string hunterId, string look)
        {
            look = look ?? LookOf(hunterId) ?? "";
            return look != "" && HasPaintedArt(hunterId + "-" + look) ? hunterId + "-" + look : hunterId;
        }

        /// <summary>Half-body art used on the battlefield and in cut-ins. Pivot at the bottom.</summary>
        public static Sprite HeroBody(string hunterId, string look = null)
        {
            var name = ArtName(hunterId, look);
            return HasPaintedArt(name) ? Painted(name + "-cutin", 0f) : Cached("bust-" + hunterId, () => MakeBust(hunterId), 0f);
        }

        public static Sprite HeroRound(string hunterId, string look = null)
        {
            var name = ArtName(hunterId, look);
            return HasPaintedArt(name) ? Painted(name + "-round") : Cached("round-" + hunterId, () => MakeRound(hunterId));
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

        /// <summary>A creature's round badge: its imported round art when there is some, otherwise drawn from its body.</summary>
        public static Sprite MonsterRound(string monsterId, bool boss) =>
            (boss
                ? Painted(monsterId + "-boss-round") ?? Painted("monster-" + monsterId + "-round")
                : Painted("monster-" + monsterId + "-round") ?? Painted(monsterId + "-boss-round"))
            ?? Cached("mround-" + monsterId + boss, () => MakeMonsterRound(monsterId, boss));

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
            var src = body.texture;
            var glow = Palette.Hex(GameData.Monsters[monsterId].glow);
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            bool readable = src.isReadable;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Len(u, v);
                float a = Mathf.Clamp01((1 - r) * S * 0.5f);
                var bg = Color.Lerp(glow * 0.45f, Palette.VoidCarbon, Mathf.Clamp01(r));
                var c = bg;
                if (readable)
                {
                    var b = src.GetPixelBilinear(0.5f + u * 0.45f, 0.62f + v * 0.36f);
                    c = Color.Lerp(bg, b, b.a);
                }
                c.a = a;
                px[y * S + x] = c;
            }
            t.SetPixels32(px);
            return Finish(t);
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
