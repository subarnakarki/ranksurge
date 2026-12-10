/**
 * Hunter License card as a self-contained SVG string (GDD MVP feature 1).
 * Pure: no DOM, no fonts to load, no network. The amber, stamped-license look matches the
 * approved System window style. Text uses system sans-serif so a canvas PNG looks the same on
 * Android WebView and iOS.
 */
import type { LicenseCard } from '@ranksurge/battle';

export const CARD_WIDTH = 1080;
export const CARD_HEIGHT = 1350;

export interface CardOptions {
  /**
   * Kai's portrait, ideally a data: URL (required for PNG export: a canvas cannot read an
   * SVG that points at another file). Omitted: a drawn placeholder.
   */
  portraitHref?: string;
  /** Shown as the license number, e.g. a short install id. Omitted: no number line. */
  licenseNo?: string;
  /** Issue date as printed, e.g. '2026-12-14'. Omitted: no date line. */
  issued?: string;
  /** Footer line under the wordmark (a store link or handle once those are final). */
  footer?: string;
}

/** Rank colours, from the prototype's rank palette. */
export const RANK_COLORS: Record<string, string> = {
  E: '#6ee7b7', D: '#38bdf8', C: '#facc15', B: '#818cf8', A: '#f87171', S: '#fbbf24',
};

const C = {
  ink: '#0d0a05',
  panel: '#17110a',
  line: '#3a2a12',
  amber: '#f5b83d',
  amberSoft: '#c9973a',
  text: '#f6ead3',
  soft: '#b9a582',
};
const FONT = "system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif";

