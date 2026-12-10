/**
 * The battle engine. Pure rules: no UI, no timers, no Math.random().
 * A battle is fully determined by its setup (including seed) and the list of actions taken.
 */
import { HUNTERS, MONSTERS, RAMPAGE, hunterStats, monsterStats } from './data.js';
import { OATHS, oathAttackBonus } from './oaths.js';
import { createRng, type Rng } from './rng.js';
import type {
  Action, BattleEvent, BattleSetup, BattleState, OathId, Side, SkillDef, SkillInfo, SkillSlot, StatBlock, UnitDef, UnitState,
} from './types.js';

/** Rules constants, ported from the prototype. */
export const RULES = {
  /** Turn meter fill per tick is speed * this. A unit acts at 100. */
  meterRate: 0.05,
  /** Starting turn meter is random in [0, this). */
  startMeterMax: 40,
  /** Ultimate charge (out of 100). Hunters only. */
  ultStart: 30,
  ultPerAction: 22,
  ultPerHit: 5,
  /** Damage = base * atk * mult * crit * variance * 100 / (100 + def * defFactor). */
  damageBase: 1.8,
  critMult: 1.6,
  varianceMin: 0.92,
  varianceSpread: 0.16,
  defFactor: 0.8,
  /** Heals add this share of the healer's attack on top of the max-health share. */
  healAtkShare: 0.2,
  /** Shield caps as a share of the target's max health. */
  shieldCap: 0.4,
  healShieldCap: 0.6,
  /** Skill power per skill level above 1. */
  skillLevelBonus: 0.12,
  /** The AI only heals when an ally is below this health share. */
  aiHealThreshold: 0.7,
  maxAllies: 4,
  maxEnemies: 3,
  /** Hard stop so a stalled battle can never loop forever. */
  maxTurns: 500,
} as const;

interface Unit {
  id: string;
  name: string;
  side: Side;
  kind: 'hunter' | 'monster' | 'echo';
  defId: string;
  boss: boolean;
  level: number;
  hp: number;
  maxHp: number;
  shield: number;
  atk: number;
  def: number;
  spd: number;
  crit: number;
  tm: number;
  ug: number;
  usesCharge: boolean;
  skills: (SkillDef & { level: number })[];
  cd: number[];
}

const SLOT_ORDER: SkillSlot[] = ['basic', 'skill', 'ultimate'];

function skillsFor(def: UnitDef): SkillDef[] {
  if (def.kind === 'hunter') {
    const h = HUNTERS[def.hunterId];
    if (!h) throw new Error(`Unknown hunter: ${def.hunterId}`);
    return [...h.skills];
  }
  const m = MONSTERS[def.monsterId];
  if (!m) throw new Error(`Unknown monster: ${def.monsterId}`);
  const list = [...m.skills];
  const strong = def.kind === 'echo' || (def.kind === 'monster' && def.boss);
  if (strong && !list.some((x) => x.kind === 'all')) {
    const used = new Set(list.map((x) => x.slot));
    const slot = SLOT_ORDER.find((x) => !used.has(x));
    if (slot) list.push({ ...RAMPAGE, slot });
  }
  return list;
}

function statsFor(def: UnitDef): StatBlock {
  if (def.kind === 'hunter') return hunterStats(def.hunterId, def.level, def.stars ?? 1, def.statPoints);
  return monsterStats(def.monsterId, def.level, { boss: def.kind === 'monster' && def.boss, echo: def.kind === 'echo' });
}

function nameFor(def: UnitDef): string {
  if (def.kind === 'hunter') return HUNTERS[def.hunterId]!.name;
  const m = MONSTERS[def.monsterId]!;
  if (def.kind === 'echo') return `${m.name} Echo`;
  return def.name ?? m.name;
}

