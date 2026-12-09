# apps/api

Read the repository root `AGENTS.md` first. This file adds what is specific to the API.

## Layout

```
src/Bridle.Domain          Entities and invariants. No dependencies.
src/Bridle.Application     Use cases: Features/<Area>/{Commands|Queries}/<UseCase>/, Common/ (Result, paging, pipeline)
src/Bridle.Infrastructure  EF Core (PostgreSQL), auditing, JWT, password hashing, HybridCache + Redis, health checks
src/Bridle.Api             Controllers, middleware, auth policies, rate limiting, OpenAPI, Program.cs
tests/Bridle.UnitTests          Entities, validators, pipeline, authorization handler
tests/Bridle.IntegrationTests   The real API over HTTP on a real PostgreSQL (Testcontainers)
tests/Bridle.ArchitectureTests  Layering and conventions (NetArchTest)
```

## The pieces a feature touches

`Domain/<Area>/<Entity>.cs` → `Infrastructure/Persistence/Configurations/<Entity>Configuration.cs` → `DbSet` in
`IApplicationDbContext` and `AppDbContext` → `Permissions.<Area>` → `Features/<Area>/...` →
`Controllers/<Area>Controller.cs` → tests → migration (on request) → `pnpm openapi`.
Notes is the worked example of every step; `docs/guide/adding-a-feature.md` walks through it.

## Conventions worth knowing before you write code

- `Result<T>` converts implicitly from a value and from an `Error`: `return note;` and `return NoteErrors.NotFound;`.
- Validators throw nothing themselves; `ValidationBehavior` turns failures into 400 `validation.failed` with
  per-field codes. Custom codes use `WithErrorCode("validation.<name>")`.
- `DbSet.Remove` is a soft delete. Reads skip deleted rows automatically.
- HybridCache is available everywhere (`HybridCache`); invalidate the key in every command that changes the data.
- Outbound HTTP clients get retries, a circuit breaker and timeouts from `AddStandardResilienceHandler`.
- Program.cs only wires things up; registrations live in `Startup/` and each layer's `DependencyInjection.cs`.

## Before reporting completion

```bash
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
pnpm openapi:check        # when an endpoint, DTO or error response changed
```

Integration tests need Docker (Testcontainers) or `BRIDLE_TEST_POSTGRES`; without either they are skipped, and
a skipped run does not count as passing.
