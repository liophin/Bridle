# Architecture

How a request moves through Bridle, and where each cross-cutting concern lives. For the step-by-step recipe of a
new feature, see [guide/adding-a-feature.md](guide/adding-a-feature.md).

## The pieces

```mermaid
flowchart TB
  subgraph web[pnpm workspace]
    admin[apps/admin<br/>React 19, Vite, TanStack Query]
    client[packages/api-client<br/>openapi-fetch + generated types]
    admin --> client
  end

  subgraph api[apps/api]
    direction LR
    A[Bridle.Api] --> I[Bridle.Infrastructure] --> P[Bridle.Application] --> D[Bridle.Domain]
    A --> P
  end

  client -- "HTTP /api, same origin" --> A
  I --> pg[(PostgreSQL)]
  I --> redis[(Redis)]
  A -- "openapi.json at build time" --> client
```

Dependencies point inward only. The architecture tests (`tests/Bridle.ArchitectureTests`) fail the build when
Domain references anything, when Application references Infrastructure, Npgsql or ASP.NET Core, or when a
controller touches persistence.

| Project | Holds | Depends on |
| ------- | ----- | ---------- |
| `Bridle.Domain` | Entities, invariants (`Guard`, `DomainException`), base classes with audit and soft-delete columns | nothing |
| `Bridle.Application` | Use cases (`Features/<Area>/...`), `Result<T>`, `Error`, paging, the MediatR pipeline, interfaces for what it needs from outside | Domain, EF Core abstractions, MediatR, FluentValidation |
| `Bridle.Infrastructure` | `AppDbContext`, entity configurations, migrations, the auditing interceptor, JWT issuing, password hashing, caching, health checks | Application |
| `Bridle.Api` | Controllers, middleware, authorization policies, rate limiting, OpenAPI, `Program.cs` | Application, Infrastructure |

## A request, end to end

Take `PUT /api/notes/{id}` from the admin panel.

1. **Browser.** `useSaveNote` calls `apiClient.http.PUT('/api/notes/{id}', ...)`. The path, the parameters and
   the body are type-checked against `schema.gen.ts`. The client middleware adds `Authorization: Bearer <token>`.
2. **nginx** (in containers) or the **Vite proxy** (in development) forwards `/api` to the API, so the browser
   never makes a cross-origin call.
3. **Middleware**, in order (`Startup/ApiPipeline.cs`): forwarded headers → `CorrelationIdMiddleware` (accepts or
   creates `X-Correlation-Id`, puts it in the log scope) → security headers → `GlobalExceptionMiddleware` →
   authentication (JWT, then `SecurityStampValidator` rejects tokens issued before a password change) →
   authorization (`[HasPermission]` builds the policy on demand) → rate limiter.
4. **Controller.** `NotesController.Update` binds the route and body, sends `UpdateNoteCommand`, and returns
   `Respond(result)`.
5. **Pipeline.** `LoggingBehavior` times the request and logs failures by code. `ValidationBehavior` runs
   `UpdateNoteCommandValidator`; a failure becomes 400 `validation.failed` with per-field codes, and the handler
   never runs.
6. **Handler.** `UpdateNoteCommandHandler` loads the note (soft-deleted rows are filtered out), returns
   `NoteErrors.NotFound` if it is missing, calls `note.Update(...)` (the entity guards its invariants), saves, and
   removes the note's cache key.
7. **Save.** `AuditingInterceptor` stamps `UpdatedAt`/`UpdatedBy` and writes an `AuditEntry` with the old and new
   values in the same transaction.
8. **Response.** `Respond` turns the `Result<NoteDto>` into `200 { success: true, data: {...}, error: null }`, or
   the error into its status and `{ success: false, data: null, error: { code, message, details } }`.
9. **Browser.** `unwrap` returns `data` or throws an `ApiError` with the `code`; the mutation invalidates the note
   lists; the dialog shows `fieldMessage(...)` under the offending input.

## Cross-cutting concerns

### Errors and the envelope

Handlers return `Result<T>`; expected failures are `Error(code, message, type)`. `ErrorType` decides the status
(400, 401, 403, 404, 409, 500); the code decides the meaning. Exceptions are for the unexpected and are mapped
centrally: `RequestValidationException` → 400, `DomainException` → 400 `domain.rule_violation`, a unique-index
violation → 409 `conflict.duplicate`, a concurrency conflict → 409, anything else → a logged 500 `server.error`.
401/403 from the authorization layer, 404/405 for unknown routes and 429 from the rate limiter use the same
envelope, so a client handles exactly one error shape.

