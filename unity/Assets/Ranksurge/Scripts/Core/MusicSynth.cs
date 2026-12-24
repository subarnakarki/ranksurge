using System;

namespace Ranksurge.Core
{
    /// <summary>
    /// Makes the music loops from notes. Notes wrap around the end of the loop, so each one is seamless.
    /// Slow: call it from a background thread.
    /// </summary>
    public static class MusicSynth
    {
        public const int Rate = 22050;
        const float Tau = 2 * MathF.PI;

        static float Hz(int midi) => 440f * MathF.Pow(2, (midi - 69) / 12f);

        /// <summary>Adds one note to the loop. The note may run past the end; it wraps to the start.</summary>
        static void Note(float[] buf, float start, float dur, float freq, Func<float, float, float> osc, float attack, float release, float gain)
        {
            int n = buf.Length, s0 = (int)(start * Rate), len = (int)((dur + release) * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = t < attack ? t / attack : t < dur ? 1 : MathF.Max(0, 1 - (t - dur) / release);
                buf[(s0 + i) % n] += osc(t, freq) * env * gain;
            }
        }

        static float S(float turns) => MathF.Sin(Tau * (turns - MathF.Floor(turns)));
        static float Soft(float t, float f) => S(f * t) + 0.35f * S(2 * f * t) + 0.12f * S(3 * f * t);
        /// <summary>Bass a small speaker can play: the ear hears the low note from its overtones.</summary>
        static float Bass(float t, float f) => 0.5f * S(f * t) + 0.55f * S(2 * f * t) + 0.5f * S(3 * f * t) + 0.36f * S(4 * f * t) + 0.22f * S(5 * f * t) + 0.14f * S(6 * f * t);
        static float Pad(float t, float f) => 0.5f * S(f * 0.997f * t) + 0.5f * S(f * 1.003f * t) + 0.3f * S(2 * f * t) + 0.16f * S(3 * f * t);
        static float Pluck(float t, float f) => (S(f * t) + 0.5f * S(2 * f * t) * MathF.Exp(-t * 12)) * MathF.Exp(-t * 5);
        static float Saw(float t, float f)
        {
            float v = 0;
            for (int h = 1; h <= 6; h++) v += S(f * h * t) / h;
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

        /// <summary>Brings the loop to one average loudness and rounds off its peaks.</summary>
        static float[] Finish(float[] buf, float level)
        {
            double sum = 0;
            foreach (var v in buf) sum += v * (double)v;
            float g = level / (float)Math.Sqrt(sum / buf.Length + 1e-9);
            for (int i = 0; i < buf.Length; i++) buf[i] = MathF.Tanh(buf[i] * g) * 0.89f;
            return buf;
        }

        /// <summary>A minor, 84 bpm: soft pad, a plucked arpeggio with echo, and a slow bass.</summary>
        public static float[] City()
        {
            const float beat = 60f / 84;
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 50, 53, 57 }, new[] { 52, 56, 59 } };
            var buf = new float[(int)(chords.Length * 4 * beat * Rate)];
            for (int bar = 0; bar < chords.Length; bar++)
            {
                float t0 = bar * 4 * beat;
                var c = chords[bar];
                foreach (var m in c) Note(buf, t0, 4 * beat, Hz(m + 12), Pad, 0.6f, 0.9f, 0.075f);
                Note(buf, t0, 2 * beat, Hz(c[0] - 12), Bass, 0.02f, 0.4f, 0.12f);
                Note(buf, t0 + 2 * beat, 2 * beat, Hz(c[0] - 12), Bass, 0.02f, 0.4f, 0.09f);
                int[] arp = { c[0] + 12, c[1] + 12, c[2] + 12, c[1] + 12, c[0] + 24, c[2] + 12, c[1] + 12, c[2] + 12 };
                for (int k = 0; k < 8; k++) Note(buf, t0 + k * beat * 0.5f, beat * 0.45f, Hz(arp[k]), Pluck, 0.004f, 0.25f, k == 0 ? 0.22f : 0.16f);
            }
            Echo(buf, beat * 0.75f, 0.3f);
            return Finish(buf, 0.19f);
        }

