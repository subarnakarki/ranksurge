# Claude Code Game Studios skills (2026-12-29)

**Goal.** Subarna asked for every skill in
[Donchitos/Claude-Code-Game-Studios](https://github.com/Donchitos/Claude-Code-Game-Studios/tree/main/.claude/skills).

**Source.** Commit `abc0de7` (2026-11-09, version 1.3.0), MIT. Files are copied unchanged.

## What is added

- `.claude/skills/`: 78 skills, next to the 15 already here. They are real folders, not links into `.agents/`: they find
  their helper at `../../hooks/yaml-helper.sh`, which a link would break. Only Claude Code sees them.
- What the skills call: `.claude/agents/` (49), `.claude/docs/`, `.claude/scripts/`, `.claude/engines/`,
  `.claude/genres/`, `.claude/hooks/yaml-helper.sh`, and two rules they cite (`test-standards.md`, `skill-authoring.md`).
- `.agents/licenses/Claude-Code-Game-Studios-LICENSE.txt`.

## What is left out

`settings.json`, the status line, the other 17 hooks, the other 12 rules, and the source's `CLAUDE.md` and `project.yaml`.
They would change every session in this repository, not only the ones that use a skill.

No game code, assets or CI change.

## Rules

- `CLAUDE.md` / `AGENTS.md` win wherever a skill disagrees: plans go in `plans/`, PR for everything, previews, and the
  owner's device verdict.
- The skills expect `design/`, `production/`, `docs/architecture/` and `project.yaml`, which this repository does not
  have. Many will say an input is missing until those exist.
- Do not let `/setup-engine` or `/start` pick an engine: this is Unity 6000.3.30f1.
- `code-review` has the same name as Claude Code's built-in review.
- Review the diff before merging any update to these files.

## Checks

- Pattern search for network calls, credentials and instructions aimed at the agent, and a scan for hidden characters.
  Not a line-by-line read. A few scripts for web games can download packages; they run only when a skill calls them.
- Copies compared with the source; every shell script passes `bash -n`; the shared helper runs without `project.yaml`.
- Not checked: running each skill.
