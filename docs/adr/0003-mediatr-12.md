# ADR 0003: MediatR pinned to 12.x

- **Status:** accepted

## Context

Use cases are dispatched through a mediator so that cross-cutting behaviour (logging, validation) wraps every
request in one place. MediatR 13 and later ship under a commercial licence; 12.x is Apache-2.0.

## Decision

Pin `MediatR` to 12.4.1 in `Directory.Packages.props`, and tell Dependabot to ignore 13+. Use only the core
request/handler/pipeline API, so a later switch (to another mediator or plain handler interfaces) touches
registration and the behaviours, not the handlers' logic.

## Consequences

- No licence cost or key for anyone using the template.
- Security fixes for 12.x must be watched for manually. The surface used is small and stable.
- The same reasoning keeps assertions on Shouldly and mocking on NSubstitute instead of the now commercially
  licensed alternatives.
