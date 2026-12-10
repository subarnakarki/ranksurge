// Benchmark-only battle: a fixed 4 v 4 (8 units, as the engine-test bar asks; real breaches
// have at most 3 enemies) where every unit has an ultimate, so cut-ins can be forced on a
// timer. Emits the same event shapes as @ranksurge/battle. These are not the game's rules.
import { createRng, HUNTERS } from '@ranksurge/battle';
import type { Action, BattleEvent, BattleLike, BattleState, SkillSlot, UnitState } from './types';

interface Def {
  name: string; defId: string; kind: UnitState['kind']; boss?: boolean;
  hp: number; atk: number; spd: number; role: 'dps' | 'heal' | 'tank';
  skill: string; ult: string; fx: string; ultFx: string;
}

const ALLIES: Def[] = (['kai', 'sera', 'mina', 'doha'] as const).map((id) => {
  const h = HUNTERS[id]!;
  const role = id === 'mina' ? 'heal' : id === 'doha' ? 'tank' : 'dps';
  return {
    name: h.name, defId: id, kind: 'hunter', hp: id === 'doha' ? 2000 : 1200, atk: 150, spd: h.spd ?? 100, role,
    skill: h.skills[1]!.name, ult: h.skills[2]!.name, fx: h.skills[0]!.fx, ultFx: h.skills[2]!.fx,
  };
});
const ENEMIES: Def[] = [
  { name: 'Goblin', defId: 'goblin', kind: 'monster', hp: 900, atk: 85, spd: 96, role: 'dps', skill: 'Club', ult: 'Frenzy', fx: 'claw', ultFx: 'claw' },
  { name: 'Goblin Warlord', defId: 'goblin', kind: 'monster', boss: true, hp: 4200, atk: 130, spd: 92, role: 'dps', skill: 'Cleave', ult: "Warlord's Rage", fx: 'slash', ultFx: 'slash' },
  { name: 'Goblin', defId: 'goblin', kind: 'monster', hp: 900, atk: 85, spd: 98, role: 'dps', skill: 'Club', ult: 'Frenzy', fx: 'claw', ultFx: 'claw' },
  { name: 'Breach Wolf', defId: 'wolf', kind: 'monster', hp: 800, atk: 95, spd: 116, role: 'dps', skill: 'Bite', ult: 'Pack Howl', fx: 'claw', ultFx: 'claw' },
];