export function escapeXml(s: string): string {
  return s.replace(/[<>&"']/g, (c) => ({ '<': '&lt;', '>': '&gt;', '&': '&amp;', '"': '&quot;', "'": '&apos;' })[c]!);
}

/** Shortens to `max` characters with an ellipsis, so long names never overflow their box. */
export function fit(s: string, max: number): string {
  const chars = [...s];
  return chars.length <= max ? s : chars.slice(0, Math.max(1, max - 1)).join('').trimEnd() + '…';
}

const rankColor = (r: string) => RANK_COLORS[r] ?? C.amber;
const num = (n: number) => Math.round(n).toLocaleString('en-US');

function text(x: number, y: number, s: string, o: { size: number; fill?: string; weight?: number; anchor?: 'start' | 'middle' | 'end'; spacing?: number; opacity?: number }): string {
  return `<text x="${x}" y="${y}" font-family="${FONT}" font-size="${o.size}" font-weight="${o.weight ?? 600}" fill="${o.fill ?? C.text}"${o.anchor ? ` text-anchor="${o.anchor}"` : ''}${o.spacing ? ` letter-spacing="${o.spacing}"` : ''}${o.opacity !== undefined ? ` opacity="${o.opacity}"` : ''}>${escapeXml(s)}</text>`;
}

/** A row of chain links, the card's signature motif (Kai's chain blade). */
function chain(x: number, y: number, count: number, color: string): string {
  let out = '';
  for (let i = 0; i < count; i++) {
    const cx = x + i * 30;
    out += i % 2 === 0
      ? `<rect x="${cx}" y="${y - 8}" width="36" height="16" rx="8" fill="none" stroke="${color}" stroke-width="4"/>`
      : `<rect x="${cx + 6}" y="${y - 3}" width="24" height="6" rx="3" fill="${color}"/>`;
  }
  return out;
}

function placeholderPortrait(x: number, y: number, w: number, h: number): string {
  const cx = x + w / 2;
  return `<g opacity="0.85">
    <circle cx="${cx}" cy="${y + h * 0.36}" r="${w * 0.2}" fill="${C.line}"/>
    <path d="M${x + w * 0.16} ${y + h} C ${x + w * 0.18} ${y + h * 0.66}, ${x + w * 0.82} ${y + h * 0.66}, ${x + w * 0.84} ${y + h} Z" fill="${C.line}"/>
  </g>`;
}

function stat(x: number, y: number, label: string, value: string): string {
  return text(x, y, label, { size: 24, fill: C.soft, spacing: 3 }) + text(x, y + 52, value, { size: 46, weight: 700 });
}

export function licenseCardSvg(card: LicenseCard, opts: CardOptions = {}): string {
  const W = CARD_WIDTH, H = CARD_HEIGHT;
  const rc = rankColor(card.rank);
  const parts: string[] = [];

  // Frame
  parts.push(`<defs>
    <linearGradient id="bg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1d1409"/><stop offset="1" stop-color="${C.ink}"/></linearGradient>
    <radialGradient id="glow" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="${C.amber}" stop-opacity="0.28"/><stop offset="1" stop-color="${C.amber}" stop-opacity="0"/></radialGradient>
    <clipPath id="portrait"><rect x="72" y="300" width="420" height="520" rx="18"/></clipPath>
  </defs>`);
  parts.push(`<rect width="${W}" height="${H}" fill="url(#bg)"/>`);
  parts.push(`<rect x="24" y="24" width="${W - 48}" height="${H - 48}" rx="36" fill="none" stroke="${C.amber}" stroke-width="6"/>`);
  parts.push(`<rect x="40" y="40" width="${W - 80}" height="${H - 80}" rx="26" fill="none" stroke="${C.amberSoft}" stroke-width="2" opacity="0.6"/>`);

  // Header
  parts.push(text(72, 112, 'HUNTER ASSOCIATION · KAELPORT', { size: 26, fill: C.amber, spacing: 6 }));
  parts.push(text(72, 196, 'HUNTER LICENSE', { size: 76, weight: 800, spacing: 4 }));
  if (opts.licenseNo) parts.push(text(W - 72, 112, `NO. ${fit(opts.licenseNo, 16)}`, { size: 26, fill: C.soft, anchor: 'end', spacing: 3 }));
  parts.push(chain(72, 246, 31, C.amberSoft));

  // Portrait
  parts.push(`<rect x="72" y="300" width="420" height="520" rx="18" fill="${C.panel}" stroke="${C.line}" stroke-width="3"/>`);
  parts.push(`<rect x="72" y="300" width="420" height="520" rx="18" fill="url(#glow)"/>`);
  parts.push(opts.portraitHref
    ? `<image href="${escapeXml(opts.portraitHref)}" x="72" y="300" width="420" height="520" preserveAspectRatio="xMidYMid slice" clip-path="url(#portrait)"/>`
    : placeholderPortrait(72, 300, 420, 520));
  parts.push(`<rect x="72" y="300" width="420" height="520" rx="18" fill="none" stroke="${C.amber}" stroke-width="3"/>`);

  // Identity and rank stamp
  parts.push(text(540, 348, 'NAME', { size: 24, fill: C.soft, spacing: 3 }));
  // The name column ends where the stamp starts (~x 800), so long names step the size down.
  const name = fit(card.name, 12);
  const nameSize = Math.max(36, Math.min(72, Math.floor(260 / (name.length * 0.6))));
  parts.push(text(540, 420, name, { size: nameSize, weight: 800 }));
  parts.push(`<g transform="rotate(-8 ${W - 190} 400)">
    <circle cx="${W - 190}" cy="400" r="84" fill="none" stroke="${rc}" stroke-width="8"/>
    <circle cx="${W - 190}" cy="400" r="70" fill="${rc}" fill-opacity="0.12" stroke="${rc}" stroke-width="2" stroke-dasharray="6 6"/>
    ${text(W - 190, 372, 'RANK', { size: 18, fill: rc, anchor: 'middle', spacing: 5 })}
    ${text(W - 190, 446, card.rank, { size: 84, weight: 900, fill: rc, anchor: 'middle' })}
  </g>`);
  parts.push(stat(540, 520, 'LEVEL', num(card.level)));
  parts.push(stat(780, 520, 'POWER', num(card.power)));
  parts.push(stat(540, 660, 'BREACHES', `${num(card.breachesCleared)} cleared`));
  parts.push(text(540, 780, 'DISTRICT', { size: 24, fill: C.soft, spacing: 3 }));
  parts.push(text(540, 830, fit(card.district, 18), { size: 40, weight: 700, fill: C.amber }));

  // Strike team
  parts.push(text(72, 900, 'STRIKE TEAM', { size: 26, fill: C.amber, spacing: 6 }));
  const slotW = 222, gap = 18;
  for (let i = 0; i < 4; i++) {
    const x = 72 + i * (slotW + gap), y = 924;
    const u = card.team[i];
    parts.push(`<rect x="${x}" y="${y}" width="${slotW}" height="150" rx="14" fill="${C.panel}" stroke="${u ? rankColor(u.rank) : C.line}" stroke-width="3"${u ? '' : ' stroke-dasharray="10 8"'}/>`);
    if (!u) { parts.push(text(x + slotW / 2, y + 86, 'Empty', { size: 28, fill: C.soft, anchor: 'middle' })); continue; }
    parts.push(text(x + 20, y + 50, u.rank, { size: 40, weight: 900, fill: rankColor(u.rank) }));
    if (u.stars > 1) parts.push(text(x + slotW - 18, y + 46, '★'.repeat(Math.min(5, u.stars - 1)), { size: 22, fill: C.amber, anchor: 'end' }));
    parts.push(text(x + 20, y + 98, fit(u.name, 11), { size: 32, weight: 700 }));
    parts.push(text(x + 20, y + 134, `Lv ${num(u.level)}`, { size: 26, fill: C.soft }));
  }

  // Bound echo
  parts.push(`<rect x="72" y="1104" width="${W - 144}" height="110" rx="16" fill="${C.panel}" stroke="${C.amber}" stroke-width="2" stroke-dasharray="${card.bestEcho ? '0' : '10 8'}"/>`);
  parts.push(text(104, 1150, 'BOUND ECHO', { size: 24, fill: C.amber, spacing: 5 }));
  if (card.bestEcho) {
    const e = card.bestEcho;
    parts.push(text(104, 1194, fit(e.name, 24), { size: 38, weight: 700 }));
    parts.push(text(W - 104, 1194, `${e.rank}-Rank · Lv ${num(e.level)}`, { size: 32, fill: rankColor(e.rank), anchor: 'end', weight: 700 }));
    parts.push(text(W - 104, 1150, `${num(card.echoes)} bound · ${num(card.hunters)} hunters`, { size: 24, fill: C.soft, anchor: 'end' }));
  } else {
    parts.push(text(104, 1194, 'No echo bound yet', { size: 34, fill: C.soft }));
    parts.push(text(W - 104, 1194, `${num(card.hunters)} hunters`, { size: 28, fill: C.soft, anchor: 'end' }));
  }

  // Footer
  parts.push(text(72, 1282, 'RANKSURGE', { size: 40, weight: 900, fill: C.amber, spacing: 8 }));
  const right = [opts.issued ? `ISSUED ${opts.issued}` : '', opts.footer ?? ''].filter(Boolean).join(' · ');
  if (right) parts.push(text(W - 72, 1280, fit(right, 44), { size: 24, fill: C.soft, anchor: 'end', spacing: 2 }));

  return `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" role="img" aria-label="${escapeXml(`Hunter License: ${card.name}, ${card.rank}-Rank, level ${card.level}`)}">${parts.join('')}</svg>`;
}
