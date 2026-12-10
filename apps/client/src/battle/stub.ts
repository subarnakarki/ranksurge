import type { Action, Battle, BattleEvent, BattleSetup, BattleState, CreateBattle, UnitState } from './api';

// Tiny seeded RNG (mulberry32) so runs are repeatable between devices.
function rng(seed: number) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export const createBattle: CreateBattle = (setup: BattleSetup): Battle => {
  const rand = rng(setup.seed);
  const units: UnitState[] = [...setup.allies, ...setup.enemies].map((d) => ({
    ...d, hp: d.maxHp, shield: 0, turnMeter: rand() * 0.5, ultCharge: 0, alive: true,
  }));
  const state: BattleState = { units, round: 1, over: false };
  const byId = (id: string) => units.find((u) => u.id === id)!;
  const living = (side: 'ally' | 'enemy') => units.filter((u) => u.alive && u.side === side);

  function checkEnd(events: BattleEvent[]) {
    if (state.over) return;
    if (!living('enemy').length) { state.over = true; state.winner = 'ally'; events.push({ type: 'end', winner: 'ally' }); }
    else if (!living('ally').length) { state.over = true; state.winner = 'enemy'; events.push({ type: 'end', winner: 'enemy' }); }
  }

  function hit(src: UnitState, tgt: UnitState, mult: number, skillId: Action['skillId'], events: BattleEvent[]) {
    const crit = rand() < 0.2;
    let amount = Math.round(src.attack * mult * (crit ? 1.5 : 1) * (0.9 + rand() * 0.2));
    const absorbed = Math.min(tgt.shield, amount);
    tgt.shield -= absorbed;
    tgt.hp = Math.max(0, tgt.hp - (amount - absorbed));
    tgt.ultCharge = Math.min(1, tgt.ultCharge + 0.08);
    events.push({ type: 'damage', sourceId: src.id, targetId: tgt.id, amount, crit, skillId });
    if (tgt.hp <= 0 && tgt.alive) { tgt.alive = false; events.push({ type: 'death', unitId: tgt.id }); }
  }

  return {
    getState: () => state,
    nextActor() {
      const alive = units.filter((u) => u.alive);
      let best = alive[0];
      let bestT = Infinity;
      for (const u of alive) {
        const t = (1 - u.turnMeter) / u.speed;
        if (t < bestT) { bestT = t; best = u; }
      }
      for (const u of alive) u.turnMeter = Math.min(1, u.turnMeter + bestT * u.speed);
      best.turnMeter = 0;
      return { unitId: best.id, events: [{ type: 'turn', unitId: best.id }] };
    },
    autoAction(actorId) {
      const me = byId(actorId);
      const foes = living(me.side === 'ally' ? 'enemy' : 'ally');
      const target = foes.reduce((a, b) => (b.hp < a.hp ? b : a), foes[0]);
      const skillId = me.ultCharge >= 1 ? 'ultimate' : rand() < 0.35 ? 'skill' : 'basic';
      return { actorId, skillId, targetId: target?.id };
    },
    act(action) {
      const events: BattleEvent[] = [];
      if (state.over) return events;
      const me = byId(action.actorId);
      const foes = living(me.side === 'ally' ? 'enemy' : 'ally');
      const friends = living(me.side);
      const target = action.targetId && byId(action.targetId).alive ? byId(action.targetId) : foes[0];
      if (!target) { checkEnd(events); return events; }

      if (action.skillId === 'ultimate') {
        me.ultCharge = 0;
        events.push({ type: 'ultimate', unitId: me.id, skillName: me.ultimateName });
        if (me.role === 'healer') {
          for (const f of friends) { const amt = Math.round(f.maxHp * 0.3); f.hp = Math.min(f.maxHp, f.hp + amt); events.push({ type: 'heal', sourceId: me.id, targetId: f.id, amount: amt }); }
        } else {
          for (const f of [...foes]) hit(me, f, 2.2, 'ultimate', events);
        }
      } else if (action.skillId === 'skill') {
        me.ultCharge = Math.min(1, me.ultCharge + 0.25);
        if (me.role === 'healer') {
          const low = friends.reduce((a, b) => (b.hp / b.maxHp < a.hp / a.maxHp ? b : a));
          const amt = Math.round(low.maxHp * 0.25); low.hp = Math.min(low.maxHp, low.hp + amt);
          events.push({ type: 'heal', sourceId: me.id, targetId: low.id, amount: amt });
        } else if (me.role === 'tank') {
          for (const f of friends) { const amt = Math.round(f.maxHp * 0.15); f.shield += amt; events.push({ type: 'shield', sourceId: me.id, targetId: f.id, amount: amt }); }
        } else {
          hit(me, target, 1.6, 'skill', events);
          if (target.alive) { target.turnMeter = Math.max(0, target.turnMeter - 0.3); events.push({ type: 'turnMeterPush', sourceId: me.id, targetId: target.id, delta: -0.3 }); }
        }
      } else {
        me.ultCharge = Math.min(1, me.ultCharge + 0.2);
        hit(me, target, 1, 'basic', events);
      }
      if (me.side === 'ally' && me === units[0]) state.round++;
      checkEnd(events);
      return events;
    },
  };
};
