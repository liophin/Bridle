# Contributing

Thanks for helping. Bridle is a template, so every change is copied into every project made from it: small,
well-tested changes that keep the patterns consistent are the most valuable kind.

## Setup

You need the .NET 10 SDK, Node 24 with pnpm (`corepack enable`), and Docker for the integration tests and the
Compose stack.

```bash
pnpm install
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
pnpm check
```

Without Docker, set `BRIDLE_TEST_POSTGRES` to a connection string for any PostgreSQL server you can create
databases on; each run creates a throwaway database and removes it.

## Making a change

1. Open an issue first for anything larger than a fix, so the approach can be agreed before the work.
2. Follow the existing patterns: Notes is the reference for anything feature-shaped
   ([adding a feature](docs/guide/adding-a-feature.md)), and [the rules](docs/guide/rules.md) apply to people too.
3. Add or update tests with the change. Integration tests go through HTTP against a real database.
4. Keep the docs true: if you change how something works, change the guide that describes it in the same commit.
   A cross-cutting decision gets an [ADR](docs/adr/).
5. After changing an endpoint, a DTO or an error response, run `pnpm openapi` and commit the regenerated files.
6. If you touch `.template.config/`, `templates/` or anything with the project name in it, generate a project
   (`dotnet pack templates/Bridle.Templates.csproj -o artifacts`, `dotnet new install ...`,
   `dotnet new bridle -n Demo`) and build it.

## Before you open a pull request

```bash
dotnet format apps/api/Bridle.slnx --verify-no-changes
dotnet build apps/api/Bridle.slnx
dotnet test --solution apps/api/Bridle.slnx
pnpm check
pnpm openapi:check
pnpm test:hooks
```

## Commits and pull requests

- Conventional commits: `type(scope): imperative summary`, lowercase, under about 72 characters
  (`feat(notes): add tag filter`, `fix(api): return 409 on duplicate email`).
- A body only when the reason is not obvious: what was wrong and what changed, in a few lines.
- One topic per pull request. Describe what changed and why in a couple of sentences, and how you verified it.

## Reporting a security issue

Please do not open a public issue. Use GitHub's private vulnerability reporting on this repository.
