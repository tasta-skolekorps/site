# ADR-0001: Monorepo with separate `api/`, `web/` and `aspire/` folders

Status: Proposed · Date: 2026-12-16

## Context

The user wants separate folders for API and frontend, Aspire for orchestration, and tests for both. One small volunteer team maintains everything; one deploy on merge to `main`.

## Decision

One repository with top-level `api/` (src + tests), `web/` (React app + Playwright tests), `aspire/` (AppHost + ServiceDefaults), `tools/`, `docs/`. One solution file `Tsk.Site.slnx` at the root for the .NET parts. Layout in [architecture.md §2](../architecture.md#2-repository-layout-target).

## Alternatives

- **`src/` + `tests/` (sibling repos' layout)** – familiar, but mixes .NET and JS projects and hides the API/frontend split the user asked for.
- **Separate repos for API and frontend** – independent pipelines, but cross-cutting changes need two PRs and contract drift is easier. Rejected for a small team.

## Consequences

- One PR can change API, client and UI together; OpenAPI drift check keeps them in sync.
- Each folder has its own toolchain (`dotnet` vs `npm`); CI jobs map 1:1 to folders.