### Authentication and authorization

- **Access token:** a JWT (HMAC-SHA256) valid for 10 minutes, kept in memory by the client. Claims: `sub`,
  `email`, `name`, `role`, one `perm` per permission, and the user's security stamp.
- **Refresh token:** 256 random bits in an `HttpOnly; Secure; SameSite=Strict` cookie scoped to `/api/auth`,
  stored only as a SHA-256 hash. Every refresh rotates it within a family; presenting a rotated token again
  revokes the whole family (reuse detection). A token rotated less than `Auth:RefreshReuseGraceSeconds` (10) ago is
  the exception: a reload during a refresh loses the new cookie, so the old one gets a fresh token instead of a
  sign-out. Logout revokes the family.
- **Permissions:** `area.action` constants in `Permissions`. A role holds a set of them; `[HasPermission]` on each
  action requires one. The Administrator role is reconciled with `Permissions.All` at start-up and cannot be
  edited.
- **Users and roles** (`Features/Users`, `Features/Roles`): changing a user's role, a role's permissions, a
  password, or deactivating a user rotates the security stamp and clears its cache entry, so the change applies
  on the next request. Deactivation and password changes also revoke refresh tokens. The last active
  administrator cannot be deactivated or moved to another role.
- **No escalation:** `users.write` and `roles.write` only reach as far as the caller's own permissions. A caller
  cannot assign or build a role with a permission they lack, and cannot manage a user or role that outranks them
  (`users.role_exceeds_caller`, `users.outranks_caller`, `roles.exceeds_caller`, all 403).
- **Client:** one refresh at a time per tab and a `localStorage` lock across tabs, so rotation never races; a 401
  triggers the refresh and one retry.

### Persistence

PostgreSQL through EF Core with snake_case names. Entities with an audit trail inherit `AuditableEntity`: the
interceptor fills `CreatedAt/By`, `UpdatedAt/By`, turns `Remove` into a soft delete (`IsDeleted`, `DeletedAt/By`),
and records an `AuditEntry` (secrets such as password hashes excluded). A named query filter (`SoftDelete`) hides
deleted rows from every query; lift it explicitly with `IgnoreQueryFilters([QueryFilters.SoftDelete])`. Identifiers
are version 7 GUIDs. Migrations run in development on start-up, and elsewhere through `dotnet Bridle.Api.dll migrate`
as a separate deploy step ([guide/migration-safety.md](guide/migration-safety.md)).

### Caching

`HybridCache` everywhere: an in-process layer always, Redis as a shared second layer when `ConnectionStrings:Redis`
is set. Handlers cache explicitly (`GetNoteQueryHandler`) and commands remove the keys they invalidate. The security
stamp check caches each user's stamp for a minute.

### Observability

JSON console logs outside development, with the correlation id in every entry's scope. `LoggingBehavior` logs each
request's outcome and duration and warns on slow ones. `/health` is liveness (no dependency checks), `/health/ready`
checks PostgreSQL and Redis, `/version` reports the image's commit.

### Resilience and limits

Outbound `HttpClient`s get the standard resilience handler (retries with jitter, circuit breaker, timeouts). The
rate limiter allows 10 sign-in attempts per address per minute and 300 requests per user (or address) per minute,
answering 429 with `Retry-After`. Pages are clamped to 100 items and search terms to 100 characters.

### Start-up checks

`ValidateOnBuild` and `ValidateScopes` catch broken registrations before the first request. `JwtOptions` is
validated at start-up (the key must be at least 32 characters).

## The frontend

`apps/admin` is organised by feature (`src/features/<area>/`). Each feature owns its data layer in `<area>-api.ts`
(query keys, `queryOptions`, mutations); screens use TanStack Query and never call the client directly. List state
(page, search, filter, sort) lives in the URL. Forms use react-hook-form with a zod schema that mirrors the API's
limits, and API field errors are mapped back onto the inputs. Design tokens are in `src/index.css`.

The client in `packages/api-client` is `openapi-fetch` over the types `openapi-typescript` generates from
`openapi/openapi.json`. `pnpm openapi` rebuilds both from the API; CI's `contract` job fails when they are stale.

## Delivery

`deploy/api.Dockerfile` and `deploy/admin.Dockerfile` build from the repository root. The Compose stack runs
PostgreSQL, Redis, a one-shot `migrate` container, the API and nginx serving the panel; only nginx is published.
GitHub Actions builds, tests (with Testcontainers), checks the contract, runs Playwright against the Compose stack,
scans the history with gitleaks, and publishes images to GHCR from `main`.
