/**
 * Content and stat formulas, ported from the playable prototype.
 * Numbers are balance data: change them here, and the balance tests tell you
 * whether the design targets still hold.
 *
 * Ids are stable API. Display names are data and may change after name checks
 * (see project naming notes), so clients must show `name`, never the id.
 */
import type { HunterRank, SkillDef, StatBlock } from './types.js';

export interface HunterData {
  id: string;
  name: string;
  rank: HunterRank | 'player';
  weapon: string;
  role: string;
  /** Hex colour for the hunter's aura and effects. */
  glow: string;
  spd: number;
  crit?: number;
  hpMul?: number;
  defMul?: number;
  /** Only the player hunter has fixed base stats; others use the rank table. */
  base?: { hp: number; atk: number; def: number };
  skills: [SkillDef, SkillDef, SkillDef];
}

export interface MonsterData {
  id: string;
  name: string;
  hp: number;
  atk: number;
  def: number;
  spd: number;
  skills: SkillDef[];
}

export interface DistrictData {
  id: string;
  name: string;
  rank: 'E' | 'D' | 'C' | 'B' | 'A' | 'S';
  pool: string[];
  boss: { monsterId: string; name: string };
}

/** Base stats of a level 1, 1-star hunter of each rank. */
export const RANK_BASE: Record<HunterRank, { hp: number; atk: number; def: number }> = {
  D: { hp: 900, atk: 92, def: 40 },
  C: { hp: 1050, atk: 106, def: 48 },
  B: { hp: 1250, atk: 122, def: 56 },
  A: { hp: 1500, atk: 142, def: 64 },
  S: { hp: 1800, atk: 166, def: 72 },
};

const s = (d: Omit<SkillDef, 'slot'> & { slot?: SkillDef['slot'] }, slot: SkillDef['slot']): SkillDef => ({ ...d, slot });

export const HUNTERS: Record<string, HunterData> = {
  // Kai, approved redesign 2026-12-10: chain blade, gold surge, ultimate Tether Storm.
  // Multipliers match the prototype so balance is unchanged; only identity changed.
  kai: {
    id: 'kai', name: 'Kai', rank: 'player', weapon: 'chain blade', role: 'Damage dealer', glow: '#f5b83d',
    spd: 108, crit: 0.25, base: { hp: 1000, atk: 125, def: 50 },
    skills: [
      s({ name: 'Chain Lash', kind: 'single', mult: 1, fx: 'chain' }, 'basic'),
      s({ name: 'Surge Hook', kind: 'single', mult: 2.3, cooldown: 3, fx: 'surge-hook' }, 'skill'),
      s({ name: 'Tether Storm', kind: 'all', mult: 1.7, fx: 'tether-storm' }, 'ultimate'),
    ],
  },
  toma: {
    id: 'toma', name: 'Bram Okoro', rank: 'D', weapon: 'gauntlets', role: 'Bruiser, shields', glow: '#fb923c', spd: 100, hpMul: 1.15,
    skills: [
      s({ name: 'Jab', kind: 'single', mult: 1, fx: 'punch' }, 'basic'),
      s({ name: 'Iron Body', kind: 'shield', value: 0.14, cooldown: 4, fx: 'shield' }, 'skill'),
      s({ name: 'Meteor Fist', kind: 'single', mult: 3.2, fx: 'punch' }, 'ultimate'),
    ],
  },
  lio: {
    id: 'lio', name: 'Lio Hart', rank: 'C', weapon: 'bow', role: 'Lightning, slows', glow: '#facc15', spd: 112,
    skills: [
      s({ name: 'Arrow', kind: 'single', ranged: true, mult: 1, fx: 'arrow' }, 'basic'),
      s({ name: 'Volt Arrow', kind: 'single', ranged: true, mult: 1.8, push: 20, cooldown: 3, fx: 'volt' }, 'skill'),
      s({ name: 'Thunder Rain', kind: 'all', mult: 1.3, fx: 'volt' }, 'ultimate'),
    ],
  },
  jax: {
    id: 'jax', name: 'Jax Rivera', rank: 'C', weapon: 'staff', role: 'Fire damage', glow: '#f97316', spd: 98,
    skills: [
      s({ name: 'Ember Shot', kind: 'single', ranged: true, mult: 1, fx: 'fire' }, 'basic'),
      s({ name: 'Fireball', kind: 'all', mult: 0.9, cooldown: 3, fx: 'fire' }, 'skill'),
      s({ name: 'Meteor', kind: 'all', mult: 1.9, fx: 'meteor' }, 'ultimate'),
    ],
  },
  mina: {
    id: 'mina', name: 'Narae Seol', rank: 'B', weapon: 'staff', role: 'Healer', glow: '#34d399', spd: 104,
    skills: [
      s({ name: 'Spirit Bolt', kind: 'single', ranged: true, mult: 0.85, fx: 'spirit' }, 'basic'),
      s({ name: 'Mend', kind: 'heal', value: 0.12, cooldown: 3, fx: 'heal' }, 'skill'),
      s({ name: 'Sanctuary', kind: 'heal', value: 0.3, shieldValue: 0.12, fx: 'heal' }, 'ultimate'),
    ],
  },
  doha: {
    id: 'doha', name: 'Gunho Pyo', rank: 'B', weapon: 'shield', role: 'Tank, shields', glow: '#fbbf24', spd: 92, hpMul: 1.4, defMul: 1.4,
    skills: [
      s({ name: 'Shield Bash', kind: 'single', mult: 0.9, fx: 'punch' }, 'basic'),
      s({ name: 'Bulwark', kind: 'shield', value: 0.18, cooldown: 4, fx: 'shield' }, 'skill'),
      s({ name: 'Titan Wall', kind: 'shield', value: 0.3, mult: 0.8, fx: 'shield' }, 'ultimate'),
    ],
  },
  aya: {
    id: 'aya', name: 'Aya Fuyuno', rank: 'A', weapon: 'lance', role: 'Ice, slows', glow: '#67e8f9', spd: 110,
    skills: [
      s({ name: 'Frost Thrust', kind: 'single', mult: 1, fx: 'ice' }, 'basic'),
      s({ name: 'Glacial Lance', kind: 'single', mult: 2, push: 30, cooldown: 3, fx: 'ice' }, 'skill'),
      s({ name: 'Absolute Zero', kind: 'all', mult: 1.5, push: 25, fx: 'ice' }, 'ultimate'),
    ],
  },
  yuna: {
    id: 'yuna', name: 'Yuna Mori', rank: 'A', weapon: 'katana', role: 'Single-target burst', glow: '#f43f5e', spd: 115, crit: 0.25,
    skills: [
      s({ name: 'Draw Cut', kind: 'single', mult: 1.1, fx: 'slash' }, 'basic'),
      s({ name: 'Crimson Arc', kind: 'all', mult: 1, cooldown: 3, fx: 'slash' }, 'skill'),
      s({ name: 'Thousand Petals', kind: 'single', mult: 4, fx: 'petals' }, 'ultimate'),
    ],
  },
  sera: {
    id: 'sera', name: 'Sera Vance', rank: 'S', weapon: 'sword', role: 'Lightning damage', glow: '#22d3ee', spd: 118, crit: 0.2,
    skills: [
      s({ name: 'Flash', kind: 'single', mult: 1.2, fx: 'volt' }, 'basic'),
      s({ name: 'Arc Storm', kind: 'all', mult: 1.2, cooldown: 3, fx: 'volt' }, 'skill'),
      s({ name: "Heaven's Verdict", kind: 'all', mult: 2.4, fx: 'volt' }, 'ultimate'),
    ],
  },
};

