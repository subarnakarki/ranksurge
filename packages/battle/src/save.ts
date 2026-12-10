/**
 * The player's save and everything that changes it between battles: breach flow, rewards,
 * echo binding and progression actions. Pure functions: each takes a save and returns a new one
 * (the input is never mutated). Storage is the client's job; this is the shape it stores.
 */
import { breachEnemies, breachRewards, gainXp, rollEchoBind, DAILY_QUEST, HUNTER_LEVEL_CAP } from './breach.js';
import {
  BREACHES_PER_DISTRICT, DISTRICTS, HUNTERS, MONSTERS, STAT_POINTS_PER_LEVEL, breachLevel, hunterStats, monsterStats, rankOf, xpToNext,
  type StatPoints,
} from './data.js';
import { bestGear, enhanceCost, gearBonus, rollLoot, salvageValue, MAX_ENHANCE, type GearItem } from './gear.js';
import type { Rng } from './rng.js';
import type { BattleSetup, OathId, Side, StatBlock, UnitDef } from './types.js';

export const SAVE_VERSION = 1;
export const TEAM_SIZE = 4;
export const MAX_SKILL_LEVEL = 5;
/** A skill's next level needs the unit at (current skill level x this). */
export const SKILL_LEVEL_REQ = 5;
/** The vertical slice starts the player with these three hunters (no recruitment in the slice). */
export const SLICE_HUNTERS = ['sera', 'mina', 'doha'] as const;

type SkillLevels = [number, number, number];

export interface HunterProgress { level: number; xp: number; stars: number; skillLevels: SkillLevels }
export interface EchoProgress { level: number; xp: number; skillLevels: SkillLevels; rank: string }
export type OwnedGear = GearItem & { equippedBy: string | null };

/**
 * Unit keys used in `team` and `equippedBy`: 'kai', a hunter id ('sera'),
 * or 'echo:' plus a monster id ('echo:goblin').
 */
export type UnitKey = string;

export interface PlayerSave {
  version: typeof SAVE_VERSION;
  kai: { level: number; xp: number; statPoints: StatPoints; unspentPoints: number; skillLevels: SkillLevels };
  hunters: Record<string, HunterProgress>;
  echoes: Record<string, EchoProgress>;
  /** Four slots. Slot 0 is always 'kai'. */
  team: (UnitKey | null)[];
  /** Breaches cleared in order: 0 = none, 4 = Old Market done, 24 = all six districts. */
  cleared: number;
  crystals: number;
  gold: number;
  /** Recruits since the last S-Rank. */
  pity: number;
  inventory: OwnedGear[];
  daily: { day: string; clears: number; claimed: boolean };
  stats: { battles: number; wins: number; losses: number; bindAttempts: number };
}

export class SaveError extends Error {
  constructor(message: string) { super(message); this.name = 'SaveError'; }
}

const ones = (): SkillLevels => [1, 1, 1];
// Saves are plain JSON, so a JSON round-trip is a full deep copy on every runtime.
const clone = <T>(s: T): T => JSON.parse(JSON.stringify(s)) as T;

export function newSave(opts: { hunters?: readonly string[]; crystals?: number } = {}): PlayerSave {
  const hunters = [...(opts.hunters ?? SLICE_HUNTERS)];
  for (const id of hunters) if (!HUNTERS[id] || id === 'kai') throw new SaveError(`Unknown hunter: ${id}`);
  const team: (UnitKey | null)[] = ['kai', ...hunters.slice(0, TEAM_SIZE - 1)];
  while (team.length < TEAM_SIZE) team.push(null);
  return {
    version: SAVE_VERSION,
    kai: { level: 1, xp: 0, statPoints: { str: 0, vit: 0, agi: 0 }, unspentPoints: 0, skillLevels: ones() },
    hunters: Object.fromEntries(hunters.map((id) => [id, { level: 1, xp: 0, stars: 1, skillLevels: ones() }])),
    echoes: {},
    team,
    cleared: 0,
    crystals: opts.crystals ?? 1000,
    gold: 0,
    pity: 0,
    inventory: [{ id: 'starter-blade', slot: 'weapon', rarity: 0, itemLevel: 1, enhance: 0, subs: [], name: 'Worn Chain Blade', equippedBy: 'kai' }],
    daily: { day: '', clears: 0, claimed: false },
    stats: { battles: 0, wins: 0, losses: 0, bindAttempts: 0 },
  };
}

// ---------- reading ----------

