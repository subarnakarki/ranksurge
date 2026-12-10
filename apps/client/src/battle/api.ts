// Stub of the battle module API (lane A). The client only reads state and renders events,
// so when lane A fixes its API this file and stub.ts are the only things to swap.

export type Side = 'ally' | 'enemy';
export type SkillId = 'basic' | 'skill' | 'ultimate';

export interface UnitDef {
  id: string;
  name: string;
  side: Side;
  role: 'damage' | 'healer' | 'tank' | 'player' | 'minion' | 'boss';
  maxHp: number;
  attack: number;
  speed: number;
  ultimateName: string;
}

export interface UnitState extends UnitDef {
  hp: number;
  shield: number;
  turnMeter: number; // 0..1
  ultCharge: number; // 0..1
  alive: boolean;
}

export interface BattleSetup {
  seed: number;
  allies: UnitDef[];
  enemies: UnitDef[];
}

export interface Action {
  actorId: string;
  skillId: SkillId;
  targetId?: string;
}

export type BattleEvent =
  | { type: 'turn'; unitId: string }
  | { type: 'damage'; sourceId: string; targetId: string; amount: number; crit: boolean; skillId: SkillId }
  | { type: 'heal'; sourceId: string; targetId: string; amount: number }
  | { type: 'shield'; sourceId: string; targetId: string; amount: number }
  | { type: 'turnMeterPush'; sourceId: string; targetId: string; delta: number }
  | { type: 'ultimate'; unitId: string; skillName: string }
  | { type: 'death'; unitId: string }
  | { type: 'end'; winner: Side };

export interface BattleState {
  units: UnitState[];
  round: number;
  over: boolean;
  winner?: Side;
}

export interface Battle {
  getState(): BattleState;
  /** Advances turn meters until a unit can act; returns its id (and emits a 'turn' event). */
  nextActor(): { unitId: string; events: BattleEvent[] };
  act(action: Action): BattleEvent[];
  /** What Auto would do for this unit. */
  autoAction(actorId: string): Action;
}

export type CreateBattle = (setup: BattleSetup) => Battle;
