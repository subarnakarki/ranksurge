import { describe, expect, it } from 'vitest';
import { bindEcho, createRng, finishBreach, licenseCard, newSave, type LicenseCard, type PlayerSave } from '@ranksurge/battle';
import { CARD_HEIGHT, CARD_WIDTH, escapeXml, fit, licenseCardSvg } from '../src/index.js';

const clearOldMarket = (): PlayerSave => {
  let s = newSave();
  for (let g = 0; g < 4; g++) s = finishBreach(s, { district: 0, breach: g, winner: 'ally' }, createRng(g)).save;
  let bound = false;
  for (let seed = 1; !bound; seed++) ({ save: s, bound } = bindEcho(s, 0, createRng(seed)));
  return s;
};

/** Minimal well-formedness check: every tag closes in order. */
function balanced(svg: string): boolean {
  const stack: string[] = [];
  for (const m of svg.matchAll(/<(\/?)([a-zA-Z][\w:-]*)[^>]*?(\/?)>/g)) {
    const [, close, name, self] = m;
    if (self) continue;
    if (close) { if (stack.pop() !== name) return false; } else stack.push(name!);
  }
  return stack.length === 0;
}

describe('licenseCardSvg', () => {
  it('renders a 1080x1350 SVG with the card facts', () => {
    const card = licenseCard(clearOldMarket());
    const svg = licenseCardSvg(card, { licenseNo: 'K-0001', issued: '2026-12-14' });
    expect(svg.startsWith('<svg xmlns="http://www.w3.org/2000/svg"')).toBe(true);
    expect(svg).toContain(`width="${CARD_WIDTH}" height="${CARD_HEIGHT}"`);
    for (const s of ['HUNTER LICENSE', 'Kai', 'Sera Vance', 'Narae Seol', 'Gunho Pyo', 'Goblin Echo', 'Harbor 7', '4 cleared', 'NO. K-0001', 'ISSUED 2026-12-14']) expect(svg).toContain(s);
    expect(balanced(svg)).toBe(true);
  });
  it('handles a brand-new save: no echo, placeholder portrait, empty slot', () => {
    const card = { ...licenseCard(newSave({ hunters: ['toma', 'lio'] })) };
    const svg = licenseCardSvg(card);
    expect(svg).toContain('No echo bound yet');
    expect(svg).toContain('Empty');
    expect(svg).not.toContain('<image');
    expect(svg).not.toContain('NO. ');
    expect(balanced(svg)).toBe(true);
  });
  it('embeds the portrait and escapes everything that comes from outside', () => {
    const card: LicenseCard = { ...licenseCard(newSave()), name: 'Kai <script>&"' };
    const svg = licenseCardSvg(card, { portraitHref: 'art/kai.webp?a=1&b="x"', footer: '<b>' });
    expect(svg).not.toContain('<script>');
    expect(svg).not.toContain('<b>');
    expect(svg).toContain('href="art/kai.webp?a=1&amp;b=&quot;x&quot;"');
    expect(balanced(svg)).toBe(true);
  });
  it('colours the rank stamp by rank', () => {
    const base = licenseCard(newSave());
    expect(licenseCardSvg({ ...base, rank: 'S' })).toContain('#fbbf24');
    expect(licenseCardSvg({ ...base, rank: 'E' })).toContain('#6ee7b7');
  });
  it('is deterministic', () => {
    const card = licenseCard(clearOldMarket());
    expect(licenseCardSvg(card)).toBe(licenseCardSvg(card));
  });
});

describe('text helpers', () => {
  it('fit() trims long names with an ellipsis and leaves short ones alone', () => {
    expect(fit('Kai', 12)).toBe('Kai');
    expect(fit('Aya Shirogane the Long', 11)).toBe('Aya Shirog…');
    expect([...fit('Aya Shirogane the Long', 11)]).toHaveLength(11);
  });
  it('escapeXml() covers the five XML specials', () => {
    expect(escapeXml(`<>&"'`)).toBe('&lt;&gt;&amp;&quot;&apos;');
  });
});
