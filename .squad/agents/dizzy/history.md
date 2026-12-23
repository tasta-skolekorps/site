# Dizzy — History

## Core Context

- **Role:** Backend Developer
- **Joined:** 2026-12-16

## Project Context

- **Owner:** Leif Bjarte Johansson
- **Project:** site — the website for TSK 2027 with all components
- **Stack (requested):** ASP.NET Core minimal REST APIs, React + TypeScript, Azure Storage for files, cheapest viable data store, .NET Aspire for local + deployment IaC, GitHub Actions
- **Architecture (requested):** separate API and frontend folders; vertical slices / feature folders; components + services with dependency injection; WebApplicationFactory integration tests; Playwright E2E tests; tests run as PR checks; features specified as GitHub issues linked to PRs
- **Created:** 2026-12-16

## Learnings

<!-- Append new learnings below -->

### 2026-12-23: Repo scaffold (#1)

- Aspire 17.0.2 brings in `YamlDotNet` 18.1.0 (advisory GHSA-r5w3-c3gf-w53h), which fails restore under warnings-as-errors. It is pinned to 18.1.2 through central transitive pinning; drop the pin once Aspire ships a fixed version.
- Test projects use `xunit.v3.mtp-off`: plain `xunit.v3` 4.x runs on Microsoft.Testing.Platform, which rejects the VSTest `dotnet test` path and fails a project with no tests.
- `TargetFramework`, nullable and analyzer settings live in `Directory.Build.props`; new projects should not repeat them.
