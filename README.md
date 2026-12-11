# Ranksurge

Free-to-play anime hunter hero-collector RPG for iOS and Android. Design doc lives outside this repo.

## Layout

| Path | What |
|---|---|
| `apps/client` | **Deprecated soon, do not build on this.** The Phaser 4 + Capacitor client was the initial proof of concept. The game moved to a 3D engine and Unity was chosen, so all new work goes in `unity`. |
| `packages/battle` | Battle rules as a pure TypeScript module. The original reference implementation, ported 1:1 to C# in `unity`; no longer updated. |
| `unity` | Unity 6 (URP) mobile client with the rules ported to C#. See `unity/README.md`. |

npm workspaces: run `npm install` once at the root.

## Rules

- One lane per area of code, each on its own branch; merge only through a PR with green CI.
- The battle module's API is the contract between lanes. The client only renders the events it returns.
