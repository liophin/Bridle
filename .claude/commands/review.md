---
description: Review the current changes against the project rules and report findings by severity
argument-hint: [base ref, default the merge base with main]
---

Review the changes on this branch. The base is `$ARGUMENTS` if given, otherwise the merge base with `main`
(`git merge-base HEAD main`); include uncommitted work (`git diff <base>` plus `git status`).

Read the diff, then read the surrounding code it depends on: a finding about a handler needs the entity and the
controller too. Delegate to the `reviewer` agent when the diff spans more than a few files, and check what it
returns before you repeat it.

Look at each angle and only report what you can point to with a file and line:

1. **Correctness**: logic errors, unhandled cases, wrong `ErrorType`, missing awaits, an off-by-one in paging,
   a query that can return deleted rows (`IgnoreQueryFilters` without a reason).
2. **Security**: an endpoint without `[HasPermission]`/`[Authorize]`/`[AllowAnonymous]`; the acting user taken from
   the body or route instead of `ICurrentUser`; secrets, tokens or personal data in logs, responses or the repo;
   input that reaches SQL, HTML or a shell unvalidated.
3. **Architecture**: a dependency pointing outward (Application using Infrastructure, a controller using the
   DbContext), business logic in a controller, a new abstraction where the Notes pattern already fits.
4. **Data**: N+1 queries, an unbounded list, a missing index for a new filter or sort, a hard delete, a schema
   change without a migration, a migration that loses data.
5. **API contract**: a renamed or removed field or error code (breaking for clients), `openapi.json` not
   regenerated, a new error code with no entry in `apps/admin/src/lib/messages.ts`.
6. **Frontend**: fetching outside a feature's `*-api.ts`, server data copied into state, `any`, `enum`,
   a layout that breaks at 390 px, a control without an accessible name, touch targets under 44 px.
7. **Tests**: behaviour without a test, a test that cannot fail, a test that depends on another's data.

Report:

- A verdict first: **ready**, **ready after small fixes**, or **needs changes**.
- Then findings ordered by severity (**blocker**, **should fix**, **nit**), each with `file:line`, what is wrong,
  why it matters, and the fix.
- Then what you checked and found fine, in one or two lines.

Do not edit files during a review unless the developer asks you to apply the fixes.