export function ownsUnit(save: PlayerSave, key: UnitKey): boolean {
  if (key === 'kai') return true;
  if (key.startsWith('echo:')) return !!save.echoes[key.slice(5)];
  return !!save.hunters[key];
}

export function unitName(key: UnitKey): string {
  if (key === 'kai') return HUNTERS.kai!.name;
  if (key.startsWith('echo:')) return `${MONSTERS[key.slice(5)]?.name ?? key} Echo`;
  return HUNTERS[key]?.name ?? key;
}

/** Everything a unit owns, for list screens. */
export function rosterKeys(save: PlayerSave): UnitKey[] {
  return ['kai', ...Object.keys(save.hunters), ...Object.keys(save.echoes).map((m) => `echo:${m}`)];
}

function progressOf(save: PlayerSave, key: UnitKey): { level: number; xp: number; skillLevels: SkillLevels } {
  if (key === 'kai') return save.kai;
  const p = key.startsWith('echo:') ? save.echoes[key.slice(5)] : save.hunters[key];
  if (!p) throw new SaveError(`Not owned: ${key}`);
  return p;
}

function baseStats(save: PlayerSave, key: UnitKey): StatBlock {
  if (key === 'kai') return hunterStats('kai', save.kai.level, 1, save.kai.statPoints);
  if (key.startsWith('echo:')) return monsterStats(key.slice(5), progressOf(save, key).level, { echo: true });
  const h = save.hunters[key]!;
  return hunterStats(key, h.level, h.stars);
}

export const gearOf = (save: PlayerSave, key: UnitKey): OwnedGear[] => save.inventory.filter((g) => g.equippedBy === key);

/** The battle definition for an owned unit, with its gear applied. */
export function unitDef(save: PlayerSave, key: UnitKey): UnitDef {
  const bonus = gearBonus(baseStats(save, key), gearOf(save, key));
  if (key === 'kai') return { kind: 'hunter', hunterId: 'kai', level: save.kai.level, statPoints: { ...save.kai.statPoints }, skillLevels: [...save.kai.skillLevels], bonus };
  if (key.startsWith('echo:')) {
    const e = progressOf(save, key);
    return { kind: 'echo', monsterId: key.slice(5), level: e.level, skillLevels: [...e.skillLevels], bonus };
  }
  const h = save.hunters[key];
  if (!h) throw new SaveError(`Not owned: ${key}`);
  return { kind: 'hunter', hunterId: key, level: h.level, stars: h.stars, skillLevels: [...h.skillLevels], bonus };
}

/** Team power, as shown on the map and the License card (prototype formula). */
export function teamPower(save: PlayerSave): number {
  return save.team.filter((k): k is string => !!k).reduce((sum, k) => {
    const s = baseStats(save, k), b = gearBonus(s, gearOf(save, k));
    return sum + Math.round(Math.round(s.hp + (b.hp ?? 0)) / 10 + Math.round(s.atk + (b.atk ?? 0)) * 2 + Math.round(s.def + (b.def ?? 0)));
  }, 0);
}

const breachIndex = (district: number, breach: number) => district * BREACHES_PER_DISTRICT + breach;

/** A breach is open if it is cleared or is the next one in order. */
export function isBreachOpen(save: PlayerSave, district: number, breach: number): boolean {
  return breach >= 0 && breach < BREACHES_PER_DISTRICT && district >= 0 && district < DISTRICTS.length && breachIndex(district, breach) <= save.cleared;
}

// ---------- breach flow ----------

/** Builds the battle for a breach with the saved team. Throws if the breach is locked. */
export function teamSetup(save: PlayerSave, district: number, breach: number, seed: number, oaths: OathId[] = []): BattleSetup {
  if (!isBreachOpen(save, district, breach)) throw new SaveError(`Breach ${district}:${breach} is locked`);
  const allies = save.team.filter((k): k is string => !!k).map((k) => unitDef(save, k));
  return { seed, allies, enemies: breachEnemies(district, breach), oaths };
}

export interface BreachOutcome {
  save: PlayerSave;
  won: boolean;
  firstClear: boolean;
  crystals: number;
  gold: number;
  xp: number;
  loot: OwnedGear[];
  kaiLevelsGained: number;
  statPointsGained: number;
  rankBefore: string;
  rankAfter: string;
  /** Team members (not Kai) who leveled up. */
  leveledUp: UnitKey[];
  dailyQuestCrystals: number;
  /** Set when this win cleared a district for the first time. */
  districtCleared: number | null;
  /** Monster id whose echo the player may now try to bind, or null. */
  echoOffer: string | null;
}

