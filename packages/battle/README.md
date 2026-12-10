# @ranksurge/battle

Ranksurge's battle rules as a pure TypeScript module: no UI, no timers, no `Math.random()`.
Extracted from the playable prototype, with the approved Kai redesign (chain blade, gold surge, Tether Storm).

- **API:** see [API.md](API.md). That file is the contract the client builds against.
- **Determinism:** a battle is fully decided by its setup (including `seed`) and the actions taken.

## Scripts

| Command | What |
|---|---|
| `npm test` | Rules, recruitment odds and guarantee, content checks, balance guards. Gates CI. |
| `npm run test:targets` | GDD design targets (Auto battle length, campaign length) on 80 simulated players. Gates CI. |
| `npm run typecheck` | `tsc --noEmit` over source and tests. |
| `npm run build` | Emits `dist/` (ESM + `.d.ts`). |
| `npm run ci` | Typecheck, test, build. |

## Tests

| File | Covers |
|---|---|
| `test/battle.test.ts` | Determinism, replay, turn flow, cooldowns, ultimate charge, targeting, events, oaths |
| `test/recruit.test.ts` | Odds add to 100%, S-Rank within 50 (1,000 simulated players), sampled odds, effective rate |
| `test/content.test.ts` | Kai redesign, banned-term guard, Old Market layout, echoes |
| `test/progression.test.ts` | Ranks, xp, rewards, gear |
| `test/save.test.ts` | Save model, breach flow, echo bind, progression actions, License card data, a full Old Market playthrough |
| `test/balance/` | Difficulty guards that pin today's curve; update deliberately |
| `test/targets/` | GDD targets; see the note at the top of that file |
| `test/sim/campaign.ts` | The "average free player" model used for campaign pacing |
