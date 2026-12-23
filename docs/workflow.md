# Development workflow and CI/CD

Decisions: [ADR-0012 CI/CD](adr/0012-ci-cd-github-actions.md), [ADR-0013 issue-driven development](adr/0013-issue-driven-development.md).

## 1. PR checks

Workflow `.github/workflows/pr.yml` (to be written in Phase 0), trigger: `pull_request` to `main` (+ `workflow_dispatch`). Path filters are **not** used on required jobs (skipped required checks block merging); jobs are fast enough to always run.

| Job | Runner | Steps | Required |
|-----|--------|-------|----------|
| `api` | ubuntu-latest, Azurite service container | checkout → setup-dotnet (from `global.json`) → `dotnet restore` → `dotnet format --verify-no-changes` → `dotnet build -warnaserror` → `dotnet test` (unit, WebApplicationFactory, Azurite contract tests) → publish test summary | ✅ |
| `web` | ubuntu-latest | checkout → setup-node (LTS, npm cache) → `npm ci` → `npm run lint` → `npm run typecheck` → `npm run test` (Vitest) → `npm run build` | ✅ |
| `e2e` | ubuntu-latest, Azurite service container | setup .NET + Node → build API + web → `npx playwright install --with-deps chromium webkit` → `npm run test:e2e` → upload Playwright report on failure | ✅ |
| `apphost` | ubuntu-latest | `dotnet build aspire/Tsk.Site.AppHost` + `aspire publish` dry-run to catch IaC breakage (⚠️ verify the exact CLI command for a no-deploy publish) | ✅ |
| `openapi-drift` | (part of `web`) | regenerate TS client from the API's OpenAPI doc and fail if `web/src/api` changes | ✅ |