/**
 * Applies a finished battle to the save. On a loss only the battle counters change and the run's
 * loot is lost. `today` (any stable day key, e.g. '2026-12-10') drives the daily quest; omit it to skip.
 */
export function finishBreach(
  save: PlayerSave,
  args: { district: number; breach: number; winner: Side; today?: string },
  rng: Rng,
): BreachOutcome {
  const { district, breach, winner, today } = args;
  if (!isBreachOpen(save, district, breach)) throw new SaveError(`Breach ${district}:${breach} is locked`);
  const s = clone(save);
  const rankBefore = rankOf(s.kai.level);
  s.stats.battles++;
  const base: BreachOutcome = {
    save: s, won: false, firstClear: false, crystals: 0, gold: 0, xp: 0, loot: [], kaiLevelsGained: 0, statPointsGained: 0,
    rankBefore, rankAfter: rankBefore, leveledUp: [], dailyQuestCrystals: 0, districtCleared: null, echoOffer: null,
  };
  if (winner !== 'ally') { s.stats.losses++; return base; }

  s.stats.wins++;
  const idx = breachIndex(district, breach), L = breachLevel(district, breach), firstClear = idx === s.cleared;
  const rw = breachRewards(L, firstClear);
  s.crystals += rw.crystals;
  s.gold += rw.gold;

  const k = gainXp(s.kai, rw.xp);
  s.kai.level = k.level; s.kai.xp = k.xp;
  const statPointsGained = k.levelsGained * STAT_POINTS_PER_LEVEL;
  s.kai.unspentPoints += statPointsGained;

  const leveledUp: UnitKey[] = [];
  for (const key of s.team) {
    if (!key || key === 'kai') continue;
    const p = progressOf(s, key);
    const r = gainXp(p, rw.xp, HUNTER_LEVEL_CAP);
    p.level = r.level; p.xp = r.xp;
    if (r.levelsGained) leveledUp.push(key);
  }

  const d = DISTRICTS[district]!;
  const enemies = breachEnemies(district, breach).map((e) => ({ boss: e.kind === 'monster' && !!e.boss }));
  const loot: OwnedGear[] = rollLoot(rng, L, enemies, d.boss.name).map((g) => ({ ...g, equippedBy: null }));
  s.inventory.push(...loot);

  if (firstClear) s.cleared++;
  const isBoss = breach === BREACHES_PER_DISTRICT - 1;

  let dailyQuestCrystals = 0;
  if (today !== undefined) {
    if (s.daily.day !== today) s.daily = { day: today, clears: 0, claimed: false };
    s.daily.clears++;
    if (s.daily.clears >= DAILY_QUEST.breaches && !s.daily.claimed) {
      s.daily.claimed = true;
      s.crystals += DAILY_QUEST.crystals;
      dailyQuestCrystals = DAILY_QUEST.crystals;
    }
  }

  return {
    ...base, won: true, firstClear, crystals: rw.crystals, gold: rw.gold, xp: rw.xp, loot,
    kaiLevelsGained: k.levelsGained, statPointsGained, rankAfter: rankOf(s.kai.level), leveledUp, dailyQuestCrystals,
    districtCleared: isBoss && firstClear ? district : null,
    echoOffer: isBoss && !s.echoes[d.boss.monsterId] ? d.boss.monsterId : null,
  };
}

/**
 * Tries to bind a district boss's echo after clearing its boss breach (70%). Retry is allowed on
 * every clear, so the client should only offer it right after a boss win with `echoOffer` set.
 */
export function bindEcho(save: PlayerSave, district: number, rng: Rng): { save: PlayerSave; bound: boolean } {
  const d = DISTRICTS[district];
  if (!d) throw new SaveError(`Unknown district: ${district}`);
  if (save.cleared < breachIndex(district, BREACHES_PER_DISTRICT - 1) + 1) throw new SaveError(`${d.boss.name} has not been defeated`);
  if (save.echoes[d.boss.monsterId]) throw new SaveError(`${d.boss.name}'s echo is already bound`);
  const s = clone(save);
  s.stats.bindAttempts++;
  const bound = rollEchoBind(rng);
  if (bound) s.echoes[d.boss.monsterId] = { level: breachLevel(district, BREACHES_PER_DISTRICT - 1), xp: 0, skillLevels: ones(), rank: d.rank };
  return { save: s, bound };
}

// ---------- progression actions ----------

