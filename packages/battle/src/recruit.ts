/**
 * Recruitment portal rules. In the full game this runs on the server; it lives here
 * so the client, the server and the balance tests share one implementation.
 */
import type { Rng } from './rng.js';
import type { HunterRank } from './types.js';

/** Published odds, in percent. These are shown to players before every recruit. */
export const RECRUIT_ODDS: Readonly<Record<HunterRank, number>> = { S: 1.5, A: 7, B: 21.5, C: 40, D: 30 };
/** An S-Rank hunter is guaranteed within this many recruits of the last one. */
export const S_RANK_GUARANTEE = 50;
export const RECRUIT_COST = { single: 100, ten: 900 } as const;
export const MAX_STARS = 5;
export const DUPLICATE_REFUND = 50;

export const RECRUIT_POOL: Readonly<Record<HunterRank, readonly string[]>> = {
  S: ['sera'],
  A: ['aya', 'yuna'],
  B: ['mina', 'doha'],
  C: ['lio', 'jax'],
  D: ['toma'],
};

export interface RecruitResult {
  hunterId: string;
  rank: HunterRank;
  /** True when this pull was forced to S by the guarantee. */
  guaranteed: boolean;
}

export interface RecruitOutcome {
  results: RecruitResult[];
  /** Recruits since the last S-Rank, after these pulls. */
  pity: number;
}

const ORDER: HunterRank[] = ['S', 'A', 'B', 'C', 'D'];

/** Rolls one rank from the published odds, ignoring the guarantee. */
export function rollRank(rng: Rng): HunterRank {
  const x = rng.next() * 100;
  let acc = 0;
  for (const r of ORDER) {
    acc += RECRUIT_ODDS[r];
    if (x < acc) return r;
  }
  return 'D';
}

/**
 * Performs `count` recruits. `pity` is the number of recruits since the last S-Rank
 * (0 for a new player). The 50th recruit without an S is always S.
 */
export function recruit(rng: Rng, pity: number, count: number): RecruitOutcome {
  const results: RecruitResult[] = [];
  for (let i = 0; i < count; i++) {
    pity++;
    const rolled = rollRank(rng);
    const guaranteed = pity >= S_RANK_GUARANTEE && rolled !== 'S';
    const rank = guaranteed ? 'S' : rolled;
    if (rank === 'S') pity = 0;
    const pool = RECRUIT_POOL[rank];
    results.push({ hunterId: pool[rng.int(pool.length)]!, rank, guaranteed });
  }
  return { results, pity };
}

/** Recruits left before the guarantee triggers, for the "guaranteed within N" label. */
export const recruitsUntilGuarantee = (pity: number): number => S_RANK_GUARANTEE - pity;
