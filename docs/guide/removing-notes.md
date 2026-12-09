# Removing the Notes module

Notes is the example every new feature is copied from, so **remove it last, not first**:

1. Build your first real feature from Notes (`/feature`).
2. Point the references at that feature (step 7 below), so `/feature` and the guides have a live example.
3. Then remove Notes, following this page or `/remove-notes`.

Removing it before you have another feature leaves `/feature` and `adding-a-feature.md` without an example, and
the admin panel without a screen.

## 1. API: the module's own files

Delete:

```
apps/api/src/Bridle.Domain/Notes/
apps/api/src/Bridle.Application/Features/Notes/
apps/api/src/Bridle.Infrastructure/Persistence/Configurations/NoteConfiguration.cs
apps/api/src/Bridle.Api/Controllers/NotesController.cs
apps/api/tests/Bridle.UnitTests/Notes/
apps/api/tests/Bridle.IntegrationTests/Notes/
```

## 2. API: where it is wired in

| File | Remove |
| ---- | ------ |
| `Application/Common/Interfaces/IApplicationDbContext.cs` | `DbSet<Note> Notes` and its `using` |
| `Infrastructure/Persistence/AppDbContext.cs` | `public DbSet<Note> Notes` and its `using` |
| `Application/Common/Authorization/Permissions.cs` | the nested `Notes` class |
| `tests/Bridle.UnitTests/Identity/PermissionAuthorizationHandlerTests.cs` | uses `Permissions.Notes.*`; switch to your feature's permissions |

The Administrator role drops the `notes.*` permissions on its own at the next start (it is reconciled with
`Permissions.All`). Other roles keep the codes in their list until you edit them; unknown codes grant nothing.

## 3. Migration

Do not delete the existing `AddNotes` migration: databases that already ran it need the history. Add a new one that
drops the table:

```bash
dotnet ef migrations add RemoveNotes --project apps/api/src/Bridle.Infrastructure --startup-project apps/api/src/Bridle.Api --output-dir Persistence/Migrations
```

Review it: it should drop `notes` and nothing else. This destroys the notes data in every database it runs on;
export it first if anyone wants it. (In a project that has never been deployed, you may instead remove both
migrations and regenerate a fresh `InitialCreate`; never do that once a shared database exists.)

## 4. Contract

```bash
pnpm openapi
```

Then remove the `// Notes (reference module)` block from `packages/api-client/src/index.ts`.

## 5. Admin panel

Delete `apps/admin/src/features/notes/` and `apps/admin/e2e/notes.spec.ts` (write an e2e scenario for your own
feature's main flow instead; CI's e2e job needs at least one). Then:

| File | Change |
| ---- | ------ |
| `src/App.tsx` | remove the `NotesPage` lazy import and its route; point the index route `<Navigate to=...>` at your feature (left at `/notes`, it redirects in a loop). `lazy` stays imported for your feature's route |
| `src/components/AppShell.tsx` | remove the Notes line from `navigation` and the `NotebookPen` icon import |
| `src/auth/LoginPage.tsx` | change the `?? '/notes'` fallback to your feature's route; rewrite or remove the `slice` panel |
| `src/lib/messages.ts` | remove `notes.not_found` |
| `src/lib/__tests__/messages.test.ts` | uses `notes.not_found`; use one of your codes |

## 6. Verify

```bash
git grep -n -i "note" -- apps packages   # see below for what may remain
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
pnpm check
pnpm openapi:check
```

What `git grep` may still find, all harmless: `NotEmpty` and `NotNull` validators, the generated migrations
(`AddNotes`, `RemoveNotes` and the snapshot), and examples in XML and JSDoc comments
(`Result.cs`, `Error.cs`, `errors.ts`, `client.ts`) and in unit tests that use `notes.*` as sample strings. Update
the comments to your feature when you repoint the references.

## 7. Repoint the references

These documents use Notes as the example. Replace it with your feature, file for file:

- `.claude/commands/feature.md`: the "Copies" columns and the opening paragraph
- `docs/guide/adding-a-feature.md`
- `AGENTS.md`, `apps/api/AGENTS.md`, `docs/guide/rules.md` (rule 2), `docs/architecture.md` (the request walkthrough)
- `.claude/agents/reviewer.md`