function makeUnit(def: UnitDef, side: Side, index: number, rng: Rng, atkBonus: number, halfHealth: boolean): Unit {
  const raw = statsFor(def);
  const b = def.bonus ?? {};
  const st = { hp: raw.hp + (b.hp ?? 0), atk: raw.atk + (b.atk ?? 0), def: raw.def + (b.def ?? 0), spd: raw.spd + (b.spd ?? 0), crit: raw.crit + (b.crit ?? 0) };
  const levels = def.kind !== 'monster' ? def.skillLevels : undefined;
  const skills = skillsFor(def).map((sk) => {
    const lv = levels?.[SLOT_ORDER.indexOf(sk.slot)] ?? 1;
    const k = 1 + RULES.skillLevelBonus * (lv - 1);
    return { ...sk, level: lv, mult: sk.mult && sk.mult * k, value: sk.value && sk.value * k };
  });
  const maxHp = Math.round(st.hp);
  const usesCharge = def.kind === 'hunter';
  const defId = def.kind === 'hunter' ? def.hunterId : def.monsterId;
  return {
    id: `${side === 'ally' ? 'a' : 'e'}${index}`,
    name: nameFor(def),
    side,
    kind: def.kind,
    defId,
    boss: def.kind === 'monster' && !!def.boss,
    level: def.level,
    hp: halfHealth ? Math.round(maxHp * 0.5) : maxHp,
    maxHp,
    shield: 0,
    atk: Math.round(st.atk * (1 + atkBonus)),
    def: Math.round(st.def),
    spd: st.spd,
    crit: st.crit,
    tm: rng.next() * RULES.startMeterMax,
    ug: usesCharge ? RULES.ultStart : 0,
    usesCharge,
    skills,
    cd: skills.map(() => 0),
  };
}

export class Battle {
  readonly seed: number;
  readonly oaths: readonly OathId[];
  private readonly rng: Rng;
  private readonly units: Unit[];
  private turn = 0;
  private active: Unit | null = null;
  private result: Side | null = null;
  private readonly history: Action[] = [];

  constructor(setup: BattleSetup) {
    if (!setup.allies.length || setup.allies.length > RULES.maxAllies) throw new Error(`Allies must be 1 to ${RULES.maxAllies}`);
    if (!setup.enemies.length || setup.enemies.length > RULES.maxEnemies) throw new Error(`Enemies must be 1 to ${RULES.maxEnemies}`);
    this.seed = setup.seed;
    this.oaths = [...new Set(setup.oaths ?? [])];
    for (const o of this.oaths) if (!OATHS[o]) throw new Error(`Unknown oath: ${o}`);
    this.rng = createRng(setup.seed);
    const atkBonus = oathAttackBonus(this.oaths);
    const half = this.oaths.includes('half-health');
    this.units = [
      ...setup.allies.map((d, i) => makeUnit(d, 'ally', i, this.rng, atkBonus, half)),
      ...setup.enemies.map((d, i) => makeUnit(d, 'enemy', i, this.rng, 0, false)),
    ];
  }

  // ---------- reading ----------

  getState(): BattleState {
    return {
      turn: this.turn,
      activeId: this.active?.id ?? null,
      units: this.units.map((u) => this.view(u)),
      oaths: [...this.oaths],
      outcome: this.result,
    };
  }

  getUnit(id: string): UnitState {
    return this.view(this.unit(id));
  }

  get outcome(): Side | null {
    return this.result;
  }

  /** Actions taken so far. With the setup, this replays the battle exactly. */
  get actions(): readonly Action[] {
    return this.history;
  }

  /** Predicts the next `n` actors without changing the battle. */
  turnOrder(n = 7): string[] {
    const sim = this.units.filter((u) => u.hp > 0).map((u) => ({ u, tm: u.tm }));
    const out: string[] = [];
    if (this.active) out.push(this.active.id);
    while (out.length < n && sim.length) {
      const a = pickReady(sim, (s) => s.tm);
      if (a) { a.tm -= 100; out.push(a.u.id); continue; }
      for (const s of sim) s.tm += s.u.spd * RULES.meterRate;
    }
    return out;
  }

  // ---------- playing ----------

  /**
   * Starts the next turn and returns whose it is, or null if the battle is over.
   * Calling it again before `act` returns the same unit.
   */
  nextActor(): string | null {
    if (this.result) return null;
    if (this.active) return this.active.id;
    const alive = this.units.filter((u) => u.hp > 0);
    let a: Unit | undefined;
    while (!(a = pickReady(alive, (u) => u.tm))) for (const u of alive) u.tm += u.spd * RULES.meterRate;
    a.tm -= 100;
    a.cd = a.cd.map((c) => Math.max(0, c - 1));
    this.turn++;
    this.active = a;
    return a.id;
  }

  /** The action the built-in AI would take for this unit now (used for Auto and for enemies). */
  autoAction(actorId: string): Action {
    const a = this.unit(actorId);
    const hurt = this.units.some((u) => u.side === a.side && u.hp > 0 && u.hp / u.maxHp < RULES.aiHealThreshold);
    for (const slot of ['ultimate', 'skill'] as const) {
      const i = a.skills.findIndex((s) => s.slot === slot);
      if (i < 0 || !this.ready(a, i)) continue;
      if (a.skills[i]!.kind === 'heal' && !hurt) continue;
      return { actorId, skillId: slot };
    }
    return { actorId, skillId: 'basic' };
  }

