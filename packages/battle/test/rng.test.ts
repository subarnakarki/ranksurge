import { describe, expect, it } from 'vitest';
import { createRng } from '../src/index.js';

describe('createRng', () => {
  it('gives the same sequence for the same seed', () => {
    const a = createRng(42), b = createRng(42);
    for (let i = 0; i < 1000; i++) expect(a.next()).toBe(b.next());
  });
  it('gives different sequences for different seeds', () => {
    const a = createRng(1), b = createRng(2);
    expect(Array.from({ length: 5 }, () => a.next())).not.toEqual(Array.from({ length: 5 }, () => b.next()));
  });
  it('stays in [0, 1) and int() stays in range', () => {
    const r = createRng(7);
    for (let i = 0; i < 10_000; i++) {
      const x = r.next();
      expect(x).toBeGreaterThanOrEqual(0);
      expect(x).toBeLessThan(1);
      const n = r.int(5);
      expect(Number.isInteger(n) && n >= 0 && n < 5).toBe(true);
    }
  });
  it('is pinned to known values so a platform or refactor change is caught', () => {
    const r = createRng(12345);
    expect([r.next(), r.next(), r.next()].map((x) => x.toFixed(8))).toMatchSnapshot();
  });
});
