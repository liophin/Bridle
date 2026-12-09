# ADR 0002: Handlers return Result, every response uses one envelope

- **Status:** accepted

## Context

Exceptions as control flow hide which failures a use case can produce, and a mix of response shapes (raw DTOs,
ProblemDetails, framework errors) makes every client branch on the shape before it can branch on the meaning.

## Decision

- Handlers return `Result<T>`: a value or an `Error(code, message, type)`. Expected failures are values.
- Every response, from a controller, the exception middleware, the authorization layer, the rate limiter or an
  unknown route, is `{ success, data, error }`. `error.code` is a stable, dotted contract (`notes.not_found`,
  `validation.failed`); `error.details` carries per-field codes for validation.
- Messages are English and meant for logs; clients translate by code.

## Consequences

- A client handles one shape, and the generated types describe it.
- Error codes are public API: renaming one is a breaking change.
- RFC 9457 ProblemDetails is not used. A project that must expose it can add a mapping at the edge.