  /** Resolves the active unit's action and returns what happened, in order. */
  act(action: Action): BattleEvent[] {
    if (this.result) throw new Error('Battle is over');
    if (!this.active) throw new Error('No active unit: call nextActor() first');
    if (action.actorId !== this.active.id) throw new Error(`It is ${this.active.id}'s turn, not ${action.actorId}'s`);
    const a = this.active;
    const i = a.skills.findIndex((s) => s.slot === action.skillId);
    if (i < 0) throw new Error(`${a.name} has no ${action.skillId}`);
    if (!this.ready(a, i)) throw new Error(`${a.name}'s ${action.skillId} is not ready`);
    this.history.push({ ...action });

    const s = a.skills[i]!;
    const ev: BattleEvent[] = [{ type: 'turn', turn: this.turn, unitId: a.id }];
    const foes = this.units.filter((u) => u.side !== a.side && u.hp > 0);
    const friends = this.units.filter((u) => u.side === a.side && u.hp > 0);

    let tgt = action.targetId ? this.units.find((u) => u.id === action.targetId) : undefined;
    if (!tgt || tgt.hp <= 0 || tgt.side === a.side) tgt = lowestShare(foes);

    const isUlt = s.slot === 'ultimate' && a.usesCharge;
    if (s.cooldown) a.cd[i] = s.cooldown;
    if (isUlt) a.ug = 0;
    else if (a.usesCharge) a.ug = Math.min(100, a.ug + RULES.ultPerAction);

    const targets = s.kind === 'single' ? [tgt!] : s.kind === 'all' || (s.kind === 'shield' && s.mult) ? foes : friends;
    if (isUlt) ev.push({ type: 'ultimate', unitId: a.id, skillName: s.name });
    ev.push({ type: 'skill', unitId: a.id, skillId: s.slot, skillName: s.name, kind: s.kind, fx: s.fx, targetIds: targets.map((t) => t.id) });

    const hit = (t: Unit, mult: number) => {
      const crit = this.rng.next() < a.crit;
      const variance = RULES.varianceMin + this.rng.next() * RULES.varianceSpread;
      const d = Math.round(RULES.damageBase * a.atk * mult * (crit ? RULES.critMult : 1) * variance * (100 / (100 + t.def * RULES.defFactor)));
      const absorbed = Math.min(t.shield, d);
      t.shield -= absorbed;
      t.hp = Math.max(0, t.hp - (d - absorbed));
      if (t.usesCharge) t.ug = Math.min(100, t.ug + RULES.ultPerHit);
      ev.push({ type: 'damage', sourceId: a.id, targetId: t.id, amount: d, crit, absorbed, hp: t.hp, shield: t.shield });
      if (s.push) {
        const before = t.tm;
        t.tm = Math.max(0, t.tm - s.push);
        ev.push({ type: 'turnMeterPush', sourceId: a.id, targetId: t.id, amount: (before - t.tm) / 100, turnMeter: t.tm / 100 });
      }
    };
    const shieldAll = (share: number, cap: number, base: (t: Unit) => number) => {
      for (const t of friends) {
        const v = Math.round(base(t) * share);
        t.shield = Math.min(t.maxHp * cap, t.shield + v);
        ev.push({ type: 'shield', sourceId: a.id, targetId: t.id, amount: v, shield: t.shield });
      }
    };

    if (s.kind === 'single') hit(tgt!, s.mult ?? 1);
    else if (s.kind === 'all') foes.forEach((t) => hit(t, s.mult ?? 1));
    else if (s.kind === 'heal') {
      for (const t of friends) {
        const h = Math.round(t.maxHp * (s.value ?? 0) + a.atk * RULES.healAtkShare);
        t.hp = Math.min(t.maxHp, t.hp + h);
        ev.push({ type: 'heal', sourceId: a.id, targetId: t.id, amount: h, hp: t.hp });
      }
      if (s.shieldValue) shieldAll(s.shieldValue, RULES.healShieldCap, (t) => t.maxHp);
    } else {
      // The prototype sizes team shields from the caster's max health.
      shieldAll(s.value ?? 0, RULES.shieldCap, () => a.maxHp);
      if (s.mult) foes.forEach((t) => hit(t, s.mult!));
    }

    for (const t of foes) if (t.hp <= 0 && !ev.some((e) => e.type === 'death' && e.unitId === t.id)) ev.push({ type: 'death', unitId: t.id });

    this.active = null;
    const allyAlive = this.units.some((u) => u.side === 'ally' && u.hp > 0);
    const enemyAlive = this.units.some((u) => u.side === 'enemy' && u.hp > 0);
    if (!enemyAlive) this.result = 'ally';
    else if (!allyAlive || this.turn >= RULES.maxTurns) this.result = 'enemy';
    if (this.result) ev.push({ type: 'end', winner: this.result });
    return ev;
  }

