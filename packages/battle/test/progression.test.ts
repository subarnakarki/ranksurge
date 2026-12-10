import { describe, expect, it } from 'vitest';
import { bestGear, breachRewards, createRng, gainXp, gearBonus, hunterStats, itemStats, rankOf, rollItem, rollLoot, xpToNext } from '../src/index.js';

describe('leveling and rank', () => {
  it('maps levels to ranks E 1-9 through S 50+', () => {
    expect([1, 9, 10, 19, 20, 30, 40, 49, 50, 200].map(rankOf)).toEqual(['E', 'E', 'D', 'D', 'C', 'B', 'A', 'A', 'S', 'S']);
  });
  it('carries leftover xp across several levels and respects a cap', () => {
    const r = gainXp({ level: 1, xp: 0 }, xpToNext(1) + xpToNext(2) + 5);
    expect(r).toEqual({ level: 3, xp: 5, levelsGained: 2 });
    expect(gainXp({ level: 99, xp: 0 }, 1e6, 99).level).toBe(99);
  });
  it('Kai keeps growing past level 99', () => {
    expect(gainXp({ level: 99, xp: 0 }, 1e6).level).toBeGreaterThan(99);
    expect(hunterStats('kai', 150).atk).toBeGreaterThan(hunterStats('kai', 99).atk);
  });
  it('first clears pay 3x crystals', () => {
    expect(breachRewards(4, true).crystals).toBe(3 * breachRewards(4, false).crystals);
  });
});

describe('gear', () => {
  it('rolls are deterministic per seed and bosses drop 2 items', () => {
    expect(rollItem(createRng(5), 4)).toEqual(rollItem(createRng(5), 4));
    expect(rollLoot(createRng(1), 4, [{ boss: true }])).toHaveLength(2);
  });
  it('rarity adds one sub stat per tier and enhancing raises the main stat', () => {
    const rng = createRng(3);
    for (let i = 0; i < 200; i++) { const it = rollItem(rng, 10, i % 2 === 0); expect(it.subs).toHaveLength(it.rarity); }
    const w = { ...rollItem(createRng(9), 10), slot: 'weapon' as const, subs: [] };
    expect(itemStats({ ...w, enhance: 10 }).atk!).toBeGreaterThan(itemStats(w).atk!);
  });
  it('gearBonus adds main stats and percent sub stats from base', () => {
    const base = hunterStats('kai', 10);
    const it = { id: 'x', slot: 'weapon' as const, rarity: 1 as const, itemLevel: 1, enhance: 0, name: 'Tempered Chain Blade', subs: [['atkPct', 10]] as ['atkPct', number][] };
    expect(gearBonus(base, [it]).atk).toBeCloseTo(itemStats(it).atk! + base.atk * 0.1, 6);
  });
  it('bestGear picks at most one item per slot', () => {
    const rng = createRng(4);
    const items = Array.from({ length: 30 }, () => rollItem(rng, 8));
    const best = bestGear(items);
    expect(new Set(best.map((i) => i.slot)).size).toBe(best.length);
  });
});

import { PACING, estimateBattleSeconds, type BattleEvent } from '../src/index.js';
describe('pacing model', () => {
  it('adds think + hit per attack, per-ally heal and shield time, and the cut-in', () => {
    const ev: BattleEvent[] = [
      { type: 'turn', turn: 1, unitId: 'a0' },
      { type: 'ultimate', unitId: 'a0', skillName: 'Tether Storm' },
      { type: 'skill', unitId: 'a0', skillId: 'ultimate', skillName: 'Tether Storm', kind: 'all', fx: 'tether-storm', targetIds: ['e0', 'e1'] },
      { type: 'damage', sourceId: 'a0', targetId: 'e0', amount: 1, crit: false, absorbed: 0, hp: 1, shield: 0 },
      { type: 'damage', sourceId: 'a0', targetId: 'e1', amount: 1, crit: false, absorbed: 0, hp: 1, shield: 0 },
      { type: 'turn', turn: 2, unitId: 'a1' },
      { type: 'skill', unitId: 'a1', skillId: 'skill', skillName: 'Mend', kind: 'heal', fx: 'heal', targetIds: ['a0', 'a1'] },
      { type: 'heal', sourceId: 'a1', targetId: 'a0', amount: 1, hp: 1 },
      { type: 'heal', sourceId: 'a1', targetId: 'a1', amount: 1, hp: 1 },
    ];
    const expected = PACING.outro + PACING.ultimateExtra + 2 * PACING.think + PACING.hit + 2 * PACING.perHeal;
    expect(estimateBattleSeconds(ev, 1)).toBeCloseTo(expected, 10);
    expect(estimateBattleSeconds(ev, 2)).toBeCloseTo(expected / 2, 10);
  });
});