export const MONSTERS: Record<string, MonsterData> = {
  goblin: { id: 'goblin', name: 'Goblin', hp: 620, atk: 78, def: 28, spd: 96, skills: [s({ name: 'Club', kind: 'single', mult: 1, fx: 'claw' }, 'basic')] },
  wolf: { id: 'wolf', name: 'Breach Wolf', hp: 560, atk: 88, def: 22, spd: 116, skills: [s({ name: 'Bite', kind: 'single', mult: 1, fx: 'claw' }, 'basic')] },
  ant: { id: 'ant', name: 'Hive Soldier', hp: 760, atk: 94, def: 46, spd: 104, skills: [s({ name: 'Mandible', kind: 'single', mult: 1, fx: 'claw' }, 'basic'), s({ name: 'Acid Spit', kind: 'single', ranged: true, mult: 1.5, cooldown: 3, fx: 'acid' }, 'skill')] },
  golem: { id: 'golem', name: 'Tower Golem', hp: 1150, atk: 82, def: 80, spd: 82, skills: [s({ name: 'Slam', kind: 'single', mult: 1, fx: 'slam' }, 'basic'), s({ name: 'Quake', kind: 'all', mult: 0.7, cooldown: 3, fx: 'slam' }, 'skill')] },
  orc: { id: 'orc', name: 'Red Orc', hp: 1000, atk: 110, def: 58, spd: 98, skills: [s({ name: 'Cleave', kind: 'single', mult: 1, fx: 'slash' }, 'basic'), s({ name: 'War Sweep', kind: 'all', mult: 0.8, cooldown: 3, fx: 'slash' }, 'skill')] },
  demon: { id: 'demon', name: 'Rift Imp', hp: 860, atk: 120, def: 48, spd: 112, skills: [s({ name: 'Hex', kind: 'single', ranged: true, mult: 1, fx: 'hell' }, 'basic'), s({ name: 'Hellfire', kind: 'all', mult: 0.8, cooldown: 3, fx: 'hell' }, 'skill')] },
};