  // ---------- internals ----------

  private unit(id: string): Unit {
    const u = this.units.find((x) => x.id === id);
    if (!u) throw new Error(`Unknown unit: ${id}`);
    return u;
  }

  private blocked(a: Unit, i: number): SkillInfo['blockedBy'] | undefined {
    const s = a.skills[i]!;
    if (a.side === 'ally' && this.oaths.includes('no-healing') && s.kind === 'heal') return 'oath';
    if (a.side === 'ally' && this.oaths.includes('no-ultimate') && s.slot === 'ultimate') return 'oath';
    if (s.slot === 'ultimate' && a.usesCharge) return a.ug >= 100 ? undefined : 'charge';
    return a.cd[i] === 0 ? undefined : 'cooldown';
  }

  private ready(a: Unit, i: number): boolean {
    return !!a.skills[i] && this.blocked(a, i) === undefined;
  }

  private view(u: Unit): UnitState {
    return {
      id: u.id, name: u.name, side: u.side, kind: u.kind, defId: u.defId, boss: u.boss, level: u.level,
      hp: u.hp, maxHp: u.maxHp, shield: u.shield, atk: u.atk, def: u.def, spd: u.spd, crit: u.crit,
      turnMeter: Math.min(1, u.tm / 100), ultCharge: u.usesCharge ? u.ug / 100 : 0, alive: u.hp > 0,
      skills: u.skills.map((s, i) => {
        const blockedBy = this.blocked(u, i);
        const info: SkillInfo = {
          id: s.slot, name: s.name, kind: s.kind, fx: s.fx, level: s.level, cooldown: s.cooldown ?? 0,
          cooldownLeft: u.cd[i] ?? 0, ready: blockedBy === undefined,
        };
        if (blockedBy) info.blockedBy = blockedBy;
        return info;
      }),
    };
  }
}

function pickReady<T>(list: T[], tm: (x: T) => number): T | undefined {
  let best: T | undefined;
  for (const x of list) if (tm(x) >= 100 && (!best || tm(x) > tm(best))) best = x;
  return best;
}

function lowestShare(list: Unit[]): Unit | undefined {
  let best: Unit | undefined;
  for (const u of list) if (!best || u.hp / u.maxHp < best.hp / best.maxHp) best = u;
  return best;
}

export function createBattle(setup: BattleSetup): Battle {
  return new Battle(setup);
}

export interface BattleResult {
  winner: Side;
  turns: number;
  /** Actions taken by allied units, and how many were ultimates. */
  allyActions: number;
  ultimates: number;
  events: BattleEvent[];
  actions: Action[];
  finalState: BattleState;
}

/**
 * Runs a battle to the end. Every unit uses the AI unless `choose` returns an action
 * for it. Used by balance tests and by the client for skip/auto-resolve.
 */
export function runBattle(setup: BattleSetup, choose?: (b: Battle, actorId: string) => Action | undefined): BattleResult {
  const b = new Battle(setup);
  const events: BattleEvent[] = [];
  let allyActions = 0;
  let ultimates = 0;
  let id: string | null;
  while ((id = b.nextActor())) {
    const action = choose?.(b, id) ?? b.autoAction(id);
    const ev = b.act(action);
    if (b.getUnit(id).side === 'ally') allyActions++;
    if (ev.some((e) => e.type === 'ultimate')) ultimates++;
    events.push(...ev);
  }
  return { winner: b.outcome!, turns: b.getState().turn, allyActions, ultimates, events, actions: [...b.actions], finalState: b.getState() };
}

/** Rebuilds a battle from its setup and recorded actions (for saves, bug reports and replays). */
export function replayBattle(setup: BattleSetup, actions: readonly Action[]): Battle {
  const b = new Battle(setup);
  for (const a of actions) {
    b.nextActor();
    b.act(a);
  }
  return b;
}