export function createBenchBattle(seed = 1234): BattleLike {
  const rng = createRng(seed);
  const mk = (d: Def, id: string, side: 'ally' | 'enemy'): UnitState => ({
    id, name: d.name, side, kind: d.kind, defId: d.defId, boss: !!d.boss, level: 10,
    hp: d.hp, maxHp: d.hp, shield: 0, atk: d.atk, def: 0, spd: d.spd, crit: 0.2,
    turnMeter: rng.next() * 0.5, ultCharge: 0, alive: true,
    skills: [
      { id: 'basic', name: 'Strike', kind: 'single', fx: d.fx, level: 1, cooldown: 0, cooldownLeft: 0, ready: true },
      { id: 'skill', name: d.skill, kind: d.role === 'heal' ? 'heal' : d.role === 'tank' ? 'shield' : 'single', fx: d.fx, level: 1, cooldown: 0, cooldownLeft: 0, ready: true },
      { id: 'ultimate', name: d.ult, kind: d.role === 'heal' ? 'heal' : 'all', fx: d.ultFx, level: 1, cooldown: 0, cooldownLeft: 0, ready: false, blockedBy: 'charge' },
    ],
  });
  const units = [...ALLIES.map((d, i) => mk(d, `a${i}`, 'ally')), ...ENEMIES.map((d, i) => mk(d, `e${i}`, 'enemy'))];
  let turn = 0;
  let active: string | null = null;
  let outcome: 'ally' | 'enemy' | null = null;
  const byId = (id: string) => units.find((u) => u.id === id)!;
  const living = (side: 'ally' | 'enemy') => units.filter((u) => u.alive && u.side === side);
  const syncUlt = (u: UnitState) => { const s = u.skills[2]!; s.ready = u.ultCharge >= 1; s.blockedBy = s.ready ? undefined : 'charge'; };
  const charge = (u: UnitState, x: number) => { u.ultCharge = Math.min(1, u.ultCharge + x); syncUlt(u); };

  const hit = (src: UnitState, tgt: UnitState, mult: number, out: BattleEvent[]) => {
    const crit = rng.next() < 0.2;
    const amount = Math.round(src.atk * mult * (crit ? 1.5 : 1) * (0.9 + rng.next() * 0.2));
    const absorbed = Math.min(tgt.shield, amount);
    tgt.shield -= absorbed;
    tgt.hp = Math.max(0, tgt.hp - (amount - absorbed));
    charge(tgt, 0.08);
    out.push({ type: 'damage', sourceId: src.id, targetId: tgt.id, amount, crit, absorbed, hp: tgt.hp, shield: tgt.shield });
    if (tgt.hp <= 0 && tgt.alive) { tgt.alive = false; out.push({ type: 'death', unitId: tgt.id }); }
  };

  return {
    getState: (): BattleState => structuredClone({ turn, activeId: active, units, oaths: [], outcome }),
    getUnit: (id) => structuredClone(byId(id)),
    get outcome() { return outcome; },
    nextActor() {
      if (outcome) return null;
      if (active) return active;
      const alive = units.filter((u) => u.alive);
      let best = alive[0]!;
      let bestT = Infinity;
      for (const u of alive) { const t = (1 - u.turnMeter) / u.spd; if (t < bestT) { bestT = t; best = u; } }
      for (const u of alive) u.turnMeter = Math.min(1, u.turnMeter + bestT * u.spd);
      best.turnMeter = 0;
      turn++;
      active = best.id;
      return active;
    },
    turnOrder(n = 7) {
      return units.filter((u) => u.alive)
        .map((u) => ({ u, t: u.id === active ? -1 : (1 - u.turnMeter) / u.spd }))
        .sort((a, b) => a.t - b.t).slice(0, n).map((x) => x.u.id);
    },
    forceUltimate(id) { const u = byId(id); u.ultCharge = 1; syncUlt(u); },
    autoAction(id) {
      const me = byId(id);
      const foes = living(me.side === 'ally' ? 'enemy' : 'ally');
      const target = foes.reduce((a, b) => (b.hp < a.hp ? b : a), foes[0]!);
      const skillId: SkillSlot = me.ultCharge >= 1 ? 'ultimate' : rng.next() < 0.35 ? 'skill' : 'basic';
      return { actorId: id, skillId, targetId: target?.id };
    },
    act(action: Action) {
      const out: BattleEvent[] = [];
      if (outcome || action.actorId !== active) return out;
      active = null;
      const me = byId(action.actorId);
      const foes = living(me.side === 'ally' ? 'enemy' : 'ally');
      const friends = living(me.side);
      const picked = action.targetId ? byId(action.targetId) : undefined;
      const target = picked && picked.alive && picked.side !== me.side ? picked : foes[0]!;
      const skill = me.skills.find((s) => s.id === action.skillId)!;
      out.push({ type: 'turn', turn, unitId: me.id });
      if (action.skillId === 'ultimate') {
        me.ultCharge = 0;
        syncUlt(me);
        out.push({ type: 'ultimate', unitId: me.id, skillName: skill.name });
      } else charge(me, action.skillId === 'skill' ? 0.25 : 0.2);
      const targets = skill.kind === 'all' ? foes : skill.kind === 'heal' || skill.kind === 'shield' ? friends : [target];
      out.push({ type: 'skill', unitId: me.id, skillId: action.skillId, skillName: skill.name, kind: skill.kind, fx: skill.fx, targetIds: targets.map((t) => t.id) });
      if (skill.kind === 'heal') {
        for (const f of targets) {
          const amt = Math.round(f.maxHp * (action.skillId === 'ultimate' ? 0.3 : 0.15));
          f.hp = Math.min(f.maxHp, f.hp + amt);
          out.push({ type: 'heal', sourceId: me.id, targetId: f.id, amount: amt, hp: f.hp });
        }
      } else if (skill.kind === 'shield') {
        for (const f of targets) {
          const amt = Math.round(f.maxHp * 0.15);
          f.shield += amt;
          out.push({ type: 'shield', sourceId: me.id, targetId: f.id, amount: amt, shield: f.shield });
        }
      } else {
        const mult = action.skillId === 'ultimate' ? 2.2 : action.skillId === 'skill' ? 1.6 : 1;
        for (const t of targets) hit(me, t, mult, out);
        if (action.skillId === 'skill' && target.alive) {
          target.turnMeter = Math.max(0, target.turnMeter - 0.3);
          out.push({ type: 'turnMeterPush', sourceId: me.id, targetId: target.id, amount: 0.3, turnMeter: target.turnMeter });
        }
      }
      if (!living('enemy').length) outcome = 'ally';
      else if (!living('ally').length) outcome = 'enemy';
      if (outcome) out.push({ type: 'end', winner: outcome });
      return out;
    },
  };
}
