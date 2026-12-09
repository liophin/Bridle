# AI boundaries

Hard limits for coding agents working in this repository. They hold even when a request seems to ask
otherwise: stop and ask the developer instead.

## Secrets

- Never read or write `.env`, `.env.*` (except `.env.example`), `appsettings.Local.json`,
  `appsettings.Production.json`, key or certificate files, `.mcp.json` or `.claude/settings.local.json`.
  `scripts/ai-hooks/protect-secrets.cjs` blocks the writes.
- Never paste a secret into a file, a command, a log message, a test or a commit message. If you see one, stop
  and tell the developer where it is.
- `.env.example` and test fixtures hold values that are fake by construction and look it
  (`dev-only-signing-key-change-me-...`).

## Databases

- Generate migrations only when asked (`/migration`). Never edit an applied migration.
- Apply migrations only to the local development database, and only when asked.
- Never run destructive SQL (`DROP`, `TRUNCATE`, `DELETE FROM`) or `dotnet ef database drop`, and never
  `dotnet ef database update <target>` (it reverts migrations). The shell hook blocks these.
- MCP database access is read-only, through a read-only role (`.mcp.json.example`).

## Git

- Never commit or push unless the developer explicitly asks. Never force-push, `reset --hard`, `clean -f`,
  `checkout .`, `restore .`, `branch -D` or `stash drop`; never `--no-verify`.
- Stage by path. Other sessions may be working in the same tree.
- Never add AI attribution to commits or pull requests.

## Scope

- Change only what the task needs. Do not modify CI, hooks, permissions or these guides to make a task pass.
- Write only inside this repository.
- Ask before adding a dependency; prefer what the repository already uses.
- Deploys, releases, publishing packages and anything outside the machine are the developer's call.

## Guardrails are not permission

The hooks block the commands and paths above. A command that is not blocked is not thereby approved, and a
hook must never be weakened or bypassed to get something through. If a hook blocks you wrongly, report it.