        /// <summary>Story scenes: a slow, tense D minor bed without drums.</summary>
        public static float[] Story()
        {
            const float beat = 60f / 70;
            int[][] chords = { new[] { 50, 57, 62 }, new[] { 50, 57, 63 }, new[] { 46, 53, 62 }, new[] { 45, 52, 61 }, new[] { 50, 57, 65 }, new[] { 48, 55, 64 }, new[] { 46, 53, 62 }, new[] { 45, 55, 61 } };
            var buf = new float[(int)(chords.Length * 4 * beat * Rate)];
            for (int bar = 0; bar < chords.Length; bar++)
            {
                float t0 = bar * 4 * beat;
                var c = chords[bar];
                foreach (var m in c) Note(buf, t0, 4 * beat, Hz(m + 12), Pad, 1.2f, 1.4f, 0.09f);
                Note(buf, t0, 3.5f * beat, Hz(c[0] - 12), Bass, 0.3f, 0.8f, 0.07f);
                Note(buf, t0 + beat, beat, Hz(c[2] + 12), Pluck, 0.01f, 0.6f, 0.09f);
                Note(buf, t0 + 2.5f * beat, beat, Hz(c[1] + 24), Pluck, 0.01f, 0.6f, 0.07f);
            }
            Echo(buf, beat * 0.75f, 0.35f);
            return Finish(buf, 0.15f);
        }

        // ---------- the end of a battle ----------

        // The kick has a click on top: a small speaker plays that and not the thump.
        static float Kick(float t, float f) => S(45 * t + 105 * (1 - MathF.Exp(-t * 30)) / 30) * MathF.Exp(-t * 12) * 0.7f + S(1100 * t) * MathF.Exp(-t * 140) * 0.7f;
        static Func<float, float, float> Snare(Random r) => (t, f) => ((float)(r.NextDouble() * 2 - 1) * 0.8f + 0.5f * S(230 * t)) * MathF.Exp(-t * 16);
        /// <summary>Brass-like: bright at the front of the note, then rounder.</summary>
        static float Horn(float t, float f)
        {
            float v = 0, open = 0.35f + 0.65f * MathF.Exp(-t * 3);
            for (int h = 1; h <= 7; h++) v += S(f * h * t) / h * (h < 3 ? 1 : open);
            return v * 0.6f;
        }

        /// <summary>Played once, about 8 seconds: the battle's D turns major. Three quick notes, a climb through B flat and C, and a long bright D.</summary>
        public static float[] Victory()
        {
            const float beat = 60f / 126;
            var buf = new float[(int)(8.4f * Rate)];
            var snare = Snare(new Random(3));
            // Pickup: three quick notes into the first chord.
            for (int k = 0; k < 3; k++)
            {
                Note(buf, k * beat / 3, beat * 0.25f, Hz(69), Horn, 0.008f, 0.05f, 0.2f);
                Note(buf, k * beat / 3, 0.1f, 0, snare, 0.001f, 0.04f, 0.16f + 0.05f * k);
            }
            (float at, float beats, int bass, int[] chord, int[] top)[] parts =
            {
                (1, 2, 38, new[] { 57, 62, 66 }, new[] { 74, 69 }), (3, 2, 34, new[] { 58, 62, 65 }, new[] { 74, 77 }),
                (5, 2, 36, new[] { 60, 64, 67 }, new[] { 76, 79 }), (7, 6, 38, new[] { 57, 62, 66, 69 }, new[] { 81 }),
            };
            foreach (var p in parts)
            {
                float t0 = p.at * beat, len = p.beats * beat;
                bool last = p.top.Length == 1;
                Note(buf, t0, 0.3f, 0, Kick, 0.001f, 0.05f, 0.4f);
                Note(buf, t0, 0.25f, 0, snare, 0.001f, 0.08f, last ? 0.3f : 0.2f);
                Note(buf, t0, len * 0.9f, Hz(p.bass), Bass, 0.01f, last ? 1.6f : 0.12f, 0.16f);
                foreach (var m in p.chord) { Note(buf, t0, len * 0.9f, Hz(m), Horn, 0.015f, last ? 1.6f : 0.12f, 0.075f); Note(buf, t0, len, Hz(m + 12), Pad, 0.1f, last ? 1.8f : 0.3f, 0.05f); }
                for (int k = 0; k < p.top.Length; k++) Note(buf, t0 + k * len / p.top.Length, len / p.top.Length * 0.92f, Hz(p.top[k]), Horn, 0.012f, last ? 1.6f : 0.1f, 0.19f);
                if (last) continue;
                Note(buf, t0 + beat, 0.2f, 0, Kick, 0.001f, 0.05f, 0.25f);
                for (int k = 0; k < 2; k++) Note(buf, t0 + (1.5f + k * 0.25f) * beat, 0.1f, 0, snare, 0.001f, 0.04f, 0.12f);
            }
            // Bells run up over the long chord and thin out, towards the calm music that follows.
            int[] run = { 74, 78, 81, 86, 81, 78, 81, 74, 78, 81 };
            for (int k = 0; k < run.Length; k++) Note(buf, (7.5f + k * 0.75f) * beat, 0.3f, Hz(run[k] + 12), Pluck, 0.004f, 0.4f, 0.13f * MathF.Pow(0.88f, k));
            return Once(buf, beat * 0.75f, 0.22f, 0.21f);
        }

