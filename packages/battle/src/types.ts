/** Public types. Everything here is part of the stable API (see API.md). */

export type Side = 'ally' | 'enemy';
export type SkillSlot = 'basic' | 'skill' | 'ultimate';
export type HunterRank = 'D' | 'C' | 'B' | 'A' | 'S';

/**
 * single: hits one enemy. all: hits every enemy.
 * heal: heals every ally (optionally adds a shield).
 * shield: shields every ally (optionally also hits every enemy).
 */
export type SkillKind = 'single' | 'all' | 'heal' | 'shield';

export interface SkillDef {
  slot: SkillSlot;
  name: string;
  kind: SkillKind;
  /** Damage multiplier on attack. */
  mult?: number;
  /** Heal or shield size as a fraction of max health. */
  value?: number;
  /** Extra shield on a heal, as a fraction of max health. */
  shieldValue?: number;
  /** Turn meter pushed back on each target, in percent (0-100). */
  push?: number;
  /** Turns before the skill can be used again. Ultimates use charge instead. */
  cooldown?: number;
  /** Projectile attack (presentation hint only). */
  ranged?: boolean;
  /** Effect key for the client renderer. Not used by the rules. */
  fx: string;
}

export interface StatBlock { hp: number; atk: number; def: number; spd: number; crit: number }

/** Flat stat bonus a client or progression layer adds (gear, buffs). */
export type StatBonus = Partial<StatBlock>;

export type UnitDef =
  | {
      kind: 'hunter';
      hunterId: string;
      level: number;
      /** Limit-break stars, 1 to 5. Ignored for Kai. */
      stars?: number;
      /** Kai only. */
      statPoints?: { str: number; vit: number; agi: number };
      /** Skill levels 1 to 5, in slot order [basic, skill, ultimate]. */
      skillLevels?: [number, number, number];
      bonus?: StatBonus;
    }
  | {
      kind: 'monster';
      monsterId: string;
      level: number;
      boss?: boolean;
      /** Display name override, e.g. "Goblin Warlord". */
      name?: string;
      bonus?: StatBonus;
    }
  | {
      kind: 'echo';
      monsterId: string;
      level: number;
      skillLevels?: [number, number, number];
      bonus?: StatBonus;
    };

export type OathId = 'no-healing' | 'no-ultimate' | 'half-health';

export interface BattleSetup {
  seed: number;
  /** Up to 4. Kai should be first. */
  allies: UnitDef[];
  /** Up to 3. */
  enemies: UnitDef[];
  oaths?: OathId[];
}

export interface SkillInfo {
  id: SkillSlot;
  name: string;
  kind: SkillKind;
  fx: string;
  level: number;
  cooldown: number;
  /** Turns left before usable (0 = ready). Always 0 for ultimates. */
  cooldownLeft: number;
  ready: boolean;
  /** Why it isn't ready, when it isn't. */
  blockedBy?: 'cooldown' | 'charge' | 'oath';
}

export interface UnitState {
  id: string;
  name: string;
  side: Side;
  kind: 'hunter' | 'monster' | 'echo';
  /** hunterId or monsterId. */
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
  /** 0 to 1. The unit acts when it reaches 1. */
  turnMeter: number;
  /** 0 to 1. Ultimate is ready at 1. Monsters have no ultimate and stay at 0. */
  ultCharge: number;
  alive: boolean;
  skills: SkillInfo[];
}

export interface BattleState {
  turn: number;
  /** Unit whose turn it is, or null between turns. */
  activeId: string | null;
  units: UnitState[];
  oaths: OathId[];
  outcome: Side | null;
}

export interface Action {
  actorId: string;
  skillId: SkillSlot;
  /** Optional for single-target skills: defaults to the enemy with the lowest health share. */
  targetId?: string;
}

export type BattleEvent =
  | { type: 'turn'; turn: number; unitId: string }
  | { type: 'skill'; unitId: string; skillId: SkillSlot; skillName: string; kind: SkillKind; fx: string; targetIds: string[] }
  | { type: 'ultimate'; unitId: string; skillName: string }
  | { type: 'damage'; sourceId: string; targetId: string; amount: number; crit: boolean; absorbed: number; hp: number; shield: number }
  | { type: 'heal'; sourceId: string; targetId: string; amount: number; hp: number }
  | { type: 'shield'; sourceId: string; targetId: string; amount: number; shield: number }
  | { type: 'turnMeterPush'; sourceId: string; targetId: string; amount: number; turnMeter: number }
  | { type: 'death'; unitId: string }
  | { type: 'end'; winner: Side };
