/**
 * Balance guards. These pin the current difficulty curve so an accidental change shows up in CI.
 * They are regression guards, not design targets: when a deliberate balance pass moves a number,
 * update the bound here in the same PR and say why.
 */
import { describe, expect, it } from 'vitest';
import { ECHO_BIND_CHANCE, breachEnemies, createRng, rollEchoBind, runBattle, type UnitDef } from '../../src/index.js';
import { seeds, sliceTeam, starterTeam } from '../helpers.js';

const winRate = (allies: UnitDef[], d: number, g: number, n = 200) =>
  seeds(n).filter((seed) => runBattle({ seed, allies, enemies: breachEnemies(d, g) }).winner === 'ally').length / n;

describe('Old Market difficulty curve', () => {
  it('the slice team at level 1 clears every Old Market breach', () => {
    for (const g of [0, 1, 2, 3]) expect(winRate(sliceTeam(1), 0, g)).toBeGreaterThanOrEqual(0.9);
  });
  it('the starter team clears breaches 1-3 at level 1', () => {
    for (const g of [0, 1, 2]) expect(winRate(starterTeam(1), 0, g)).toBeGreaterThanOrEqual(0.9);
  });
  // Balance pass 2026-12-10 moved the Warlord from level 5 to level 6 for the starter team.
  it('the Goblin Warlord stops a level 1 starter team but falls to the same team at level 6', () => {
    expect(winRate(starterTeam(1), 0, 3)).toBeLessThanOrEqual(0.2);
    expect(winRate(starterTeam(6), 0, 3)).toBeGreaterThanOrEqual(0.8);
  });
});

describe('later districts need progress', () => {
  it('a starter team at the level it would have cannot beat the Rift Core boss', () => {
    expect(winRate(starterTeam(50), 5, 3, 50)).toBe(0);
  });
});

describe('echo binding', () => {
  it('binds at the published 70% rate', () => {
    const rng = createRng(11), n = 50_000;
    let ok = 0;
    for (let i = 0; i < n; i++) if (rollEchoBind(rng)) ok++;
    expect(Math.abs(ok / n - ECHO_BIND_CHANCE)).toBeLessThan(0.01);
  });
});
