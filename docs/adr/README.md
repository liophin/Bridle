# Architecture decision records

A decision that affects more than one feature is recorded here before it is implemented: the context, the decision
and its consequences, in a page or less. Number them in order; never renumber or delete one. A reversed decision
gets a new record, and the old one's status becomes "superseded by ADR NNNN".

| ADR | Decision |
| --- | -------- |
| [0001](0001-monorepo-layout.md) | One repository for the API, the panel and the tooling |
| [0002](0002-result-and-envelope.md) | Handlers return `Result`, every response uses one envelope |
| [0003](0003-mediatr-12.md) | MediatR pinned to 12.x |
| [0004](0004-same-origin-sessions.md) | Same-origin calls, access token in memory, refresh token in a cookie |
| [0005](0005-generated-client.md) | The frontend client is generated from the OpenAPI document |
