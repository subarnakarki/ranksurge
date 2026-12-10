/** Gear drops and stats, ported from the prototype. Battles take gear as a flat StatBonus. */
import type { Rng } from './rng.js';
import type { StatBlock, StatBonus } from './types.js';

export type GearSlot = 'weapon' | 'armor' | 'accessory';
export type Rarity = 0 | 1 | 2 | 3;
export type SubStat = 'atkPct' | 'hpPct' | 'defPct' | 'spd' | 'crit';

export const RARITY_NAMES = ['Common', 'Rare', 'Epic', 'Legendary'] as const;
const RARITY_MULT = [1, 1.25, 1.55, 1.9];
export const MAX_ENHANCE = 10;
/** Chance a normal monster drops an item. Bosses always drop BOSS_DROPS. */
export const DROP_CHANCE = 0.45;
export const BOSS_DROPS = 2;

export interface GearItem {
  id: string;
  slot: GearSlot;
  rarity: Rarity;
  /** Item level (the breach level it dropped at). */
  itemLevel: number;
  /** Enhance level 0 to 10. */
  enhance: number;
  subs: [SubStat, number][];
  name: string;
}

const BASES: Record<GearSlot, string[]> = {
  weapon: ['Dagger', 'Longsword', 'Katana', 'War Lance', 'Rune Staff', 'Gauntlets', 'Storm Bow', 'Chain Blade'],
  armor: ['Hunter Coat', 'Breach Plate', 'Shade Cloak', 'Raid Vest'],
  accessory: ['Mana Ring', 'Rift Amulet', 'Echo Earring', 'Guild Sigil'],
};
const PREFIX = ['Worn', 'Tempered', 'Rift-forged', 'Sovereign'];
const SLOTS: GearSlot[] = ['weapon', 'armor', 'accessory'];
const SUB_POOL: SubStat[] = ['atkPct', 'hpPct', 'defPct', 'spd', 'crit'];

function rollSub(rng: Rng, k: SubStat): number {
  if (k === 'crit') return +(0.02 + rng.next() * 0.03).toFixed(2);
  if (k === 'spd') return 1 + rng.int(4);
  if (k === 'defPct') return 4 + rng.int(7);
  return 3 + rng.int(6);
}

/** Rolls one dropped item. Better rarity odds at higher levels and from bosses. */
export function rollItem(rng: Rng, itemLevel: number, boss = false, bossName?: string): GearItem {
  const x = rng.next() * 100;
  const b = Math.min(10, itemLevel * 0.4);
  const rarity = (boss ? (x < 14 + b ? 3 : x < 60 + b ? 2 : 1) : x < 1 + b * 0.3 ? 3 : x < 9 + b ? 2 : x < 38 + b ? 1 : 0) as Rarity;
  const slot = SLOTS[rng.int(3)]!;
  const base = BASES[slot][rng.int(BASES[slot].length)]!;
  const pool = [...SUB_POOL];
  const subs: [SubStat, number][] = [];
  for (let i = 0; i < rarity; i++) {
    const k = pool.splice(rng.int(pool.length), 1)[0]!;
    subs.push([k, rollSub(rng, k)]);
  }
  const name = rarity === 3 && boss && bossName ? `${bossName}'s ${base}` : `${PREFIX[rarity]} ${base}`;
  return { id: `g${Math.floor(rng.next() * 2 ** 32).toString(36)}`, slot, rarity, itemLevel, enhance: 0, subs, name };
}

/** Rolls the loot for a won battle: 45% per normal monster, 2 items per boss. */
export function rollLoot(rng: Rng, itemLevel: number, enemies: { boss?: boolean }[], bossName?: string): GearItem[] {
  const out: GearItem[] = [];
  for (const e of enemies) {
    const n = e.boss ? BOSS_DROPS : rng.next() < DROP_CHANCE ? 1 : 0;
    for (let k = 0; k < n; k++) out.push(rollItem(rng, itemLevel, !!e.boss, bossName));
  }
  return out;
}

/** Main stats of an item at its enhance level. */
export function itemStats(it: GearItem): StatBonus {
  const k = (1 + 0.1 * it.enhance) * RARITY_MULT[it.rarity]!;
  const L = it.itemLevel;
  if (it.slot === 'weapon') return { atk: Math.round((8 + 2 * L) * k) };
  if (it.slot === 'armor') return { hp: Math.round((60 + 20 * L) * k), def: Math.round((3 + L) * k) };
  return { crit: +((0.025 + 0.002 * L) * k).toFixed(3), spd: Math.round((2 + 0.15 * L) * k) };
}

/** Total bonus from a unit's gear, given its base stats (percent subs scale off base). */
export function gearBonus(base: StatBlock, items: GearItem[]): StatBonus {
  const o = { hp: 0, atk: 0, def: 0, spd: 0, crit: 0 };
  for (const it of items) {
    const m = itemStats(it);
    for (const k of Object.keys(m) as (keyof StatBlock)[]) o[k] += m[k] ?? 0;
    for (const [k, v] of it.subs) {
      if (k === 'atkPct') o.atk += (base.atk * v) / 100;
      else if (k === 'hpPct') o.hp += (base.hp * v) / 100;
      else if (k === 'defPct') o.def += (base.def * v) / 100;
      else o[k] += v;
    }
  }
  return o;
}

/** Score used by auto-equip to rank items. */
export function itemScore(it: GearItem): number {
  const m = itemStats(it);
  let s = (m.atk ?? 0) * 3 + (m.hp ?? 0) / 8 + (m.def ?? 0) * 2 + (m.crit ?? 0) * 1500 + (m.spd ?? 0) * 10;
  for (const [k, v] of it.subs) s += k === 'atkPct' ? v * 8 : k === 'hpPct' ? v * 6 : k === 'defPct' ? v * 4 : k === 'spd' ? v * 10 : v * 1500;
  return Math.round(s);
}

export const enhanceCost = (it: GearItem): number => Math.round(80 * (it.enhance + 1) * (1 + it.itemLevel / 8) * RARITY_MULT[it.rarity]!);
export const salvageValue = (it: GearItem): number =>
  Math.round(40 * RARITY_MULT[it.rarity]! ** 2 * (1 + it.itemLevel / 6)) + Math.round(enhanceCost({ ...it, enhance: Math.max(0, it.enhance - 1) }) * it.enhance * 0.5);

/** Picks the best item per slot from `items` (auto-equip). */
export function bestGear(items: GearItem[]): GearItem[] {
  return SLOTS.flatMap((slot) => {
    const best = items.filter((i) => i.slot === slot).sort((a, b) => itemScore(b) - itemScore(a))[0];
    return best ? [best] : [];
  });
}