export function setTeam(save: PlayerSave, team: (UnitKey | null)[]): PlayerSave {
  if (team.length !== TEAM_SIZE || team[0] !== 'kai') throw new SaveError('Team needs 4 slots with Kai in slot 1');
  const used = team.filter((k): k is string => !!k);
  if (new Set(used).size !== used.length) throw new SaveError('A unit can only be in one slot');
  for (const k of used) if (!ownsUnit(save, k)) throw new SaveError(`Not owned: ${k}`);
  const s = clone(save);
  s.team = [...team];
  return s;
}

export function spendStatPoints(save: PlayerSave, stat: keyof StatPoints, count = 1): PlayerSave {
  if (!(stat in save.kai.statPoints)) throw new SaveError(`Unknown stat: ${stat}`);
  if (!Number.isInteger(count) || count < 1) throw new SaveError('Count must be a positive whole number');
  if (save.kai.unspentPoints < count) throw new SaveError('Not enough stat points');
  const s = clone(save);
  s.kai.statPoints[stat] += count;
  s.kai.unspentPoints -= count;
  return s;
}

/** Gold to train a hunter or echo one level (Kai levels only from battles). */
export function trainCost(save: PlayerSave, key: UnitKey): number {
  if (key === 'kai') throw new SaveError('Kai levels up only by fighting');
  return Math.round(xpToNext(progressOf(save, key).level) * 3);
}

export function train(save: PlayerSave, key: UnitKey): PlayerSave {
  const cost = trainCost(save, key);
  if (progressOf(save, key).level >= HUNTER_LEVEL_CAP) throw new SaveError('Already at the level cap');
  if (save.gold < cost) throw new SaveError('Not enough gold');
  const s = clone(save);
  const p = progressOf(s, key);
  s.gold -= cost;
  p.level++;
  p.xp = 0;
  return s;
}

const SLOTS = ['basic', 'skill', 'ultimate'] as const;
export type SkillSlotName = (typeof SLOTS)[number];

export function skillUpgradeCost(save: PlayerSave, key: UnitKey, slot: SkillSlotName): number {
  const lv = progressOf(save, key).skillLevels[SLOTS.indexOf(slot)]!;
  return Math.round(250 * lv * lv * (slot === 'ultimate' ? 1.5 : 1));
}

export function upgradeSkill(save: PlayerSave, key: UnitKey, slot: SkillSlotName): PlayerSave {
  const i = SLOTS.indexOf(slot);
  if (i < 0) throw new SaveError(`Unknown skill slot: ${slot}`);
  const p = progressOf(save, key), lv = p.skillLevels[i]!;
  if (lv >= MAX_SKILL_LEVEL) throw new SaveError('Skill is at max level');
  if (p.level < lv * SKILL_LEVEL_REQ) throw new SaveError(`Needs level ${lv * SKILL_LEVEL_REQ}`);
  const cost = skillUpgradeCost(save, key, slot);
  if (save.gold < cost) throw new SaveError('Not enough gold');
  const s = clone(save);
  s.gold -= cost;
  progressOf(s, key).skillLevels[i] = lv + 1;
  return s;
}

function item(save: PlayerSave, itemId: string): OwnedGear {
  const it = save.inventory.find((g) => g.id === itemId);
  if (!it) throw new SaveError(`No item ${itemId}`);
  return it;
}

/** Equips an item on a unit (replacing what it wore in that slot), or unequips it with `null`. */
export function equip(save: PlayerSave, itemId: string, key: UnitKey | null): PlayerSave {
  item(save, itemId);
  if (key !== null && !ownsUnit(save, key)) throw new SaveError(`Not owned: ${key}`);
  const s = clone(save);
  const it = item(s, itemId);
  if (key !== null) for (const g of s.inventory) if (g.equippedBy === key && g.slot === it.slot) g.equippedBy = null;
  it.equippedBy = key;
  return s;
}

/** Puts the best free (or already worn) item in each slot on a unit. */
export function autoEquip(save: PlayerSave, key: UnitKey): PlayerSave {
  if (!ownsUnit(save, key)) throw new SaveError(`Not owned: ${key}`);
  const s = clone(save);
  const pool = s.inventory.filter((g) => g.equippedBy === null || g.equippedBy === key);
  const best = new Set(bestGear(pool).map((g) => g.id));
  for (const g of pool) g.equippedBy = best.has(g.id) ? key : null;
  return s;
}

