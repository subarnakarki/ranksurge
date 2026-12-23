# Game development agent skills (2026-12-23)

**Goal.** Give every agent working on Rank Surge the same game development guides, installed in the repository so new
sessions have them without setup. Subarna first asked for the whole pack, then for only the skills this project can use.

**Source.** [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills)
at commit `2edd54a`, Apache-2.0. Installed with `npx skills add gamedev-skills/awesome-gamedev-agent-skills -y`, then
trimmed from 83 skills to 15 with `npx skills remove`.

## What is kept

| Area | Skills |
|---|---|
| Unity | `unity-animation`, `unity-build-pipeline`, `unity-build-size`, `unity-csharp-scripting`, `unity-scriptableobjects` |
| Battle feel and look | `game-feel`, `game-visuals`, `camera-systems`, `shader-programming` |
| Screens, sound and art | `game-ui-ux`, `audio-design`, `create-game-assets` |
| Systems | `rpg`, `save-systems`, `performance-optimization` |

## What is removed

- Other engines, including Phaser: `apps/client` is deprecated and not to be built on.
- Unity features the game does not use: physics, NavMesh, tilemaps and the Input System package.
- Other genres, Steam and itch.io publishing, game jams and prototypes, and the pack's router and game loop.
- Guides that do not fit how the game works: enemy movement AI, branching dialogue, level layout, controller input,
  procedural generation, and design docs (`plans/` already covers those).

## What is added

- `.agents/skills/`: the skill files, read by Codex, Gemini and other agents that use this folder.
- `.claude/skills/`: links to the same files for Claude Code.
- `skills-lock.json`: the source commit and a hash for each skill.
- `.agents/licenses/`: the pack's licence and notice.

No game code, assets or CI change.

## Rules

- `AGENTS.md` wins wherever a skill disagrees with it: plan first, PR for everything, in-engine screenshots.
- The house art style in `AGENTS.md` wins over any style advice in `create-game-assets` or `game-visuals`.
- A kept skill may name a removed one as a companion. Ignore the pointer, or add that skill back if it is needed.
- Skills are instructions that agents follow, so review the diff before merging any update to them.

## Checks

- Text files scanned for hidden characters, and scripts and guides searched for network calls, credential use and
  instructions aimed at the agent: nothing harmful found. This was a pattern search, not a line-by-line read.
- Installed files are identical to the source commit, and all 15 links resolve.
