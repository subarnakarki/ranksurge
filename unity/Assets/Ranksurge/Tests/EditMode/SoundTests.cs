using System;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Measures the made sounds and music (plans/2026-12-23-audio-review.md).</summary>
    public class SoundTests
    {
        static double Speaker(float[] d, int rate) => Synth.Average(Synth.PhoneSpeaker(d, rate));

        [Test]
        public void NoSoundIsCutOffOrEndsInAClick()
        {
            foreach (var name in Synth.Names)
                for (int take = 0; take < (Synth.Repeated.Contains(name) ? Synth.Takes : 1); take++)
                {
                    var d = Synth.Make(name, take);
                    Assert.Greater(Synth.Peak(d), 0.03f, name + " is silent");
                    Assert.LessOrEqual(Synth.Peak(d), 0.95f, name);
                    Assert.AreEqual(0, d[d.Length - 1], 1e-3, name + " ends on zero");
                }
        }

        [Test]
        public void TheUltimateIsAsLoudAsAHit()
        {
            Assert.GreaterOrEqual(Synth.Loudest(Synth.Make("ult"), Synth.Rate), Synth.Loudest(Synth.Make("hit"), Synth.Rate));
        }

        [Test]
        public void TheVictoryTuneHasNoJumps()
        {
            var d = Synth.Make("victory");
            for (int i = 1; i < d.Length; i++) Assert.Less(Math.Abs(d[i] - d[i - 1]), 0.12f, "at " + i / (float)Synth.Rate);
        }

        [Test]
        public void HitsStillSoundOnASmallSpeaker()
        {
            foreach (var name in new[] { "hit", "heavy", "boom" })
            {
                var d = Synth.Make(name);
                Assert.Less(Synth.Loudest(d, Synth.Rate) - Synth.Loudest(Synth.PhoneSpeaker(d, Synth.Rate), Synth.Rate), 8, name);
            }
        }

        [Test]
        public void MusicIsHeardOnASmallSpeaker()
        {
            foreach (var (name, d) in new[] { ("city", MusicSynth.City()), ("battle", MusicSynth.Battle(false)), ("boss", MusicSynth.Battle(true)), ("story", MusicSynth.Story()) })
            {
                Assert.Less(Synth.Average(d) - Speaker(d, MusicSynth.Rate), 5, name);
                Assert.LessOrEqual(Synth.Peak(d), 0.9f, name);
                // The step over the loop's join is no larger than ordinary steps inside it.
                float most = 0;
                for (int i = 1; i < d.Length; i++) most = Math.Max(most, Math.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Math.Abs(d[0] - d[d.Length - 1]), most, name);
            }
        }

        [Test]
        public void ABattleEndsInMusicWithoutAGap()
        {
            foreach (var (name, d) in new[] { ("victory", MusicSynth.Victory()), ("defeat", MusicSynth.Defeat()) })
            {
                Assert.That(d.Length / (float)MusicSynth.Rate, Is.InRange(6f, 10f), name);
                Assert.LessOrEqual(Synth.Peak(d), 0.9f, name);
                Assert.Less(Synth.Average(d) - Speaker(d, MusicSynth.Rate), 5, name);
                Assert.AreEqual(0, d[d.Length - 1], 1e-3, name + " ends on zero");
                // Heard from the first note until the calm loop comes in, two seconds before the end.
                int part = MusicSynth.Rate / 4;
                for (int at = 0; at + part < d.Length - 2 * MusicSynth.Rate; at += part)
                    Assert.Greater(Synth.Average(d.Skip(at).Take(part).ToArray()), -26, $"{name} at {at / (float)MusicSynth.Rate:0.00} s");
            }
        }

        [Test]
        public void TheBattleLoopIsLongEnoughNotToWear()
        {
            Assert.Greater(MusicSynth.Battle(false).Length / (float)MusicSynth.Rate, 50);
        }

        [Test]
        public void TheLimiterHoldsFiveStackedHits()
        {
            var clips = new[] { "heavy", "boom", "boom", "hit", "crit" }.Select(n => Synth.Make(n)).ToArray();
            var mix = new float[Synth.Rate * 2];
            for (int i = 0; i < mix.Length / 2; i++) { float v = clips.Sum(c => i >= 4000 && i - 4000 < c.Length ? c[i - 4000] : 0); mix[2 * i] = v; mix[2 * i + 1] = v * 0.7f; }
            Assert.Greater(Synth.Peak(mix), 1.5f);
            var lim = new Limiter(Synth.Rate, 2);
            for (int at = 0; at < mix.Length; at += 512) { var block = mix.Skip(at).Take(512).ToArray(); lim.Process(block); Assert.LessOrEqual(Synth.Peak(block), 0.8913f); }
        }

        [Test]
        public void TheLimiterLeavesAQuietMixAlone()
        {
            var d = Enumerable.Range(0, 4000).Select(i => 0.5f * MathF.Sin(i * 0.05f)).ToArray();
            var o = (float[])d.Clone();
            new Limiter(Synth.Rate, 1).Process(o);
            int look = Synth.Rate * 3 / 1000;
            for (int i = look; i < d.Length; i++) Assert.AreEqual(d[i - look], o[i], 1e-4);
        }
    }
}
