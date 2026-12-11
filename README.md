# Ranksurge

Free-to-play anime hunter hero-collector RPG for iOS and Android. Design doc lives outside this repo.

## Layout

| Path | What |
|---|---|
| `apps/client` | Phaser 4 + Capacitor mobile client (portrait battle scene for the engine test) |
| `packages/battle` | Battle rules as a pure TypeScript module (lane A) |
| `unity` | Unity 6 (URP) mobile client with the rules ported to C#. See `unity/README.md`. |

npm workspaces: run `npm install` once at the root.

## Rules

- One lane per area of code, each on its own branch; merge only through a PR with green CI.
- The battle module's API is the contract between lanes. The client only renders the events it returns.
