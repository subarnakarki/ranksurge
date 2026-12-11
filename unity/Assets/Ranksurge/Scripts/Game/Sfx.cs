using System;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Sound effects synthesised at startup (no audio files): noise bursts, tones and sweeps shaped
    /// with envelopes. Placeholder quality, but every hit and skill has a sound.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 44100;
        static AudioSource[] _pool;
        static int _next;
        public static bool Muted;

        public static AudioClip Click, Hit, HeavyHit, Slash, Zap, Fire, Ice, Heal, Shield, Chain, Whoosh, Ult, Victory, Defeat, Reveal, RevealBig, Coin, Boom, Stun;

        /// <summary>Turns sound effects on or off and remembers the choice on this device.</summary>
        public static void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt("sfx-muted", muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Init(GameObject host)
        {
            Muted = PlayerPrefs.GetInt("sfx-muted", 0) == 1;
            _pool = new AudioSource[10];
            for (int i = 0; i < _pool.Length; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0;
                _pool[i] = s;
            }
            var rnd = new System.Random(9);
            float N() => (float)(rnd.NextDouble() * 2 - 1);

            Click = Make("click", 0.05f, t => Mathf.Sin(t * 2 * Mathf.PI * 1800) * Env(t, 0.002f, 0.04f) * 0.4f);
            Hit = Make("hit", 0.18f, t => (N() * 0.7f + Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(180, 60, t / 0.18f))) * Env(t, 0.001f, 0.16f) * 0.6f);
            HeavyHit = Make("heavy", 0.4f, t => (N() * 0.6f * Env(t, 0.001f, 0.12f) + Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(120, 38, t / 0.4f)) * Env(t, 0.002f, 0.38f)) * 0.8f);
            Slash = Make("slash", 0.22f, t => BandNoise(N, t, 0.22f) * Env(t, 0.01f, 0.2f) * 0.55f);
            Whoosh = Make("whoosh", 0.3f, t => BandNoise(N, t, 0.3f) * Mathf.Sin(Mathf.PI * t / 0.3f) * 0.35f);
            Zap = Make("zap", 0.35f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * (900 + 400 * Mathf.Sin(t * 90)))) * Env(t, 0.002f, 0.33f) * 0.22f + N() * 0.15f * Env(t, 0.001f, 0.1f));
            Fire = Make("fire", 0.5f, t => N() * (0.5f + 0.5f * Mathf.Sin(t * 40)) * Env(t, 0.03f, 0.45f) * 0.45f);
            Ice = Make("ice", 0.45f, t => (Mathf.Sin(t * 2 * Mathf.PI * 2400) * 0.4f + Mathf.Sin(t * 2 * Mathf.PI * 3100) * 0.3f + N() * 0.2f) * Env(t, 0.001f, 0.4f) * 0.4f);
            Heal = Make("heal", 0.7f, t => (Mathf.Sin(t * 2 * Mathf.PI * 660) + Mathf.Sin(t * 2 * Mathf.PI * 990) * 0.6f + Mathf.Sin(t * 2 * Mathf.PI * 1320) * 0.3f) * Env(t, 0.02f, 0.65f) * 0.22f);
            Shield = Make("shield", 0.5f, t => (Mathf.Sin(t * 2 * Mathf.PI * 440) * Mathf.Sin(t * 2 * Mathf.PI * 7)) * Env(t, 0.01f, 0.45f) * 0.4f);
            Chain = Make("chain", 0.35f, t => (Mathf.Sin(t * 2 * Mathf.PI * 2200) * Mathf.Abs(Mathf.Sin(t * 120)) + N() * 0.3f) * Env(t, 0.002f, 0.32f) * 0.35f);
            Ult = Make("ult", 1.0f, t => (Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(110, 440, t)) * 0.5f + BandNoise(N, t, 1f) * 0.4f) * Mathf.Clamp01(t * 2) * Env(t, 0.01f, 0.98f) * 0.5f);
            Boom = Make("boom", 0.8f, t => (N() * Env(t, 0.001f, 0.5f) * 0.7f + Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(90, 30, t)) * Env(t, 0.001f, 0.78f)) * 0.8f);
            Stun = Make("stun", 0.5f, t => Mathf.Sin(t * 2 * Mathf.PI * (1200 + 300 * Mathf.Sin(t * 50))) * Env(t, 0.005f, 0.45f) * 0.2f);
            Coin = Make("coin", 0.35f, t => (t < 0.08f ? Mathf.Sin(t * 2 * Mathf.PI * 1568) : Mathf.Sin(t * 2 * Mathf.PI * 2093)) * Env(t, 0.002f, 0.33f) * 0.3f);
            Reveal = Make("reveal", 0.6f, t => Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(300, 900, t / 0.6f)) * Env(t, 0.01f, 0.55f) * 0.3f);
            RevealBig = Make("reveal-big", 1.4f, t => (Chord(t, 523, 659, 784) + Chord(t, 1046, 1318, 1568) * 0.4f * Mathf.Clamp01(t * 3)) * Env(t, 0.01f, 1.35f) * 0.2f + N() * 0.12f * Env(t, 0.001f, 0.3f));
            Victory = Make("victory", 1.6f, t => (t < 0.2f ? Chord(t, 523, 659, 784) : t < 0.4f ? Chord(t, 587, 740, 880) : Chord(t, 659, 831, 988)) * Env(t, 0.01f, 1.55f) * 0.22f);
            Defeat = Make("defeat", 1.4f, t => Chord(t, Mathf.Lerp(330, 220, t / 1.4f), Mathf.Lerp(392, 262, t / 1.4f), Mathf.Lerp(466, 311, t / 1.4f)) * Env(t, 0.02f, 1.35f) * 0.2f);
        }

        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (Muted || clip == null || _pool == null) return;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            s.pitch = pitch * UnityEngine.Random.Range(0.96f, 1.04f);
            s.PlayOneShot(clip, volume);
        }

        static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / (decay * 0.3f));
        static float Chord(float t, float a, float b, float c) => Mathf.Sin(t * 2 * Mathf.PI * a) + Mathf.Sin(t * 2 * Mathf.PI * b) + Mathf.Sin(t * 2 * Mathf.PI * c);

        // Cheap filtered noise: noise multiplied by a fast sine gives a band-limited hiss.
        static float BandNoise(Func<float> n, float t, float len) => n() * Mathf.Sin(t * 2 * Mathf.PI * Mathf.Lerp(3000, 600, t / len));
    }
}
