import { describe, expect, it } from 'vitest';
import { Battle, RULES, breachEnemies, createBattle, replayBattle, runBattle, type BattleEvent, type BattleSetup } from '../src/index.js';
import { hunter, monster, seeds, sliceTeam, starterTeam } from './helpers.js';

const setup = (seed = 1, extra: Partial<BattleSetup> = {}): BattleSetup => ({ seed, allies: sliceTeam(5), enemies: breachEnemies(0, 3), ...extra });

describe('determinism', () => {
  it('same setup gives the same battle, event for event', () => {
    expect(runBattle(setup(9)).events).toEqual(runBattle(setup(9)).events);
  });
  it('different seeds give different battles', () => {
    expect(runBattle(setup(1)).events).not.toEqual(runBattle(setup(2)).events);
  });
  it('replaying the recorded actions reproduces the final state', () => {
    const r = runBattle(setup(3));
    expect(replayBattle(setup(3), r.actions).getState()).toEqual(r.finalState);
  });
  it('a battle never touches Math.random', () => {
    const orig = Math.random;
    Math.random = () => { throw new Error('Math.random used'); };
    try { runBattle(setup(4)); } finally { Math.random = orig; }
  });
});

describe('setup', () => {
  it('assigns stable ids a0..a3 and e0..e2', () => {
    const s = createBattle(setup()).getState();
    expect(s.units.map((u) => u.id)).toEqual(['a0', 'a1', 'a2', 'a3', 'e0', 'e1', 'e2']);
  });
  it('rejects bad team sizes and unknown ids', () => {
    expect(() => createBattle({ seed: 1, allies: [], enemies: [monster('goblin')] })).toThrow();
    expect(() => createBattle({ seed: 1, allies: sliceTeam(1).concat(hunter('lio')), enemies: [monster('goblin')] })).toThrow();
    expect(() => createBattle({ seed: 1, allies: [hunter('nobody')], enemies: [monster('goblin')] })).toThrow();
    expect(() => createBattle({ seed: 1, allies: [hunter('kai')], enemies: [monster('nothing')] })).toThrow();
  });
  it('starts hunters with 30% ultimate charge and monsters with none', () => {
    const s = createBattle(setup()).getState();
    for (const u of s.units) expect(u.ultCharge).toBe(u.kind === 'hunter' ? 0.3 : 0);
  });
  it('applies flat stat bonuses (gear)', () => {
    const plain = createBattle({ seed: 1, allies: [hunter('kai', 5)], enemies: [monster('goblin')] }).getUnit('a0');
    const geared = createBattle({ seed: 1, allies: [hunter('kai', 5, { bonus: { atk: 40, hp: 200 } })], enemies: [monster('goblin')] }).getUnit('a0');
    expect(geared.atk - plain.atk).toBe(40);
    expect(geared.maxHp - plain.maxHp).toBe(200);
  });
  it('gives bosses an all-enemy attack', () => {
    const boss = createBattle(setup()).getState().units.find((u) => u.boss)!;
    expect(boss.name).toBe('Goblin Warlord');
    expect(boss.skills.some((s) => s.kind === 'all')).toBe(true);
  });
});

