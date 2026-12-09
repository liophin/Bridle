---
description: Build a feature end to end (entity to screen) by following the Notes reference module
argument-hint: <feature in plain words, e.g. "projects with a name, a status and a due date">
---

Build this feature end to end: **$ARGUMENTS**

Notes is the reference module (or the feature that replaced it, see `docs/guide/removing-notes.md`). Every file you create has a Notes counterpart; open that counterpart before
writing yours and follow it, including its comments, naming and tests. Read `docs/guide/adding-a-feature.md`
first if you have not in this session.

## 1. Plan, then stop

Present, and wait for the developer's approval before writing any file:

- **Names**: entity (singular, PascalCase), feature folder (plural), route (`/api/<plural-kebab>`), permission
  area (`<plural-lower>`), query key root.
- **Fields**: name, C# type, required or optional, maximum length or range, and which ones are searchable and
  sortable. Ask about anything the description leaves open (uniqueness, defaults, who may delete).
- **Error codes** the feature introduces (`<area>.not_found`, `<area>.duplicate_name`, ...).
- **The file list** from step 2, with the Notes file each one copies.
- **Anything that does not fit the Notes shape** (a relation, a file upload, a state machine). Say how you
  would handle it, or that it needs a decision.

## 2. Backend, in this order

| #   | File                                                                                                                                | Copies                                 |
| --- | ----------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------- |
| 1   | `apps/api/src/Bridle.Domain/<Area>/<Entity>.cs`                                                                                     | `Domain/Notes/Note.cs`                 |
| 2   | `apps/api/src/Bridle.Infrastructure/Persistence/Configurations/<Entity>Configuration.cs`                                            | `NoteConfiguration.cs`                 |
| 3   | `DbSet` in `IApplicationDbContext` and `AppDbContext`                                                                               | the `Notes` set                        |
| 4   | Permissions: a nested class in `Application/Common/Authorization/Permissions.cs`                                                    | `Permissions.Notes`                    |
| 5   | `Application/Features/<Area>/<Entity>Dto.cs`, `<Entity>Errors.cs`, and `<Entity>Cache.cs` if reads are cached                       | `NoteDto`, `NoteErrors`, `NoteCache`   |
| 6   | `Commands/Create<Entity>/`, `Commands/Update<Entity>/`, `Commands/Delete<Entity>/` (command, handler, validator)                    | `Features/Notes/Commands/*`            |
| 7   | `Queries/Get<Entity>/`, `Queries/List<Entities>/`                                                                                   | `Features/Notes/Queries/*`             |
| 8   | `apps/api/src/Bridle.Api/Controllers/<Entities>Controller.cs`                                                                       | `NotesController.cs`                   |
| 9   | Unit tests: `tests/Bridle.UnitTests/<Area>/` (entity rules, validators)                                                             | `UnitTests/Notes/NoteTests.cs`         |
| 10  | Integration tests: `tests/Bridle.IntegrationTests/<Area>/` (CRUD, 404, validation, paging, search, permissions, soft delete, audit) | `IntegrationTests/Notes/NotesTests.cs` |

Rules that matter most here (all of them: `docs/guide/rules.md`):

- Entities: private setters, a static `Create`, mutators that guard invariants with `Guard`, inherit
  `AuditableEntity`. Never assign audit or soft-delete columns.
- Handlers return `Result<T>`; expected failures are `Error`s from `<Entity>Errors`, never exceptions.
- Lists go through `PageRequest.Create`, order by a stable key last, and project with the DTO's `Projection`.
- Controllers inherit `ApiControllerBase`, send one request, and declare exactly one `[HasPermission]` per action.
- New error codes get a line in `apps/admin/src/lib/messages.ts`.

## 3. Migration: ask first

Schema changed. Tell the developer and ask whether to generate the migration now. If they agree, follow
`/migration` exactly. Never apply it to any database other than the local development one.

## 4. Contract

```bash
pnpm openapi          # regenerates packages/api-client/openapi/openapi.json and src/schema.gen.ts
```

Add DTO shortcuts for the new types to `packages/api-client/src/index.ts`, as Notes has.

## 5. Frontend

| #   | File                                                                                              | Copies                 |
| --- | ------------------------------------------------------------------------------------------------- | ---------------------- |
| 1   | `apps/admin/src/features/<area>/<area>-api.ts` (keys, query options, mutations)                   | `notes-api.ts`         |
| 2   | `<area>-params.ts` (list state in the URL)                                                        | `notes-params.ts`      |
| 3   | `<entity>-form.ts` (zod schema mirroring the API limits)                                          | `note-form.ts`         |
| 4   | `<Entities>Page.tsx`, `<Entity>Dialog.tsx`, `Delete<Entity>Dialog.tsx`                            | the Notes screens      |
| 5   | A lazy route in `App.tsx` and one line in `components/navigation.ts`, gated by the read permission | Notes                  |
| 6   | Tests in `features/<area>/__tests__/`                                                             | `notes-params.test.ts` |
| 7   | An e2e scenario in `apps/admin/e2e/` when the feature has a main flow                             | `notes.spec.ts`        |

Screens are designed at 390 px first and must work at 1440 px. No fetching in components outside the feature's
`*-api.ts`, no literal API paths, no `any`, no TypeScript `enum`.

## 6. Verify, then report

Run and show the output of each (`docs/guide/ai-safety.md`):

```bash
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
pnpm check
pnpm openapi:check
```

Open the new screens at 390 px and 1440 px. If no browser is available, say so in the first line of the report
and list the routes to check by hand.

Report: what was built, the file list, the error codes and permissions added, whether a migration was generated,
and anything you decided that the developer should confirm. Do not commit; propose a message (`/commit`).
