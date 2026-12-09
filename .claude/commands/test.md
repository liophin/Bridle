---
description: Run the right test suites for the current changes (or a named area) and report the result with evidence
argument-hint: [api | web | unit | integration | architecture | e2e | hooks | all | <filter>]
---

Run tests for: **$ARGUMENTS** (when empty, choose from `git status` and `git diff --name-only main...HEAD`).

| Changed                           | Run                                                                                                        |
| --------------------------------- | ---------------------------------------------------------------------------------------------------------- |
| `apps/api/**`                     | `dotnet test --solution apps/api/Bridle.slnx`                                                              |
| only domain or application rules  | `dotnet test --project apps/api/tests/Bridle.UnitTests`                                                    |
| layering, naming, endpoint access | `dotnet test --project apps/api/tests/Bridle.ArchitectureTests`                                            |
| endpoints, persistence, auth      | `dotnet test --project apps/api/tests/Bridle.IntegrationTests`                                             |
| `apps/admin/**`, `packages/**`    | `pnpm test` (add `--filter @bridle/admin` to narrow)                                                       |
| `scripts/ai-hooks/**`             | `pnpm test:hooks`                                                                                          |
| a user flow across the stack      | `pnpm --filter @bridle/admin e2e` against a running stack (`docker compose up`)                            |
| a filter, e.g. `Notes`            | `dotnet test --project <project> -- --filter-class "*Notes*"`, or `pnpm --filter @bridle/admin test notes` |

Integration tests need PostgreSQL. They start one with Testcontainers when Docker is running; otherwise set
`BRIDLE_TEST_POSTGRES` to a connection string for a local server (a throwaway database is created and removed).
Without either they are **skipped**, and the summary says so. A skipped suite is not a passed suite: report it
as skipped, with the reason.

Report:

- The command(s) you ran and the summary line of each (total, passed, failed, skipped).
- For each failure: the test name, the assertion message, and the first application frame of the stack trace.
  Then the cause, after reading the code under test. Do not "fix" a test to match broken behaviour.
- Anything you could not run, and why.