describe('turn flow', () => {
  it('nextActor is idempotent until act is called', () => {
    const b = createBattle(setup());
    const id = b.nextActor();
    expect(b.nextActor()).toBe(id);
    expect(b.getState().activeId).toBe(id);
  });
  it('rejects acting out of turn, before nextActor, or with an unready skill', () => {
    const b = createBattle(setup());
    expect(() => b.act({ actorId: 'a0', skillId: 'basic' })).toThrow(/nextActor/);
    const id = b.nextActor()!;
    const other = b.getState().units.find((u) => u.id !== id)!.id;
    expect(() => b.act({ actorId: other, skillId: 'basic' })).toThrow(/turn/);
    expect(() => b.act({ actorId: id, skillId: 'ultimate' })).toThrow(); // 30% charge, or a monster
  });
  it('turnOrder starts with the active unit and does not change the battle', () => {
    const b = createBattle(setup());
    const before = JSON.stringify(b.getState());
    const order = b.turnOrder(7);
    expect(JSON.stringify(b.getState())).toBe(before);
    expect(order[0]).toBe(b.nextActor());
    expect(order).toHaveLength(7);
  });
  it('faster units act more often', () => {
    const b = createBattle({ seed: 5, allies: [hunter('sera', 30)], enemies: [monster('golem', 1, { bonus: { hp: 1e7 } })] });
    const counts: Record<string, number> = {};
    for (let i = 0; i < 200; i++) { const id = b.nextActor()!; counts[id] = (counts[id] ?? 0) + 1; b.act(b.autoAction(id)); }
    expect(counts.a0! / counts.e0!).toBeCloseTo(118 / (82 + 14 * 0 + Math.min(14, 0.6)), 0);
  });
  it('puts a skill on cooldown and lowers it each turn', () => {
    const b = createBattle({ seed: 1, allies: [hunter('kai', 50)], enemies: [monster('golem', 1, { bonus: { hp: 1e7 } })] });
    let id = b.nextActor()!;
    while (id !== 'a0') { b.act(b.autoAction(id)); id = b.nextActor()!; }
    b.act({ actorId: 'a0', skillId: 'skill' });
    expect(b.getUnit('a0').skills[1]).toMatchObject({ cooldownLeft: 3, ready: false, blockedBy: 'cooldown' });
    let kaiTurns = 0;
    while (kaiTurns < 3) { id = b.nextActor()!; if (id === 'a0') { kaiTurns++; if (kaiTurns < 3) b.act({ actorId: id, skillId: 'basic' }); } else b.act(b.autoAction(id)); }
    expect(b.getUnit('a0').skills[1]!.ready).toBe(true);
  });
  it('charges the ultimate by acting and being hit, then empties it when used', () => {
    const b = createBattle({ seed: 2, allies: [hunter('kai', 50)], enemies: [monster('golem', 1, { bonus: { hp: 1e7 } })] });
    for (let guard = 0; guard < 100; guard++) {
      const id = b.nextActor()!;
      if (id === 'a0' && b.getUnit('a0').ultCharge >= 1) {
        const ev = b.act({ actorId: 'a0', skillId: 'ultimate' });
        expect(ev.some((e) => e.type === 'ultimate' && e.skillName === 'Tether Storm')).toBe(true);
        expect(b.getUnit('a0').ultCharge).toBe(0);
        return;
      }
      b.act(id === 'a0' ? { actorId: id, skillId: 'basic' } : b.autoAction(id));
    }
    throw new Error('Ultimate never charged');
  });
  it('defaults a missing or dead target to the enemy with the lowest health share', () => {
    const b = createBattle({ seed: 1, allies: [hunter('kai', 1)], enemies: [monster('goblin', 1, { bonus: { hp: 1e6 } }), monster('goblin', 1)] });
    const kaiTurn = () => { let id = b.nextActor()!; while (id !== 'a0') { b.act(b.autoAction(id)); id = b.nextActor()!; } };
    kaiTurn();
    b.act({ actorId: 'a0', skillId: 'basic', targetId: 'e1' });
    kaiTurn();
    const ev = b.act({ actorId: 'a0', skillId: 'basic', targetId: 'nope' });
    expect(ev.find((e) => e.type === 'damage')).toMatchObject({ targetId: 'e1' });
  });
  it('stops at the turn limit and counts it as a loss', () => {
    const r = runBattle({ seed: 1, allies: [hunter('doha', 99)], enemies: [monster('golem', 1, { bonus: { hp: 1e9, def: 1e6 } })] });
    expect(r.turns).toBe(RULES.maxTurns);
    expect(r.winner).toBe('enemy');
  });
});

