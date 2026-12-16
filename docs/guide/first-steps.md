# First steps after creating a project

## Day one

- [ ] **Rename** (only if you used GitHub's "Use this template"): `node scripts/rename.mjs Acme`, then commit.
      `dotnet new bridle -n Acme` already did this.
- [ ] **Secrets.** Copy `deploy/.env.example` to `deploy/.env` and replace every value. Generate the signing key with
      `openssl rand -base64 48`. The development values in `appsettings.Development.json` are for your machine only.
- [ ] **Run it:** `docker compose up --build`, sign in, create a note. If that works, the whole chain works.
- [ ] **CI.** Push to GitHub. To use your own runners, set the repository variable `BRIDLE_RUNNER` (for example
      `["self-hosted","linux"]`). Set `BRIDLE_PUBLISH_IMAGES=true` to publish images to `ghcr.io/<owner>/bridle-api` and `bridle-admin`.
      Details: [ci-cd.md](ci-cd.md). Docker: [docker.md](docker.md).
- [ ] **Agents.** Read `AGENTS.md`. Add anything specific to your product to `docs/guide/rules.md`.
- [ ] **First feature:** `/feature <what it is>`, or follow `docs/guide/adding-a-feature.md`.
- [ ] **Remove Notes** once your feature exists: `/remove-notes <Feature>` or `docs/guide/removing-notes.md`.

## Trimming what you do not need

Everything below is optional. Each entry says what to delete and what refers to it. Run the checks in
`docs/guide/ai-safety.md` after any removal.

### Redis

The API works without it: HybridCache keeps an in-process cache on each instance. Keep Redis once you run more
than one API instance.

- `deploy/docker-compose.yml`: the `redis` service, `ConnectionStrings__Redis`, and `redis` under `api.depends_on`
- `deploy/docker-compose.dev.yml`: the `redis` entry
- Optional: the `Microsoft.Extensions.Caching.StackExchangeRedis` and `AspNetCore.HealthChecks.Redis` packages, and
  the `if (... RedisConnectionName ...)` block in `Infrastructure/DependencyInjection.cs`

### End-to-end tests (Playwright)

- `apps/admin/e2e/`, `apps/admin/playwright.config.ts`, the `e2e` script and `@playwright/test` in
  `apps/admin/package.json`, the `e2e` task in `turbo.json`
- `.github/workflows/ci.yml`: the `e2e` job, and `e2e` in the `images` job's `needs`

### Publishing images

- `.github/workflows/ci.yml`: the `images` job
- `.github/workflows/cleanup.yml`: the `images` job

### Housekeeping workflows

- `.github/workflows/cleanup.yml` deletes pull request caches and old images. Safe to delete.
- `.github/dependabot.yml` opens dependency updates monthly. Safe to delete, but then update the SHA-pinned actions
  and packages by hand.
- Keep `.github/workflows/security.yml` (secret scanning).

### MCP servers

- `.mcp.json.example` and `docs/guide/mcp.md`, and the MCP line in `AGENTS.md`

### Agent tooling for one tool only

- Not using Claude Code: delete `CLAUDE.md`, `apps/*/CLAUDE.md` and `.claude/`. The hooks in `scripts/ai-hooks/`
  work with any agent that runs commands before and after tool calls; wire them into yours or delete them along
  with `pnpm test:hooks` in `ci.yml`.
- Keep `AGENTS.md` and `docs/guide/` in any case: they are the rules.

### Documentation you will not maintain

- `docs/adr/`: keep the folder for your own decisions, delete the template's records if they do not apply.
- `docs/guide/lessons.md`: empty it and grow it from your own mistakes.

## What not to remove

The architecture tests, the integration tests, `security.yml` and the hooks that block secret writes and
destructive commands are what keep agents on the rails. Removing them makes every later change riskier.
