/**
 * Battle length model. The rules have no clock, so this converts a battle's events into
 * an estimated on-screen duration, using the prototype's animation timings at 1x speed.
 * The client lane should replace these numbers with measured ones once scenes exist.
 */
import type { BattleEvent } from './types.js';

export const PACING = {
  /** Seconds at 1x speed. */
  intro: 0.9,
  outro: 0.5,
  /** Wind-up, travel, impact and return for one action. */
  perAction: 1.0,
  /** Each target after the first on a multi-target skill. */
  perExtraTarget: 0.09,
  /** Ultimate cut-in plus the bigger impact. */
  ultimateExtra: 1.1,
  /** GDD: "battles run 30-60 seconds at 2x speed". */
  targetSeconds: { min: 30, max: 60, speed: 2 },
} as const;

export function estimateBattleSeconds(events: readonly BattleEvent[], speed: number = PACING.targetSeconds.speed): number {
  let t = PACING.intro + PACING.outro;
  for (const e of events) {
    if (e.type === 'skill') t += PACING.perAction + Math.max(0, e.targetIds.length - 1) * PACING.perExtraTarget;
    else if (e.type === 'ultimate') t += PACING.ultimateExtra;
  }
  return t / speed;
}