/** Bosses and echoes without an all-enemy attack gain this one. */
export const RAMPAGE: SkillDef = { slot: 'skill', name: 'Rampage', kind: 'all', mult: 0.9, cooldown: 3, fx: 'slam' };

export const DISTRICTS: DistrictData[] = [
  { id: 'old-market', name: 'Old Market', rank: 'E', pool: ['goblin', 'wolf'], boss: { monsterId: 'goblin', name: 'Goblin Warlord' } },
  { id: 'harbor-7', name: 'Harbor 7', rank: 'D', pool: ['wolf', 'goblin', 'ant'], boss: { monsterId: 'wolf', name: 'Moonfang Alpha' } },
  { id: 'subway-9', name: 'Subway Line 9', rank: 'C', pool: ['ant', 'wolf'], boss: { monsterId: 'ant', name: 'Hive Knight' } },
  { id: 'skyline', name: 'Skyline Towers', rank: 'B', pool: ['golem', 'ant'], boss: { monsterId: 'golem', name: 'Iron Colossus' } },
  { id: 'red-spire', name: 'Red Spire', rank: 'A', pool: ['orc', 'golem'], boss: { monsterId: 'orc', name: 'Crimson Warlord' } },
  { id: 'rift-core', name: 'Rift Core', rank: 'S', pool: ['demon', 'orc'], boss: { monsterId: 'demon', name: 'Rift Sovereign' } },
];

export const BREACHES_PER_DISTRICT = 4;

/** Player rank from level: E 1-9, D 10-19, C 20-29, B 30-39, A 40-49, S 50+. */
export function rankOf(level: number): 'E' | 'D' | 'C' | 'B' | 'A' | 'S' {
  return level >= 50 ? 'S' : level >= 40 ? 'A' : level >= 30 ? 'B' : level >= 20 ? 'C' : level >= 10 ? 'D' : 'E';
}

/** Experience needed to go from `level` to `level + 1`. */
export const xpToNext = (level: number): number => 70 + level * 65;

/** Stat points: Strength, Vitality, Agility. 5 granted per level. */
export interface StatPoints { str: number; vit: number; agi: number }
export const STAT_POINTS_PER_LEVEL = 5;

export function hunterStats(id: string, level: number, stars = 1, points?: StatPoints): StatBlock {
  const h = HUNTERS[id];
  if (!h) throw new Error(`Unknown hunter: ${id}`);
  if (h.rank === 'player') {
    const k = 1 + 0.085 * (level - 1);
    const p = points ?? { str: 0, vit: 0, agi: 0 };
    const b = h.base!;
    return {
      hp: b.hp * k + p.vit * 42,
      atk: b.atk * k + p.str * 3.2,
      def: b.def * k + p.vit * 1.8,
      spd: h.spd + Math.floor(level / 8) + p.agi * 0.35,
      crit: (h.crit ?? 0.12) + p.agi * 0.0025,
    };
  }
  const b = RANK_BASE[h.rank];
  const k = (1 + 0.09 * (level - 1)) * (1 + 0.08 * (stars - 1));
  return { hp: b.hp * k * (h.hpMul ?? 1), atk: b.atk * k, def: b.def * k * (h.defMul ?? 1), spd: h.spd, crit: h.crit ?? 0.12 };
}

/**
 * Enemy growth per breach level (L = level - 1). Balance data: tuned against the campaign target.
 * hp/atk multiplier = 1 + lin * L + quad * L^2; def multiplier = 1 + defLin * L.
 */
export const ENEMY_CURVE = { hpLin: 0.23, hpQuad: 0.01, atkLin: 0.24, atkQuad: 0.01, defLin: 0.12, atkMult: 1.25 };

export function monsterStats(id: string, level: number, opts: { boss?: boolean; echo?: boolean } = {}): StatBlock {
  const m = MONSTERS[id];
  if (!m) throw new Error(`Unknown monster: ${id}`);
  const L = level - 1;
  const echo = !!opts.echo;
  const c = ENEMY_CURVE;
  const k = echo ? (1 + 0.1 * L) * 1.25 : 1 + c.hpLin * L + c.hpQuad * L * L;
  const ka = echo ? k : 1 + c.atkLin * L + c.atkQuad * L * L;
  const kd = echo ? k : 1 + c.defLin * L;
  const b = opts.boss ? { hp: 3.2, atk: 1.3, def: 1.15 } : { hp: 1, atk: 1, def: 1 };
  return {
    hp: m.hp * k * b.hp,
    atk: m.atk * ka * b.atk * c.atkMult,
    def: m.def * kd * b.def,
    spd: m.spd + (echo ? 0 : Math.min(14, level * 0.6)),
    crit: 0.12,
  };
}

/** Breach level used for enemy scaling: 1 for Old Market breach 1, 24 for the Rift Core boss. */
export const breachLevel = (district: number, breach: number): number => district * BREACHES_PER_DISTRICT + breach + 1;