        /// <summary>Played once, about 8 seconds: D minor, slow. A falling line over a soft pad, one low drum, no shouting: the player will try again.</summary>
        public static float[] Defeat()
        {
            const float beat = 60f / 76;
            var buf = new float[(int)(8.8f * Rate)];
            (float at, float beats, int bass, int[] chord, int[] top)[] parts =
            {
                (0, 2, 38, new[] { 50, 57, 65 }, new[] { 77, 76 }), (2, 2, 34, new[] { 53, 58, 62 }, new[] { 74, 70 }),
                (4, 2, 33, new[] { 52, 57, 61 }, new[] { 69, 73 }), (6, 3, 38, new[] { 50, 57, 62 }, new[] { 74 }),
            };
            foreach (var p in parts)
            {
                float t0 = p.at * beat, len = p.beats * beat;
                bool last = p.top.Length == 1;
                Note(buf, t0, len * 0.9f, Hz(p.bass), Bass, 0.02f, last ? 1.4f : 0.4f, 0.14f);
                if (p.at == 0 || last) Note(buf, t0, 0.4f, 0, Kick, 0.001f, 0.1f, 0.35f);
                foreach (var m in p.chord) Note(buf, t0, len, Hz(m + 12), Pad, p.at == 0 ? 0.05f : 0.25f, last ? 1.6f : 0.6f, 0.085f);
                for (int k = 0; k < p.top.Length; k++)
                {
                    float at = t0 + k * len / p.top.Length;
                    Note(buf, at, len / p.top.Length * 0.9f, Hz(p.top[k]), Soft, 0.03f, last ? 1.4f : 0.3f, 0.11f);
                    Note(buf, at, 0.6f, Hz(p.top[k]), Pluck, 0.004f, 0.5f, 0.16f);
                }
            }
            return Once(buf, beat * 0.75f, 0.28f, 0.17f);
        }

        /// <summary>For a piece that is played once: the notes above end inside it, and the last second fades to nothing.</summary>
        static float[] Once(float[] buf, float delay, float feedback, float level)
        {
            int d = (int)(delay * Rate), tail = Rate;
            for (int i = d; i < buf.Length; i++) buf[i] += buf[i - d] * feedback;
            Finish(buf, level);
            for (int i = 0; i < tail; i++) buf[buf.Length - 1 - i] *= i / (float)tail;
            return buf;
        }