Also: `concurrency: pr-${{ github.ref }}` with `cancel-in-progress: true`; Dependabot for NuGet, npm and GitHub Actions (weekly, grouped); CodeQL (free, because the repo is public – ⚠️ support for this repo's SHA-256 object format is unverified; checked in issue 3).

### Branch protection on `main` (ruleset – created by Leif)

**All changes – code and docs – go via PR to `main`; there is no `dev`/`preview` branch** (Leif). Leif creates the ruleset; the dev team only supplies the check names below.

- Require PR, 0–1 approvals (solo maintainer: 0, but require conversation resolution), squash merge only, linear history.
- Required status checks (job names from `pr.yml`): **`api`**, **`web`** (includes `openapi-drift`), **`e2e`**, **`apphost`**. Add them to the ruleset once issue 3 has merged `pr.yml` – a required check that never runs blocks every PR. Until then the ruleset requires a PR only.
- Block force pushes and deletions. Auto-delete head branches.

## 2. Deploy on merge to `main`

Workflow `.github/workflows/deploy.yml`, trigger: `push` to `main` + `workflow_dispatch`. Environment **`production`** (deployment branch policy: `main` only). `concurrency: deploy-production` (no cancel).

1. Re-run fast tests (`dotnet test`, `npm run test`) – guards against merge skew.
2. `azure/login` with **OIDC** (federated credential for `repo:tasta-skolekorps@334118641/site@1499733147:environment:production`), no client secrets. Repos created after 2026-07-15 use this ID-based subject ([GitHub docs](https://docs.github.com/en/actions/reference/security/oidc)); the form without IDs is rejected. Before anything is changed, a guard stops the run if the active subscription or tenant is not the expected one.
3. `aspire deploy` (Aspire CLI, pinned `ASPIRE_VERSION`) – provisions/updates ACA environment, Container App, Storage, role assignments, SWA resource; builds and pushes the API image to the shared registry `leifssharedacr` under repository `tsk-site-api` with a unique tag. Secrets (`MEMBER_PASSWORD`, `ADMIN_PASSWORD`, `SPOND_*`) are passed as Aspire parameters and land as **ACA secrets**.
4. Build `web` with `VITE_API_BASE_URL` set to the API's address and upload `web/dist` to SWA (`Azure/static-web-apps-deploy@v1` with deployment token fetched via `az staticwebapp secrets list`, or SWA CLI). ⚠️ Spike S2.
5. Smoke test: `GET /health` on the API and Playwright `@smoke` against production.
   Steps 4 and 5 take the API and frontend addresses from environment variables: the default Azure hostnames until issue 6 is done, then `api.` and `ny.`, and `www.` after cutover.
6. Job summary: API URL, SWA URL, image tag, commit.

Why `aspire deploy` rather than `azd`: the sibling repos already deploy successfully with `aspire deploy` + OIDC + shared ACR, so we reuse that known-good recipe and identity setup ([ADR-0009](adr/0009-iac-aspire.md)). `azd` remains a fallback.

### Deploy identity (same pattern as flaskeinnsamling `docs/deploy.md`)

- User-assigned managed identity in `rg-common` with a federated credential for the `production` environment. It belongs to this site only and needs no app registration.

> **Placement (decided by Leif 2026-12-23, plan question 14):** a Visual Studio subscription with a monthly credit, the site's own resource group, and the siblings' shared registry. Everything regional, including this identity, goes in the same region as the shared registry, expected Norway East, confirmed in #34. Limits of the subscription: [ADR-0006](adr/0006-hosting-aca-and-swa.md#consequences).

- *Contributor* + *Role Based Access Control Administrator* on `<site resource group>`, the latter constrained to the storage roles the API needs (*Storage Table Data Contributor*, *Storage Blob Data Contributor*, *Storage Blob Delegator*).
- *AcrPush* + constrained RBAC admin (AcrPull only) on `leifssharedacr`; custom *Resource Group Deployment Operator* on `rg-common` (as in the sibling repos).

### Secrets and variables

| Name | Type | Scope |
|------|------|-------|
| `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | secrets – not passwords, but this repo's logs are public and GitHub masks only secrets | environment `production` |
| `AZURE_LOCATION`, `AZURE_RESOURCE_GROUP`, and the registry's name and resource group | variables (location confirmed in #34) | environment `production` |
| `MEMBER_PASSWORD`, `ADMIN_PASSWORD` | secrets – **provided by Leif**; the deploy passes them as Aspire parameters → ACA secrets. Rotate by updating the secret and re-running the deploy (logs everyone out) | environment `production` |
| `SPOND_USERNAME`, `SPOND_PASSWORD` | secrets – personal Spond admin account ([ADR-0010](adr/0010-spond-integration.md)); rotate when the owner changes | environment `production` (Phase 5) |
| `FRONTEND_ORIGINS` (comma-separated; SWA's default hostname until issue 6 is done, pre-launch `https://ny.tastaskolekorps.no`, cutover `ny` + `www`, then `https://www.tastaskolekorps.no`) | variable | environment `production` |

## 3. Issue-driven development

Every change starts as a GitHub issue; every PR closes (or references) an issue.

### Issue types (templates to be added in Phase 0 under `.github/ISSUE_TEMPLATE/`)

| Template | Label | Sections |
|----------|-------|----------|
| Feature | `type:feature` | User story ("Som medlem vil jeg … slik at …"), role(s), acceptance criteria (checkboxes, Given/When/Then), API endpoints affected, UI screens, tests required (integration/E2E), privacy notes, out of scope |
| Bug | `type:bug` | Steps to reproduce, expected, actual, role, browser/device, screenshot |
| Spike | `type:spike` | Question to answer, time box, deliverable (ADR update / doc), decision needed from |
| Epic | `type:epic` | Goal, sub-issues checklist (GitHub sub-issues), exit criteria |
| Chore/Docs | `type:chore` / `type:docs` | What and why |

### Labels (reuse existing ones in the repo)

- Type: `type:feature`, `type:bug`, `type:spike`, `type:chore`, `type:docs`, `type:epic`.
- Priority: `priority:p0` (blocking), `priority:p1` (now), `priority:p2` (next).
- Decision: `go:yes`, `go:no`, `go:needs-research`.
- Area/feature labels (created with the backlog): `area:api`, `area:web`, `area:infra`, `area:ci`, `feature:pages`, `feature:media`, `feature:tilsynsvakt`, `feature:flaskeinnsamling`, `feature:spond`, `feature:social`, `feature:auth`.
- Milestones = roadmap phases (`Phase 0 – Foundations` … `Phase 7 – Decommission`).

### Branches, commits, PRs

- Branch: `<type>/<issue-number>-<short-slug>`, e.g. `feature/23-member-login`, `fix/41-swap-accept-409`, `spike/7-swa-provisioning`.
- Commits: English, imperative ("Add member login endpoint"). Conventional Commits prefixes optional.
- PR title: same as the issue title; PR body starts with **`Closes #N`** (or `Refs #N` for partial work) so the issue is linked and auto-closed on merge.
- PR template (Phase 0): Summary, `Closes #`, screenshots for UI, test evidence (which tests added), checklist (docs updated, no secrets, Norwegian UI texts reviewed, privacy rules respected).
- Squash merge → deploy. Small PRs (one issue each). No direct pushes to `main`, including docs.

## 4. Definition of done

- Acceptance criteria met; integration tests for every new endpoint; E2E for every new user journey.
- PR checks green; deployed to production and smoke-tested.
- Docs/ADRs updated when a decision changed.

## 5. Proposed initial backlog

Created as GitHub issues on 2026-12-23; the issues are the source of truth from now on. IDs 1–30 match their issue numbers; other IDs show the issue number. Epics list their sub-issues. Each feature is planned in detail when implementation starts (in its issue).

| ID | Title | Type | Phase | Depends on |
|----|-------|------|-------|-----------|
| E0 (#37) | Foundations | epic | 0 | – |
| S1 (#33) | Spike: DNS records for pre-launch `ny`/`api` (dev team) (part A) and cookie behaviour on `ny.`→`api.` in Safari/Chrome/Firefox (part B) | spike | 0 | part A: –; part B: 6, 7 |
| S2 (#34) | Spike: provision Static Web Apps (Free) from the Aspire AppHost and deploy `web/dist` from Actions | spike | 0 | – |
| S3 (#35) | Spike: WYSIWYG editor choice (TipTap vs Lexical) + HTML sanitising rules | spike | 1 | – |
| S4 (#36) | Spike: Playwright stack startup in CI (webServer vs Aspire.Hosting.Testing) | spike | 0 | 1 |
| 1 | Scaffold repo: `api/`, `web/`, `aspire/`, solution, central packages, `global.json` | chore | 0 | – |
| 2 | Aspire AppHost: Azurite (Tables+Blobs), API, Vite web, ServiceDefaults | feature | 0 | 1 |
| 3 | PR checks workflow (`api`, `web`, `e2e`, `apphost`); hand the check names to Leif for the `main` ruleset | chore | 0 | 1 |
| 4 | Issue templates, PR template, labels, milestones | chore | 0 | – |
| 5 | Deploy workflow: Azure setup, OIDC, `aspire deploy` to ACA, SWA upload, smoke test | feature | 0 | 2, S2 |
| 6 | Pre-launch custom domains + managed certificates (`ny` on SWA, `api` on ACA) with `noindex` on `ny` | chore | 0 | 5, S1 part A |
| 7 | Auth: Member/Admin login, logout, `me`, policies, rate limit, CSRF header, Data Protection in Blob | feature | 0 | 2 |
| 8 | Frontend shell: layout, navigation, login UI, services DI context, generated API client | feature | 0 | 7 |
| E1 (#38) | Info pages + WYSIWYG | epic | 1 | E0 |
| 9 | Pages API: CRUD, publish, visibility, revisions (Table + Blob) | feature | 1 | 7 |
| 10 | Page rendering + menu (public/member) | feature | 1 | 9, 8 |
| 11 | Admin WYSIWYG editor with sanitising | feature | 1 | 9, S3 |
| 12 | Import historic content from **lydenavtasta.no** (one-time scrape/import into pages; details planned in the issue) | chore | 1 | 11 |
| C1 (#32) | **Cutover:** `www` (+ apex) → SWA – lower TTLs, SWA custom-domain validation + TLS, `FRONTEND_ORIGINS` update, apex → `www` 301, remove `noindex`, smoke test, rollback plan; no other action on the old site ([ADR-0007](adr/0007-frontend-api-communication-and-cookies.md)) | chore | 1 (timing decided in the issue) | 6, 12 |
| E2 (#39) | Media library | epic | 4 | E0 |
| 13 | Media API: albums, SAS upload, thumbnails, Member/Admin visibility, `/content` auth check → short-lived SAS redirect, external-video items (only Public media), no public containers | feature | 4 | 7 |
| 14 | Media gallery UI + insert image in editor | feature | 4 | 13, 11 |
| E3 (#40) | Tilsynsvakt | epic | 2 | E0 |
| 15 | Tilsynsvakt API: guards, shifts, swaps, sign-off, calendar rules (port + tests) | feature | 2 | 7 |
| 16 | Tilsynsvakt UI: plan, roster, sign-up, swap, checklist, contacts (no offline/PWA) | feature | 2 | 15, 8 |
| 17 | Tilsynsvakt admin UI: guards and duties | feature | 2 | 15 |
| 18 | Migrate Tilsynsvakt data (tool in `tools/`, JSON backup, dry-run, verification report) | feature | 2 | 15 |
| E4 (#41) | Flaskeinnsamling | epic | 3 | E0 |
| 19 | Flaskeinnsamling API: seasons, assignments, reception, import/export, Rodeark PDF (port + tests) | feature | 3 | 7 |
| 20 | Rode map, reception list, family info page | feature | 3 | 19, 8 |
| 21 | Flaskeinnsamling admin UI incl. Mottaksliste print | feature | 3 | 19 |
| 22 | Migrate Flaskeinnsamling season data (tool in `tools/`, JSON backup, dry-run, verification report) | feature | 3 | 19 |
| E5 (#42) | Spond integration | epic | 5 | E0 |
| 23 | Spond client module (port from tilsynsvakt) + fake Spond for tests | feature | 5 | 2 |
| 24 | Spond event index: scheduled read → minimal `SpondEvents` projection ([ADR-0010](adr/0010-spond-integration.md)); calendar UI | feature | 5 | 23 |
| 25 | Move Tilsynsvakt roster sync into site (scheduled job), disable old workflow | feature | 5 | 23, 18 |
| 26 | Admin "sync now" + dry-run preview of Tilsynsvakt Spond event create/update; Spond credential rotation runbook (writes beyond Tilsynsvakt are out of scope) | feature | 5 | 25 |
| E6 (#43) | Social media | epic | 6 | E0 |
| 27 | Social embeds on front page: Facebook Page Plugin + Instagram featured posts, click-to-load placeholders, embed allow-list in sanitiser/CSP ([ADR-0015](adr/0015-social-media-and-external-embeds.md)) | feature | 6 | 10 |
| 27b (#31) | TikTok creator-profile embed behind feature flag ("maybe") | feature | 6 | 27 |
| E7 (#44) | Decommission | epic | 7 | E3, E4, E5 |
| 28 | Redirect old URLs (`tilsynsvakt.tastaskolekorps.no`, Flaskeinnsamling GitHub Pages) to the new routes, then archive both repos and delete their Azure resources (after backup) | feature | 7 | 16, 18, 20, 22, 25 |
| 29 | Privacy page + cookie/consent text (incl. Spond integration and click-to-load embeds) | docs | 1 | 10 |
| 30 | Backups: soft delete + admin export | feature | 4 | 9, 13 |
