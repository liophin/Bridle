# Lessons

What has gone wrong in this codebase, and the rule each mistake produced. Agents read this before working, so a
mistake is made once. Keep it short: at most 20 entries; move older ones to `docs/guide/archive/lessons.md`.

Format, newest first:

```markdown
## L-01: <the rule, as an instruction>

- **What happened:** one or two sentences.
- **Root cause:** why it was possible.
- **How to apply:** what to do differently, and where it is enforced (a test, a hook, a rule number).
```

## L-01: Build-time OpenAPI generation runs Program.cs without configuration

- **What happened:** generating the OpenAPI document failed because start-up validated the JWT key and seeded
  the database.
- **Root cause:** the generator boots the host to read endpoint metadata, with no environment behind it.
- **How to apply:** start-up work that needs configuration or a database is skipped when the entry assembly is
  `GetDocument.Insider` (see `Program.cs`). Keep new start-up work behind the same check.
