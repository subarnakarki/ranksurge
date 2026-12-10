// Which units have real art (Gemini placeholder art from Drive), and the texture keys for it.
// Units without an entry keep the tinted placeholder disc.
import type Phaser from 'phaser';

const HUNTERS = ['kai', 'sera', 'mina', 'doha'];
const MONSTERS: Record<string, string> = { goblin: 'goblin', wolf: 'wolf', 'goblin-boss': 'goblin-warlord' };

export function preloadArt(load: Phaser.Loader.LoaderPlugin, textures: Phaser.Textures.TextureManager) {
  const add = (key: string, file: string) => { if (!textures.exists(key)) load.image(key, `art/${file}.webp`); };
  for (const h of HUNTERS) { add(`${h}-round`, `${h}-round`); add(`${h}-cutin`, `${h}-cutin`); }
  for (const f of new Set(Object.values(MONSTERS))) add(f, f);
  add('warlord-cutin', 'warlord-cutin');
  add('old-market-bg', 'old-market-bg');
}

interface UnitLike { defId: string; kind: string; boss?: boolean }

/** Round portrait for hunters (battle unit and turn bar). */
export function roundKey(u: UnitLike): string | null { return u.kind !== 'monster' && HUNTERS.includes(u.defId) ? `${u.defId}-round` : null; }

/** Full-body cut-out for monsters. */
export function spriteKey(u: UnitLike): string | null { return u.kind === 'monster' ? MONSTERS[u.boss ? `${u.defId}-boss` : u.defId] ?? null : null; }

/** Ultimate cut-in portrait. */
export function cutinKey(u: UnitLike): string | null {
  if (u.kind === 'monster') return u.boss && u.defId === 'goblin' ? 'warlord-cutin' : null;
  return HUNTERS.includes(u.defId) ? `${u.defId}-cutin` : null;
}