describe('events', () => {
  const check = (events: BattleEvent[], b: Battle) => {
    const last = events[events.length - 1]!;
    expect(last).toEqual({ type: 'end', winner: b.outcome });
    expect(events.filter((e) => e.type === 'end')).toHaveLength(1);
  };
  it('every action opens with turn then skill, and the battle closes with one end event', () => {
    for (const seed of seeds(20)) {
      const b = createBattle(setup(seed));
      const all: BattleEvent[] = [];
      let id: string | null;
      while ((id = b.nextActor())) {
        const ev = b.act(b.autoAction(id));
        expect(ev[0]).toMatchObject({ type: 'turn', unitId: id });
        expect(ev.find((e) => e.type === 'skill')).toBeDefined();
        all.push(...ev);
      }
      check(all, b);
    }
  });
  it('event hp and shield values match the state after each action', () => {
    for (const seed of seeds(20)) {
      const b = createBattle(setup(seed, { allies: starterTeam(3) }));
      let id: string | null;
      while ((id = b.nextActor())) {
        const ev = b.act(b.autoAction(id));
        const lastByUnit = new Map<string, { hp?: number; shield?: number }>();
        for (const e of ev) {
          if (e.type === 'damage') lastByUnit.set(e.targetId, { hp: e.hp, shield: e.shield });
          if (e.type === 'heal') lastByUnit.set(e.targetId, { ...lastByUnit.get(e.targetId), hp: e.hp });
          if (e.type === 'shield') lastByUnit.set(e.targetId, { ...lastByUnit.get(e.targetId), shield: e.shield });
        }
        for (const [uid, v] of lastByUnit) {
          const u = b.getUnit(uid);
          if (v.hp !== undefined) expect(u.hp).toBe(v.hp);
          if (v.shield !== undefined) expect(u.shield).toBe(v.shield);
        }
      }
    }
  });
  it('health never leaves [0, max], and death events match dead units', () => {
    for (const seed of seeds(30)) {
      const r = runBattle(setup(seed, { allies: starterTeam(1) }));
      for (const u of r.finalState.units) {
        expect(u.hp).toBeGreaterThanOrEqual(0);
        expect(u.hp).toBeLessThanOrEqual(u.maxHp);
      }
      const deaths = new Set(r.events.flatMap((e) => (e.type === 'death' ? [e.unitId] : [])));
      for (const u of r.finalState.units) expect(deaths.has(u.id)).toBe(!u.alive);
    }
  });
  it('turn meter pushes appear for slowing skills', () => {
    const b = createBattle({ seed: 1, allies: [hunter('lio', 20)], enemies: [monster('golem', 1, { bonus: { hp: 1e6 } })] });
    for (let i = 0; i < 40; i++) {
      const id = b.nextActor()!;
      const a = id === 'a0' && b.getUnit('a0').skills[1]!.ready ? { actorId: id, skillId: 'skill' as const } : b.autoAction(id);
      const ev = b.act(a);
      if (a.skillId === 'skill' && id === 'a0') { expect(ev.some((e) => e.type === 'turnMeterPush')).toBe(true); return; }
    }
    throw new Error('Volt Arrow never used');
  });
});

describe('oaths', () => {
  const kaiOnly = (oaths: BattleSetup['oaths']) => createBattle({ seed: 1, allies: [hunter('kai', 10), hunter('mina', 10)], enemies: [monster('goblin')], oaths });
  it('each oath raises allied attack and leaves enemies alone', () => {
    const base = kaiOnly([]);
    const boosted = kaiOnly(['no-ultimate']);
    expect(boosted.getUnit('a0').atk).toBeGreaterThan(base.getUnit('a0').atk);
    expect(boosted.getUnit('e0').atk).toBe(base.getUnit('e0').atk);
  });
  it('half-health starts allies at half health', () => {
    const b = kaiOnly(['half-health']);
    const u = b.getUnit('a0');
    expect(u.hp).toBe(Math.round(u.maxHp / 2));
  });
  it('no-healing blocks heal skills, no-ultimate blocks ultimates, and auto respects both', () => {
    const b = kaiOnly(['no-healing', 'no-ultimate']);
    const mina = b.getUnit('a1');
    expect(mina.skills.find((s) => s.id === 'skill')).toMatchObject({ ready: false, blockedBy: 'oath' });
    expect(mina.skills.find((s) => s.id === 'ultimate')).toMatchObject({ ready: false, blockedBy: 'oath' });
    const r = runBattle({ seed: 3, allies: [hunter('kai', 10), hunter('mina', 10)], enemies: breachEnemies(0, 3), oaths: ['no-healing', 'no-ultimate'] });
    expect(r.events.some((e) => e.type === 'heal' || e.type === 'ultimate')).toBe(false);
  });
});
