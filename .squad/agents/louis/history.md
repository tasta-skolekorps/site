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
