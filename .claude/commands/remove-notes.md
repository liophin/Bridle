---
description: Remove the Notes reference module once another feature can take its place as the example
argument-hint: <the feature that becomes the new reference, e.g. Projects>
---

Remove the Notes module and make **$ARGUMENTS** the reference feature. Follow `docs/guide/removing-notes.md`; it
is the checklist, this is the procedure.

1. **Check the precondition.** `$ARGUMENTS` must exist end to end: entity, use cases, controller, tests, admin
   screens. If it is missing or incomplete, stop and say so: without it, `/feature` has nothing to copy.
2. **Plan, then stop.** List every file you will delete and every file you will edit (sections 1, 2, 5 and 7 of the
   guide), and the migration you will generate. Say plainly that the migration drops the `notes` table and its data.
   Wait for the developer's approval.
3. **Remove** the module and its wiring, in the guide's order.
4. **Migration:** generate `RemoveNotes` as `/migration` describes and show its `Up`. It must drop `notes` and
   nothing else. Never apply it beyond the local database.
5. **Contract:** `pnpm openapi`, then remove the Notes block from `packages/api-client/src/index.ts`.
6. **Repoint the references** (section 7) at `$ARGUMENTS`, mapping each Notes file to its counterpart.
7. **Verify** with every command in section 6 and show the output. `git grep -n -i "note" -- apps packages`
   should only find unrelated words.
8. **Report** the deleted files, the edited files, the migration, and anything you could not map. Do not commit;
   propose a message such as `refactor: remove the notes reference module`.
