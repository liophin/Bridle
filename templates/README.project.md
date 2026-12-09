# Bridle

.NET 10 API and React admin panel, set up for working with coding agents.

## Run it

```bash
docker compose up --build
```

Open http://localhost:8080 and sign in as `admin@example.com` / `ChangeMe123!`. These are the development values
from `deploy/.env.example`: copy it to `deploy/.env` and change them before the stack runs anywhere but your machine.

## Develop

You need the .NET 10 SDK, Node 24+ with pnpm (`corepack enable`) and Docker.

```bash
pnpm install
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.dev.yml up -d postgres redis
dotnet run --project apps/api/src/Bridle.Api   # API on :5080; migrates and seeds in Development
pnpm dev                                        # admin on :5173
```

```bash
dotnet test --solution apps/api/Bridle.slnx    # integration tests use Testcontainers (Docker)
pnpm check                                      # lint, typecheck, build, test, prettier
pnpm openapi                                    # after changing an endpoint or DTO
```

## First steps

Work through [docs/guide/first-steps.md](docs/guide/first-steps.md): replace the development secrets, run the
stack, build your first feature, then remove the Notes example ([removing-notes.md](docs/guide/removing-notes.md)).
The same page lists the optional parts (Redis, e2e, image publishing, MCP) and how to drop each one.

## Working with agents

Start with [AGENTS.md](AGENTS.md). Notes is the reference module; `/feature` builds new features in its shape,
and [docs/guide/adding-a-feature.md](docs/guide/adding-a-feature.md) explains the same steps for people.

## Documentation

- [Architecture](docs/architecture.md)
- [Rules](docs/guide/rules.md), [AI boundaries](docs/guide/ai-boundaries.md), [Working safely](docs/guide/ai-safety.md)
- [Docker](docs/guide/docker.md), [CI/CD](docs/guide/ci-cd.md), [Migrations](docs/guide/migration-safety.md), [MCP servers](docs/guide/mcp.md)
- [Decisions](docs/adr/)
