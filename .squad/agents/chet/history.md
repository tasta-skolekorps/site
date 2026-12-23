# Chet — History

## Core Context

- **Role:** Frontend Developer
- **Joined:** 2026-12-16

## Project Context

- **Owner:** Leif Bjarte Johansson
- **Project:** site — the website for TSK 2027 with all components
- **Stack (requested):** ASP.NET Core minimal REST APIs, React + TypeScript, Azure Storage for files, cheapest viable data store, .NET Aspire for local + deployment IaC, GitHub Actions
- **Architecture (requested):** separate API and frontend folders; vertical slices / feature folders; components + services with dependency injection; WebApplicationFactory integration tests; Playwright E2E tests; tests run as PR checks; features specified as GitHub issues linked to PRs
- **Created:** 2026-12-16

## Learnings

<!-- Append new learnings below -->

### 2026-12-23: `web/` scaffold (#1)

- `eslint-plugin-jsx-a11y` 6.10.2 does not support ESLint 10, so there is no accessibility linting yet.
- `web/.gitattributes` forces LF so the Prettier check passes on a Windows clone.
- TypeScript is held at `~5.9` for `openapi-typescript`.
