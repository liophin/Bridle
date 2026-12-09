# Rules

Numbered so reviews and commits can cite them ("rule 12"). Each rule says what to do; the reason follows when
it is not obvious. When a rule and the code disagree, the code is wrong or the rule is stale: say which, do not
quietly pick one.

## Working agreement

1. **Plan before touching three or more files.** Present the files, the approach and the risks; wait for approval.
2. **Follow the nearest existing pattern.** Notes is the reference module. A new abstraction needs a reason that
   the existing shape cannot meet, stated in the plan.
3. **Never commit or push without an explicit instruction.** Finish, verify, update the docs, then report
   "ready to commit" with a proposed message (`/commit`).
4. **Evidence before claims.** "Done", "fixed" and "passes" require the command and its output in the same turn
   (`docs/guide/ai-safety.md`).
5. **Code, comments, commit messages and docs are in English.** Talk to the developer in their language.
6. **Keep the diff minimal.** No drive-by refactors, renames or reformatting of code the task does not need.

## Backend structure

7. **Dependencies point inward:** Domain ← Application ← Infrastructure ← Api. The architecture tests enforce it.
8. **One use case, one folder:** `Features/<Area>/{Commands|Queries}/<UseCase>/` holding the request, its handler
   and its validator. Requests end in `Command` or `Query`; handlers and validators are `sealed`.
9. **Controllers are transport only.** Bind, send one request through `ISender`, return `Respond(result)`. No
   data access, no business rules.
10. **Handlers return `Result<T>`.** Expected failures are `Error` values with a stable, dotted code
    (`notes.not_found`); exceptions are for the unexpected.
11. **Error codes are a public contract.** Never rename or reuse one. A new code gets a message in
    `apps/admin/src/lib/messages.ts`.
12. **Validation runs before the handler**, in a FluentValidation validator beside the request. Entities still
    guard their own invariants with `Guard`; the validator gives the client field-level errors.

## Data

13. **Entities protect themselves:** private setters, a static `Create`, mutators that check invariants.
14. **Never assign audit or soft-delete columns.** `AuditingInterceptor` writes them and the audit entry. Delete
    with `DbSet.Remove`; it becomes a soft delete.
15. **Never hard delete and never bypass the soft-delete filter** without a stated reason
    (`IgnoreQueryFilters([QueryFilters.SoftDelete])`).
16. **Every list is paged** through `PageRequest.Create`, ordered by a stable key last, and projected to a DTO.
17. **Delete behaviour is `Restrict`** unless the dependent row has no meaning without its parent.
18. **Timestamps are UTC `DateTimeOffset`** from `TimeProvider`, never `DateTime.Now`.
19. **Schema changes go through migrations generated on request** (`/migration`), reviewed before they are applied.

## Security

20. **Every endpoint declares its access:** one `[HasPermission]`, or `[Authorize]`, or an explicit
    `[AllowAnonymous]`. An architecture test fails otherwise.
21. **The acting user comes from the token** (`ICurrentUser`), never from a route, query string or body.
22. **Nobody grants more than they hold.** A caller may only assign a role, or build or edit one, whose
    permissions are a subset of their own (`PrivilegeGuard.Covers`), and may not manage a user or a role that
    holds permissions they lack. Any new feature that hands out access follows the same check.
23. **Secrets live in the environment.** Committed files hold only obviously fake development values
    (`.env.example`). Never log tokens, passwords or personal data.

## API

24. **Every response uses the envelope** `{ success, data, error }`, including errors from middleware.
25. **No API versioning in URLs.** Evolve additively; a breaking change is a new endpoint and a migration path.
26. **The OpenAPI document and the typed client are regenerated with the backend change** (`pnpm openapi`).
    CI fails when they are stale.

## Frontend

27. **Data access lives in the feature's `*-api.ts`** (query keys, query options, mutations). Components never
    call the client directly and never copy server data into state.
28. **Types come from the generated client.** No hand-written DTOs, no `any`, no TypeScript `enum`.
29. **List state lives in the URL**, so a filtered page survives a reload and can be shared.
30. **Design for 390 px first** and check 1440 px. Touch targets are at least 44 px; every control has an
    accessible name.
31. **Tokens and colours come from `src/index.css`.** No hard-coded colours in components.

## Documentation

32. **Docs describe the code as it is.** Update the guide in the same change that makes it stale.
33. **A cross-cutting decision gets an ADR** in `docs/adr/` before it is implemented.
