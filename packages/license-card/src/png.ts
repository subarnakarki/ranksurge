/**
 * Browser-only: turns the card into a PNG Blob for the share sheet. Uses the DOM (Image, canvas,
 * fetch), so it runs in the client's WebView, not in Node.
 */
import type { LicenseCard } from '@ranksurge/battle';
import { CARD_HEIGHT, CARD_WIDTH, licenseCardSvg, type CardOptions } from './svg.js';

/** Reads an image URL into a data: URL, so the SVG carries it inside (canvas can't load files an SVG points at). */
export async function toDataUrl(url: string): Promise<string> {
  if (url.startsWith('data:')) return url;
  const blob = await (await fetch(url)).blob();
  return await new Promise<string>((resolve, reject) => {
    const r = new FileReader();
    r.onload = () => resolve(String(r.result));
    r.onerror = () => reject(r.error ?? new Error('Could not read image'));
    r.readAsDataURL(blob);
  });
}

export interface PngOptions extends Omit<CardOptions, 'portraitHref'> {
  /** Portrait URL (relative, absolute or data:). Inlined before drawing. */
  portraitUrl?: string;
  /** Output scale; 1 = 1080x1350. */
  scale?: number;
}

export async function licenseCardPng(card: LicenseCard, opts: PngOptions = {}): Promise<Blob> {
  const { portraitUrl, scale = 1, ...rest } = opts;
  const portraitHref = portraitUrl ? await toDataUrl(portraitUrl) : undefined;
  const svg = licenseCardSvg(card, { ...rest, ...(portraitHref ? { portraitHref } : {}) });
  const img = new Image();
  img.decoding = 'async';
  img.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
  await img.decode();
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(CARD_WIDTH * scale);
  canvas.height = Math.round(CARD_HEIGHT * scale);
  const ctx = canvas.getContext('2d');
  if (!ctx) throw new Error('Canvas 2D is not available');
  ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
  return await new Promise<Blob>((resolve, reject) => canvas.toBlob((b) => (b ? resolve(b) : reject(new Error('PNG encoding failed'))), 'image/png'));
}
