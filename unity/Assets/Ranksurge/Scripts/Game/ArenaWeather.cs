using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The air of a painted stage: one particle system of at most 60 particles and up to two soft mist
    /// sheets per district, so the rain, spores and embers in the paintings move. Particles are hidden by
    /// the fighters in front of them. Everything is a child of the stage and goes with it.
    /// </summary>
    public sealed class ArenaWeather : MonoBehaviour
    {
        /// <summary>One district's air. Speeds are metres a second; Wind is along the screen, to the right.</summary>
        public struct Look
        {
            public Color Color; public int Count; public float Size, Fall, Wind, Drift, Life; public bool Streak;
            /// <summary>Particle colour strength; above 1 feeds the bloom.</summary>
            public float Glow;
            public Color Mist; public int Mists;
            /// <summary>Distant lightning now and then (never with Reduce flashing).</summary>
            public bool Lightning;
        }

        public const int MaxParticles = 60, MaxMists = 2;

        public static Look For(int district)
        {
            switch (Mathf.Clamp(district, 0, 6))
            {
                case 0: return new Look { Color = Palette.Hex("#FFB648"), Count = 34, Size = 0.07f, Fall = -0.45f, Wind = 0.25f, Drift = 0.35f, Life = 5, Glow = 2.4f };           // lantern sparks
                case 1: return new Look { Color = Palette.Hex("#BFD9F2").WithA(0.35f), Count = 60, Size = 0.035f, Fall = 13, Wind = -3.2f, Life = 0.8f, Streak = true, Glow = 1, Mist = Palette.Hex("#8FB4D0").WithA(0.07f), Mists = 2 }; // slanted rain
                case 2: return new Look { Color = Palette.Hex("#B6F04A"), Count = 36, Size = 0.075f, Fall = -0.12f, Wind = 0.1f, Drift = 0.45f, Life = 7, Glow = 1.7f, Mist = Palette.Hex("#7FA85A").WithA(0.05f), Mists = 1 }; // spores
                case 3: return new Look { Color = Palette.Hex("#C9DBFF").WithA(0.25f), Count = 45, Size = 0.025f, Fall = 11, Wind = -1.2f, Life = 0.9f, Streak = true, Glow = 1, Lightning = true }; // fine rain
                case 4: return new Look { Color = Palette.Hex("#FF6A2A"), Count = 48, Size = 0.07f, Fall = -0.9f, Wind = 0.5f, Drift = 0.5f, Life = 4, Glow = 2.6f, Mist = Palette.Hex("#C2402A").WithA(0.08f), Mists = 1 }; // embers over a red floor haze
                case 5: return new Look { Color = Palette.Hex("#E9A2FF"), Count = 30, Size = 0.11f, Fall = -0.6f, Drift = 0.2f, Life = 6, Glow = 1.9f };                             // rising shards
                default: return new Look { Color = Palette.Hex("#F6EFD8").WithA(0.8f), Count = 44, Size = 0.06f, Fall = 0.7f, Wind = 0.3f, Drift = 0.4f, Life = 7, Glow = 1.3f, Mist = Palette.Hex("#9FB0D8").WithA(0.05f), Mists = 1 }; // light snow, gold in the light
            }
        }

        Look _look;
        SpriteRenderer[] _mist;
        SpriteRenderer _flash;
        float _nextFlash, _flashAt = -9;

        public static ArenaWeather Build(Transform parent, int district)
        {
            var go = new GameObject("weather");
            go.transform.SetParent(parent, false);
            // The box the air fills: over the field, along the screen's width.
            go.transform.localPosition = Arena.FormationCenter + Vector3.up * 2.6f;
            go.transform.localRotation = Quaternion.LookRotation(Arena.FormationAway);
            var w = go.AddComponent<ArenaWeather>();
            w._look = For(district);
            w.Particles(district);
            w.Mist();
            return w;
        }

        void Particles(int district)
        {
            var l = _look;
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = Mathf.Min(l.Count, MaxParticles);
            main.startLifetime = new ParticleSystem.MinMaxCurve(l.Life * 0.7f, l.Life * 1.2f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(l.Size * 0.6f, l.Size * 1.4f);
            main.startColor = l.Color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission;
            em.rateOverTime = l.Count / Mathf.Max(0.1f, l.Life);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // Rain starts above the screen and falls through it; motes start anywhere.
            shape.scale = new Vector3(14, l.Streak ? 1 : 6, 9);
            shape.position = new Vector3(0, l.Streak ? 5 : 0, 0);
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = l.Wind; v.y = -l.Fall; v.z = 0;
            if (l.Drift > 0)
            {
                var n = ps.noise;
                n.enabled = true;
                n.strength = l.Drift;
                n.frequency = 0.3f;
                n.quality = ParticleSystemNoiseQuality.Low;
            }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Art.AdditiveGround) { name = "weather", mainTexture = l.Streak ? Art.SparkTex : district == 5 ? Art.ShardTex : Art.SoftDotTex };
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", l.Glow);
            r.material = mat;
            r.sortingOrder = Fx.OrderBack + 5;
            r.renderMode = l.Streak ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (l.Streak) { r.velocityScale = 0.035f; r.lengthScale = 1.5f; }
            ps.Play();
        }

        void Mist()
        {
            _mist = new SpriteRenderer[Mathf.Min(_look.Mists, MaxMists)];
            for (int i = 0; i < _mist.Length; i++) _mist[i] = Sheet("mist-" + i, Art.SmokeTex, _look.Mist, Fx.OrderBack - 8);
            if (_look.Lightning)
            {
                _flash = Sheet("far-flash", Art.GlowTex, Color.clear, Fx.OrderBack - 15);
                _nextFlash = Time.time + Random.Range(6f, 12f);
            }
        }

        SpriteRenderer Sheet(string name, Texture2D tex, Color c, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.S(tex);
            sr.sharedMaterial = Art.Additive;
            sr.color = c;
            sr.sortingOrder = order;
            Fx.SetIntensity(sr, 1f);
            return sr;
        }

        void LateUpdate()
        {
            var cam = App.I != null ? App.I.Cam : Camera.main;
            if (cam == null) return;
            float t = Time.time;
            for (int i = 0; i < _mist.Length; i++)
            {
                // Low and wide behind the fighters, drifting slowly across.
                var tr = _mist[i].transform;
                tr.position = Arena.FormationCenter + Arena.FormationAway * (3.5f + i * 2.5f) + Vector3.up * 0.9f
                    + Arena.FormationSide * Mathf.Sin(t * 0.07f + i * 2.4f) * 2.2f;
                tr.rotation = cam.transform.rotation;
                tr.localScale = new Vector3(13, 3.2f, 1);
            }
            if (_flash == null) return;
            if (FeelSettings.ReduceFlashing) { _flash.color = Color.clear; return; }
            if (t > _nextFlash)
            {
                _flashAt = t;
                _nextFlash = t + Random.Range(11f, 20f);
                _flash.transform.position = cam.transform.position + cam.transform.forward * 60f + cam.transform.up * 16f + cam.transform.right * Random.Range(-14f, 14f);
                _flash.transform.rotation = cam.transform.rotation;
                _flash.transform.localScale = new Vector3(46, 28, 1);
            }
            // One soft swell and fade, not a flicker.
            float k = (t - _flashAt) / 0.7f;
            _flash.color = Palette.Hex("#AFC4FF").WithA(k < 0 || k > 1 ? 0 : 0.22f * Mathf.Sin(k * Mathf.PI));
        }
    }
}
