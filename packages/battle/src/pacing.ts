/**
 * Battle length model. The rules have no clock, so this converts a battle's events into
 * an estimated on-screen duration at 1x speed.
 *
 * Timings measured in the Phaser battle scene on 2026-12-10 (placeholder animations; expect them
 * to grow when final art lands, then re-measure). Player think time is not included: Auto only.
 */
import type { BattleEvent } from './types.js';

export const PACING = {
  /** Seconds at 1x speed. */
  intro: 0,
  /** End banner. */
  outro: 1.2,
  /** Pause before every action (Auto and enemy turns). */
  think: 0.15,
  /** Lunge plus impact for any damaging skill, whatever the target count. */
  hit: 0.4,
  /** Per ally healed or shielded. */
  perHeal: 0.12,
  perShield: 0.08,
  /** Ultimate cut-in: slide in, hold, slide out. */
  ultimateExtra: 1.16,
  /**
   * GDD (revised 2026-12-10): a battle runs 30-60 s at 2x including the player's own turns;
   * on Auto it aims for 10-25 s at 2x. Only the Auto band is testable here: the client's
   * event log measures the with-player band in playtests.
   */
  targetSeconds: { min: 10, max: 25, speed: 2, withPlayer: { min: 30, max: 60 } },
} as const;

export function estimateBattleSeconds(events: readonly BattleEvent[], speed: number = PACING.targetSeconds.speed): number {
  let t = PACING.intro + PACING.outro;
  let i = 0;
  while (i < events.length) {
    const e = events[i]!;
    if (e.type === 'ultimate') t += PACING.ultimateExtra;
    if (e.type !== 'skill') { i++; continue; }
    t += PACING.think;
    let hit = false, heals = 0, shields = 0;
    for (i++; i < events.length && events[i]!.type !== 'turn'; i++) {
      const x = events[i]!;
      if (x.type === 'damage') hit = true;
      else if (x.type === 'heal') heals++;
      else if (x.type === 'shield') shields++;
    }
    t += (hit ? PACING.hit : 0) + heals * PACING.perHeal + shields * PACING.perShield;
  }
  return t / speed;
}
