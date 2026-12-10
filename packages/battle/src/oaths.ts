import type { OathId } from './types.js';

export interface OathData {
  id: OathId;
  name: string;
  description: string;
  /** Attack bonus for the allied team, as a fraction (0.2 = +20%). */
  attackBonus: number;
}

/**
 * Oaths: take a restriction before a fight for a power boost (GDD MVP feature 2).
 * The boosts are first-pass placeholders for the week-3 balance pass.
 * Oaths stack: each one adds its bonus.
 */
export const OATHS: Record<OathId, OathData> = {
  'no-healing': { id: 'no-healing', name: 'Oath of Iron', description: 'Allies cannot use healing skills.', attackBonus: 0.15 },
  'no-ultimate': { id: 'no-ultimate', name: 'Oath of Restraint', description: 'Allies cannot use ultimates.', attackBonus: 0.25 },
  'half-health': { id: 'half-health', name: 'Oath of Blood', description: 'Allies start the fight at half health.', attackBonus: 0.3 },
};

export const oathAttackBonus = (oaths: readonly OathId[]): number =>
  [...new Set(oaths)].reduce((sum, id) => sum + OATHS[id].attackBonus, 0);
