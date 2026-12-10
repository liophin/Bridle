# Bridle

[![ci](https://github.com/liophin/Bridle/actions/workflows/ci.yml/badge.svg)](https://github.com/liophin/Bridle/actions/workflows/ci.yml)
[![security](https://github.com/liophin/Bridle/actions/workflows/security.yml/badge.svg)](https://github.com/liophin/Bridle/actions/workflows/security.yml)
[![license: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**Reins for AI-built .NET apps.**

Bridle is a production-ready .NET 10 + React starter designed for coding agents like Claude Code and Codex. The
code is laid out so an agent can follow its patterns, the rules are written down where agents read them, and
hooks stop the mistakes agents tend to make.

![A /feature run in a project generated from the template: plan, files, migration, passing tests](docs/assets/feature.gif)

<sub>`/feature products with a name, price and stock` in a fresh `dotnet new bridle -n Shop` project: a real session, sped up.</sub>

## Why it is AI-ready

Agents do well when the next step is a copy of the last one, and when they cannot do the dangerous thing by
accident. Bridle gives them both:

- **One reference module.** Notes is complete from database table to screen: entity, command, validator,
  endpoint, typed client, page and tests. `/feature` builds the next feature by copying its shape file by file.
- **Rules agents actually read.** `AGENTS.md` is the entry point for any tool; `CLAUDE.md` imports it. Numbered
  rules, hard limits and a verification standard live in `docs/guide/`.
- **Guardrails that run, not just advice.** Hooks block writes to secret files and destructive shell, git and
  database commands. They build and test before an agent's commit and format every file it writes. All four are
  tested.
- **Conventions are tests.** Architecture tests fail when a layer reaches outward, a handler is not sealed, or an
  endpoint does not declare who may call it.
- **A contract the compiler checks.** The admin panel's API client is generated from the OpenAPI document, and
  CI fails when the two drift.
- **Commands for the routine:** `/feature`, `/migration`, `/review`, `/commit`, `/test`, and `/remove-notes`
  once your first feature can take over as the example.

## The admin panel

![Signing in, writing a note and searching in the Bridle admin panel](docs/assets/demo.gif)

## Up and running in 60 seconds

You need Docker and the .NET 10 SDK.

```bash
git clone https://github.com/liophin/Bridle
dotnet new install ./Bridle
dotnet new bridle -n Acme
cd Acme
docker compose up --build
```

Open http://localhost:8080 and sign in as `admin@example.com` / `ChangeMe123!` (the development defaults in
`deploy/.env.example`; change them before the stack leaves your machine).

`dotnet new bridle -n Acme` renames everything: namespaces, projects, npm packages, Docker images, cookies and
environment variables. If you created your repository with GitHub's **Use this template** instead, run
`node scripts/rename.mjs Acme` once (this needs Node).

A NuGet package (`dotnet new install Bridle.Templates`) is planned; until it is published, install from the clone
as above. [docs/guide/docker.md](docs/guide/docker.md) covers the stack, its settings and common problems.

### Working on the code

You also need Node 24 or later and pnpm (`corepack enable` installs the version the repository pins).

```bash
pnpm install
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.dev.yml up -d postgres redis
dotnet run --project apps/api/src/Bridle.Api   # API on :5080; migrates and seeds in Development
pnpm dev                                        # admin on :5173, proxies /api to the API
```

`appsettings.Development.json` points at that PostgreSQL with the same development values as `deploy/.env.example`; set
`ConnectionStrings:Redis` to `localhost:6379` there to use Redis as the shared cache layer too.
Every other environment takes its settings from environment variables (`ConnectionStrings__Database`,
`Jwt__SigningKey`, `Bootstrap__AdminEmail`, ...); the API refuses to start without a signing key.

## Architecture

```mermaid
flowchart LR
  subgraph Browser
    UI[Admin panel<br/>React + TanStack Query]
  end
  UI -- "/api (same origin)" --> NGINX[nginx]
  NGINX --> API

  subgraph API[ASP.NET Core API]
    direction TB
    MW[Middleware<br/>correlation id, errors,<br/>auth, rate limiting] --> CTRL[Controller]
    CTRL --> PIPE[MediatR pipeline<br/>logging, validation]
    PIPE --> H[Handler]
  end

  H --> DB[(PostgreSQL<br/>EF Core, soft delete, audit)]
  H <--> CACHE[(HybridCache<br/>memory + Redis)]
  API -. OpenAPI document .-> CLIENT[Generated typed client]
  CLIENT -.-> UI
```

The API is a clean architecture in four projects: **Domain** (entities and invariants) ← **Application** (use
cases as commands and queries) ← **Infrastructure** (EF Core, JWT, caching) ← **Api** (controllers, middleware).
Every response uses one envelope, `{ success, data, error }`, and errors carry a stable code the panel
translates. Details are in [docs/architecture.md](docs/architecture.md).

### What is built in

| Concern | How |
| ------- | --- |
| Authentication | JWT access tokens in memory, rotating refresh tokens in an HttpOnly cookie, reuse detection, security stamp |
| Authorization | `[HasPermission("area.action")]`, roles holding permission sets, a test that every endpoint declares access |
| Users and roles | Screens and endpoints to create users, edit roles and their permissions, deactivate accounts and change passwords; the last administrator cannot be locked out |
| Validation | FluentValidation in the request pipeline, per-field error codes |
| Errors | `Result<T>` from handlers, one exception middleware, one envelope for every response |
| Data | PostgreSQL with EF Core, snake_case schema, migrations, soft delete, automatic audit trail |
| Caching | HybridCache with an in-process layer and Redis behind it |
| Resilience | Standard retry, timeout and circuit-breaker policy on outbound HTTP |
| Operations | Structured JSON logs with correlation ids, `/health`, `/health/ready`, `/version`, rate limiting |
| API docs | OpenAPI document, Scalar UI in development |
| Tests | xUnit v3, Testcontainers PostgreSQL, NetArchTest, Vitest, Playwright |
| Delivery | Docker images, Compose stack, GitHub Actions on hosted or self-hosted runners, gitleaks, Dependabot |

## Repository layout

```
apps/
  api/                      .NET solution
    src/Bridle.Domain       entities, invariants
    src/Bridle.Application  Features/<Area>/{Commands,Queries}/<UseCase>/, pipeline, Result, paging
    src/Bridle.Infrastructure  EF Core, auditing, JWT, password hashing, caching, health checks
    src/Bridle.Api          controllers, middleware, authorization, rate limiting, OpenAPI
    tests/                  unit, integration (Testcontainers), architecture (NetArchTest)
  admin/                    React 19 + Vite + Tailwind admin panel, Playwright e2e
packages/
  api-client/               OpenAPI document + generated types + fetch client with token refresh
  config/                   shared TypeScript and ESLint configuration
deploy/                     Dockerfiles, nginx, docker-compose.yml
scripts/
  ai-hooks/                 agent guardrails and their tests
  openapi.mjs               regenerates the API contract and typed client
docs/
  architecture.md           how a request flows and where each concern lives
  guide/                    rules, AI boundaries, verification, adding a feature, migrations, MCP
  adr/                      architecture decision records
.claude/                    commands, a reviewer agent, hook registration
AGENTS.md, CLAUDE.md        the entry points for agents
```

## Continuous integration

`ci.yml` checks formatting, builds with warnings as errors, runs every test suite against a real PostgreSQL,
lints and type-checks the web workspace, verifies the generated client is current, runs the Compose stack with
Playwright, and publishes images to GHCR from `main`. `security.yml` runs gitleaks over the full history.
`cleanup.yml` prunes pull request caches and old images. To use your own runners, set the repository variable
`BRIDLE_RUNNER` to a label list such as `["self-hosted","linux"]`. How to turn it on, run it on your own
machines, keep the minutes down and deploy the images: [docs/guide/ci-cd.md](docs/guide/ci-cd.md).

In this repository `ci` and `security` run on every push; image publishing is off (it needs the
`BRIDLE_PUBLISH_IMAGES` variable, see the guide).

## Documentation

- [Architecture](docs/architecture.md)
- [First steps and trimming](docs/guide/first-steps.md) · [Adding a feature](docs/guide/adding-a-feature.md) · [Removing the Notes example](docs/guide/removing-notes.md)
- [Rules](docs/guide/rules.md) · [AI boundaries](docs/guide/ai-boundaries.md) · [Working safely](docs/guide/ai-safety.md)
- [Docker](docs/guide/docker.md) · [CI/CD](docs/guide/ci-cd.md) · [Migrations](docs/guide/migration-safety.md) · [MCP servers](docs/guide/mcp.md)
- [Decisions](docs/adr/)
- [Contributing](CONTRIBUTING.md)

## License

[MIT](LICENSE)
