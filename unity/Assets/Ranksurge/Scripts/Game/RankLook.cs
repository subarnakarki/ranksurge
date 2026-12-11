using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// What a hunter's stars look like on the battlefield. Each star adds a layer, so a stronger hunter reads at a glance:
    /// 2★ a soft aura, 3★ a rune circle under the feet, 4★ rising sparks, 5★ a halo, 6★ (awakened) light wings and a brighter rim.
    /// </summary>
    public sealed class RankLook
    {
        public readonly int Stars;
        readonly Transform _face;          // turns with the painted body to face the camera
        readonly SpriteRenderer _aura, _aura2, _rune, _halo, _wingL, _wingR;
        readonly SpriteRenderer[] _motes;
        readonly float[] _moteSeed;
        readonly float _h;
        readonly Color _c;
        float _vis = 1;

        /// <summary>How much brighter the body's rim light is at these stars (1 for a 1★ hunter).</summary>
        /// <summary>The star layers an Echo shows at each rank: an aura at 3, rune and sparks at 4, the halo at 5.</summary>
        public static int EchoStars(int tier) => tier >= 5 ? 5 : tier == 4 ? 4 : tier == 3 ? 2 : 0;

        /// <summary>The star layers a roster key shows: a hunter's stars, Kai's rank, or an Echo's rank.</summary>
        public static int ForKey(PlayerSave s, string key)
        {
            if (key == "kai") return KaiStars(GameData.RankOf(s.kai.level));
            if (key.StartsWith("echo:")) { var e = s.EchoOf(key.Substring(5)); return e != null ? EchoStars(e.tier) : 0; }
            return Progression.StarsOf(s, key);
        }

        /// <summary>Kai's hunter rank (E up to S) as star layers, so Kai's look grows with rank.</summary>
        public static int KaiStars(string rank) => rank switch { "S" => 6, "A" => 5, "B" => 4, "C" => 3, "D" => 2, _ => 1 };

        public static float RimBoost(int stars) => stars >= 6 ? 1.6f : 1 + Mathf.Max(0, stars - 1) * 0.08f;

        /// <summary>The colour of the rank layers: the hunter's own colour, warming to gold as the stars rise.</summary>
        public static Color Tint(Color hunter, int stars) => Color.Lerp(hunter, Palette.SurgeGold, Mathf.Clamp01((stars - 2) / 4f) * 0.6f);

        public static RankLook Attach(Transform root, int stars, Color hunter, float height, int order, bool flat3d)
            => stars >= 2 ? new RankLook(root, stars, hunter, height, order, flat3d) : null;

        RankLook(Transform root, int stars, Color hunter, float height, int order, bool flat3d)
        {
            Stars = stars;
            _h = height;
            _c = Tint(hunter, stars);
            _face = new GameObject("rank-look").transform;
            _face.SetParent(root, false);

            _aura = Sprite(_face, "aura", Art.S(Art.GlowTex), order - 1);
            _aura.transform.localPosition = Vector3.up * height * 0.5f;
            _aura.transform.localScale = new Vector3(height * 0.9f, height * 1.15f, 1);

            if (stars >= 3)
            {
                _rune = Sprite(root, "rank-rune", Art.S(Art.RingTex), order - 1);
                if (flat3d)
                {
                    _rune.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    _rune.transform.localPosition = Vector3.up * 0.04f;
                    _rune.transform.localScale = Vector3.one * height * 0.5f;
                }
                else _rune.transform.localScale = new Vector3(height * 0.66f, height * 0.2f, 1);
            }
            if (stars >= 4)
            {
                _motes = new SpriteRenderer[stars >= 6 ? 9 : 6];
                _moteSeed = new float[_motes.Length];
                for (int i = 0; i < _motes.Length; i++)
                {
                    _motes[i] = Sprite(_face, "mote", Art.S(Art.GlowTex), order + 1);
                    _moteSeed[i] = i / (float)_motes.Length + Random.value * 0.1f;
                }
            }
            if (stars >= 5)
            {
                _halo = Sprite(_face, "halo", Art.CircleRing, order - 1);
                _halo.transform.localPosition = new Vector3(0, height * 0.97f, 0);
                _halo.transform.localScale = new Vector3(height * 0.32f, height * 0.1f, 1);
            }
            if (stars >= 6)
            {
                _aura2 = Sprite(_face, "aura-core", Art.S(Art.GlowTex), order - 1);
                _aura2.transform.localPosition = Vector3.up * height * 0.55f;
                _aura2.transform.localScale = new Vector3(height * 0.5f, height * 0.75f, 1);
                _wingL = Sprite(_face, "wing", Art.S(Art.GlowTex), order - 1);
                _wingR = Sprite(_face, "wing", Art.S(Art.GlowTex), order - 1);
            }
            Tick(0, 1);
        }

        static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = Art.Additive;
            sr.sortingOrder = order;
            return sr;
        }

        /// <param name="facing">The rotation of the painted body, so the layers stand in front of the camera with it.</param>
        public void Tick(float t, float vis, Quaternion? facing = null)
        {
            _vis = vis;
            if (facing.HasValue) _face.rotation = facing.Value;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
            float a = (Stars >= 6 ? 0.42f : 0.18f + Stars * 0.03f) * (0.8f + 0.2f * pulse) * vis;
            _aura.color = _c.WithA(a);
            if (_aura2) _aura2.color = Color.Lerp(_c, Color.white, 0.5f).WithA(0.3f * (0.7f + 0.3f * pulse) * vis);
            if (_rune)
            {
                _rune.color = _c.WithA((0.35f + 0.15f * pulse) * vis);
                _rune.transform.Rotate(0, 0, -25f * Time.deltaTime, Space.Self);
            }
            if (_halo)
            {
                _halo.color = Palette.SurgeCore.WithA((0.65f + 0.25f * pulse) * vis);
                _halo.transform.localPosition = new Vector3(0, _h * (0.97f + 0.015f * Mathf.Sin(t * 1.6f)), 0);
            }
            if (_motes != null)
                for (int i = 0; i < _motes.Length; i++)
                {
                    // Sparks drift up around the body and fade out near the head.
                    float k = Mathf.Repeat(t * 0.32f + _moteSeed[i], 1f);
                    float side = (i % 2 == 0 ? -1 : 1) * (0.22f + 0.12f * Mathf.Sin(i * 2.3f));
                    _motes[i].transform.localPosition = new Vector3(side * _h + Mathf.Sin(t * 1.3f + i) * 0.08f, k * _h * 1.05f, -0.02f);
                    float s = _h * 0.06f * (1 - k * 0.5f);
                    _motes[i].transform.localScale = new Vector3(s, s, 1);
                    _motes[i].color = Color.Lerp(_c, Color.white, 0.4f).WithA(Mathf.Sin(k * Mathf.PI) * 0.9f * vis);
                }
            if (_wingL)
            {
                float spread = 32 + 6 * Mathf.Sin(t * 1.4f);
                for (int k = 0; k < 2; k++)
                {
                    var w = k == 0 ? _wingL : _wingR;
                    float sgn = k == 0 ? -1 : 1;
                    w.transform.localPosition = new Vector3(sgn * _h * 0.2f, _h * 0.66f, 0);
                    w.transform.localRotation = Quaternion.Euler(0, 0, -sgn * spread);
                    w.transform.localScale = new Vector3(_h * 0.16f, _h * 0.62f, 1);
                    w.color = Color.Lerp(_c, Color.white, 0.35f).WithA((0.32f + 0.12f * pulse) * vis);
                }
            }
        }

        public void SetVisible(float vis) => _vis = vis;
        public float Visible => _vis;
    }

    /// <summary>
    /// The same star layers on a portrait in the menus: aura, rune, wings behind the art; sparks and halo in front.
    /// Add the back layer before the portrait image and the front layer after it, both over the portrait's rect.
    /// </summary>
    public sealed class UiRankLook : MonoBehaviour
    {
        int _stars; Color _c; bool _front;
        Image _aura, _rune, _halo, _wingL, _wingR;
        Image[] _motes;

        public static void Add(RectTransform parent, Vector2 center, Vector2 size, int stars, Color hunter, bool front)
        {
            if (stars < 2) return;
            var rt = Ui.Rect(parent, front ? "rank-front" : "rank-back");
            rt.AtC(0.5f, 1, center.x, center.y, size.x, size.y);
            var look = rt.gameObject.AddComponent<UiRankLook>();
            look.Init(stars, RankLook.Tint(hunter, stars), front);
        }

        Image Layer(string name, Sprite sprite)
        {
            var img = Ui.Image(transform, sprite, Color.clear, name);
            img.raycastTarget = false;
            img.material = Art.Additive;
            return img;
        }

        void Init(int stars, Color c, bool front)
        {
            _stars = stars; _c = c; _front = front;
            if (!front)
            {
                _aura = Layer("aura", Art.Glow);
                _aura.rectTransform.AtC(0.5f, 0.5f, 0, 0, 1, 1);
                if (stars >= 3) { _rune = Layer("rune", Art.CircleRing); }
                if (stars >= 6) { _wingL = Layer("wing", Art.Glow); _wingR = Layer("wing", Art.Glow); }
            }
            else
            {
                if (stars >= 4)
                {
                    _motes = new Image[stars >= 6 ? 12 : 8];
                    for (int i = 0; i < _motes.Length; i++) _motes[i] = Layer("mote", Art.Glow);
                }
                if (stars >= 5) _halo = Layer("halo", Art.CircleRing);
            }
            Update();
        }

        void Update()
        {
            var size = ((RectTransform)transform).rect.size;
            float w = size.x, h = size.y, t = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
            if (_aura)
            {
                _aura.rectTransform.sizeDelta = new Vector2(w * 0.95f, h * 1.05f);
                _aura.color = _c.WithA((_stars >= 6 ? 0.55f : 0.2f + _stars * 0.04f) * (0.8f + 0.2f * pulse));
            }
            if (_rune)
            {
                _rune.rectTransform.AtC(0.5f, 0, 0, h * 0.04f, w * 0.55f, w * 0.14f);
                _rune.color = _c.WithA(0.45f + 0.2f * pulse);
            }
            if (_wingL)
            {
                float spread = 30 + 5 * Mathf.Sin(t * 1.4f);
                for (int k = 0; k < 2; k++)
                {
                    var img = k == 0 ? _wingL : _wingR;
                    float sgn = k == 0 ? -1 : 1;
                    img.rectTransform.AtC(0.5f, 0.5f, sgn * w * 0.16f, h * 0.14f, w * 0.18f, h * 0.62f);
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, -sgn * spread);
                    img.color = Color.Lerp(_c, Color.white, 0.35f).WithA(0.45f + 0.15f * pulse);
                }
            }
            if (_halo)
            {
                _halo.rectTransform.AtC(0.5f, 1, 0, -h * (0.05f + 0.01f * Mathf.Sin(t * 1.6f)), w * 0.26f, w * 0.07f);
                _halo.color = Palette.SurgeCore.WithA(0.75f + 0.2f * pulse);
            }
            if (_motes != null)
                for (int i = 0; i < _motes.Length; i++)
                {
                    float k = Mathf.Repeat(t * 0.28f + i / (float)_motes.Length, 1f);
                    float side = (i % 2 == 0 ? -1 : 1) * (0.2f + 0.1f * Mathf.Sin(i * 2.3f));
                    float s = w * 0.035f * (1 - k * 0.5f);
                    _motes[i].rectTransform.AtC(0.5f, 0, side * w + Mathf.Sin(t * 1.3f + i) * 8, k * h, s, s);
                    _motes[i].color = Color.Lerp(_c, Color.white, 0.4f).WithA(Mathf.Sin(k * Mathf.PI) * 0.9f);
                }
        }
    }
}
