// Same pass bar as apps/client/src/benchScore.ts, so the two engines are judged identically.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Bench
{
    public class Score
    {
        public float ActiveSeconds, AvgFps, Low1Fps, SlowPct, WorstMs, PausedSeconds;
        public int Frames, Hitches, Pauses;
        public bool Valid, Pass;
    }

    public static class BenchScore
    {
        public const float TargetFps = 60;
        public const float PauseMs = 1000;

        public static Score Compute(List<float> deltasMs, float refreshHz)
        {
            var frames = deltasMs.Where(d => d <= PauseMs).ToList();
            var paused = deltasMs.Where(d => d > PauseMs).ToList();
            float activeSeconds = frames.Sum() / 1000f;
            float target = Math.Min(TargetFps, refreshHz);
            float budget = 1000f / target;
            var sorted = frames.OrderByDescending(d => d).ToList();
            var worst1 = sorted.Take(Math.Max(1, frames.Count / 100)).ToList();
            float avgWorst1 = worst1.Count > 0 ? worst1.Average() : 0;
            float avgFps = activeSeconds > 0 ? frames.Count / activeSeconds : 0;
            float low1 = avgWorst1 > 0 ? Math.Min(1000f / avgWorst1, refreshHz) : 0;
            float slowPct = frames.Count(d => d > budget * 1.5f) * 100f / Math.Max(1, frames.Count);
            bool valid = activeSeconds >= 45;
            return new Score
            {
                ActiveSeconds = activeSeconds, Frames = frames.Count, AvgFps = avgFps, Low1Fps = low1, SlowPct = slowPct,
                Hitches = frames.Count(d => d > 50), WorstMs = sorted.Count > 0 ? sorted[0] : 0,
                Pauses = paused.Count, PausedSeconds = paused.Sum() / 1000f,
                Valid = valid, Pass = valid && avgFps >= target * 0.95f && slowPct <= 2 && low1 >= 45,
            };
        }

        /// <summary>Share of frames drawn faster than 80 Hz (adaptive-refresh phones switch rates mid-run).</summary>
        public static string RefreshMix(List<float> deltasMs)
        {
            var frames = deltasMs.Where(d => d <= PauseMs).ToList();
            if (frames.Count == 0) return "?";
            int high = (int)Math.Round(frames.Count(d => d < 12.5f) * 100f / frames.Count);
            if (high >= 90) return "90-120 Hz";
            if (high <= 5) return "60 Hz";
            return $"adaptive, {high}% of frames at 90-120 Hz";
        }
    }
}
