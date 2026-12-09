---
description: Generate and review an EF Core migration for the current model changes (never applies it to shared databases)
argument-hint: [MigrationName]
---

Generate a migration for the pending model changes. Read `docs/guide/migration-safety.md` first. Stop at the
first step that fails and report it.

1. **What changed.** Run `git diff --stat` and read the changes under `apps/api/src/Bridle.Domain/` and
   `apps/api/src/Bridle.Infrastructure/Persistence/`. Summarise them: new entities, added, removed or renamed
   columns, type or length changes, indexes, relationships, delete behaviour.

2. **Is there anything to generate?**

   ```bash
   dotnet ef migrations has-pending-model-changes --project apps/api/src/Bridle.Infrastructure --startup-project apps/api/src/Bridle.Api
   ```

   If there is nothing pending, say so and stop.

3. **Name.** Use `$ARGUMENTS` if given; otherwise propose a PascalCase name that says what changes
   (`AddProjects`, `AddDueDateToTasks`) and wait for confirmation.

4. **Generate.**

   ```bash
   dotnet ef migrations add <Name> --project apps/api/src/Bridle.Infrastructure --startup-project apps/api/src/Bridle.Api --output-dir Persistence/Migrations
   ```

5. **Review the generated `Up` and `Down`** and report, table by table, what they do. Call out, in the first lines
   of your report, anything that loses data or locks a large table:
   - a dropped table or column, or a rename that EF generated as drop and add;
   - a narrowed type or length, or a nullable column made required without a default;
   - an index created on a table that may be large;
   - a cascade delete (the convention here is `Restrict`).

   A destructive change needs the developer's explicit approval, and usually a two-step migration instead
   (add, backfill, then remove in a later release). Propose that rather than accepting the loss.

6. **Confirm the model is in sync.** Run step 2 again; it must report no pending changes.

7. **Build and test.** `dotnet build apps/api/Bridle.slnx` and `dotnet test --solution apps/api/Bridle.slnx`.
   Integration tests apply every migration to a fresh database, so they prove the migration runs.

8. **Stop.** Do not run `dotnet ef database update` against anything but your local development database, and
   only if the developer asks. Deployed environments are migrated by `dotnet Bridle.Api.dll migrate` in the deploy.

To undo a migration that was generated but never applied anywhere: `dotnet ef migrations remove` with the same
`--project` and `--startup-project` options.
