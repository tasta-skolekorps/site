# Louis — History

## Core Context

- **Role:** DevOps Engineer
- **Joined:** 2026-12-16

## Project Context

- **Owner:** Leif Bjarte Johansson
- **Project:** site — the website for TSK 2027 with all components
- **Stack (requested):** ASP.NET Core minimal REST APIs, React + TypeScript, Azure Storage for files, cheapest viable data store, .NET Aspire for local + deployment IaC, GitHub Actions
- **Architecture (requested):** separate API and frontend folders; vertical slices / feature folders; components + services with dependency injection; WebApplicationFactory integration tests; Playwright E2E tests; tests run as PR checks; features specified as GitHub issues linked to PRs
- **Created:** 2026-12-16

## Learnings

<!-- Append new learnings below -->

- 2026-12-23 (#3, part 3a): the build-time OpenAPI generator ignores `OpenApiOptions.OpenApiVersion` and writes 3.2. Set `OpenApiGenerateDocumentsOptions` to `--openapi-version OpenApi3_1` in the API project.
- 2026-12-23 (#34): SWA from Aspire works; the gotchas are recorded in ADR-0009 (spike S2).
- 2026-12-23 (#34): `az.cmd` on Windows breaks on `&`, `|` or parentheses in URLs and `--query`. Fetch JSON and filter in PowerShell. Without the `$filter`, a role-assignment query silently returns everyone's assignments.
- 2026-12-23 (#34): Microsoft Graph calls are blocked by Conditional Access on this machine. Read the object ID from the ARM token's `oid` claim instead of `az ad signed-in-user show`.
