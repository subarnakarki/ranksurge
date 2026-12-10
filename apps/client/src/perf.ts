// Measures the engine-test pass bar on the device itself:
//  - frame pacing (avg fps, 1% low, share of slow frames) over a benchmark window
//  - first battle frame, counted from the moment the WebView started loading
//  - tap-to-visible-response latency
// Results are shown on screen so you can read them off the phone (or screenshot them).

export interface BenchResult {
  seconds: number;
  frames: number;
  refreshHz: number;
  avgFps: number;
  low1Fps: number;
  slowPct: number; // frames longer than 1.5x the display interval
  hitches: number; // frames longer than 50 ms
  worstMs: number;
  firstFrameMs: number;
  tapMedianMs: number | null;
  cutIns: number;
  pass: boolean;
  ua: string;
}

class Perf {
  firstFrameMs = 0;
  private deltas: number[] = [];
  private window: number[] = [];
  private taps: number[] = [];
  private pendingTap: number | null = null;
  private benchStart = 0;
  private benchDeltas: number[] | null = null;
  cutIns = 0;
  benchSeconds = 60;
  hud!: HTMLDivElement;
  private lastHud = 0;
  private lastFrameTs = 0;

  attachHud(el: HTMLDivElement) { this.hud = el; }

  /** Call once per rendered frame (from a requestAnimationFrame loop, independent of Phaser). */
  frame(ts: number) {
    if (!this.firstFrameMs) this.firstFrameMs = Math.round(performance.now());
    if (this.lastFrameTs) {
      const d = ts - this.lastFrameTs;
      this.window.push(d);
      if (this.window.length > 120) this.window.shift();
      this.deltas.push(d);
      if (this.deltas.length > 600) this.deltas.shift();
      this.benchDeltas?.push(d);
    }
    this.lastFrameTs = ts;
    if (this.pendingTap !== null) { this.taps.push(performance.now() - this.pendingTap); if (this.taps.length > 50) this.taps.shift(); this.pendingTap = null; }
    if (ts - this.lastHud > 500) { this.lastHud = ts; this.drawHud(); }
  }

  /** Call from a tap handler after the visual response has been applied, with the DOM event timestamp. */
  tap(eventTimeStamp: number) {
    // Next frame() call is the first frame that can show the response.
    this.pendingTap = eventTimeStamp;
  }

  get tapMedianMs(): number | null {
    if (!this.taps.length) return null;
    const s = [...this.taps].sort((a, b) => a - b);
    return Math.round(s[Math.floor(s.length / 2)]);
  }

  get refreshHz(): number {
    if (this.deltas.length < 30) return 60;
    const s = [...this.deltas].sort((a, b) => a - b);
    const median = s[Math.floor(s.length / 2)];
    // Snap to common display rates.
    const hz = 1000 / median;
    return [30, 60, 90, 120, 144].reduce((a, b) => (Math.abs(b - hz) < Math.abs(a - hz) ? b : a));
  }

  get benching() { return this.benchDeltas !== null; }
  get benchElapsed() { return this.benching ? (performance.now() - this.benchStart) / 1000 : 0; }

  startBench() { this.benchDeltas = []; this.benchStart = performance.now(); this.cutIns = 0; }

  endBench(): BenchResult {
    const d = this.benchDeltas ?? [];
    this.benchDeltas = null;
    const seconds = (performance.now() - this.benchStart) / 1000;
    const refreshHz = this.refreshHz;
    const interval = 1000 / refreshHz;
    const sorted = [...d].sort((a, b) => b - a);
    const onePct = sorted.slice(0, Math.max(1, Math.floor(d.length / 100)));
    const avg1 = onePct.reduce((a, b) => a + b, 0) / onePct.length;
    const avgFps = d.length / seconds;
    const slowPct = (d.filter((x) => x > interval * 1.5).length / Math.max(1, d.length)) * 100;
    const low1Fps = 1000 / avg1;
    const target = Math.min(60, refreshHz);
    const r: BenchResult = {
      seconds: +seconds.toFixed(1),
      frames: d.length,
      refreshHz,
      avgFps: +avgFps.toFixed(1),
      low1Fps: +low1Fps.toFixed(1),
      slowPct: +slowPct.toFixed(2),
      hitches: d.filter((x) => x > 50).length,
      worstMs: Math.round(sorted[0] ?? 0),
      firstFrameMs: this.firstFrameMs,
      tapMedianMs: this.tapMedianMs,
      cutIns: this.cutIns,
      // "Steady 60": average at or above 95% of target, at most 2% slow frames, 1% lows above 45 fps.
      pass: avgFps >= target * 0.95 && slowPct <= 2 && low1Fps >= 45,
      ua: navigator.userAgent,
    };
    try { localStorage.setItem('ranksurge.lastBench', JSON.stringify(r)); } catch { /* ignore */ }
    console.log('[bench]', JSON.stringify(r));
    return r;
  }

  private drawHud() {
    if (!this.hud) return;
    const w = this.window;
    const avg = w.length ? 1000 / (w.reduce((a, b) => a + b, 0) / w.length) : 0;
    const worst = w.length ? Math.max(...w) : 0;
    const tap = this.tapMedianMs;
    this.hud.textContent =
      `${avg.toFixed(0)} fps  worst ${worst.toFixed(0)}ms  ${this.refreshHz}Hz\n` +
      `first frame ${this.firstFrameMs}ms  tap ${tap ?? '–'}ms` +
      (this.benching ? `\nBENCH ${this.benchElapsed.toFixed(0)}/${this.benchSeconds}s` : '');
  }
}

export const perf = new Perf();
