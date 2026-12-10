import type { Action, BattleEvent, BattleState, Side, UnitState } from '@ranksurge/battle';
export type { Action, BattleEvent, BattleState, Side, SkillSlot, UnitState } from '@ranksurge/battle';

/**
 * What the battle scene needs from a battle. The real `Battle` from @ranksurge/battle fits it as is;
 * the benchmark uses `createBenchBattle` (a fixed 4 v 4 stress setup that can force ultimates).
 */
export interface BattleLike {
  getState(): BattleState;
  getUnit(id: string): UnitState;
  nextActor(): string | null;
  act(action: Action): BattleEvent[];
  autoAction(id: string): Action;
  turnOrder(n?: number): string[];
  readonly outcome: Side | null;
  /** Benchmark only: fill a unit's ultimate so the next action plays a cut-in. */
  forceUltimate?(id: string): void;
}
