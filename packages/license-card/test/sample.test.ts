/** Writes sample cards to ./samples for a visual check (npm run sample). */
import { mkdirSync, writeFileSync } from 'node:fs';
import { it } from 'vitest';
import { bindEcho, createRng, finishBreach, licenseCard, newSave } from '@ranksurge/battle';
import { licenseCardSvg } from '../src/index.js';

it('writes samples', () => {
  if (!process.env.WRITE_SAMPLES) return;
  mkdirSync('samples', { recursive: true });
  let s = newSave();
  writeFileSync('samples/new.svg', licenseCardSvg(licenseCard(s), { licenseNo: 'K-7F3A', issued: '2026-12-14' }));
  for (let g = 0; g < 4; g++) s = finishBreach(s, { district: 0, breach: g, winner: 'ally' }, createRng(g)).save;
  let bound = false;
  for (let seed = 1; !bound; seed++) ({ save: s, bound } = bindEcho(s, 0, createRng(seed)));
  writeFileSync('samples/old-market.svg', licenseCardSvg(licenseCard(s), { licenseNo: 'K-7F3A', issued: '2026-12-14' }));
  writeFileSync('samples/long-name.svg', licenseCardSvg({ ...licenseCard(s), name: 'Valentina Okonkwo-Reyes', rank: 'S' }, { issued: '2026-12-14' }));
});
