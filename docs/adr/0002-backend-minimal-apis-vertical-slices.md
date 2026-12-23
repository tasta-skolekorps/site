# ADR-0002: Backend – ASP.NET Core minimal APIs with vertical slices and DI

Status: Proposed · Date: 2026-12-16

## Context

User requirements: ASP.NET Core minimal REST APIs, vertical slicing / feature folders, components and services with dependency injection. The site combines several loosely related features (pages, media, Tilsynsvakt, Flaskeinnsamling, Spond, social). The sibling repos already use .NET 10 minimal APIs successfully.

## Decision

- .NET 11 (Leif, 2026-12-23), minimal APIs, one folder per feature under `api/src/Tsk.Site.Api/Features/`, each exposing `AddXxxFeature()` and `MapXxxEndpoints()`.
- Inside a feature: thin endpoint handlers → services (business rules) → stores (persistence) – all wired by constructor DI against interfaces.
- Shared technical code in `Infrastructure/`; no shared "business" layer.
- ProblemDetails with stable error `code`, .NET 11 built-in validation, OpenAPI document as the frontend contract.
- **One deployable API** (modular monolith), not microservices.

## Alternatives

- **Controllers (MVC)** – more ceremony, not requested.
- **Layered architecture (Controllers/Services/Repositories folders)** – scatters a feature over many folders; harder for volunteers to find code.
- **One service per feature (microservices)** – multiplies ACA apps, cold starts and deployments; no benefit at this scale.
- **MediatR/CQRS library** – extra indirection and (now) a commercial licence for MediatR; plain services are enough.

## Consequences

- Features can be ported from tilsynsvakt/flaskeinnsamling nearly as-is into their own folders.
- Boundary discipline is by convention; reviewers enforce "no cross-feature store access". A later architecture test (e.g. NetArchTest) can automate it.