        // Eight bars each. D minor: the chords of the first half, then a lift for the second.
        static readonly int[][] A = { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 } };
        static readonly int[][] B = { new[] { 43, 50, 58 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 45, 49, 52 }, new[] { 43, 50, 58 }, new[] { 41, 48, 57 }, new[] { 46, 50, 53 }, new[] { 45, 49, 52 } };
        static readonly int[] HookA = { 74, 72, 69, 72, 74, 77, 76, 72, 74, 72, 69, 67, 69, 72, 73, 76 };
        static readonly int[] HookB = { 70, 74, 79, 77, 77, 74, 72, 69, 70, 74, 77, 74, 73, 76, 81, 79 };
        static readonly int[] HookBoss = { 62, 63, 62, 57, 65, 63, 62, 58, 62, 63, 67, 65, 64, 61, 57, 61 };

        /// <summary>
        /// Battle, D minor, 140 bpm, 32 bars: the theme, the theme with its hook, new chords with a second hook, and a
        /// thinner break. The boss version adds a low pulse and a darker hook, and its break keeps the drums.
        /// </summary>
        public static float[] Battle(bool boss)
        {
            const float beat = 60f / 140;
            const int bars = 32;
            var buf = new float[(int)(bars * 4 * beat * Rate)];
            var rnd = new Random(boss ? 11 : 5);
            float N() => (float)(rnd.NextDouble() * 2 - 1);
            var snare = Snare(rnd);
            Func<float, float, float> hat = (t, f) => N() * S(7000 * t) * MathF.Exp(-t * 60);
            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                int part = bar / 8;
                bool rest = part == 3 && !boss && bar % 8 < 6;
                var c = (part == 2 ? B : A)[bar % 8];
                for (int b = 0; b < 4; b++)
                {
                    if (!rest || b == 0) Note(buf, t0 + b * beat, 0.3f, 0, Kick, 0.001f, 0.05f, 0.34f);
                    if (b % 2 == 1 && !rest) Note(buf, t0 + b * beat, 0.2f, 0, snare, 0.001f, 0.05f, 0.24f);
                    for (int h = 0; h < 2; h++) Note(buf, t0 + (b + h * 0.5f) * beat, 0.05f, 0, hat, 0.001f, 0.02f, h == 1 ? 0.13f : 0.08f);
                }
                // A short fill into the next part.
                if (bar % 8 == 7) for (int k = 0; k < 4; k++) Note(buf, t0 + (3 + k * 0.25f) * beat, 0.15f, 0, snare, 0.001f, 0.04f, 0.12f + 0.05f * k);
                for (int k = 0; k < 8; k++)
                {
                    if (rest && k % 4 != 0) continue;
                    int m = c[0] - 12 + (k % 4 == 3 ? 12 : 0);
                    Note(buf, t0 + k * beat * 0.5f, beat * 0.42f, Hz(m), Bass, 0.005f, 0.05f, 0.12f);
                }
                if (boss) for (int k = 0; k < 16; k++) if (k % 4 != 0) Note(buf, t0 + k * beat * 0.25f, beat * 0.18f, Hz(c[0]), Saw, 0.004f, 0.04f, 0.055f);
                foreach (var m in c) Note(buf, t0, 4 * beat, Hz(m + 12), Saw, 0.08f, 0.3f, rest ? 0.06f : 0.045f);
                // The arpeggio carries the harmony where there is no hook.
                if (part == 0 || rest) for (int k = 0; k < 8; k++) Note(buf, t0 + k * beat * 0.5f, beat * 0.4f, Hz(c[new[] { 0, 1, 2, 1 }[k % 4]] + 24), Pluck, 0.004f, 0.15f, 0.12f);
                var hook = boss ? HookBoss : part == 2 ? HookB : HookA;
                if (part == 1 || part == 2 || (boss && part == 3))
                    for (int k = 0; k < 4; k++) Note(buf, t0 + k * beat, beat * 0.8f, Hz(hook[(bar * 4 + k) % hook.Length] + (boss ? 12 : 0)), Soft, 0.01f, 0.15f, 0.13f);
            }
            Echo(buf, beat * 0.5f, 0.18f);
            return Finish(buf, boss ? 0.23f : 0.21f);
        }
    }
}
