/** Breach contents, rewards, experience and echo binding. */
import { BREACHES_PER_DISTRICT, DISTRICTS, breachLevel, xpToNext } from './data.js';
import { createRng, type Rng } from './rng.js';
import type { UnitDef } from './types.js';

/**
 * Enemies in a breach. Breaches 0-2 hold 2-3 monsters; breach 3 is the boss with 2 guards.
 * The lineup is fixed per breach (same every visit), like the prototype.
 */
export function breachEnemies(district: number, breach: number): UnitDef[] {
  const d = DISTRICTS[district];
  if (!d) throw new Error(`Unknown district index: ${district}`);
  if (breach < 0 || breach >= BREACHES_PER_DISTRICT) throw new Error(`Breach must be 0 to ${BREACHES_PER_DISTRICT - 1}`);
  const L = breachLevel(district, breach);
  const r = createRng(L * 7919 + 3);
  const n = breach === 0 ? 2 : 3;
  const out: UnitDef[] = [];
  for (let i = 0; i < n; i++) out.push({ kind: 'monster', monsterId: d.pool[r.int(d.pool.length)]!, level: L });
  if (breach === BREACHES_PER_DISTRICT - 1) {
    out.length = 2;
    out.splice(1, 0, { kind: 'monster', monsterId: d.boss.monsterId, level: L, boss: true, name: d.boss.name });
  }
  return out;
}

export interface BreachRewards { crystals: number; gold: number; xp: number }

/** Rewards for winning a breach at breach level L. First clears pay 3x crystals. */
export function breachRewards(level: number, firstClear: boolean): BreachRewards {
  return {
    crystals: Math.round((50 + 12 * level) * (firstClear ? 3 : 1)),
    gold: 60 + 25 * level,
    xp: 30 + 14 * level,
  };
}

export const DAILY_QUEST = { breaches: 3, crystals: 300 } as const;

export interface Leveling { level: number; xp: number }

/** Adds experience; returns the new level, leftover xp and levels gained. Hunters cap at 99; Kai does not. */
export function gainXp(cur: Leveling, xp: number, cap = Infinity): Leveling & { levelsGained: number } {
  let { level, xp: have } = cur;
  have += xp;
  let gained = 0;
  while (have >= xpToNext(level) && level < cap) {
    have -= xpToNext(level);
    level++;
    gained++;
  }
  return { level, xp: have, levelsGained: gained };
}

export const HUNTER_LEVEL_CAP = 99;
export const ECHO_BIND_CHANCE = 0.7;

/** Rolls whether a defeated boss's echo binds. Retry allowed on every clear. */
export function rollEchoBind(rng: Rng, chance = ECHO_BIND_CHANCE): boolean {
  return rng.next() < chance;
}
