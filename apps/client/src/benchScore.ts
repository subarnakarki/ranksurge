// Pure scoring for the engine-test benchmark, kept separate so it can be unit tested.
//
// The bar is "a steady 60 fps", so frames are judged against a 60 fps budget even on
// 90/120 Hz screens: a frame counts as slow only if it took longer than 1.5 x 16.7 ms,
// i.e. it would have dropped a frame at 60 fps.
// Gaps longer than PAUSE_MS mean the WebView stopped drawing (app backgrounded, screen
// off, notification shade). They are not jank; they are excluded and reported as pauses.

export const TARGET_FPS = 60;
export const PAUSE_MS = 1000;

export interface Score {
  activeSeconds: number;
  frames: number;
  avgFps: number;
  low1Fps: number;
  slowPct: number;
  hitches: number;
  worstMs: number;
  pauses: number;
  pausedSeconds: number;
  valid: boolean;
  pass: boolean;
}

export function scoreBench(deltasMs: number[], refreshHz: number): Score {
  const frames = deltasMs.filter((d) => d <= PAUSE_MS);
  const paused = deltasMs.filter((d) => d > PAUSE_MS);
  const activeMs = frames.reduce((a, b) => a + b, 0);
  const activeSeconds = activeMs / 1000;
  const target = Math.min(TARGET_FPS, refreshHz);
  const budget = 1000 / target;

  const sorted = [...frames].sort((a, b) => b - a);
  const worst1 = sorted.slice(0, Math.max(1, Math.floor(frames.length / 100)));
  const avgWorst1 = worst1.reduce((a, b) => a + b, 0) / Math.max(1, worst1.length);

  const avgFps = activeSeconds > 0 ? frames.length / activeSeconds : 0;
  // Cap reported fps at the target: 120 fps on a 120 Hz screen is not "better than 60" for the bar.
  const low1Fps = avgWorst1 > 0 ? Math.min(1000 / avgWorst1, refreshHz) : 0;
  const slowPct = (frames.filter((d) => d > budget * 1.5).length / Math.max(1, frames.length)) * 100;
  const hitches = frames.filter((d) => d > 50).length;

  // A run with less than 45 s of real drawing time is not a fair 60 s test.
  const valid = activeSeconds >= 45;
  const pass = valid && avgFps >= target * 0.95 && slowPct <= 2 && low1Fps >= 45;

  return {
    activeSeconds: +activeSeconds.toFixed(1),
    frames: frames.length,
    avgFps: +avgFps.toFixed(1),
    low1Fps: +low1Fps.toFixed(1),
    slowPct: +slowPct.toFixed(2),
    hitches,
    worstMs: Math.round(sorted[0] ?? 0),
    pauses: paused.length,
    pausedSeconds: +(paused.reduce((a, b) => a + b, 0) / 1000).toFixed(1),
    valid,
    pass,
  };
}

/**
 * Phones with adaptive refresh (60/120 Hz) switch rates during a run, so one "display Hz"
 * number is misleading. Reports the share of frames drawn faster than 80 Hz.
 */
export function refreshMix(deltasMs: number[]): { highPct: number; label: string } {
  const frames = deltasMs.filter((d) => d <= PAUSE_MS);
  if (!frames.length) return { highPct: 0, label: '?' };
  const fast = frames.filter((d) => d < 12.5);
  const highPct = Math.round((fast.length / frames.length) * 100);
  if (highPct >= 90) return { highPct, label: '90-120 Hz' };
  if (highPct <= 5) return { highPct, label: '60 Hz' };
  return { highPct, label: `adaptive, ${highPct}% of frames at 90-120 Hz` };
}