export function enhance(save: PlayerSave, itemId: string): PlayerSave {
  const it = item(save, itemId);
  if (it.enhance >= MAX_ENHANCE) throw new SaveError('Item is at max enhance');
  const cost = enhanceCost(it);
  if (save.gold < cost) throw new SaveError('Not enough gold');
  const s = clone(save);
  s.gold -= cost;
  item(s, itemId).enhance++;
  return s;
}

export function salvage(save: PlayerSave, itemId: string): PlayerSave {
  const it = item(save, itemId);
  if (it.equippedBy) throw new SaveError('Unequip the item first');
  const s = clone(save);
  s.gold += salvageValue(it);
  s.inventory = s.inventory.filter((g) => g.id !== itemId);
  return s;
}

// ---------- License card ----------

export interface LicenseCard {
  name: string;
  rank: string;
  level: number;
  power: number;
  team: { key: UnitKey; name: string; rank: string; level: number; stars: number }[];
  /** Highest-level bound echo, or null before the first bind. */
  bestEcho: { key: UnitKey; name: string; level: number; rank: string } | null;
  breachesCleared: number;
  /** Name of the furthest district reached. */
  district: string;
  hunters: number;
  echoes: number;
}

/** Data for the shareable Hunter License card (GDD MVP feature 1). Rendering is the card lane's job. */
export function licenseCard(save: PlayerSave): LicenseCard {
  const unitRank = (k: UnitKey) => k === 'kai' ? rankOf(save.kai.level) : k.startsWith('echo:') ? save.echoes[k.slice(5)]!.rank : HUNTERS[k]!.rank as string;
  const team = save.team.filter((k): k is string => !!k).map((k) => ({
    key: k, name: unitName(k), rank: unitRank(k), level: progressOf(save, k).level,
    stars: k === 'kai' || k.startsWith('echo:') ? 1 : save.hunters[k]!.stars,
  }));
  const echoes = Object.entries(save.echoes).sort((a, b) => b[1].level - a[1].level);
  const best = echoes[0];
  return {
    name: HUNTERS.kai!.name,
    rank: rankOf(save.kai.level),
    level: save.kai.level,
    power: teamPower(save),
    team,
    bestEcho: best ? { key: `echo:${best[0]}`, name: unitName(`echo:${best[0]}`), level: best[1].level, rank: best[1].rank } : null,
    breachesCleared: save.cleared,
    district: DISTRICTS[Math.min(DISTRICTS.length - 1, Math.floor(save.cleared / BREACHES_PER_DISTRICT))]!.name,
    hunters: Object.keys(save.hunters).length,
    echoes: echoes.length,
  };
}

// ---------- storage format ----------

export const serializeSave = (save: PlayerSave): string => JSON.stringify(save);

/**
 * Reads a stored save (a JSON string or parsed object). Checks the version and shape and throws a
 * SaveError on anything it can't trust, so the client can fall back to a fresh save. Future
 * versions migrate here.
 */
export function parseSave(raw: unknown): PlayerSave {
  let v: unknown = raw;
  if (typeof raw === 'string') {
    try { v = JSON.parse(raw); } catch { throw new SaveError('Save is not valid JSON'); }
  }
  if (!v || typeof v !== 'object') throw new SaveError('Save is not an object');
  const o = v as Partial<PlayerSave>;
  if (o.version !== SAVE_VERSION) throw new SaveError(`Unsupported save version: ${String(o.version)}`);
  const num = (x: unknown, name: string) => { if (typeof x !== 'number' || !Number.isFinite(x) || x < 0) throw new SaveError(`Bad ${name}`); };
  num(o.kai?.level, 'kai.level'); num(o.cleared, 'cleared'); num(o.crystals, 'crystals'); num(o.gold, 'gold'); num(o.pity, 'pity');
  if (!o.hunters || typeof o.hunters !== 'object' || !o.echoes || typeof o.echoes !== 'object') throw new SaveError('Bad roster');
  if (!Array.isArray(o.team) || o.team.length !== TEAM_SIZE || o.team[0] !== 'kai') throw new SaveError('Bad team');
  if (!Array.isArray(o.inventory)) throw new SaveError('Bad inventory');
  for (const id of Object.keys(o.hunters)) if (!HUNTERS[id]) throw new SaveError(`Unknown hunter in save: ${id}`);
  for (const id of Object.keys(o.echoes)) if (!MONSTERS[id]) throw new SaveError(`Unknown echo in save: ${id}`);
  const save = clone(o) as PlayerSave;
  for (const k of save.team) if (k && !ownsUnit(save, k)) throw new SaveError(`Team has a unit the save doesn't own: ${k}`);
  return save;
}
