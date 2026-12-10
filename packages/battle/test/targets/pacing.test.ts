/**
 * Design targets from the GDD. These are the numbers the week-3 balance pass tunes toward.
 * Run with `npm run test:targets`. CI runs them and reports the result without blocking merges
 * until the balance pass lands; after that, move them into the gating suite.
 */
import { describe, expect, it } from 'vitest';
import { PACING, breachEnemies, estimateBattleSeconds, runBattle } from '../../src/index.js';
import { median, seeds, sliceTeam } from '../helpers.js';
import { simulateCampaign } from '../sim/campaign.js';

describe('GDD: battles run 30-60 seconds at 2x speed', () => {
  // Level 1-5 covers where a slice tester will be in Old Market.
  for (const level of [1, 5]) for (const g of [0, 1, 2, 3]) {
    it(`Old Market breach ${g + 1} with the slice team at level ${level}`, () => {
      const secs = seeds(100).map((seed) => estimateBattleSeconds(runBattle({ seed, allies: sliceTeam(level), enemies: breachEnemies(0, g) }).events));
      const m = median(secs);
      expect(m, `median ${m.toFixed(1)}s`).toBeGreaterThanOrEqual(PACING.targetSeconds.min);
      expect(m, `median ${m.toFixed(1)}s`).toBeLessThanOrEqual(PACING.targetSeconds.max);
    });
  }
});

describe('GDD: about 100-190 battles to clear all six districts with an average team', () => {
  it('median of 40 simulated free players', () => {
    const runs = seeds(40).map((s) => simulateCampaign(s));
    expect(runs.every((r) => r.finished)).toBe(true);
    const m = median(runs.map((r) => r.battles));
    expect(m, `median ${m} battles`).toBeGreaterThanOrEqual(100);
    expect(m, `median ${m} battles`).toBeLessThanOrEqual(190);
  });
});
