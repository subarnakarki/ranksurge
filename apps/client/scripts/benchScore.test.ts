import { test } from 'node:test';
import assert from 'node:assert/strict';
import { refreshMix, scoreBench } from '../src/benchScore.ts';

const frames = (n: number, ms: number) => Array.from({ length: n }, () => ms);

test('steady 120 Hz passes', () => {
  const s = scoreBench(frames(7200, 1000 / 120), 120);
  assert.equal(s.pass, true);
  assert.equal(s.slowPct, 0);
});

test('steady 60 fps on a 120 Hz screen passes (bar is 60, not display rate)', () => {
  const s = scoreBench(frames(3600, 1000 / 60), 120);
  assert.equal(s.slowPct, 0);
  assert.equal(s.pass, true);
});

test('mix of 120 and 60 fps frames on 120 Hz passes', () => {
  const d = [...frames(4000, 1000 / 120), ...frames(1500, 1000 / 60)];
  assert.equal(scoreBench(d, 120).pass, true);
});

test('one long background pause is excluded, not counted as jank', () => {
  const d = [...frames(3000, 1000 / 120), 49376, ...frames(3000, 1000 / 120)];
  const s = scoreBench(d, 120);
  assert.equal(s.pauses, 1);
  assert.equal(s.worstMs < 20, true);
  assert.equal(s.pass, true);
});

test('a run that is mostly paused is invalid', () => {
  const d = [...frames(3000, 1000 / 120), 49376];
  const s = scoreBench(d, 120);
  assert.equal(s.valid, false);
  assert.equal(s.pass, false);
});

test('real jank at 45 fps misses', () => {
  const s = scoreBench(frames(2700, 1000 / 45), 120);
  assert.equal(s.pass, false);
});

test('3% of frames at 33 ms misses on slow-frame share', () => {
  const d = [...frames(3500, 1000 / 60), ...frames(110, 33.4)];
  const s = scoreBench(d, 60);
  assert.equal(s.slowPct > 2, true);
  assert.equal(s.pass, false);
});

test('refreshMix: adaptive 60/120 Hz phone (Android run 3 reported "60 Hz" with avg 71.8 fps)', () => {
  // 60 s at a 60/120 mix that averages ~72 fps: 860 frames at 120 Hz, 3450 at 60 Hz.
  const d = [...Array(860).fill(8.33), ...Array(3450).fill(16.67)];
  const m = refreshMix(d);
  assert.equal(m.highPct, 20);
  assert.match(m.label, /adaptive/);
  assert.equal(refreshMix(Array(600).fill(16.67)).label, '60 Hz');
  assert.equal(refreshMix(Array(600).fill(8.33)).label, '90-120 Hz');
});
