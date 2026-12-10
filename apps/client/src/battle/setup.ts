import { breachEnemies, breachLevel, HUNTERS, type BattleSetup, type UnitState } from '@ranksurge/battle';

/** Old Market (district 0) breach with the slice team: Kai, Sera Vance, Mina Seo, Doha Kang. */
export function oldMarketSetup(breach: number, seed: number): BattleSetup {
  const level = breachLevel(0, breach);
  return {
    seed,
    allies: [
      { kind: 'hunter', hunterId: 'kai', level, statPoints: { str: 2 * level, vit: level, agi: level } },
      { kind: 'hunter', hunterId: 'sera', level, stars: 1 },
      { kind: 'hunter', hunterId: 'mina', level, stars: 1 },
      { kind: 'hunter', hunterId: 'doha', level, stars: 1 },
    ],
    enemies: breachEnemies(0, breach),
  };
}

const MONSTER_COLORS: Record<string, number> = { goblin: 0x7a9a3a, wolf: 0x6b5f8a, ant: 0x8a6a3a, golem: 0x8a8a8a, orc: 0xb5402a, demon: 0x9b2a6a };

/** Placeholder colour for a unit: the hunter's glow, or a fixed monster colour. Bosses are rust red. */
export function unitColor(u: Pick<UnitState, 'kind' | 'defId' | 'boss'>): number {
  // Doha's glow is amber like Kai's; keep placeholder circles distinct until real art lands.
  if (u.kind === 'hunter' && u.defId === 'doha') return 0x5b8def;
  if (u.kind === 'hunter') {
    const glow = HUNTERS[u.defId]?.glow;
    if (glow) return parseInt(glow.slice(1), 16);
  }
  if (u.boss) return 0xb5502a;
  return MONSTER_COLORS[u.defId] ?? 0x888888;
}
