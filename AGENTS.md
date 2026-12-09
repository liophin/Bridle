# AGENTS.md

The instructions every coding agent follows in this repository, whatever the tool. `CLAUDE.md` imports this file;
other agents read it directly. Rules live in `docs/guide/`; this file says where, and what is never negotiable.

## What this is

Bridle is a .NET 10 + React starter for applications built with coding agents. One reference module, **Notes**,
shows a feature end to end; every new feature copies its shape.

```
apps/api            ASP.NET Core API: Bridle.Domain, .Application, .Infrastructure, .Api + tests
apps/admin          React 19 + Vite admin panel
packages/api-client Typed client generated from the API's OpenAPI document
packages/config     Shared TypeScript, ESLint settings
deploy/             Dockerfiles, nginx, docker compose
scripts/ai-hooks/   Guards the agent tools run before and after each action
docs/guide/         The rules, layer by layer
```

## Read before working

1. [`docs/guide/rules.md`](docs/guide/rules.md): the numbered rules.
2. [`docs/guide/ai-boundaries.md`](docs/guide/ai-boundaries.md): what you must never do.
3. [`docs/guide/ai-safety.md`](docs/guide/ai-safety.md): how to verify and report.
4. [`docs/guide/lessons.md`](docs/guide/lessons.md): mistakes already made here.
5. The guide for the area you are changing (table below).

## Never negotiable

- **Never commit or push without an explicit instruction.** Stop at "ready to commit" with a proposed message.
- **Evidence before claims.** Run the check in the same turn and show its output. Skipped is not passed.
- **Never touch secrets.** No reading or writing `.env` or credential files; only fake values in `.example` files.
- **Never run destructive commands** on data, the database or git history. Migrations are generated only on
  request and applied only to the local database.
- **Follow Notes.** A new feature mirrors the Notes files one for one (`/feature`).

## Commands

```bash
# API
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
dotnet run --project apps/api/src/Bridle.Api        # http://localhost:5080, needs PostgreSQL (see README)

# Web (pnpm workspace)
pnpm install
pnpm dev                                            # admin on http://localhost:5173, proxies /api to the API
pnpm check                                          # lint, typecheck, build, test, prettier
pnpm openapi                                        # regenerate the API contract and typed client

# Everything in containers
docker compose up --build                           # http://localhost:8080
```

## Where things are explained

| Topic                                              | File                                                               |
| -------------------------------------------------- | ------------------------------------------------------------------ |
| Architecture, request flow, cross-cutting concerns | [`docs/architecture.md`](docs/architecture.md)                     |
| Adding a feature, step by step                     | [`docs/guide/adding-a-feature.md`](docs/guide/adding-a-feature.md) |
| First steps, trimming optional parts | [`docs/guide/first-steps.md`](docs/guide/first-steps.md) |
| Removing the Notes example | [`docs/guide/removing-notes.md`](docs/guide/removing-notes.md) |
| Docker: the stack, configuration, troubleshooting | [`docs/guide/docker.md`](docs/guide/docker.md) |
| CI/CD: workflows, runners, deploying | [`docs/guide/ci-cd.md`](docs/guide/ci-cd.md) |
| Migrations                                         | [`docs/guide/migration-safety.md`](docs/guide/migration-safety.md) |
| API specifics                                      | [`apps/api/AGENTS.md`](apps/api/AGENTS.md)                         |
| Admin panel specifics                              | [`apps/admin/AGENTS.md`](apps/admin/AGENTS.md)                     |
| Decisions and their reasons                        | [`docs/adr/`](docs/adr/)                                           |

## Agent tooling

- **Commands** (`.claude/commands/`): `/feature`, `/migration`, `/review`, `/commit`, `/test`, `/remove-notes`. They are plain
  Markdown procedures; an agent without slash commands can read and follow the file.
- **Hooks** (`scripts/ai-hooks/`, registered in `.claude/settings.json`): block writes to secret files, block
  destructive shell, git and database commands, build and test before a commit, and format each written file.
  They are plain Node scripts reading the tool call on stdin; wire them into any agent that supports hooks.
  Their tests: `pnpm test:hooks`. Never weaken a hook to get a command through.
- **MCP** (`.mcp.json.example`): read-only PostgreSQL and GitHub. Copy to `.mcp.json` (ignored by git) and supply
  credentials through the environment.
