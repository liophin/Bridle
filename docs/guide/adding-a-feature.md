# Adding a feature

Every feature in Bridle has the same shape as **Notes**, the reference module. This guide follows one request
through that shape; `/feature` turns it into a procedure for an agent. The running example adds **Projects**
(a name, an optional description, a status).

## 0. Decide the names

| Thing                          | Notes                                       | Projects                                        |
| ------------------------------ | ------------------------------------------- | ----------------------------------------------- |
| Entity                         | `Note`                                      | `Project`                                       |
| Feature folder (API and admin) | `Notes` / `notes`                           | `Projects` / `projects`                         |
| Route                          | `/api/notes`                                | `/api/projects`                                 |
| Permissions                    | `notes.read`, `notes.write`, `notes.delete` | `projects.read`, ...                            |
| Error codes                    | `notes.not_found`                           | `projects.not_found`, `projects.duplicate_name` |

## 1. Domain: the entity guards itself

`apps/api/src/Bridle.Domain/Projects/Project.cs`, shaped like `Note.cs`: inherit `AuditableEntity`, private
setters, a private constructor for EF, a static `Create`, and mutators that validate through `Guard`. Length limits
are public constants, so the configuration, the validator and the frontend schema use the same numbers.

Do not add `CreatedAt`, `IsDeleted` or similar: `AuditableEntity` has them and the persistence layer fills them.

## 2. Persistence: configuration and DbSet

- `Infrastructure/Persistence/Configurations/ProjectConfiguration.cs`, like `NoteConfiguration.cs`: key, lengths,
  indexes for what you filter and sort by. A unique index on live rows uses `.HasFilter("is_deleted = false")`.
- Add `DbSet<Project> Projects` to `IApplicationDbContext` and `AppDbContext`.

The soft-delete filter applies automatically to every `AuditableEntity`.

## 3. Permissions

Add a nested class to `Application/Common/Authorization/Permissions.cs`:

```csharp
public static class Projects
{
    public const string Read = "projects.read";
    public const string Write = "projects.write";
    public const string Delete = "projects.delete";
}
```

`Permissions.All` picks them up by reflection, and the Administrator role receives them on the next start.

## 4. Application: one folder per use case

```
Features/Projects/
  ProjectDto.cs                 record + Projection expression + From(entity)
  ProjectErrors.cs              every Error the feature returns
  ProjectCache.cs               cache keys (only if reads are cached)
  Commands/CreateProject/       CreateProjectCommand, ...Handler, ...Validator
  Commands/UpdateProject/
  Commands/DeleteProject/
  Queries/GetProject/
  Queries/ListProjects/
```

- Handlers return `Result<T>`. `return dto;` on success, `return ProjectErrors.NotFound;` on an expected failure.
- A uniqueness rule is checked in the handler (`AnyAsync`) and returned as a `Conflict` error; the unique index is
  the backstop for two requests racing, answered as 409 by the exception middleware.
- Lists: `PageRequest.Create(...)`, filter, `CountAsync`, order with a stable last key, `Skip/Take`,
  `Select(ProjectDto.Projection)`. See `ListNotesQueryHandler`.
- If a read is cached (`GetNoteQueryHandler`), every command that changes the row removes its key.

## 5. API: a thin controller

`Api/Controllers/ProjectsController.cs`, like `NotesController.cs`: inherit `ApiControllerBase`, one
`[HasPermission]` per action, bind, send, `Respond(...)` / `RespondCreated(...)` / `RespondNoContent(...)`.
Declare `[ProducesResponseType<ApiResponse<object>>(404)]` on actions that can return not found, so the client
knows about it.

## 6. Tests

- Unit (`tests/Bridle.UnitTests/Projects/`): entity rules and validators.
- Integration (`tests/Bridle.IntegrationTests/Projects/`): the HTTP contract on a real database. Copy the outline
  of `NotesTests.cs`: create and read back, validation codes, not found, update, soft delete with audit entries,
  paging and search, anonymous 401, and a role without the permission getting 403.
- The architecture tests already cover the new code: naming, sealing, layering, declared access.

## 7. Migration

Ask for it (`/migration AddProjects`), read the generated `Up` and `Down`, and run the tests: they apply every
migration to a fresh database.

## 8. Contract

```bash
pnpm openapi
```

regenerates `packages/api-client/openapi/openapi.json` and `src/schema.gen.ts`. Add shortcuts for the new DTOs to
`packages/api-client/src/index.ts`. CI fails if you forget.

## 9. Admin screens

```
apps/admin/src/features/projects/
  projects-api.ts          keys, queryOptions, useSaveProject, useDeleteProject
  projects-params.ts       list state in the URL
  project-form.ts          zod schema with the API's limits
  ProjectsPage.tsx         list, search, filter, sort, pagination, empty and error states
  ProjectDialog.tsx        create and edit, maps API field errors onto inputs
  DeleteProjectDialog.tsx
  __tests__/
```

Then: a lazy route in `App.tsx`, one line in the `navigation` array in `components/navigation.ts`, and a message for each new
error code in `lib/messages.ts`. Check the screens at 390 px and 1440 px.

## 10. Verify

```bash
dotnet build apps/api/Bridle.slnx && dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
pnpm check && pnpm openapi:check
```
