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

### 2026-12-16 – Folded in Leif's answers (DNS, Spond, social, media, consolidation, Azure)
- DNS: dev team owns it, old site keeps apex/www → pre-launch `ny.` (SWA) + permanent `api.` (ACA); cutover moves only the frontend origin, so the host-only `__Host-` cookie on `api.` survives. SWA Free 2-domain cap: `ny` before, `www`+apex after. Origins are a config list (`Frontend:Origins`).
- Media: nothing public in Blob (`allowBlobPublicAccess=false`); stored media via `/api/media/{id}/content` → 302 to ≤5 min SAS. Only external video (YouTube etc.) is Public. Public pages can't reference stored media.
- Spond (ADR-0010 Accepted): personal admin account, store minimal projection only, writes = Tilsynsvakt events only.
- Social (ADR-0015): embeds + click-to-load; Instagram API (Instagram Login) needs professional account but no FB Page and no App Review for own account (Standard Access) – verified on Meta docs.
- Migration/archive = separate backlog features; Azure sub/region/RG deferred to first deploy – never hardcode them in docs.

### 2026-12-16 – Third round of Leif's answers
- Planning principle: each feature is planned in detail in its issue; plan.md keeps only blocking questions open (5, 10, 11, 15) – the rest are Resolved or Deferred to a named issue.
- ACA now always on (`minReplicas 1`): ≈ USD 4–6/month idle. Rates came from the Azure Retail Prices API (`prices.azure.com/api/retail/prices`), because the pricing page renders prices client-side. Idle vCPU is 1/8 of active; memory costs the same idle or active.
- QuestPDF Community: free under USD 1 M revenue / qualifying non-profits; government/public-sector excluded → note that the band must be its own legal entity.
- Old site is out of scope (DNS switch only); historic content comes from lydenavtasta.no (issue 12). Leif creates the `main` ruleset; add required checks only after `pr.yml` exists.

### 2026-12-23 – Plan accepted, backlog created
- Issues #1–#30 match backlog IDs; epics #37–#44. Phase order: info pages → Tilsynsvakt → Flaskeinnsamling → media → Spond → social.
- Repo uses SHA-256 object format: `actions/checkout` v4 fails on non-push events (heartbeat); the newer pin in `sync-squad-labels.yml` works.
- `issues: labeled` fires squad-heartbeat once per label per issue – bulk labelling costs Actions minutes.
