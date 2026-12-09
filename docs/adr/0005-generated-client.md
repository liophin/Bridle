# ADR 0005: The frontend client is generated from the API's OpenAPI document

- **Status:** accepted

## Context

Hand-written client types drift from the API silently, and an agent changing an endpoint has no signal that the
panel broke until it runs.

## Decision

- The API writes its OpenAPI document at build time (`Microsoft.Extensions.ApiDescription.Server`, only when asked).
- `openapi-typescript` turns it into `packages/api-client/src/schema.gen.ts`; `openapi-fetch` uses those types, so a
  wrong path, parameter or body is a compile error.
- `pnpm openapi` regenerates both files; CI's `contract` job regenerates them and fails on any difference.
- The document is kept precise: success responses are declared, JSON numbers are strict (no `integer | string`),
  and line endings are normalised so Windows and Linux produce the same bytes.

## Consequences

- Backend changes that affect the contract are visible in the diff and break the frontend build where they matter.
- Contributors run `pnpm openapi` after changing an endpoint or DTO.
