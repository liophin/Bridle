# ADR 0001: One repository for the API, the panel and the tooling

- **Status:** accepted

## Context

A feature in Bridle spans an entity, a use case, an endpoint, a typed client and a screen. Coding agents work best
when they can see all of it, change it in one pass, and verify it with one set of commands.

## Decision

One repository: `apps/api` (a .NET solution), `apps/admin` and `packages/*` (a pnpm workspace orchestrated with
Turborepo), `deploy/`, `scripts/` and `docs/` at the root. The .NET and Node toolchains stay separate; the generated
OpenAPI document is the only bridge between them.

## Consequences

- A feature is one branch and one review, and CI can prove the client matches the API in the same run.
- Agents get one `AGENTS.md`, one set of rules and one hook configuration.
- Contributors need both the .NET SDK and Node with pnpm. Docker covers running the stack without either.
