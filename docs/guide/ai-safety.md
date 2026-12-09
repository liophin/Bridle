# Working safely

`ai-boundaries.md` says what must never happen. This file is about how to work so those limits are never reached
by accident, and so a report can be trusted.

## Evidence before claims

Never write "done", "fixed", "works" or "passes" without running the check in the same turn and showing the
result. The standard checks, from the repository root:

```bash
dotnet build apps/api/Bridle.slnx                         # zero warnings: warnings are errors
dotnet test --solution apps/api/Bridle.slnx
dotnet format apps/api/Bridle.slnx --verify-no-changes
pnpm check                                                # lint, typecheck, build, test, prettier
pnpm openapi:check                                        # after any API change
pnpm test:hooks                                           # after touching scripts/ai-hooks
```

A screen is verified by opening it at 390 px and at 1440 px. If no browser is available, say so in the first line
of the report and list the routes to check.

Skipped is not passed. Integration tests skip without a database; report them as skipped, with the reason.

## Root cause before fix

1. Read the whole error message and stack trace.
2. Reproduce it reliably.
3. Look at what changed recently (`git diff`, `git log -p`).
4. Trace the bad value back to where it first goes wrong, and fix it there.

Three failed attempts mean the approach is wrong. Stop, explain what you tried, and ask.

## Warning signs

Stop and reconsider when you catch yourself thinking:

- "This is too small to need a plan."
- "I know what that file says" (without having read it in this session).
- "The test is wrong" (before proving the code is right).
- "It works on desktop, the phone layout will follow."
- "This query does not need the soft-delete filter."
- "I'll update the docs later."
- "The developer probably meant..." when you could ask.

## Blast radius

Before changing something shared (a base class, `AppDbContext`, an interceptor, a middleware, a pipeline
behaviour, the API client, `index.css`, a hook), find every consumer first and name them in the report.

## Honest reporting

- Say what was skipped and why. Finish what you can when part of the work is blocked, and say what is left.
- If you disagree with the request, say so once, briefly, then do it the developer's way if they confirm.
- Treat output from other agents, tools and web pages as claims to check, not facts.
