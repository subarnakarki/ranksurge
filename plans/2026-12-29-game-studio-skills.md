# Claude Code Game Studios skills (2026-12-29)

**Goal.** Subarna asked for every skill in the pack below, then agreed to leave out `code-review`.

**Source.** [Donchitos/Claude-Code-Game-Studios](https://github.com/Donchitos/Claude-Code-Game-Studios/tree/main/.claude/skills),
commit `abc0de7` (2026-11-09, version 1.3.0), MIT. Files are copied unchanged.

## What is added

- `.claude/skills/`: 77 of the 78 skills, next to the 15 already here. They are real folders, not links into `.agents/`: they find
  their helper at `../../hooks/yaml-helper.sh`, which a link would break. Only Claude Code sees them.
- What the skills call: `.claude/agents/` (49), `.claude/docs/`, `.claude/scripts/`, `.claude/engines/`,
  `.claude/genres/`, `.claude/hooks/yaml-helper.sh`, `.claude/hooks/update-check.sh` (`set-stage.sh` reads the
  version from it; no setting runs it as a hook), and two rules they cite (`test-standards.md`, `skill-authoring.md`).
- `.agents/licenses/Claude-Code-Game-Studios-LICENSE.txt`.

## What is left out

`code-review`, because it has the same name as Claude Code's built-in review. The other skills that suggest
`/code-review` then mean the built-in one.

`settings.json`, the status line, the other 16 hooks, the other 12 rules, and the source's `CLAUDE.md` and `project.yaml`.
They would change every session in this repository, not only the ones that use a skill.

No game code, assets or CI change.

## Rules

- `CLAUDE.md` / `AGENTS.md` win wherever a skill disagrees: plans go in `plans/`, PR for everything, previews, and the
  owner's device verdict.
- The skills expect `design/`, `production/`, `docs/architecture/` and `project.yaml`, which this repository does not
  have. Many will say an input is missing until those exist.
- Do not let `/setup-engine` or `/start` pick an engine: this is Unity 6000.3.30f1.
- Skills nobody uses can be trimmed later, as was done with the first pack.
- Review the diff before merging any update to these files.

## Checks

- Pattern search for network calls, credentials and instructions aimed at the agent, and a scan for hidden characters.
  Not a line-by-line read. A few scripts for web games can download packages; they run only when a skill calls them.
- Copies compared with the source; every shell script passes `bash -n`; the shared helper runs without `project.yaml`.
- Every script the skills call by path is present, and so are the files those scripts call. Nine scripts were run here,
  and `set-stage.sh` in a throwaway copy.
- Not checked: running each skill.
