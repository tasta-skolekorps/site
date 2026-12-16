# Miles — History

## Core Context

- **Role:** Lead / Architect
- **Joined:** 2026-12-16

## Project Context

- **Owner:** Leif Bjarte Johansson
- **Project:** site — the website for TSK 2027 with all components
- **Stack (requested):** ASP.NET Core minimal REST APIs, React + TypeScript, Azure Storage for files, cheapest viable data store, .NET Aspire for local + deployment IaC, GitHub Actions
- **Architecture (requested):** separate API and frontend folders; vertical slices / feature folders; components + services with dependency injection; WebApplicationFactory integration tests; Playwright E2E tests; tests run as PR checks; features specified as GitHub issues linked to PRs
- **Created:** 2026-12-16

## Learnings

<!-- Append new learnings below -->

### 2026-12-16 – Site plan and tech stack docs
- Wrote docs/ (plan, architecture, testing, workflow, 14 ADRs). Docs only, no code.
- Data store: Azure Table Storage (+ Blob) in one storage account; Azurite via Aspire. Sibling repos tilsynsvakt/flaskeinnsamling already use Table Storage + Aspire 13.6 + `aspire deploy` + shared ACR `leifssharedacr` (rg-common).
- SWA Free cannot link a Container App backend (Standard only) -> plan same-site custom domains (www./api.tastaskolekorps.no) + credentialed CORS + SameSite=Lax host-only cookie + custom-header CSRF guard.
- Aspire has no first-party SWA resource (checked source) -> provision via Azure.Provisioning.AppService.StaticSite; PublishAsScheduledAzureContainerAppJob exists for Spond sync.
- Spond: no official API; reuse tilsynsvakt's own C# SpondClient (Olen/Spond is GPL Python, Spond.API C# immature).
- site repo is PRIVATE -> Actions minutes count; CodeQL needs GHAS.
