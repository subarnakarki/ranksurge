import type { UnitDef } from '../battle/api';

// Slice roster with placeholder stats. Colours are placeholder art only.
export const ALLIES: (UnitDef & { color: number })[] = [
  { id: 'kai', name: 'Kai', side: 'ally', role: 'player', maxHp: 1400, attack: 150, speed: 1.15, ultimateName: 'Tether Storm', color: 0xf2b134 },
  { id: 'sera', name: 'Sera Vance', side: 'ally', role: 'damage', maxHp: 1100, attack: 175, speed: 1.1, ultimateName: 'Crimson Volley', color: 0xe0485a },
  { id: 'mina', name: 'Mina Seo', side: 'ally', role: 'healer', maxHp: 1000, attack: 90, speed: 1.05, ultimateName: 'Lantern Rain', color: 0x5cd6a0 },
  { id: 'doha', name: 'Doha Kang', side: 'ally', role: 'tank', maxHp: 2000, attack: 100, speed: 0.95, ultimateName: 'Iron Bulwark', color: 0x5b8def },
];

export const ENEMIES: (UnitDef & { color: number })[] = [
  { id: 'gob1', name: 'Goblin', side: 'enemy', role: 'minion', maxHp: 900, attack: 85, speed: 1.0, ultimateName: 'Frenzy', color: 0x7a9a3a },
  { id: 'gob2', name: 'Goblin', side: 'enemy', role: 'minion', maxHp: 900, attack: 85, speed: 1.02, ultimateName: 'Frenzy', color: 0x7a9a3a },
  { id: 'wolf', name: 'Breach Wolf', side: 'enemy', role: 'minion', maxHp: 800, attack: 95, speed: 1.2, ultimateName: 'Pack Howl', color: 0x6b5f8a },
  { id: 'warlord', name: 'Goblin Warlord', side: 'enemy', role: 'boss', maxHp: 4200, attack: 130, speed: 0.9, ultimateName: "Warlord's Rage", color: 0xb5502a },
];
