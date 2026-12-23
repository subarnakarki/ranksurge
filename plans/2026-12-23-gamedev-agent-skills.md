# Game development agent skills (2026-12-23)

**Goal.** Give every agent working on Rank Surge the same game development guides, installed in the repository so new
sessions have them without setup. Subarna asked for the whole pack.

**Source.** [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills)
at commit `2edd54a`, Apache-2.0, 83 skills. Installed with
`npx skills add gamedev-skills/awesome-gamedev-agent-skills -y`.

## What is added

- `.agents/skills/`: the skill files, read by Codex, Gemini and other agents that use this folder.
- `.claude/skills/`: links to the same files for Claude Code.
- `skills-lock.json`: the source commit and a hash for each skill.
- `.agents/licenses/`: the pack's licence and notice.

No game code, assets or CI change.

## Rules

- `AGENTS.md` wins wherever a skill disagrees with it: plan first, PR for everything, in-engine screenshots.
- The game is Unity 6000.3. The Godot, Unreal, Roblox and other engine skills do not apply to `unity/`.
- Skills are instructions that agents follow, so review the diff before merging any update to them.

## Checks

- Text files scanned for hidden characters, and scripts and guides searched for network calls, credential use and
  instructions aimed at the agent: nothing harmful found. This was a pattern search, not a line-by-line read.
- Installed files are identical to the source commit, and all 83 links resolve.
