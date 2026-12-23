using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Two original music loops synthesised at startup on a background thread (no audio files): a calm city theme for menus and the
    /// map, and a driving theme for battles. Notes wrap around the end of the buffer so each loop is seamless.
    /// Switching screens crossfades between them.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        const int Rate = 22050;
        public enum Track { None, City, Battle }

        static Music _i;
        AudioSource _a, _b;
        AudioClip _city, _battle;
        Task<float[]> _cityNotes, _battleNotes;
        Track _want = Track.None, _playing = Track.None;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("music-volume", 0.55f);
            set { PlayerPrefs.SetFloat("music-volume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>While true (a story voice line is playing), music drops to a third so the voice is clear.</summary>
        public static bool Duck;

        public static void Init(GameObject host)
        {
            _i = host.AddComponent<Music>();
            _i._a = host.AddComponent<AudioSource>();
            _i._b = host.AddComponent<AudioSource>();
            foreach (var s in new[] { _i._a, _i._b }) { s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; }
            // Tens of millions of sine calls: on the main thread this froze the first screen and the first battle.
            // The battle loop follows the city one, so it is ready long before the first fight and uses one core.
            _i._cityNotes = Task.Run(CityNotes);
            _i._battleNotes = _i._cityNotes.ContinueWith(_ => BattleNotes(), TaskScheduler.Default);
        }

        public static void Play(Track t) { if (_i != null) _i._want = t; }

        void Update()
        {
            // A track that is still being computed starts as soon as it is ready; until then the old one plays on.
            if (_want != _playing && Ready(_want))
            {
                var clip = _want == Track.City ? (_city ??= Clip("music-city", _cityNotes)) : _want == Track.Battle ? (_battle ??= Clip("music-battle", _battleNotes)) : null;
                // The old track fades out on _b while the new one starts on _a.
                (_a, _b) = (_b, _a);
                _a.clip = clip; _a.volume = 0;
                if (clip != null) _a.Play();
                _playing = _want;
            }
            float target = Volume * (_playing == Track.Battle ? 0.8f : 0.7f) * (Duck ? 0.35f : 1f);
            float k = Time.unscaledDeltaTime / 1.2f;
            _a.volume = Mathf.MoveTowards(_a.volume, _a.clip != null ? target : 0, k);
            _b.volume = Mathf.MoveTowards(_b.volume, 0, k);
            if (_b.volume <= 0 && _b.isPlaying) _b.Stop();
        }

        bool Ready(Track t) => t == Track.City ? _cityNotes.IsCompleted : t != Track.Battle || _battleNotes.IsCompleted;

        static AudioClip Clip(string name, Task<float[]> notes)
        {
            if (notes.IsFaulted) { Debug.LogWarning($"{name} could not be made: {notes.Exception?.GetBaseException().Message}"); return null; }
            var clip = AudioClip.Create(name, notes.Result.Length, 1, Rate, false);
            clip.SetData(notes.Result, 0);
            return clip;
        }

        // ---------- synthesis (runs on a background thread: no Unity objects below this line) ----------

        static float Hz(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);

        /// <summary>Adds one note to the loop. The note may run past the end; it wraps to the start.</summary>
        static void Note(float[] buf, float start, float dur, float freq, Func<float, float, float> osc, float attack, float release, float gain)
        {
            int n = buf.Length;
            int s0 = (int)(start * Rate), len = (int)((dur + release) * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = t < attack ? t / attack : t < dur ? 1 : Mathf.Max(0, 1 - (t - dur) / release);
                buf[(s0 + i) % n] += osc(t, freq) * env * gain;
            }
        }

        static float Soft(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t) + 0.35f * Mathf.Sin(4 * Mathf.PI * f * t) + 0.12f * Mathf.Sin(6 * Mathf.PI * f * t);
        static float Pad(float t, float f) =>
            0.5f * Mathf.Sin(2 * Mathf.PI * f * 0.997f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * f * 1.003f * t) + 0.22f * Mathf.Sin(4 * Mathf.PI * f * t) + 0.1f * Mathf.Sin(6 * Mathf.PI * f * t);
        static float Pluck(float t, float f) => (Mathf.Sin(2 * Mathf.PI * f * t) + 0.5f * Mathf.Sin(4 * Mathf.PI * f * t) * Mathf.Exp(-t * 12)) * Mathf.Exp(-t * 5);
        static float Saw(float t, float f)
        {
            float v = 0;
            for (int h = 1; h <= 6; h++) v += Mathf.Sin(2 * Mathf.PI * f * h * t) / h;
            return v * 0.6f;
        }

        static void Echo(float[] buf, float delay, float feedback)
        {
            int d = (int)(delay * Rate), n = buf.Length;
            var wet = new float[n];
            // Two passes around the loop so the echo tail wraps cleanly.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++) wet[i] = buf[(i - d + n) % n] * feedback + wet[(i - d + n) % n] * feedback;
            for (int i = 0; i < n; i++) buf[i] += wet[i];
        }

        static float[] Finish(float[] buf)
        {
            float peak = 0.0001f;
            foreach (var v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = 0.75f / peak;
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * g * 1.2f) * 0.85f;
            return buf;
        }

        /// <summary>A minor, 84 bpm: soft pad, a plucked arpeggio with echo, and a slow bass.</summary>
        static float[] CityNotes()
        {
            const float bpm = 84; float beat = 60f / bpm;
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 50, 53, 57 }, new[] { 52, 56, 59 } };
            var buf = new float[(int)(chords.Length * 4 * beat * Rate)];
            for (int bar = 0; bar < chords.Length; bar++)
            {
                float t0 = bar * 4 * beat;
                var c = chords[bar];
                foreach (var m in c) Note(buf, t0, 4 * beat, Hz(m), Pad, 0.6f, 0.9f, 0.07f);
                Note(buf, t0, 2 * beat, Hz(c[0] - 12), Soft, 0.02f, 0.4f, 0.22f);
                Note(buf, t0 + 2 * beat, 2 * beat, Hz(c[0] - 12), Soft, 0.02f, 0.4f, 0.16f);
                int[] arp = { c[0] + 12, c[1] + 12, c[2] + 12, c[1] + 12, c[0] + 24, c[2] + 12, c[1] + 12, c[2] + 12 };
                for (int k = 0; k < 8; k++)
                    Note(buf, t0 + k * beat * 0.5f, beat * 0.45f, Hz(arp[k]), Pluck, 0.004f, 0.25f, k == 0 ? 0.16f : 0.11f);
            }
            Echo(buf, beat * 0.75f, 0.3f);
            return Finish(buf);
        }

        /// <summary>D minor, 140 bpm: kick, snare and hats, a pulsing bass, a saw pad and a lead hook.</summary>
        static float[] BattleNotes()
        {
            const float bpm = 140; float beat = 60f / bpm;
            int[][] chords = { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 } };
            var buf = new float[(int)(chords.Length * 4 * beat * Rate)];
            var rnd = new System.Random(5);
            float N() => (float)(rnd.NextDouble() * 2 - 1);
            Func<float, float, float> kick = (t, f) => Mathf.Sin(2 * Mathf.PI * (45 * t + 105 * (1 - Mathf.Exp(-t * 30)) / 30)) * Mathf.Exp(-t * 9);
            Func<float, float, float> snare = (t, f) => (N() * 0.8f + 0.5f * Mathf.Sin(2 * Mathf.PI * 190 * t)) * Mathf.Exp(-t * 16);
            Func<float, float, float> hat = (t, f) => N() * Mathf.Sin(2 * Mathf.PI * 7000 * t) * Mathf.Exp(-t * 60);
            int[] hook = { 74, 72, 69, 72, 74, 77, 76, 72 };
            for (int bar = 0; bar < chords.Length; bar++)
            {
                float t0 = bar * 4 * beat;
                var c = chords[bar];
                for (int b = 0; b < 4; b++)
                {
                    Note(buf, t0 + b * beat, 0.3f, 0, kick, 0.001f, 0.05f, 0.5f);
                    if (b % 2 == 1) Note(buf, t0 + b * beat, 0.2f, 0, snare, 0.001f, 0.05f, 0.28f);
                    for (int h = 0; h < 2; h++) Note(buf, t0 + (b + h * 0.5f) * beat, 0.05f, 0, hat, 0.001f, 0.02f, h == 1 ? 0.12f : 0.07f);
                }
                for (int k = 0; k < 8; k++)
                {
                    int m = c[0] - 12 + (k % 4 == 3 ? 12 : 0);
                    Note(buf, t0 + k * beat * 0.5f, beat * 0.42f, Hz(m), Saw, 0.005f, 0.05f, 0.16f);
                }
                foreach (var m in c) Note(buf, t0, 4 * beat, Hz(m + 12), Saw, 0.08f, 0.3f, 0.035f);
                if (bar >= 4)
                {
                    // The hook comes in for the second half of the loop.
                    for (int k = 0; k < 4; k++)
                        Note(buf, t0 + k * beat, beat * 0.8f, Hz(hook[(bar * 4 + k) % hook.Length]), Soft, 0.01f, 0.15f, 0.09f);
                }
            }
            Echo(buf, beat * 0.5f, 0.18f);
            return Finish(buf);
        }
    }
}
