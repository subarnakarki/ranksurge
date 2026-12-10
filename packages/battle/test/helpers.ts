import type { UnitDef } from '../src/index.js';

export const hunter = (hunterId: string, level = 1, extra: Partial<Extract<UnitDef, { kind: 'hunter' }>> = {}): UnitDef => ({ kind: 'hunter', hunterId, level, ...extra });
export const monster = (monsterId: string, level = 1, extra: Partial<Extract<UnitDef, { kind: 'monster' }>> = {}): UnitDef => ({ kind: 'monster', monsterId, level, ...extra });

/** The vertical-slice team: Kai, Sera Vance (damage), Narae Seol (healer), Gunho Pyo (tank). */
export const sliceTeam = (level: number): UnitDef[] => ['kai', 'sera', 'mina', 'doha'].map((id) => hunter(id, level));
/** The prototype's starting team. */
export const starterTeam = (level: number): UnitDef[] => ['kai', 'toma', 'lio'].map((id) => hunter(id, level));

export const median = (xs: number[]): number => { const s = [...xs].sort((a, b) => a - b); return s[Math.floor(s.length / 2)]!; };
export const seeds = (n: number, start = 1): number[] => Array.from({ length: n }, (_, i) => start + i);
