import { describe, expect, it } from 'vitest';
import { HUNTERS, RECRUIT_ODDS, RECRUIT_POOL, S_RANK_GUARANTEE, createRng, recruit, recruitsUntilGuarantee, rollRank } from '../src/index.js';

describe('recruitment (shown odds and the S-Rank guarantee)', () => {
  it('published odds add up to exactly 100%', () => {
    expect(Object.values(RECRUIT_ODDS).reduce((a, b) => a + b, 0)).toBeCloseTo(100, 10);
  });
  it('every pool hunter exists and has the rank the pool says', () => {
    for (const [rank, ids] of Object.entries(RECRUIT_POOL)) for (const id of ids) expect(HUNTERS[id]?.rank).toBe(rank);
  });
  it('never goes more than 50 recruits without an S-Rank (1,000 players x 500 recruits)', () => {
    for (let seed = 1; seed <= 1000; seed++) {
      const rng = createRng(seed);
      let pity = 0, sinceS = 0, maxGap = 0;
      for (let batch = 0; batch < 50; batch++) {
        const out = recruit(rng, pity, 10);
        for (const r of out.results) { sinceS++; if (r.rank === 'S') { maxGap = Math.max(maxGap, sinceS); sinceS = 0; } }
        pity = out.pity;
      }
      expect(maxGap).toBeLessThanOrEqual(S_RANK_GUARANTEE);
    }
  });
  it('the 50th recruit without an S is an S, and resets the counter', () => {
    const rng = createRng(1);
    const out = recruit(rng, 49, 1);
    expect(out.results[0]!.rank).toBe('S');
    expect(out.pity).toBe(0);
    expect(recruitsUntilGuarantee(0)).toBe(50);
  });
  it('raw rolls match the published odds within sampling error (200,000 rolls)', () => {
    const rng = createRng(2024), n = 200_000, counts: Record<string, number> = {};
    for (let i = 0; i < n; i++) { const r = rollRank(rng); counts[r] = (counts[r] ?? 0) + 1; }
    for (const [rank, pct] of Object.entries(RECRUIT_ODDS)) {
      const p = pct / 100, sd = Math.sqrt((p * (1 - p)) / n);
      expect(Math.abs((counts[rank] ?? 0) / n - p)).toBeLessThan(4 * sd);
    }
  });
  it('the guarantee lifts the real S-Rank rate above 1.5% (shown to players as the effective rate)', () => {
    const rng = createRng(77);
    let pity = 0, s = 0;
    const n = 200_000;
    for (let i = 0; i < n / 10; i++) { const out = recruit(rng, pity, 10); pity = out.pity; s += out.results.filter((r) => r.rank === 'S').length; }
    const rate = s / n;
    // Expected recruits per S with a hard cap at 50: (1 - q^50) / p, with p = 1.5%, q = 1 - p. About 2.83%.
    const p = RECRUIT_ODDS.S / 100, expected = p / (1 - (1 - p) ** S_RANK_GUARANTEE);
    expect(expected).toBeCloseTo(0.0283, 3);
    expect(Math.abs(rate - expected)).toBeLessThan(0.002);
  });
});
