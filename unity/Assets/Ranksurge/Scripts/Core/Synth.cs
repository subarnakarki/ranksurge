using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    /// <summary>
    /// Makes the sound effects: noise, tones and sweeps shaped with envelopes. Plain arithmetic, so tests can measure
    /// every sound (plans/2026-12-23-audio-review.md).
    /// </summary>
    public static class Synth
    {
        public const int Rate = 44100;
        /// <summary>Effects that repeat all the time are made in this many versions.</summary>
        public const int Takes = 3;

        /// <summary>Every sound by name. The ones in Repeated also exist as name-1 and name-2.</summary>
        public static readonly string[] Names =
        {
            "click", "hit", "heavy", "slash", "whoosh", "zap", "fire", "ice", "heal", "shield", "chain", "ult", "boom", "stun", "coin",
            "reveal", "reveal-big", "victory", "defeat", "crit", "soak", "good", "bad", "poison", "turn", "ready", "fallen",
        };
        public static readonly string[] Repeated = { "hit", "heavy", "whoosh" };

        /// <summary>A wave whose pitch may change: it adds up the phase, so a sweep passes through exactly the pitches written.</summary>
        sealed class Osc
        {
            double _phase;
            public float Sin(float hz) { _phase += hz / Rate; return MathF.Sin((float)(_phase % 1) * 2 * MathF.PI); }
        }

        public static float[] Make(string name, int take = 0)
        {
            var rnd = new Random(9 + take * 131 + name.Length * 17);
            float N() => (float)(rnd.NextDouble() * 2 - 1);
            Osc a = new Osc(), b = new Osc(), c = new Osc(), d = new Osc();
            // Noise times a falling tone gives a band-limited hiss.
            float Hiss(float t, float len) => N() * a.Sin(Lerp(3000, 600, t / len));
            switch (name)
            {
                case "click": return Fill(0.05f, t => a.Sin(1800) * Env(t, 0.002f, 0.04f) * 0.4f);
                case "hit": return Warm(Fill(0.18f, t => (N() * 0.7f + a.Sin(Lerp(200, 90, t / 0.18f))) * Env(t, 0.001f, 0.16f) * 0.6f), 2.2f);
                case "heavy": return Warm(Fill(0.4f, t => {
                    float hz = Lerp(150, 70, t / 0.4f);
                    return N() * 0.8f * Env(t, 0.001f, 0.14f) + (a.Sin(hz) * 0.7f + b.Sin(hz * 3) * 0.45f + c.Sin(hz * 5) * 0.2f) * Env(t, 0.002f, 0.38f);
                }), 2.4f);
                case "boom": return Warm(Fill(0.8f, t => {
                    float hz = Lerp(120, 50, t / 0.8f);
                    return N() * Env(t, 0.001f, 0.5f) * 0.8f + (a.Sin(hz) * 0.7f + b.Sin(hz * 4) * 0.35f) * Env(t, 0.001f, 0.78f);
                }), 2.2f);
                case "slash": return Fill(0.22f, t => Hiss(t, 0.22f) * Env(t, 0.01f, 0.2f) * 0.55f);
                case "whoosh": return Fill(0.3f, t => Hiss(t, 0.3f) * MathF.Sin(MathF.PI * t / 0.3f) * 0.35f);
                case "zap": return Fill(0.35f, t => MathF.Sign(a.Sin(900 + 400 * MathF.Sin(t * 90))) * Env(t, 0.002f, 0.33f) * 0.22f + N() * 0.15f * Env(t, 0.001f, 0.1f));
                case "fire": return Fill(0.5f, t => N() * (0.5f + 0.5f * MathF.Sin(t * 40)) * Env(t, 0.03f, 0.45f) * 0.45f);
                case "ice": return Fill(0.45f, t => (a.Sin(2400) * 0.4f + b.Sin(3100) * 0.3f + N() * 0.2f) * Env(t, 0.001f, 0.4f) * 0.4f);
                case "heal": return Fill(0.7f, t => (a.Sin(660) + b.Sin(990) * 0.6f + c.Sin(1320) * 0.3f) * Env(t, 0.02f, 0.65f) * 0.22f);
                case "shield": return Fill(0.5f, t => a.Sin(440) * b.Sin(7) * Env(t, 0.01f, 0.45f) * 0.4f);
                case "chain": return Fill(0.35f, t => (a.Sin(2200) * MathF.Abs(MathF.Sin(t * 120)) + N() * 0.3f) * Env(t, 0.002f, 0.32f) * 0.35f);
                // Rises for half a second, holds, and lets go in the last fifth. It used to fade out while it was fading in.
                case "ult": return Warm(Fill(1.0f, t =>
                {
                    float hz = Lerp(110, 440, t);
                    return (a.Sin(hz) * 0.55f + b.Sin(hz * 1.5f) * 0.25f + c.Sin(hz * 2) * 0.2f + N() * d.Sin(Lerp(600, 3000, t)) * 0.35f)
                        * Clamp01(t * 2) * Clamp01((1 - t) / 0.2f) * 0.62f;
                }), 1.8f);
                case "stun": return Fill(0.5f, t => a.Sin(1200 + 300 * MathF.Sin(t * 50)) * Env(t, 0.005f, 0.45f) * 0.2f);
                case "coin": return Fill(0.35f, t => a.Sin(t < 0.08f ? 1568 : 2093) * Env(t, 0.002f, 0.33f) * 0.3f);
                case "reveal": return Fill(0.6f, t => a.Sin(Lerp(300, 900, t / 0.6f)) * Env(t, 0.01f, 0.55f) * 0.3f);
                case "reveal-big":
                {
                    Osc e = new Osc(), f = new Osc();
                    return Fill(1.4f, t => ((a.Sin(523) + b.Sin(659) + c.Sin(784)) + (d.Sin(1046) + e.Sin(1318) + f.Sin(1568)) * 0.4f * Clamp01(t * 3))
                        * Env(t, 0.01f, 1.35f) * 0.2f + N() * 0.12f * Env(t, 0.001f, 0.3f));
                }
                // F, G minor, then F over A: the major key that shares its notes with the D minor battle loops.
                case "victory": return Fill(1.6f, t =>
                {
                    int i = t < 0.2f ? 0 : t < 0.4f ? 1 : 2;
                    return (a.Sin(Pick(i, 349, 392, 440)) + b.Sin(Pick(i, 440, 466, 523)) + c.Sin(Pick(i, 523, 587, 698))) * (Env(t, 0.01f, 1.55f) + 0.15f * Env(MathF.Max(0, t - 0.4f), 0.01f, 1.2f) * (t > 0.4f ? 1 : 0)) * 0.24f;
                });
                case "defeat": return Fill(1.4f, t => (a.Sin(Lerp(294, 220, t / 1.4f)) + b.Sin(Lerp(349, 262, t / 1.4f)) + c.Sin(Lerp(440, 330, t / 1.4f))) * Env(t, 0.02f, 1.35f) * 0.2f);

                // A critical: a short bright ring over the hit.
                case "crit": return Fill(0.26f, t => (a.Sin(2640) * 0.6f + b.Sin(3960) * 0.35f + N() * 0.25f * Env(t, 0.001f, 0.03f)) * Env(t, 0.001f, 0.24f) * 0.5f);
                // A shield taking the damage: a glassy tick.
                case "soak": return Fill(0.16f, t => (a.Sin(1900) * 0.5f + b.Sin(2870) * 0.4f + c.Sin(4300) * 0.2f) * Env(t, 0.001f, 0.13f) * 0.35f);
                case "good": return Fill(0.3f, t => a.Sin(t < 0.1f ? 740 : 988) * Env(t, 0.01f, 0.28f) * 0.26f);
                case "bad": return Fill(0.32f, t => (a.Sin(t < 0.11f ? 466 : 349) + 0.3f * b.Sin(t < 0.11f ? 932 : 698)) * Env(t, 0.01f, 0.3f) * 0.26f);
                case "poison": return Fill(0.42f, t => a.Sin(260 + 160 * MathF.Abs(MathF.Sin(t * 26))) * MathF.Abs(MathF.Sin(t * 26)) * Env(t, 0.01f, 0.4f) * 0.45f);
                case "turn": return Fill(0.4f, t => (t < 0.12f ? a.Sin(587) : b.Sin(880)) * Env(t < 0.12f ? t : t - 0.12f, 0.008f, 0.26f) * 0.2f);
                case "ready": return Fill(0.45f, t => (a.Sin(Lerp(440, 880, Clamp01(t / 0.3f))) + 0.4f * b.Sin(Lerp(880, 1760, Clamp01(t / 0.3f)))) * Clamp01(t / 0.05f) * Clamp01((0.45f - t) / 0.2f) * 0.2f);
                // One of ours goes down: lower and sadder than the enemies' boom.
                case "fallen": return Warm(Fill(0.9f, t => (a.Sin(Lerp(294, 196, t / 0.9f)) + 0.6f * b.Sin(Lerp(349, 233, t / 0.9f)) + 0.5f * c.Sin(Lerp(110, 70, t / 0.9f))) * Env(t, 0.01f, 0.88f) * 0.34f), 1.4f);
            }
            throw new ArgumentException("No such sound: " + name);
        }

        static float Pick(int i, float x, float y, float z) => i == 0 ? x : i == 1 ? y : z;
        static float Lerp(float x, float y, float t) => x + (y - x) * Clamp01(t);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Env(float t, float attack, float decay) => t < attack ? t / attack : MathF.Exp(-(t - attack) / (decay * 0.3f));

        static float[] Fill(float seconds, Func<float, float> f)
        {
            var data = new float[(int)MathF.Ceiling(seconds * Rate)];
            // The last few milliseconds always reach zero, so no sound ends in a click.
            for (int i = 0; i < data.Length; i++) data[i] = f(i / (float)Rate) * MathF.Min(1, (data.Length - 1 - i) / 132f);
            return data;
        }

        /// <summary>Gentle overload: adds overtones, which small speakers can play, to a sound that is mostly low. Never over 0.89 (-1 dB).</summary>
        static float[] Warm(float[] data, float drive)
        {
            float peak = 1e-4f;
            for (int i = 0; i < data.Length; i++) peak = MathF.Max(peak, MathF.Abs(data[i]));
            float top = MathF.Tanh(drive);
            for (int i = 0; i < data.Length; i++) data[i] = MathF.Tanh(data[i] / peak * drive) / top * 0.89f;
            return data;
        }

        // ---------- measuring, for the tests

        public static float Peak(float[] data) { float p = 0; foreach (var v in data) p = MathF.Max(p, MathF.Abs(v)); return p; }

        /// <summary>The loudest stretch of this length, in decibels.</summary>
        public static double Loudest(float[] data, int rate, float seconds = 0.1f)
        {
            int n = Math.Min(data.Length, (int)(rate * seconds));
            double sum = 0, best = 0;
            for (int i = 0; i < data.Length; i++)
            {
                sum += data[i] * (double)data[i];
                if (i >= n) sum -= data[i - n] * (double)data[i - n];
                best = Math.Max(best, sum / n);
            }
            return 10 * Math.Log10(best + 1e-12);
        }

        public static double Average(float[] data) { double s = 0; foreach (var v in data) s += v * (double)v; return 10 * Math.Log10(s / data.Length + 1e-12); }

        /// <summary>What a small phone speaker plays: everything under 350 Hz taken out (a fourth-order high-pass).</summary>
        public static float[] PhoneSpeaker(float[] data, int rate)
        {
            var x = (float[])data.Clone();
            foreach (double q in new[] { 0.5412, 1.3066 })
            {
                double w = 2 * Math.PI * 350 / rate, al = Math.Sin(w) / (2 * q), cs = Math.Cos(w), a0 = 1 + al;
                double b0 = (1 + cs) / 2 / a0, b1 = -(1 + cs) / a0, a1 = -2 * cs / a0, a2 = (1 - al) / a0;
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int i = 0; i < x.Length; i++)
                {
                    double v = x[i], y = b0 * v + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                    x2 = x1; x1 = v; y2 = y1; y1 = y; x[i] = (float)y;
                }
            }
            return x;
        }
    }

    /// <summary>
    /// Turns the whole mix down for a moment before it would go over the ceiling, so stacked hits don't crackle. It looks
    /// 3 ms ahead, holds the lowest level any coming sample needs, and lets go over 80 ms. Allocates only when made.
    /// </summary>
    public sealed class Limiter
    {
        public const float Ceiling = 0.89f;
        readonly int _look, _channels;
        readonly float[] _delay, _need, _smooth;
        readonly int[] _queue;
        readonly float _release;
        int _i, _head, _tail;
        float _gain = 1;
        double _sum;

        public Limiter(int rate, int channels)
        {
            _channels = Math.Max(1, channels);
            _look = Math.Max(8, rate * 3 / 1000);
            _delay = new float[_look * _channels];
            _need = new float[_look + 1];
            _queue = new int[_look + 2];
            _smooth = new float[_look];
            for (int k = 0; k < _look; k++) _smooth[k] = 1;
            _sum = _look;
            _release = 1 - MathF.Exp(-1f / (0.08f * rate));
        }

        public int Channels => _channels;

        public void Process(float[] data)
        {
            int window = _look + 1, q = _queue.Length;
            for (int at = 0; at + _channels <= data.Length; at += _channels, _i++)
            {
                float peak = 0;
                for (int c = 0; c < _channels; c++) peak = MathF.Max(peak, MathF.Abs(data[at + c]));
                float need = peak > Ceiling ? Ceiling / peak : 1;
                // The lowest need in the window, kept with a queue of samples whose need only rises.
                _need[_i % window] = need;
                if (_head != _tail && _queue[_head] <= _i - window) _head = (_head + 1) % q;
                while (_head != _tail && _need[_queue[(_tail + q - 1) % q] % window] >= need) _tail = (_tail + q - 1) % q;
                _queue[_tail] = _i; _tail = (_tail + 1) % q;
                _gain = MathF.Min(_need[_queue[_head] % window], _gain + (1 - _gain) * _release);
                int slot = _i % _look;
                _sum += _gain - _smooth[slot];
                _smooth[slot] = _gain;
                float g = MathF.Min(1, (float)(_sum / _look));
                for (int c = 0; c < _channels; c++)
                {
                    int d = slot * _channels + c;
                    float was = _delay[d];
                    _delay[d] = data[at + c];
                    data[at + c] = MathF.Max(-Ceiling, MathF.Min(Ceiling, was * g));
                }
                if (_i == int.MaxValue - 1) Restart();
            }
        }

        // Once in half a day of play the sample count would overflow.
        void Restart() { _i = -1; _head = _tail = 0; for (int k = 0; k < _need.Length; k++) _need[k] = 1; }
    }
}
