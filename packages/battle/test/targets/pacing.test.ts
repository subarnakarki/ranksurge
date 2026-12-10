/**
 * Design targets from the GDD, checked against 80 simulated free players (see test/sim/campaign.ts).
 * Battle length uses the measured scene timings in PACING (placeholder art: re-measure when final art lands).
 */
import { describe, expect, it } from 'vitest';
import { PACING } from '../../src/index.js';
import { median, seeds } from '../helpers.js';
import { simulateCampaign } from '../sim/campaign.js';

const runs = seeds(80).map((s) => simulateCampaign(s));

describe('GDD: Auto battles aim for 10-25 seconds at 2x speed', () => {
  it('median fight across the whole campaign', () => {
    const m = median(runs.flatMap((r) => r.fightSeconds));
    expect(m, `median ${m.toFixed(1)}s`).toBeGreaterThanOrEqual(PACING.targetSeconds.min);
    expect(m, `median ${m.toFixed(1)}s`).toBeLessThanOrEqual(PACING.targetSeconds.max);
  });
});

describe('GDD: about 100-190 battles to clear all six districts with an average team', () => {
  it('every simulated player finishes', () => {
    expect(runs.every((r) => r.finished)).toBe(true);
  });
  it('median battles to finish', () => {
    const m = median(runs.map((r) => r.battles));
    expect(m, `median ${m} battles`).toBeGreaterThanOrEqual(100);
    expect(m, `median ${m} battles`).toBeLessThanOrEqual(190);
  });
});
