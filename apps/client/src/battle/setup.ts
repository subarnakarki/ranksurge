import { HUNTERS, type UnitState } from '@ranksurge/battle';

const MONSTER_COLORS: Record<string, number> = { goblin: 0x7a9a3a, wolf: 0x6b5f8a, ant: 0x8a6a3a, golem: 0x8a8a8a, orc: 0xb5402a, demon: 0x9b2a6a };

/** Placeholder colour for a unit: the hunter's glow, or a fixed monster colour. Bosses are rust red. */
export function unitColor(u: Pick<UnitState, 'kind' | 'defId' | 'boss'>): number {
  // Gunho's glow is amber like Kai's; keep placeholder circles distinct until real art lands.
  if (u.kind === 'hunter' && u.defId === 'doha') return 0x5b8def;
  if (u.kind === 'hunter') {
    const glow = HUNTERS[u.defId]?.glow;
    if (glow) return parseInt(glow.slice(1), 16);
  }
  if (u.boss) return 0xb5502a;
  return MONSTER_COLORS[u.defId] ?? 0x888888;
}
