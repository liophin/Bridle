# ADR 0004: Same-origin API calls, access token in memory, refresh token in a cookie

- **Status:** accepted

## Context

A browser session needs a credential that survives a reload without being readable by injected script, and the
panel and the API should not need a CORS policy to talk to each other.

## Decision

- The panel calls relative `/api` paths. Vite's proxy (development) and nginx (containers) forward them, so every
  call is same-origin.
- The short-lived access token is returned in the response body and kept in memory only.
- The refresh token is an `HttpOnly; Secure; SameSite=Strict` cookie scoped to `/api/auth`, rotated on every use,
  stored hashed, with reuse detection per token family.
- Tabs coordinate refreshes through a `localStorage` lock, so two tabs never present the same token.

## Consequences

- No token in `localStorage`, no CORS configuration, and the cookie never travels to other endpoints.
- A reload costs one refresh request before the first protected call.
- Serving the panel and the API from different origins needs this decision revisited (a CORS policy and
  `SameSite=None` cookies).
