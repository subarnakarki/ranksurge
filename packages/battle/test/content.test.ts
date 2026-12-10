import { describe, expect, it } from 'vitest';
import { DISTRICTS, HUNTERS, MONSTERS, OATHS, RAMPAGE_NAME_CHECK, createBattle, breachEnemies, runBattle } from './content-helpers.js';
import { hunter, monster } from './helpers.js';

describe('Kai redesign (approved 2026-12-10)', () => {
  const kai = HUNTERS.kai!;
  it('fights with a chain blade, glows surge gold, and has Tether Storm as an all-enemy ultimate', () => {
    expect(kai.weapon).toBe('chain blade');
    expect(kai.glow.toLowerCase()).toBe('#f5b83d');
    expect(kai.skills[2]).toMatchObject({ slot: 'ultimate', name: 'Tether Storm', kind: 'all' });
    expect(kai.skills.map((s) => s.fx)).toEqual(['chain', 'surge-hook', 'tether-storm']);
  });
  it('keeps the prototype multipliers, so the redesign does not change balance', () => {
    expect(kai.skills.map((s) => [s.mult, s.cooldown])).toEqual([[1, undefined], [2.3, 3], [1.7, undefined]]);
  });
  it('Tether Storm hits every living enemy', () => {
    const b = createBattle({ seed: 1, allies: [hunter('kai', 50)], enemies: [monster('golem', 1, { bonus: { hp: 1e6 } }), monster('golem', 1, { bonus: { hp: 1e6 } }), monster('golem', 1, { bonus: { hp: 1e6 } })] });
    for (let i = 0; i < 200; i++) {
      const id = b.nextActor()!;
      if (id === 'a0' && b.getUnit('a0').ultCharge >= 1) {
        const ev = b.act({ actorId: 'a0', skillId: 'ultimate' });
        expect(new Set(ev.flatMap((e) => (e.type === 'damage' ? [e.targetId] : [])))).toEqual(new Set(['e0', 'e1', 'e2']));
        return;
      }
      b.act(id === 'a0' ? { actorId: id, skillId: 'basic' } : b.autoAction(id));
    }
    throw new Error('Tether Storm never fired');
  });
});

describe('originality guard', () => {
  // Project rule: no terms tied to existing series (Solo Leveling in particular).
  const banned = [/\bgates?\b/i, /dungeon break/i, /\barise\b/i, /shadow monarch/i, /\bshadow\b/i, /\bmonarch\b/i];
  it('no display name or description uses a banned term', () => {
    const text = [
      ...Object.values(HUNTERS).flatMap((h) => [h.name, h.weapon, h.role, ...h.skills.map((s) => s.name)]),
      ...Object.values(MONSTERS).flatMap((m) => [m.name, ...m.skills.map((s) => s.name)]),
      ...DISTRICTS.flatMap((d) => [d.name, d.boss.name]),
      ...Object.values(OATHS).flatMap((o) => [o.name, o.description]),
      RAMPAGE_NAME_CHECK,
    ];
    for (const t of text) for (const re of banned) expect(t, `"${t}" matches ${re}`).not.toMatch(re);
  });
});

describe('Old Market (vertical slice district)', () => {
  it('has 3 breaches and the Goblin Warlord boss breach with 2 guards', () => {
    expect(breachEnemies(0, 0)).toHaveLength(2);
    expect(breachEnemies(0, 1)).toHaveLength(3);
    expect(breachEnemies(0, 2)).toHaveLength(3);
    const boss = breachEnemies(0, 3);
    expect(boss).toHaveLength(3);
    expect(boss[1]).toMatchObject({ kind: 'monster', boss: true, name: 'Goblin Warlord' });
  });
  it('lineups are fixed per breach', () => {
    expect(breachEnemies(0, 2)).toEqual(breachEnemies(0, 2));
  });
  it('a bound Warlord echo can fight on the allied side', () => {
    const r = runBattle({ seed: 1, allies: [hunter('kai', 5), { kind: 'echo', monsterId: 'goblin', level: 4 }], enemies: breachEnemies(0, 0) });
    const echo = r.finalState.units.find((u) => u.kind === 'echo')!;
    expect(echo).toMatchObject({ side: 'ally', name: 'Goblin Echo' });
    expect(echo.skills.some((s) => s.kind === 'all')).toBe(true);
  });
});
