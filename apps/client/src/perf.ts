// Measures the engine-test pass bar on the device itself:
//  - frame pacing (avg fps, 1% low, share of slow frames) over a benchmark window
//  - first battle frame, counted from the moment the WebView started loading
//  - tap-to-visible-response latency
// Results are shown on screen so you can read them off the phone (or screenshot them).

import { scoreBench, PAUSE_MS } from './benchScore';

export interface BenchResult {
  seconds: number;
  activeSeconds: number;
  pauses: number;
  pausedSeconds: number;
  valid: boolean;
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
  slowCauses: string;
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
  private tagLabel = '';
  private tagUntil = 0;
  private causes = new Map<string, number>();

  /** Labels what is happening for the next few ms, so slow frames can be attributed to a cause. */
  tag(label: string, ms: number) { this.tagLabel = label; this.tagUntil = performance.now() + ms; }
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
      if (d <= PAUSE_MS) this.window.push(d);
      if (this.window.length > 120) this.window.shift();
      if (d <= PAUSE_MS) this.deltas.push(d);
      if (this.deltas.length > 600) this.deltas.shift();
      this.benchDeltas?.push(d);
      if (this.benching && d <= PAUSE_MS) {
        this.benchActiveMs += d;
        if (d > 25) {
          const k = performance.now() < this.tagUntil ? this.tagLabel : 'other';
          this.causes.set(k, (this.causes.get(k) ?? 0) + 1);
        }
      }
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
  /** Seconds of actual drawing since the benchmark started (pauses excluded). */
  get benchElapsed() { return this.benching ? this.benchActiveMs / 1000 : 0; }
  private benchActiveMs = 0;

  startBench() { this.benchDeltas = []; this.benchStart = performance.now(); this.benchActiveMs = 0; this.cutIns = 0; this.causes.clear(); }

  endBench(): BenchResult {
    const d = this.benchDeltas ?? [];
    this.benchDeltas = null;
    const seconds = (performance.now() - this.benchStart) / 1000;
    const refreshHz = this.refreshHz;
    const sc = scoreBench(d, refreshHz);
    const r: BenchResult = {
      ...sc,
      seconds: +seconds.toFixed(1),
      refreshHz,
      firstFrameMs: this.firstFrameMs,
      tapMedianMs: this.tapMedianMs,
      cutIns: this.cutIns,
      slowCauses: [...this.causes].sort((a, b) => b[1] - a[1]).map(([k, n]) => `${k} ${n}`).join(', '),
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
