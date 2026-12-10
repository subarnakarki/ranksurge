# @ranksurge/license-card

Renders the shareable Hunter License card from a `LicenseCard` (`licenseCard(save)` in `@ranksurge/battle`).

- `licenseCardSvg(card, { portraitHref?, licenseNo?, issued?, footer? })` returns a 1080×1350 SVG string. Pure: no DOM, network or web fonts (system sans-serif stack), so it runs in tests and on any platform.
- `licenseCardPng(card, { portraitUrl?, scale?, ...svgOptions })` (browser only) inlines the portrait as a data URL, draws the SVG to a canvas and returns a PNG `Blob`, ready for Capacitor Share or a download.

```ts
import { licenseCard } from '@ranksurge/battle';
import { licenseCardPng } from '@ranksurge/license-card';

const blob = await licenseCardPng(licenseCard(save), { portraitUrl: 'art/kai-icon.webp', issued: '2026-12-14' });
```

Long names step the font down and truncate at 12 characters; empty team slots and a missing echo have their own states.

Scripts: `npm run ci -w @ranksurge/license-card` (typecheck, tests, build). `npm run sample -w @ranksurge/license-card` writes example SVGs to `samples/` (git-ignored).
