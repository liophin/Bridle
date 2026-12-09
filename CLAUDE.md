# CLAUDE.md

@AGENTS.md

## Claude Code specifics

- Slash commands: `/feature`, `/migration`, `/review`, `/commit`, `/test`, `/remove-notes` (`.claude/commands/`).
  The `reviewer` agent (`.claude/agents/reviewer.md`) gives `/review` an independent read on large diffs.
- Hooks in `.claude/settings.json` run on every tool call. A message starting with `BLOCKED:` comes from
  `scripts/ai-hooks/`: read it, fix the cause, and never try to route around it.
- After writing a file the format hook may change it; re-read before editing the same region again.
- Rules belong in `docs/guide/`, not here. This file only adds what is specific to Claude Code.
