using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Effect primitives in world space: particle emitters, glowing sprites, beams and chains,
    /// camera shake and hit-stop. Battle choreography is built from these (see SkillFx).
    /// </summary>
    public static class Fx
    {
        public const int OrderBack = -50, OrderUnits = 0, OrderFx = 60, OrderTop = 80;
        static Transform _root;
        static readonly Dictionary<string, ParticleSystem> _emitters = new Dictionary<string, ParticleSystem>();
        static MaterialPropertyBlock _mpb;

        public static Transform Root
        {
            get
            {
                if (_root == null) { _root = new GameObject("Fx").transform; }
                return _root;
            }
        }

        public enum Kind { Spark, Glow, Ember, Smoke, Debris, Petal, Plus, Frost, Bolt }

        /// <summary>Persistent particle systems, one per look. Calls emit particles into them.</summary>
        static ParticleSystem Emitter(Kind kind)
        {
            string key = kind.ToString();
            if (_emitters.TryGetValue(key, out var ps) && ps != null) return ps;
            var go = new GameObject("emitter-" + key);
            go.transform.SetParent(Root, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.playOnAwake = false;
            main.maxParticles = 1500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;

            float gravity = 0, drag = 0;
            Texture2D tex = Art.GlowTex;
            bool stretch = false, alphaBlend = false;
            AnimationCurve size = AnimationCurve.EaseInOut(0, 1, 1, 0);
            float intensity = 2.2f;
            switch (kind)
            {
                case Kind.Spark: tex = Art.SparkTex; stretch = true; drag = 3.5f; gravity = 0.35f; intensity = 3f; break;
                case Kind.Glow: tex = Art.GlowTex; drag = 2.5f; size = new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.15f, 1), new Keyframe(1, 0)); break;
                case Kind.Ember: tex = Art.SoftDotTex; drag = 0.8f; gravity = -0.12f; intensity = 3f; break;
                case Kind.Smoke: tex = Art.SmokeTex; alphaBlend = true; drag = 2f; gravity = -0.05f; size = AnimationCurve.EaseInOut(0, 0.5f, 1, 1.4f); break;
                case Kind.Debris: tex = Art.ShardTex; gravity = 2.2f; drag = 0.5f; size = AnimationCurve.Linear(0, 1, 1, 0.6f); intensity = 1.6f; break;
                case Kind.Petal: tex = Art.PetalTex; gravity = 0.15f; drag = 1.5f; size = AnimationCurve.Linear(0, 1, 1, 0.4f); intensity = 1.4f; break;
                case Kind.Plus: tex = Art.PlusTex; gravity = -0.25f; drag = 1f; intensity = 2.2f; break;
                case Kind.Frost: tex = Art.ShardTex; gravity = 0.6f; drag = 1.2f; intensity = 2.4f; break;
                case Kind.Bolt: tex = Art.SparkTex; stretch = true; drag = 0; intensity = 4f; break;
            }
            main.gravityModifier = gravity;
            if (drag > 0)
            {
                var lv = ps.limitVelocityOverLifetime;
                lv.enabled = true;
                lv.drag = drag;
                lv.multiplyDragByParticleSize = false;
                lv.multiplyDragByParticleVelocity = false;
            }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, size);

            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = alphaBlend ? new Material(Art.SpriteFx) : new Material(Art.Additive);
            mat.mainTexture = tex;
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", intensity);
            if (alphaBlend && mat.HasProperty("_Rim")) mat.SetColor("_Rim", new Color(0, 0, 0, 0));
            r.material = mat;
            r.sortingOrder = alphaBlend ? OrderFx - 5 : OrderFx;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 2.2f;
            }
            else r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            _emitters[key] = ps;
            return ps;
        }

        static bool _warm;

        /// <summary>
        /// Makes the effect pictures and particle systems a battle can need, one a frame, so the first shield or
        /// ultimate doesn't stop to draw them. Runs once per game, while the first battle opens.
        /// </summary>
        public static IEnumerator Prewarm()
        {
            if (_warm) yield break;
            foreach (Kind k in System.Enum.GetValues(typeof(Kind))) { Emitter(k); yield return null; }
            var pictures = new System.Func<Object>[]
            {
                () => Art.HexTex, () => Art.SpeedLines, () => Art.SlashTex, () => Art.RingTex, () => Art.BeamTex,
                () => Art.ChainTex, () => Art.BoltTex, () => Art.NoiseTex, () => Art.FadeDownTex,
            };
            foreach (var make in pictures) { make(); yield return null; }
            _warm = true;
        }

        /// <summary>Emits count particles at pos, flying outward in a spread around dirDeg.</summary>
        public static void Burst(Kind kind, Vector3 pos, Color color, int count, float speed, float size, float life,
            float dirDeg = 90, float spreadDeg = 360, float radius = 0.05f, float speedJitter = 0.5f, float spin = 0)
        {
            var ps = Emitter(kind);
            var ep = new ParticleSystem.EmitParams();
            var facing = Facing;
            for (int i = 0; i < count; i++)
            {
                float ang = (dirDeg + Random.Range(-spreadDeg, spreadDeg) * 0.5f) * Mathf.Deg2Rad;
                var dir = facing * new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0);
                var off = facing * (Vector3)(Random.insideUnitCircle * radius);
                ep.position = pos + off;
                ep.velocity = dir * speed * Random.Range(1 - speedJitter, 1 + speedJitter);
                ep.startSize = size * Random.Range(0.6f, 1.3f);
                ep.startLifetime = life * Random.Range(0.7f, 1.3f);
                ep.startColor = color;
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = spin * Random.Range(-1f, 1f);
                ps.Emit(ep, 1);
            }
        }

        /// <summary>A glowing additive sprite that scales and fades out, then destroys itself.</summary>
        public static SpriteRenderer Flash(Texture2D tex, Vector3 pos, Color color, float fromScale, float toScale, float duration,
            float rotation = 0, float intensity = 2.5f, int order = OrderFx, System.Func<float, float> ease = null, float holdAlpha = 0.15f)
        {
            if (FeelSettings.ReduceFlashing && order >= OrderFx && !FlashAllowed(pos)) color.a = 0;
            var sr = GlowSprite(tex, pos, color, fromScale, rotation, intensity, order);
            App.I.StartCoroutine(FlashRoutine(sr, fromScale, toScale, duration, ease ?? Ease.OutCubic, holdAlpha));
            return sr;
        }

        /// <summary>
        /// A ring (or other mark) lying on the ground at a fighter's feet, under the fighters. The same size
        /// spreads wider on screen lying down than it did standing up, so it is drawn a little smaller.
        /// </summary>
        public static SpriteRenderer GroundRing(Vector3 feet, Color color, float fromScale, float toScale, float duration,
            float intensity = 2.5f, Texture2D tex = null, float roll = 0)
        {
            var sr = Flash(tex != null ? tex : Art.RingTex, feet + Vector3.up * 0.04f, color, fromScale * GroundScale, toScale * GroundScale, duration, 0, intensity, OrderBack);
            sr.transform.rotation = Quaternion.Euler(90, roll, 0);
            sr.sharedMaterial = Art.AdditiveGround;
            return sr;
        }
        public const float GroundScale = 0.85f;

        /// <summary>The way the camera looks: effect sprites and bursts are drawn flat to it. The battle camera
        /// looks across the field at 45 degrees, so anything drawn in the world's X/Y plane is squeezed to 0.7 of its width.</summary>
        static Quaternion Facing
        {
            get { var cam = App.I != null ? App.I.Cam : null; return cam != null ? cam.transform.rotation : Quaternion.identity; }
        }

        // Reduce flashing: where and when effects flashed in the last second.
        static readonly List<(Vector3 pos, float time)> _flashes = new List<(Vector3, float)>();

        /// <summary>At most three flashes a second around one spot. Layers drawn in the same moment count as one flash.</summary>
        static bool FlashAllowed(Vector3 pos)
        {
            float now = Time.unscaledTime;
            _flashes.RemoveAll(f => now - f.time > 1f || f.time > now);
            int near = 0;
            foreach (var f in _flashes)
            {
                if ((f.pos - pos).sqrMagnitude > 4f) continue;
                if (now - f.time < 0.05f) return true;
                near++;
            }
            if (near >= 3) return false;
            _flashes.Add((pos, now));
            return true;
        }

        static IEnumerator FlashRoutine(SpriteRenderer sr, float a, float b, float duration, System.Func<float, float> ease, float hold)
        {
            var c = sr.color;
            yield return Tween.Value(duration, k =>
            {
                if (!sr) return;
                float s = Mathf.LerpUnclamped(a, b, k);
                sr.transform.localScale = new Vector3(s, s, 1);
                var cc = c; cc.a = c.a * (k < hold ? 1 : 1 - (k - hold) / (1 - hold));
                sr.color = cc;
            }, ease);
            if (sr) Object.Destroy(sr.gameObject);
        }

        public static SpriteRenderer GlowSprite(Texture2D tex, Vector3 pos, Color color, float scale, float rotation = 0, float intensity = 2.5f, int order = OrderFx)
        {
            var go = new GameObject("flash");
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1);
            go.transform.rotation = Facing * Quaternion.Euler(0, 0, rotation);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.S(tex);
            sr.sharedMaterial = Art.Additive;
            sr.color = color;
            sr.sortingOrder = order;
            SetIntensity(sr, intensity);
            return sr;
        }

        public static void SetIntensity(Renderer r, float intensity)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_Intensity", intensity);
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>A textured line (beam, chain, bolt). Returns it so the caller can animate points.</summary>
        public static LineRenderer Line(Texture2D tex, Color color, float width, int points, float intensity = 2.5f, bool tile = false, float tilesPerUnit = 1f)
        {
            var go = new GameObject("line");
            go.transform.SetParent(Root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.textureMode = tile ? LineTextureMode.Tile : LineTextureMode.Stretch;
            lr.sharedMaterial = Art.AdditiveWith(tex);
            lr.startColor = lr.endColor = color;
            lr.sortingOrder = OrderFx;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            lr.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_Intensity", intensity);
            _mpb.SetVector("_MainTex_ST", new Vector4(tile ? tilesPerUnit : 1, 1, 0, 0));
            lr.SetPropertyBlock(_mpb);
            return lr;
        }

        /// <summary>A jagged lightning bolt from a to b that flickers and fades.</summary>
        public static IEnumerator Bolt(Vector3 a, Vector3 b, Color color, float width = 0.35f, float duration = 0.35f, int segments = 12, float jag = 0.35f)
        {
            var lr = Line(Art.BeamTex, color, width, segments + 1, 4f);
            var core = Line(Art.BeamTex, Color.white, width * 0.35f, segments + 1, 5f);
            float t = 0;
            var pts = new Vector3[segments + 1];
            while (t < duration)
            {
                var perp = Vector3.Cross(b - a, Facing * Vector3.forward).normalized;
                for (int i = 0; i <= segments; i++)
                {
                    float k = i / (float)segments;
                    float off = (i == 0 || i == segments) ? 0 : Random.Range(-jag, jag) * Mathf.Sin(k * Mathf.PI);
                    pts[i] = Vector3.Lerp(a, b, k) + perp * off;
                }
                lr.SetPositions(pts); core.SetPositions(pts);
                float fade = 1 - t / duration;
                lr.startColor = lr.endColor = color.WithA(fade);
                core.startColor = core.endColor = Color.white.WithA(fade);
                t += 0.04f;
                yield return new WaitForSeconds(0.04f);
            }
            Object.Destroy(lr.gameObject); Object.Destroy(core.gameObject);
        }

        /// <summary>Glowing ball that flies from a to b along an arc, leaving a trail.</summary>
        public static IEnumerator Projectile(Vector3 a, Vector3 b, Color color, float size, float duration, float arc = 0.6f,
            Kind trail = Kind.Ember, Texture2D head = null, bool spinHead = false)
        {
            var core = GlowSprite(head ?? Art.GlowTex, a, color, size, 0, 3f, OrderFx + 2);
            var hot = GlowSprite(Art.GlowTex, a, Color.white, size * 0.45f, 0, 3f, OrderFx + 3);
            float t = 0;
            var prev = a;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                var p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
                if (core) core.transform.position = p;
                if (hot) hot.transform.position = p;
                var dir = p - prev;
                if (core && dir.sqrMagnitude > 0.0001f && !spinHead)
                {
                    // The head points along its path as the camera sees it.
                    var facing = Facing;
                    var seen = Quaternion.Inverse(facing) * dir;
                    core.transform.rotation = facing * Quaternion.Euler(0, 0, Mathf.Atan2(seen.y, seen.x) * Mathf.Rad2Deg);
                }
                if (core && spinHead) core.transform.Rotate(0, 0, 900 * Time.deltaTime);
                Burst(trail, p, color, 2, 0.6f, size * 0.45f, 0.35f, 0, 360, size * 0.2f);
                prev = p;
                yield return null;
            }
            if (core) Object.Destroy(core.gameObject);
            if (hot) Object.Destroy(hot.gameObject);
        }

        static readonly List<IFxUnit> _missed = new List<IFxUnit>();

        /// <summary>True while an action that misses everyone is playing: nothing lands, so nothing shakes, freezes or thuds.</summary>
        public static bool Whiff { get; private set; }

        /// <summary>Names the targets the playing action misses, so its effect shows no contact on them. Pass nothing once it is over.</summary>
        public static void Misses(IEnumerable<IFxUnit> missed = null, bool all = false)
        {
            _missed.Clear();
            if (missed != null) _missed.AddRange(missed);
            Whiff = all;
        }

        /// <summary>Standard hit: flash, sparks and a ring at the target.</summary>
        public static void Impact(Vector3 p, Color color, float power = 1f)
        {
            foreach (var m in _missed) if ((m.Center - p).sqrMagnitude < 0.36f) return;
            // Both start near full size: the hit-stop holds the first frame, so that is the one people see.
            Flash(Art.GlowTex, p, color, 1.6f * power, 2.6f * power, 0.28f, 0, 3f);
            Flash(Art.RingTex, p, color, 1.2f * power, 2.8f * power, 0.35f, 0, 2.5f);
            Burst(Kind.Spark, p, Color.Lerp(color, Color.white, 0.4f), (int)(14 * power), 9f * power, 0.32f, 0.35f);
            Burst(Kind.Glow, p, color, (int)(6 * power), 2.5f, 0.6f * power, 0.45f);
        }

        // ---------- camera ----------

        static float _trauma;
        /// <summary>Shakes the camera at least this hard. Hits close together take the strongest instead of adding up,
        /// so 3x speed does not shake harder than 1x.</summary>
        public static void Shake(float amount) { if (!Whiff) _trauma = Mathf.Clamp(amount, _trauma, 1.2f); }
        /// <summary>Adds to the shake: the long rumbles of the death cues are built from small steps.</summary>
        public static void Rumble(float amount) { _trauma = Mathf.Min(1.2f, _trauma + amount); }

        /// <summary>Called by App every frame: returns the camera offset for the current shake.</summary>
        public static Vector3 ShakeOffset(float dt)
        {
            if (_trauma <= 0) return Vector3.zero;
            _trauma = Mathf.Max(0, _trauma - dt * 1.8f);
            float s = _trauma * _trauma * 0.45f * FeelSettings.ShakeScale;
            float t = Time.unscaledTime * 35f;
            return new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2 * s, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2 * s, 0);
        }

        /// <summary>Freezes the action for a few frames on heavy hits.</summary>
        /// <summary>Shortest and longest freeze on a contact frame, in real seconds (60-90 ms).</summary>
        public const float HitStopMin = 0.06f, HitStopMax = 0.09f;
        static float _stopUntil;

        /// <summary>
        /// Freezes the battle for a moment on a contact frame. The length is held to 60-90 ms, and
        /// stops that overlap last as long as the longest one instead of adding up.
        /// </summary>
        public static IEnumerator HitStop(float seconds)
        {
            if (Whiff) yield break;
            float end = Time.realtimeSinceStartup + Mathf.Clamp(seconds, HitStopMin, HitStopMax);
            if (end > _stopUntil) _stopUntil = end;
            Time.timeScale = 0.03f;
            while (Time.realtimeSinceStartup < end) yield return null;
            if (Time.realtimeSinceStartup >= _stopUntil) App.I.ApplyTime();
        }

        public static void ClearAll()
        {
            Misses();
            foreach (var ps in _emitters.Values) if (ps) ps.Clear();
            if (_root == null) return;
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                var c = _root.GetChild(i);
                if (!c.name.StartsWith("emitter-")) Object.Destroy(c.gameObject);
            }
        }
    }
}
