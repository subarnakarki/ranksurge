// Unity side of the engine test: the same 4 v 4 benchmark battle as the Phaser client
// (apps/client/src/scenes/BattleScene.ts in bench mode), with the same art, effects, ultimate
// cut-ins, 60 s run and pass bar. Everything is built from code, so the only scene is an
// empty one that holds this component (made by Editor/BuildScript.cs).
//
// World units are Phaser pixels: the screen is 1080 x 1920 units, and P(x, y) converts the
// Phaser layout (origin top-left, y down) to Unity (origin centre, y up).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Bench
{
    public class BenchGame : MonoBehaviour
    {
        const float W = 1080, H = 1920;
        const float BenchSeconds = 60;
        static readonly Color Gold = Hex(0xf2b134);

        static Vector3 P(float x, float y) => new Vector3(x - W / 2, H / 2 - y, 0);
        static Color Hex(int rgb, float a = 1) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        // ---------- shared resources ----------
        Camera cam;
        Vector3 camHome;
        Material alphaMat, addMat;
        Font font;
        Sprite white, whiteLeft, glow, spark, disc, ringSprite, gradient;

        // ---------- battle state ----------
        BenchBattle battle;
        readonly Dictionary<string, UnitView> views = new Dictionary<string, UnitView>();
        readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();
        readonly List<Image> orderIcons = new List<Image>();
        int turns;
        float speed = 2;
        bool running;

        // ---------- bench state ----------
        enum Mode { Ready, Running, Result }
        Mode mode = Mode.Ready;
        readonly List<float> deltas = new List<float>(8000);
        readonly Dictionary<string, int> slowCauses = new Dictionary<string, int>();
        int slowGpu, slowCpu, slowUnknown, cutIns;
        float benchElapsed, nextForcedUlt, firstFrameMs = -1, hudTimer;
        string curTag; float tagUntil;
        readonly FrameTiming[] timing = new FrameTiming[1];
        Text hud, overlay;
        GameObject overlayPanel;

        class UnitView
        {
            public string Id;
            public Transform Root, Body;
            public Vector3 Home;
            public SpriteRenderer Aura;
            public Transform HpFill, ShieldFill, UltFill;
            public float BarWidth, BodyScaleY, Phase;
            public CanvasGroup Label;
            public List<SpriteRenderer> Sprites = new List<SpriteRenderer>();
            public float Alpha = 1;
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            FrameTimingManager.CaptureFrameTimings();

            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = camHome = new Vector3(0, 0, -10);
            FitCamera();

            alphaMat = Resources.Load<Material>("Mats/Alpha") ?? new Material(Shader.Find("Sprites/Default"));
            addMat = Resources.Load<Material>("Mats/Additive") ?? alphaMat;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MakeTextures();
        }

        void FitCamera()
        {
            // Show the whole 1080 x 1920 stage on any aspect (letterbox like Phaser's FIT).
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            cam.orthographicSize = Mathf.Max(H / 2, (W / 2) / aspect);
        }

        void Start()
        {
            BuildStage();
            NewBattle(1234);
            ShowOverlay("RANKSURGE · UNITY ENGINE TEST\n\nSame 4 v 4 battle, art and cut-ins as the Phaser build.\n\nTap to run the 60 s test", Gold);
        }

        // ---------- procedural textures ----------

        Sprite MakeSprite(Texture2D t, Vector2 pivot) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, 1, 0, SpriteMeshType.FullRect);

        Texture2D NewTex(int w, int h, Func<int, int, Color> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        void MakeTextures()
        {
            var w4 = NewTex(4, 4, (x, y) => Color.white);
            white = MakeSprite(w4, new Vector2(0.5f, 0.5f));
            whiteLeft = MakeSprite(w4, new Vector2(0, 0.5f));
            // Same soft disc as the Phaser 'glow' texture (16 rings of 0.25 alpha falloff).
            glow = MakeSprite(NewTex(128, 128, (x, y) =>
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64));
                float a = 0; for (int k = 64; k > 0; k -= 4) if (r <= k) a = a + (1 - a) * (1 - k / 64f) * 0.25f;
                return new Color(1, 1, 1, a);
            }), new Vector2(0.5f, 0.5f));
            spark = MakeSprite(NewTex(16, 16, (x, y) => new Color(1, 1, 1, Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8, 8)) <= 8 ? 1 : 0)), new Vector2(0.5f, 0.5f));
            disc = MakeSprite(NewTex(140, 140, (x, y) =>
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(70, 70));
                if (r > 64) return new Color(1, 1, 1, 0);
                if (r > 58) return Color.white;
                return r <= 60 ? Color.white : new Color(1, 1, 1, 0);
            }), new Vector2(0.5f, 0.5f));
            ringSprite = MakeSprite(NewTex(140, 140, (x, y) =>
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(70, 70));
                return new Color(1, 1, 1, r >= 65.5f && r <= 70.5f ? 1 : 0);
            }), new Vector2(0.5f, 0.5f));
            gradient = MakeSprite(NewTex(4, 64, (x, y) => new Color(1, 1, 1, 1 - y / 63f)), new Vector2(0.5f, 0.5f));
        }

        // ---------- scene objects ----------

        SpriteRenderer Spr(Transform parent, Sprite s, Vector3 local, int order, Color c, bool additive = false)
        {
            var go = new GameObject(s != null ? s.name : "sprite");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.sharedMaterial = additive ? addMat : alphaMat;
            r.color = c;
            r.sortingOrder = order;
            return r;
        }

        SpriteRenderer Box(Transform parent, Vector3 local, float w, float h, Color c, int order, bool left = false)
        {
            var r = Spr(parent, left ? whiteLeft : white, local, order, c);
            r.transform.localScale = new Vector3(w / 4, h / 4, 1);
            return r;
        }

        Canvas WorldCanvas(Transform parent, Vector3 local, int order, float w = W, float h = H)
        {
            var go = new GameObject("canvas", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.worldCamera = cam;
            c.sortingOrder = order;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w, h);
            rt.localPosition = local;
            return c;
        }

        Text Label(Transform parent, Vector2 pos, string text, int size, Color color, FontStyle style = FontStyle.Bold, float width = 1000, int outline = 0)
        {
            var go = new GameObject("text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = text;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(width, size * 1.5f);
            rt.anchoredPosition = pos;
            if (outline > 0)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = Color.black;
                o.effectDistance = new Vector2(outline, -outline);
            }
            return t;
        }

        Transform stage, unitsRoot;
        Canvas fxCanvas, hudCanvas;

        void BuildStage()
        {
            stage = new GameObject("Stage").transform;
            // Background: the Old Market street, darkened like the Phaser build (35% overlay as a tint,
            // plus the bottom gradient behind the HUD).
            var bgSprite = Resources.Load<Sprite>("Art/old-market-bg");
            var bg = Spr(stage, bgSprite, Vector3.zero, -100, new Color(0.65f, 0.65f, 0.66f));
            if (bgSprite != null) bg.transform.localScale = new Vector3(W / bgSprite.rect.width, H / bgSprite.rect.height, 1);
            var grad = Spr(stage, gradient, P(W / 2, 1450 + 235), -99, Hex(0x0b0b12, 0.8f));
            grad.transform.localScale = new Vector3(W / 4, 470 / 64f, 1);

            unitsRoot = new GameObject("Units").transform;
            unitsRoot.SetParent(stage, false);
            fxCanvas = WorldCanvas(stage, Vector3.zero, 3000);
            hudCanvas = WorldCanvas(stage, Vector3.zero, 5000);
            BuildHud();
            BuildCutIn();
        }

        void BuildHud()
        {
            var t = hudCanvas.transform;
            HudRect(t, new Vector2(W / 2, 130), new Vector2(W - 40, 110), Hex(0, 0.45f));
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("icon", typeof(RectTransform));
                go.transform.SetParent(t, false);
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(96, 96);
                rt.anchoredPosition = Ui(110 + i * 123, 130);
                orderIcons.Add(img);
            }
            string[] skills = { "Strike", "Skill", "Ultimate" };
            for (int i = 0; i < 3; i++)
            {
                HudRect(t, new Vector2(220 + i * 320, 1640), new Vector2(280, 150), Hex(0x221a10, 0.9f));
                Label(t, Ui(220 + i * 320, 1640), skills[i], 34, Hex(0xffe7b0), FontStyle.Bold, 250);
            }
            Label(t, Ui(200, 1820), "Auto: ON", 36, Color.white, FontStyle.Normal, 300);
            Label(t, Ui(500, 1820), "Speed 2×", 36, Color.white, FontStyle.Normal, 300);
            Label(t, Ui(840, 1820), "Benchmark…", 36, Color.white, FontStyle.Normal, 300);
            hud = Label(t, Ui(260, 40), "", 26, new Color(0.5f, 1, 0.5f), FontStyle.Normal, 500);
            hud.alignment = TextAnchor.UpperLeft;
            ((RectTransform)hud.transform).sizeDelta = new Vector2(500, 80);
        }

        static Vector2 Ui(float x, float y) => new Vector2(x - W / 2, H / 2 - y);

        Image HudRect(Transform parent, Vector2 phaserPos, Vector2 size, Color c)
        {
            var go = new GameObject("rect", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.anchoredPosition = Ui(phaserPos.x, phaserPos.y);
            return img;
        }

        void ShowOverlay(string text, Color edge)
        {
            if (overlayPanel == null)
            {
                var c = WorldCanvas(stage, Vector3.zero, 20000);
                overlayPanel = c.gameObject;
                var bgImg = HudRect(c.transform, new Vector2(W / 2, H / 2), new Vector2(W - 80, 1260), Hex(0x0b0b12, 0.95f));
                var o = bgImg.gameObject.AddComponent<Outline>();
                o.effectDistance = new Vector2(4, -4);
                overlay = Label(c.transform, Vector2.zero, "", 40, Color.white, FontStyle.Normal, W - 160);
                ((RectTransform)overlay.transform).sizeDelta = new Vector2(W - 160, 1200);
                overlay.lineSpacing = 1.3f;
            }
            overlayPanel.GetComponentInChildren<Outline>().effectColor = edge;
            overlay.text = text;
            overlayPanel.SetActive(true);
        }

        // ---------- units ----------

        static Color UnitColor(Unit u)
        {
            switch (u.DefId)
            {
                case "kai": return Hex(0xf5b83d);
                case "sera": return Hex(0x22d3ee);
                case "mina": return Hex(0x34d399);
                case "doha": return Hex(0xfbbf24);
                case "wolf": return Hex(0x9b5cff);
                default: return u.Boss ? Hex(0xff3020) : Hex(0x7bc043);
            }
        }

        static string RoundKey(Unit u) => u.Side == Side.Ally ? u.DefId + "-round" : null;
        static string SpriteKey(Unit u) => u.Side == Side.Enemy ? (u.Boss ? "goblin-warlord" : u.DefId) : null;
        static string CutinKey(Unit u) => u.Side == Side.Ally ? u.DefId + "-cutin" : u.Boss ? "warlord-cutin" : null;

        void NewBattle(int seed)
        {
            battle = new BenchBattle(seed);
            if (views.Count == 0)
            {
                foreach (var u in battle.Units) colors[u.Id] = UnitColor(u);
                Vector2[] allyPos = { new Vector2(540, 1390), new Vector2(200, 1270), new Vector2(880, 1270), new Vector2(540, 1170) };
                Vector2[] enemyPos = { new Vector2(220, 760), new Vector2(540, 560), new Vector2(860, 760), new Vector2(540, 880) };
                int a = 0, e = 0;
                foreach (var u in battle.Units)
                {
                    var p = u.Side == Side.Ally ? allyPos[a++] : enemyPos[e++];
                    MakeUnit(u, p, u.Boss ? 1.6f : 1);
                }
            }
            else
            {
                foreach (var v in views.Values) { v.Root.localPosition = v.Home; v.Root.localScale = Vector3.one; SetUnitAlpha(v, 1); }
            }
            RefreshBars();
        }

        void MakeUnit(Unit u, Vector2 pos, float scale)
        {
            int order = (int)pos.y; // Phaser depth = y
            var root = new GameObject(u.Id).transform;
            root.SetParent(unitsRoot, false);
            root.localPosition = P(pos.x, pos.y);
            var v = new UnitView { Id = u.Id, Root = root, Home = root.localPosition, Phase = UnityEngine.Random.value * 10 };
            var color = colors[u.Id];
            string round = RoundKey(u), sprite = SpriteKey(u);
            v.Aura = Spr(root, glow, Vector3.zero, order, color, true);
            v.Aura.transform.localScale = Vector3.one * 1.8f * scale;
            v.Sprites.Add(v.Aura);
            SpriteRenderer body;
            Sprite art = round != null ? Resources.Load<Sprite>("Art/" + round) : sprite != null ? Resources.Load<Sprite>("Art/" + sprite) : null;
            if (round != null && art != null)
            {
                body = Spr(root, art, Vector3.zero, order + 1, Color.white);
                body.transform.localScale = Vector3.one * (130 / art.rect.height) * scale;
                var ring = Spr(root, ringSprite, Vector3.zero, order + 2, u.DefId == "kai" ? Gold : color);
                ring.transform.localScale = Vector3.one * (136 / 140f) * scale;
                v.Sprites.Add(ring);
            }
            else if (sprite != null && art != null)
            {
                float h = 200 * scale;
                body = Spr(root, art, new Vector3(0, -70 * scale + h / 2, 0), order + 1, Color.white);
                body.transform.localScale = Vector3.one * (h / art.rect.height);
                v.Aura.color = new Color(color.r, color.g, color.b, 0.35f);
            }
            else
            {
                body = Spr(root, disc, Vector3.zero, order + 1, color);
                body.transform.localScale = Vector3.one * scale;
            }
            v.Sprites.Add(body);
            v.Body = body.transform;
            v.BodyScaleY = body.transform.localScale.y;
            v.BarWidth = 160 * Mathf.Min(scale, 1.3f);
            float bw = v.BarWidth;
            v.Sprites.Add(Box(root, new Vector3(0, -90 * scale, 0), bw, 14, Hex(0, 0.7f), order + 3));
            var hp = Box(root, new Vector3(-bw / 2, -90 * scale, 0), bw, 14, u.Side == Side.Ally ? Hex(0x4cd964) : Hex(0xff3b30), order + 4, true);
            var sh = Box(root, new Vector3(-bw / 2, -82 * scale, 0), bw, 5, Hex(0xbfe3ff), order + 4, true);
            var ult = Box(root, new Vector3(-bw / 2, -102 * scale, 0), bw, 6, Gold, order + 4, true);
            v.Sprites.Add(hp); v.Sprites.Add(sh); v.Sprites.Add(ult);
            v.HpFill = hp.transform; v.ShieldFill = sh.transform; v.UltFill = ult.transform;
            var lc = WorldCanvas(root, new Vector3(0, (sprite != null ? 150 : 100) * scale, 0), order + 5, 400, 60);
            v.Label = lc.gameObject.AddComponent<CanvasGroup>();
            Label(lc.transform, Vector2.zero, u.Name, 28, Color.white, FontStyle.Bold, 400, 2);
            views[u.Id] = v;
        }

        void SetUnitAlpha(UnitView v, float a)
        {
            v.Alpha = a;
            foreach (var s in v.Sprites) { var c = s.color; c.a = s == v.Aura ? c.a : a; s.color = c; }
            v.Label.alpha = a;
        }

        void RefreshBars()
        {
            foreach (var u in battle.Units)
            {
                var v = views[u.Id];
                SetBar(v.HpFill, v.BarWidth, u.Hp / u.MaxHp, 14);
                SetBar(v.ShieldFill, v.BarWidth, Mathf.Min(1, u.Shield / u.MaxHp), 5);
                SetBar(v.UltFill, v.BarWidth, u.UltCharge, 6);
            }
        }

        static void SetBar(Transform t, float w, float frac, float h) => t.localScale = new Vector3(w * Mathf.Clamp01(frac) / 4, h / 4, 1);

        void UpdateTurnOrder()
        {
            var order = battle.TurnOrder(8);
            for (int i = 0; i < orderIcons.Count; i++)
            {
                var img = orderIcons[i];
                if (i >= order.Count) { img.enabled = false; continue; }
                var u = battle.Get(order[i]);
                var key = RoundKey(u) ?? SpriteKey(u);
                img.enabled = true;
                img.sprite = key != null ? Resources.Load<Sprite>("Art/" + key) : disc;
                img.color = key != null ? Color.white : colors[u.Id];
            }
        }

        // ---------- particles (pooled sprites, CPU-updated like Phaser's emitters) ----------

        class Particle
        {
            public SpriteRenderer R;
            public Vector2 V;
            public float Age, Life, S0, S1, A0, A1;
            public Vector2 Shape = Vector2.one;
            public Color C;
        }

        class Emitter
        {
            public readonly List<Particle> Live = new List<Particle>();
            public readonly Stack<Particle> Free = new Stack<Particle>();
            public Transform Root;
            public Sprite Sprite;
            public int Order;
        }

        Emitter sparks, golds, embers, streaks;

        Emitter NewEmitter(string name, Sprite s, int order, Transform parent = null)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent != null ? parent : stage, false);
            return new Emitter { Root = root, Sprite = s, Order = order };
        }

        Particle Emit(Emitter e, Vector3 pos, Vector2 vel, float life, float s0, float s1, float a0, float a1, Color c)
        {
            var p = e.Free.Count > 0 ? e.Free.Pop() : new Particle { R = Spr(e.Root, e.Sprite, Vector3.zero, e.Order, Color.white, true) };
            p.R.enabled = true;
            p.R.transform.localPosition = pos;
            p.V = vel; p.Age = 0; p.Life = life; p.S0 = s0; p.S1 = s1; p.A0 = a0; p.A1 = a1; p.C = c; p.Shape = Vector2.one;
            p.R.transform.localRotation = Quaternion.identity;
            e.Live.Add(p);
            return p;
        }

        void Explode(Emitter e, int n, Vector3 at, float vMin, float vMax, float life, float s0, Color c)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = UnityEngine.Random.value * Mathf.PI * 2, sp = UnityEngine.Random.Range(vMin, vMax);
                Emit(e, at, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp, life, s0, 0, 1, 1, c);
            }
        }

        void StepEmitter(Emitter e, float dt)
        {
            for (int i = e.Live.Count - 1; i >= 0; i--)
            {
                var p = e.Live[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.R.enabled = false;
                    e.Live.RemoveAt(i);
                    e.Free.Push(p);
                    continue;
                }
                float k = p.Age / p.Life;
                var tr = p.R.transform;
                tr.localPosition += (Vector3)(p.V * dt);
                float s = Mathf.Lerp(p.S0, p.S1, k);
                tr.localScale = new Vector3(s * p.Shape.x, s * p.Shape.y, 1);
                var c = p.C; c.a *= Mathf.Lerp(p.A0, p.A1, k);
                p.R.color = c;
            }
        }

        float emberTimer, streakTimer;
        bool streaking;
        static readonly Color[] EmberTints = { Hex(0x9b5cff), Hex(0xf2b134), Hex(0xff7a3a) };

        void StepParticles(float dt)
        {
            if (sparks == null)
            {
                embers = NewEmitter("embers", spark, -50);
                sparks = NewEmitter("sparks", spark, 2500);
                golds = NewEmitter("gold", spark, 2510);
            }
            // Ambient embers: one every 60 ms, rising for 9 s (always-on load, as in Phaser).
            emberTimer += dt;
            while (emberTimer >= 0.06f)
            {
                emberTimer -= 0.06f;
                Emit(embers, P(UnityEngine.Random.value * W, H), new Vector2(UnityEngine.Random.Range(-20f, 20f), UnityEngine.Random.Range(60f, 160f)), 9, 0.5f, 0, 0.7f, 0, EmberTints[UnityEngine.Random.Range(0, 3)]);
            }
            if (streaking)
            {
                streakTimer += dt * speed;
                while (streakTimer >= 0.016f)
                {
                    streakTimer -= 0.016f;
                    for (int i = 0; i < 2; i++)
                    {
                        var p = Emit(streaks, P(UnityEngine.Random.value * W, H / 2 + UnityEngine.Random.Range(-300f, 300f)), new Vector2(-UnityEngine.Random.Range(1800f, 3000f), 0), 0.4f, 1, 1, 0.8f, 0, Color.white);
                        p.Shape = new Vector2(120 * UnityEngine.Random.Range(0.5f, 1.5f) / 4, 1); // 4 px tall, 60-180 px long
                    }
                }
            }
            float sdt = dt * speed;
            StepEmitter(embers, dt);
            StepEmitter(sparks, sdt);
            StepEmitter(golds, sdt);
            if (streaks != null) StepEmitter(streaks, sdt);
        }

        // ---------- tweens ----------

        class Tw
        {
            public float T, Dur, Delay;
            public Action Begin;
            public Action<float> Apply;
            public Func<float, float> Ease;
            public bool Yoyo, Started, Done;
            public int Repeat;
            public object Target;
        }

        readonly List<Tw> tweens = new List<Tw>();

        static float Linear(float k) => k;
        static float CubicOut(float k) => 1 - Mathf.Pow(1 - k, 3);
        static float CubicIn(float k) => k * k * k;
        static float QuadOut(float k) => 1 - (1 - k) * (1 - k);
        static float QuadIn(float k) => k * k;
        static float BackOut(float k) { const float s = 1.70158f; k -= 1; return k * k * ((s + 1) * k + s) + 1; }

        Tw Tween(object target, float ms, Action<float> apply, Func<float, float> ease = null, float delayMs = 0, Action begin = null, bool yoyo = false, int repeat = 0)
        {
            var t = new Tw { Target = target, Dur = ms / 1000f, Delay = delayMs / 1000f, Apply = apply, Ease = ease ?? Linear, Begin = begin, Yoyo = yoyo, Repeat = repeat };
            tweens.Add(t);
            return t;
        }

        Tw MoveTo(Transform tr, Vector3 to, float ms, Func<float, float> ease = null, float delayMs = 0)
        {
            Vector3 from = Vector3.zero;
            return Tween(tr, ms, k => tr.localPosition = Vector3.LerpUnclamped(from, to, k), ease, delayMs, () => from = tr.localPosition);
        }

        Tw MoveBy(Transform tr, Vector3 by, float ms, Func<float, float> ease = null)
        {
            Vector3 from = Vector3.zero;
            return Tween(tr, ms, k => tr.localPosition = from + by * k, ease, 0, () => from = tr.localPosition);
        }

        void StepTweens(float dt)
        {
            for (int i = 0; i < tweens.Count; i++)
            {
                var t = tweens[i];
                if (t.Done) continue;
                if (t.Delay > 0) { t.Delay -= dt; continue; }
                if (!t.Started) { t.Started = true; t.Begin?.Invoke(); }
                t.T += dt;
                float cycle = t.Yoyo ? t.Dur * 2 : t.Dur;
                if (t.T >= cycle && t.Repeat > 0) { t.T -= cycle; t.Repeat--; }
                float local = Mathf.Min(t.T, cycle);
                float k = t.Yoyo ? (local <= t.Dur ? local / t.Dur : 2 - local / t.Dur) : local / Mathf.Max(1e-4f, t.Dur);
                t.Apply(t.Ease(Mathf.Clamp01(k)));
                if (t.T >= cycle) t.Done = true;
            }
            tweens.RemoveAll(t => t.Done);
        }

        IEnumerator Until(Tw t) { while (!t.Done && tweens.Contains(t)) yield return null; }
        IEnumerator All(params Tw[] ts) { foreach (var t in ts) yield return Until(t); }
        IEnumerator Wait(float ms) { float end = ms / 1000f; float t = 0; while (t < end) { t += Time.deltaTime * speed; yield return null; } }

        // ---------- shake / flash ----------

        float shakeLeft, shakeAmp;
        SpriteRenderer flash;

        void Shake(float ms, float intensity) { shakeLeft = ms / 1000f; shakeAmp = intensity * W; }

        void Flash(float ms)
        {
            if (flash == null) { flash = Box(stage, Vector3.zero, W * 1.2f, H * 1.2f, Color.white, 30000); }
            flash.enabled = true;
            Tween(flash, ms, k => { flash.color = new Color(1, 240 / 255f, 200 / 255f, 1 - k); if (k >= 1) flash.enabled = false; });
        }

        // ---------- the battle loop ----------

        void BeginBench()
        {
            overlayPanel.SetActive(false);
            deltas.Clear(); slowCauses.Clear();
            slowGpu = slowCpu = slowUnknown = cutIns = 0;
            benchElapsed = 0;
            turns = 0;
            nextForcedUlt = Time.realtimeSinceStartup + 6;
            mode = Mode.Running;
            running = true;
            Tag("battle start", 1500);
            NewBattle(1234);
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (running)
            {
                var id = battle.NextActor();
                if (id == null) break;
                turns++;
                UpdateTurnOrder();
                var v = views[id];
                Tween(v.Root, 120, k => v.Root.localScale = Vector3.one * (1 + 0.08f * k), null, 0, null, true);
                if (Time.realtimeSinceStartup > nextForcedUlt) { battle.ForceUltimate(id); nextForcedUlt = Time.realtimeSinceStartup + 6; }
                var (slot, target) = battle.AutoAction(id);
                yield return Wait(150);
                if (!running) yield break;
                yield return Play(battle.Act(id, slot, target));
                RefreshBars();
            }
            if (!running) yield break;
            yield return Wait(1200);
            if (!running) yield break;
            NewBattle((turns * 7919) % 100000);
            StartCoroutine(Loop());
        }

        IEnumerator Play(List<Ev> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (!running) yield break;
                var e = events[i];
                switch (e)
                {
                    case UltimateEv u:
                        yield return CutIn(u.Unit);
                        break;
                    case SkillEv s:
                        var hits = new List<DamageEv>();
                        while (i + 1 < events.Count && events[i + 1] is DamageEv d) { hits.Add(d); i++; }
                        if (hits.Count > 0) yield return Attack(s.Unit, s.Fx, hits);
                        break;
                    case HealEv h:
                        FloatText(h.Tgt, "+" + h.Amount, Hex(0x7dffb0), false);
                        Explode(sparks, 18, views[h.Tgt].Home, 200, 700, 0.45f, 1.2f, Hex(0x7dffb0));
                        yield return Wait(120);
                        break;
                    case ShieldEv sh:
                        FloatText(sh.Tgt, "+" + sh.Amount + " shield", Hex(0xbfe3ff), false);
                        yield return Wait(80);
                        break;
                    case PushEv p:
                        FloatText(p.Tgt, "Turn −30%", Hex(0xc9a8ff), false);
                        break;
                    case DeathEv dth:
                        {
                            Tag("death", 500);
                            var v = views[dth.Unit];
                            Explode(sparks, 60, v.Home, 200, 700, 0.45f, 1.2f, colors[dth.Unit]);
                            Tween(v.Root, 400, k => { SetUnitAlpha(v, 1 - k); v.Root.localScale = Vector3.one * (1 - 0.4f * k); });
                            break;
                        }
                    case EndEv end:
                        Banner(end.Winner == Side.Ally ? "BREACH CLEARED" : "DEFEATED");
                        break;
                }
                RefreshBars();
            }
        }

        IEnumerator Attack(string sourceId, string fx, List<DamageEv> hits)
        {
            var src = views[sourceId];
            var first = views[hits[0].Tgt];
            var color = colors[sourceId];
            bool isKai = fx == "chain";
            bool tethered = isKai || hits.Count > 1 || fx == "volt" || fx == "arrow";
            yield return Until(MoveTo(src.Root, src.Home + (first.Home - src.Home) * 0.35f, 140, QuadOut));
            foreach (var h in hits)
            {
                var t = views[h.Tgt];
                if (tethered) Tether(src.Home, t.Home, isKai ? Gold : color);
                Explode(sparks, h.Crit ? 40 : 22, t.Home, 200, 700, 0.45f, 1.2f, isKai ? Gold : color);
                if (isKai) Explode(golds, 20, t.Home, 80, 400, 0.7f, 1.6f, Gold);
                float dx = h.Crit ? 24 : 12;
                Tween(t.Root, 40, k => t.Root.localPosition = t.Home + new Vector3(dx * k, 0, 0), null, 0, null, true, 2);
                FloatText(h.Tgt, h.Amount + (h.Crit ? "!" : ""), h.Crit ? Hex(0xffd23f) : Color.white, h.Crit);
            }
            if (hits.Any(h => h.Crit) || hits.Count > 1) Shake(160, 0.006f);
            MoveTo(src.Root, src.Home, 200, QuadIn);
            yield return Wait(260);
        }

        void Tether(Vector3 a, Vector3 b, Color color)
        {
            var outer = Box(stage, a, 1, 10, color, 2600);
            var inner = Box(stage, a, 1, 3, Color.white, 2601);
            outer.sharedMaterial = inner.sharedMaterial = addMat;
            var dir = b - a;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Tween(outer, 380, p =>
            {
                float len = dir.magnitude * Mathf.Min(1, p * 3);
                var mid = a + dir.normalized * len / 2;
                foreach (var (r, thick, alpha) in new[] { (outer, 10f, 0.9f), (inner, 3f, 1f) })
                {
                    r.transform.localPosition = mid;
                    r.transform.localRotation = Quaternion.Euler(0, 0, ang);
                    r.transform.localScale = new Vector3(Mathf.Max(0.01f, len / 4), thick / 4, 1);
                    var c = r.color; c.a = alpha * (1 - p); r.color = c;
                }
                if (p >= 1) { Destroy(outer.gameObject); Destroy(inner.gameObject); }
            });
        }

        readonly Stack<Text> dmgPool = new Stack<Text>();

        void FloatText(string targetId, string text, Color color, bool big)
        {
            var v = views[targetId];
            var t = dmgPool.Count > 0 ? dmgPool.Pop() : Label(fxCanvas.transform, Vector2.zero, "", 48, Color.white, FontStyle.Bold, 500, 4);
            t.gameObject.SetActive(true);
            t.text = text;
            t.color = color;
            t.fontSize = big ? 72 : 48;
            var rt = (RectTransform)t.transform;
            var start = new Vector2(v.Home.x + (UnityEngine.Random.value - 0.5f) * 60, v.Home.y + 40);
            float s0 = big ? 1.4f : 1;
            Tween(t, 800, k =>
            {
                rt.anchoredPosition = start + new Vector2(0, 140 * k);
                rt.localScale = Vector3.one * Mathf.Lerp(s0, 1, k);
                var c = t.color; c.a = 1 - k; t.color = c;
                if (k >= 1) { t.gameObject.SetActive(false); dmgPool.Push(t); }
            }, CubicOut);
        }

        void Banner(string text)
        {
            var t = Label(fxCanvas.transform, Vector2.zero, text, 110, Hex(0xffe7b0), FontStyle.Bold, W, 6);
            t.transform.localScale = Vector3.one * 0.3f;
            Tween(t, 300, k => t.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1, k), BackOut);
            Tween(t, 1, k => { }, null, 1500).Begin = () => Destroy(t.gameObject);
        }

        // ---------- ultimate cut-in ----------

        Transform cutLayer;
        SpriteRenderer cutDim, cutBand, cutEdge, cutPortrait, cutGlow;
        Canvas cutCanvas;
        Text cutWho, cutName;
        Outline cutNameGlow;

        void BuildCutIn()
        {
            cutLayer = new GameObject("CutIn").transform;
            cutLayer.SetParent(stage, false);
            cutDim = Box(cutLayer, Vector3.zero, W * 1.1f, H * 1.1f, Color.black, 10000);
            cutBand = Box(cutLayer, P(-W, H / 2), W * 1.6f, 420, Color.white, 10001);
            cutEdge = Box(cutLayer, P(-W, H / 2 + 220), W * 1.6f, 12, Color.white, 10002);
            // Phaser angle -12 (clockwise-positive, y down) is +12 degrees in Unity.
            cutBand.transform.localRotation = cutEdge.transform.localRotation = Quaternion.Euler(0, 0, 12);
            cutGlow = Spr(cutLayer, glow, P(W + 300, H / 2 - 40), 10003, Color.white, true);
            cutGlow.transform.localScale = Vector3.one * 7;
            cutPortrait = Spr(cutLayer, disc, P(W + 300, H / 2 - 40), 10004, Color.white);
            streaks = NewEmitter("streaks", white, 10005, cutLayer);
            cutCanvas = WorldCanvas(cutLayer, Vector3.zero, 10006);
            cutWho = Label(cutCanvas.transform, Ui(-600, H / 2 - 80), "", 52, Hex(0xffe7b0), FontStyle.Bold, 1200);
            cutName = Label(cutCanvas.transform, Ui(-600, H / 2 + 40), "", 96, Color.white, FontStyle.BoldAndItalic, 1400, 5);
            cutNameGlow = cutName.gameObject.AddComponent<Outline>();
            cutNameGlow.effectDistance = new Vector2(10, -10);
            cutWho.transform.localRotation = cutName.transform.localRotation = Quaternion.Euler(0, 0, 12);
            // Warm-up: touch each cut-in texture once so it is uploaded before the first ultimate.
            foreach (var k in new[] { "kai-cutin", "sera-cutin", "mina-cutin", "doha-cutin", "warlord-cutin" }) Resources.Load<Sprite>("Art/" + k);
            cutLayer.gameObject.SetActive(false);
        }

        IEnumerator CutIn(string unitId)
        {
            cutIns++;
            Tag("cut-in", 1600 / speed);
            var u = battle.Get(unitId);
            var color = colors[unitId];
            cutWho.text = u.Name;
            cutName.text = u.Ult.ToUpperInvariant();
            cutNameGlow.effectColor = u.Side == Side.Ally ? Hex(0xf2b134, 0.8f) : Hex(0xff3020, 0.8f);
            cutDim.color = new Color(0, 0, 0, 0);
            cutBand.color = new Color(color.r, color.g, color.b, 0.95f);
            cutBand.transform.localPosition = P(-W, H / 2);
            cutEdge.transform.localPosition = P(-W, H / 2 + 220);
            var key = CutinKey(u);
            var art = key != null ? Resources.Load<Sprite>("Art/" + key) : null;
            if (art != null) { cutPortrait.sprite = art; cutPortrait.color = Color.white; cutPortrait.transform.localScale = Vector3.one * 1.3f; }
            else { cutPortrait.sprite = disc; cutPortrait.color = color; cutPortrait.transform.localScale = Vector3.one * 3.2f; }
            cutPortrait.transform.localPosition = P(W + 300, H / 2 - 40);
            cutGlow.transform.localPosition = P(W + 300, H / 2 - 40);
            cutGlow.color = u.Side == Side.Ally ? Gold : Hex(0xff3020);
            cutGlow.enabled = art == null; // skipped behind real art, as in the trimmed Phaser build
            var whoRt = (RectTransform)cutWho.transform; var nameRt = (RectTransform)cutName.transform;
            whoRt.anchoredPosition = Ui(-600, H / 2 - 80);
            nameRt.anchoredPosition = Ui(-600, H / 2 + 40);
            cutLayer.gameObject.SetActive(true);
            streaking = true;

            Tween(cutDim, 150, k => cutDim.color = new Color(0, 0, 0, 0.65f * k));
            var portraitIn = MoveTo(cutPortrait.transform, P(W * 0.68f, H / 2 - 40), 260, CubicOut);
            MoveTo(cutGlow.transform, P(W * 0.68f, H / 2 - 40), 260, CubicOut);
            yield return All(
                MoveTo(cutBand.transform, P(W / 2, H / 2), 220, CubicOut),
                MoveTo(cutEdge.transform, P(W / 2, H / 2 + 220), 220, CubicOut),
                portraitIn,
                Tween(nameRt, 280, k => { nameRt.anchoredPosition = Vector2.LerpUnclamped(Ui(-600, H / 2 + 40), Ui(W * 0.4f, H / 2 + 40), k); whoRt.anchoredPosition = Vector2.LerpUnclamped(Ui(-600, H / 2 - 80), Ui(W * 0.4f, H / 2 - 80), k); }, BackOut, 60));
            MoveTo(cutGlow.transform, P(W * 0.62f, H / 2 - 40), 600);
            yield return Until(MoveTo(cutPortrait.transform, P(W * 0.62f, H / 2 - 40), 600));
            Flash(180);
            var nameFrom = nameRt.anchoredPosition; var whoFrom = whoRt.anchoredPosition;
            yield return All(
                MoveBy(cutBand.transform, new Vector3(-1600, 0, 0), 200, CubicIn),
                MoveBy(cutEdge.transform, new Vector3(-1600, 0, 0), 200, CubicIn),
                Tween(nameRt, 200, k => { nameRt.anchoredPosition = nameFrom + new Vector2(-1600 * k, 0); whoRt.anchoredPosition = whoFrom + new Vector2(-1600 * k, 0); }, CubicIn),
                MoveBy(cutPortrait.transform, new Vector3(900, 0, 0), 200, CubicIn),
                MoveBy(cutGlow.transform, new Vector3(900, 0, 0), 200, CubicIn),
                Tween(cutPortrait, 200, k => cutPortrait.color = new Color(cutPortrait.color.r, cutPortrait.color.g, cutPortrait.color.b, 1 - k), CubicIn),
                Tween(cutDim, 220, k => cutDim.color = new Color(0, 0, 0, 0.65f * (1 - k))));
            streaking = false;
            foreach (var p in streaks.Live) { p.R.enabled = false; streaks.Free.Push(p); }
            streaks.Live.Clear();
            cutLayer.gameObject.SetActive(false);
            foreach (var f in battle.Units.Where(x => x.Side != u.Side)) Explode(golds, 30, views[f.Id].Home, 80, 400, 0.7f, 1.6f, Gold);
            Shake(300, 0.012f);
        }

        // ---------- frame loop and measurement ----------

        void Tag(string name, float ms) { curTag = name; tagUntil = Time.realtimeSinceStartup + ms / 1000f; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (firstFrameMs < 0) firstFrameMs = Time.realtimeSinceStartup * 1000;
            FitCamera();

            if (mode == Mode.Running)
            {
                float ms = Time.unscaledDeltaTime * 1000;
                deltas.Add(ms);
                if (ms <= BenchScore.PauseMs) benchElapsed += Time.unscaledDeltaTime;
                if (ms > 25 && ms <= BenchScore.PauseMs) RecordSlow();
                if (benchElapsed >= BenchSeconds) FinishBench();
            }
            else if (mode == Mode.Ready && Input.GetMouseButtonDown(0))
            {
                BeginBench();
            }

            StepTweens(dt * speed);
            StepParticles(dt);
            // Idle breathing and aura pulse so every unit animates every frame.
            foreach (var v in views.Values)
            {
                float t = Time.time + v.Phase;
                var s = v.Body.localScale;
                v.Body.localScale = new Vector3(s.x, v.BodyScaleY * (1 + 0.025f * (1 + Mathf.Sin(t * 3))), 1);
                var c = v.Aura.color; c.a = v.Alpha * (0.4f + 0.3f * (1 + Mathf.Sin(t * 2.6f)) / 2); v.Aura.color = c;
            }

            if (shakeLeft > 0)
            {
                shakeLeft -= dt;
                cam.transform.position = camHome + (Vector3)(UnityEngine.Random.insideUnitCircle * shakeAmp);
            }
            else cam.transform.position = camHome;

            hudTimer += Time.unscaledDeltaTime;
            if (hudTimer > 0.5f && hud != null)
            {
                hudTimer = 0;
                int n = Mathf.Min(60, deltas.Count);
                float avg = n > 0 ? 1000f / deltas.Skip(deltas.Count - n).Average() : 1f / Mathf.Max(1e-3f, Time.unscaledDeltaTime);
                hud.text = $"{avg:0} fps  {RefreshHz():0}Hz\nfirst frame {firstFrameMs:0}ms" + (mode == Mode.Running ? $"\nBENCH {benchElapsed:0}/{BenchSeconds:0}s" : "");
            }
        }

        void LateUpdate() => FrameTimingManager.CaptureFrameTimings();

        void RecordSlow()
        {
            string cause = Time.realtimeSinceStartup < tagUntil ? curTag : "other";
            slowCauses[cause] = slowCauses.TryGetValue(cause, out var n) ? n + 1 : 1;
            // Split by where the time went, when the phone reports it (Vulkan/GLES frame timing).
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].cpuFrameTime > 0)
            {
                if (timing[0].gpuFrameTime > 16.7) slowGpu++;
                else if (timing[0].cpuMainThreadFrameTime > 16.7) slowCpu++;
                else slowUnknown++;
            }
            else slowUnknown++;
        }

        static float RefreshHz()
        {
            var r = Screen.currentResolution.refreshRateRatio.value;
            return r > 1 ? (float)r : 60;
        }

        void FinishBench()
        {
            running = false;
            mode = Mode.Result;
            StopAllCoroutines();
            streaking = false;
            if (cutLayer != null) cutLayer.gameObject.SetActive(false);
            var s = BenchScore.Compute(deltas, RefreshHz());
            string causes = string.Join(", ", slowCauses.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"));
            var lines = new[]
            {
                !s.Valid ? "RERUN (app was paused)" : s.Pass ? "PASS" : "MISS",
                "Unity " + Application.unityVersion + " · " + SystemInfo.graphicsDeviceType,
                $"Avg {s.AvgFps:0.0} fps  (judged at 60)",
                $"Display: {BenchScore.RefreshMix(deltas)}",
                $"1% low {s.Low1Fps:0.0} fps",
                $"Frames over 25ms {s.SlowPct:0.00}%   >50ms: {s.Hitches}",
                $"Slow frames at: {(causes.Length > 0 ? causes : "none")}",
                $"Slow frames from: GPU {slowGpu}, CPU {slowCpu}, unknown {slowUnknown}",
                $"Worst frame {s.WorstMs:0} ms",
                $"Measured {s.ActiveSeconds:0.0}s   paused {s.PausedSeconds:0.0}s ({s.Pauses}x)",
                $"First frame {firstFrameMs:0} ms after launch",
                $"Cut-ins {cutIns}   Frames {s.Frames}",
                SystemInfo.deviceModel,
                "",
                "Screenshot this, then tap to run again",
            };
            Debug.Log("[bench] " + string.Join(" | ", lines));
            ShowOverlay(string.Join("\n", lines), !s.Valid ? Hex(0xffcc00) : s.Pass ? Hex(0x4cd964) : Hex(0xff3b30));
            // Ignore the tap that might already be down.
            StartCoroutine(UnlockTap());
        }

        IEnumerator UnlockTap()
        {
            mode = Mode.Result;
            var until = Time.realtimeSinceStartup + 1;
            while (Time.realtimeSinceStartup < until) yield return null;
            mode = Mode.Ready;
        }
    }
}
