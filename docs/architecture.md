# Architecture – TSK 2027 site

Status: proposed (2026-12-16). Decisions are recorded as ADRs in [adr/](adr/README.md).

## 1. Tech stack

| Concern | Selection | Rationale (ADR) |
|---------|-----------|-----------------|
| Backend runtime | **.NET 11**, C# | Decided by Leif 2026-12-23; supported until 2028-11-14, the same date as .NET 10 |
| Backend API style | **ASP.NET Core minimal APIs** (REST, JSON), feature folders / vertical slices | User requirement; low ceremony; matches sibling repos ([ADR-0002](adr/0002-backend-minimal-apis-vertical-slices.md)) |
| API docs | Built-in `Microsoft.AspNetCore.OpenApi` document + Scalar UI (dev only) | OpenAPI is the contract for the generated TypeScript client |
| Validation & errors | .NET 11 minimal API validation (`AddValidation()` + DataAnnotations), RFC 9457 **ProblemDetails** with Norwegian `title`/`detail` and stable `code` | Convention already proven in tilsynsvakt |
| Frontend | **React + TypeScript**, built with **Vite** | User requirement; Vite is the default React toolchain and has first-class Aspire support (`AddViteApp`) ([ADR-0003](adr/0003-frontend-react-typescript-vite.md)) |
| Frontend routing / data | React Router; TanStack Query for server state | Standard, small, well-documented |
| API client | Generated types from the API's OpenAPI doc (`openapi-typescript` + `openapi-fetch`) | Type-safe contract, no hand-written DTOs in TS. TypeScript is pinned to **5.x**, which `openapi-typescript` requires |
| WYSIWYG editor | **TipTap** (MIT core, ProseMirror-based) – ⚠️ to confirm in spike vs Lexical | Headless, React-friendly, outputs HTML; server sanitises with `HtmlSanitizer` |
| Data store | **Azure Table Storage** (same storage account as blobs) | Cheapest viable store; Azurite emulator in Aspire; access patterns are key-based ([ADR-0004](adr/0004-data-store-azure-table-storage.md)) |
| File storage | **Azure Blob Storage** (media, page HTML bodies, Data Protection keys) – **all containers private**; stored media is Member/Admin-only, served via API-checked short-lived SAS | User requirement; Leif: only external video is public ([ADR-0005](adr/0005-file-storage-azure-blob.md)) |
| API hosting | **Azure Container Apps**, Consumption, **`minReplicas 0` during development**, 1 from go-live | Cold starts accepted during development; from go-live none (Leif: "Delay is not ok") at ≈ USD 4–6/month after the free grant ([ADR-0006](adr/0006-hosting-aca-and-swa.md)) |
| Frontend hosting | **Azure Static Web Apps, Free plan** | Free, global CDN, free TLS, 2 custom domains ([ADR-0006](adr/0006-hosting-aca-and-swa.md)) |
| SWA ↔ API | **Same-site custom domains** under `tastaskolekorps.no`: pre-launch `ny.` (SWA) + `api.` (ACA); after cutover `www.` + `api.` – plus credentialed CORS | Free plan can't link a Container App backend; old site keeps `www` until cutover ([ADR-0007](adr/0007-frontend-api-communication-and-cookies.md)) |
| Social media / external video | Official embeds (Facebook Page Plugin, Instagram post embeds, TikTok profile embed – maybe, YouTube) behind **click-to-load** consent; no Meta/TikTok API | ([ADR-0015](adr/0015-social-media-and-external-embeds.md)) |
| Auth | ASP.NET Core **cookie authentication**; shared Member password, separate Admin password; Public anonymous | User requirement ([ADR-0008](adr/0008-cookie-auth-shared-passwords.md)) |
| IaC + local orchestration | **Aspire 17.0** AppHost (C#) – local run *and* `aspire deploy` to Azure | User requirement; version decided by Leif 2026-12-23 ([ADR-0009](adr/0009-iac-aspire.md)) |
| Container registry | The siblings' shared registry `leifssharedacr` in `rg-common`, referenced as an existing resource | Decided by Leif; no extra cost |
| Observability | Aspire ServiceDefaults (OpenTelemetry, health checks `/health` `/alive`) → Log Analytics in Azure; Aspire dashboard locally | Free locally, low cost in Azure |
| Spond | Server-side Spond client (ported from tilsynsvakt `SpondClient`) behind `ISpondClient`, **personal admin account**; reads all, persists a minimal event index; writes only Tilsynsvakt events; scheduled sync as ACA scheduled job or GitHub Action | No official API; risk accepted by Leif ([ADR-0010](adr/0010-spond-integration.md)) |
| PDF | QuestPDF (existing Rodeark generator), **Community licence** (`QuestPDF.Settings.License = LicenseType.Community`) | Proven in flaskeinnsamling; free for organisations under USD 1 M revenue (plan question 18) |
| Maps | Leaflet + Kartverket tiles (frontend); server-drawn tiles in PDF | Proven in flaskeinnsamling |
| Backend tests | xUnit + `Microsoft.AspNetCore.Mvc.Testing` (**WebApplicationFactory**), Azurite-backed contract tests | User requirement ([ADR-0011](adr/0011-testing-strategy.md)) |
| Frontend tests | Vitest + React Testing Library (unit/component); **Playwright** (`@playwright/test`) E2E | User requirement ([ADR-0011](adr/0011-testing-strategy.md)) |
| Lint/format | `dotnet format --verify-no-changes`, .NET analyzers (warnings as errors); ESLint + Prettier, `tsc --noEmit` | PR checks |
| CI/CD | **GitHub Actions**: PR checks; deploy on merge to `main` with OIDC → Azure | User requirement ([ADR-0012](adr/0012-ci-cd-github-actions.md)) |
| Work tracking | GitHub issues (features/bugs/spikes) linked to PRs with `Closes #N` | User requirement ([ADR-0013](adr/0013-issue-driven-development.md)) |
| Package managers | NuGet (central package management via `Directory.Packages.props`), npm | Defaults; Dependabot for both |

## 2. Repository layout (target)

```text
site/
├─ README.md
├─ Tsk.Site.slnx                      # solution: api + aspire + tests
├─ aspire.config.json                 # Aspire CLI pointer to the AppHost
├─ Directory.Build.props              # nullable, warnings-as-errors, analyzers
├─ Directory.Packages.props           # central NuGet versions
├─ global.json                        # pin .NET SDK
├─ api/                               # ── BACKEND ──
│  ├─ src/
│  │  └─ Tsk.Site.Api/
│  │     ├─ Program.cs                # composition root only: AddXxxFeature() / MapXxxEndpoints()
│  │     ├─ Features/                 # vertical slices (see §3)
│  │     │  ├─ Auth/
│  │     │  ├─ Pages/
│  │     │  ├─ Media/
│  │     │  ├─ Tilsynsvakt/
│  │     │  ├─ Flaskeinnsamling/
│  │     │  ├─ SpondEvents/
│  │     │  └─ Social/
│  │     ├─ Infrastructure/           # shared technical plumbing (no business logic)
│  │     │  ├─ Storage/               # TableClient/BlobClient helpers, entity base types
│  │     │  ├─ Spond/                 # ISpondClient + HTTP implementation
│  │     │  ├─ Problems/              # ProblemDetails + error codes
│  │     │  └─ Security/              # cookie, CORS, antiforgery header, rate limiting
│  │     └─ appsettings*.json
│  └─ tests/
│     ├─ Tsk.Site.Api.Tests/          # WebApplicationFactory integration tests (in-memory fakes)
│     └─ Tsk.Site.Api.ContractTests/  # same store tests against Azurite (service container in CI, Aspire locally)
├─ web/                               # ── FRONTEND ──
│  ├─ package.json, vite.config.ts, tsconfig.json, eslint.config.js
│  ├─ public/
│  │  └─ staticwebapp.config.json     # SPA fallback, headers, cache rules (Vite copies it to dist/)
│  ├─ src/
│  │  ├─ main.tsx, App.tsx, routes.tsx
│  │  ├─ features/                    # vertical slices (see §4)
│  │  ├─ shared/                      # design system components, hooks, utils
│  │  └─ api/                         # generated OpenAPI types + configured fetch client
│  └─ tests/
│     └─ e2e/                         # Playwright specs, fixtures, page objects
├─ aspire/                            # ── ORCHESTRATION / IaC ──
│  ├─ Tsk.Site.AppHost/               # local orchestration + Azure provisioning
│  └─ Tsk.Site.ServiceDefaults/       # OpenTelemetry, health checks, resilience
├─ tools/                             # optional one-off console tools (data migration from old repos)
├─ .github/
│  ├─ workflows/                      # pr.yml, deploy.yml, spond-sync.yml (later)
│  ├─ ISSUE_TEMPLATE/                 # feature, bug, spike
│  ├─ pull_request_template.md
│  └─ dependabot.yml
└─ docs/
```

API and frontend live in **separate top-level folders** (`api/`, `web/`) with separate toolchains. Aspire is the only thing that knows about both.

## 3. Backend conventions – vertical slices with minimal APIs

**One feature = one folder** containing everything for that feature: endpoints, request/response contracts, services, storage, validation. No global `Controllers/`, `Services/`, `Repositories/` folders. Cross-feature sharing only via `Infrastructure/` (technical) or an explicit public service interface of another feature.

```text
Features/Tilsynsvakt/
├─ TilsynsvaktFeature.cs        # AddTilsynsvaktFeature(IServiceCollection) + MapTilsynsvaktEndpoints(IEndpointRouteBuilder)
├─ Shifts/
│  ├─ ShiftEndpoints.cs         # MapGroup("/api/tilsynsvakt/shifts") … static handler methods
│  ├─ ShiftContracts.cs         # request/response records (the API contract)
│  ├─ IShiftService.cs          # business operations (sign up, replace, cancel, sign off)
│  ├─ ShiftService.cs
│  └─ ShiftValidation.cs
├─ Guards/ …
├─ Swaps/ …
└─ Storage/
   ├─ ITilsynsvaktStore.cs      # persistence abstraction used by services
   ├─ TableTilsynsvaktStore.cs  # Azure Table implementation
   └─ Entities.cs
```

Rules:

- **Endpoints are thin**: bind/validate input, call a service, map result to `TypedResults`. No storage calls in endpoints.
- **Services hold business rules** and depend on abstractions (`IXxxStore`, `ISpondClient`, `TimeProvider`, `IOptions<T>`), injected via **constructor DI**. Registered in the feature's `AddXxxFeature()` (scoped by default; stores singleton because `TableClient` is thread-safe).
- **Stores** are the only code touching `Azure.Data.Tables` / `Azure.Storage.Blobs`. Tests swap them for in-memory fakes through `WebApplicationFactory.ConfigureTestServices`.
- Use `TimeProvider` (never `DateTime.Now`); time zone `Europe/Oslo`; API dates ISO `yyyy-MM-dd`.
- Route groups per feature apply auth policies (`RequireAuthorization("Member")`/`("Admin")`), rate limiting and OpenAPI tags once.
- Options classes per feature bound from configuration (`Tilsynsvakt:Calendar:*`, `Spond:*` …) and validated on start (`ValidateOnStart`).
- Errors: throw/return domain errors mapped to ProblemDetails with stable `code` (e.g. `shift_taken`) – the frontend switches on `code`, never on text.
- `Program.cs` is a list of `builder.AddXxxFeature()` / `app.MapXxxEndpoints()` calls plus cross-cutting middleware.

Route map (initial): `/api/auth/*`, `/api/pages/*`, `/api/media/*`, `/api/tilsynsvakt/*`, `/api/flaskeinnsamling/*`, `/api/events/*` (Spond index), `/api/social/*`, `/api/admin/...` only where an admin-only *sub-resource* is clearer than a policy on the same route.

## 4. Frontend conventions – feature folders, components and services

```text
web/src/
├─ features/
│  ├─ pages/
│  │  ├─ components/        # PageView.tsx, PageEditor.tsx (TipTap), PageList.tsx
│  │  ├─ services/          # pagesService.ts – typed calls via the generated api client
│  │  ├─ hooks/             # usePage(slug), useSavePage() – TanStack Query wrappers
│  │  ├─ routes.tsx         # routes owned by this feature (lazy-loaded)
│  │  └─ index.ts           # public surface of the feature
│  ├─ auth/  media/  tilsynsvakt/  flaskeinnsamling/  events/  social/
├─ shared/
│  ├─ components/           # Button, Layout, Nav, Dialog, FormField … (design system, no API calls)
│  ├─ services/             # cross-cutting services: httpClient, authSession, featureFlags
│  └─ di/                   # ServicesProvider: React context that provides service instances
└─ api/                     # generated schema.d.ts + createApiClient()
```

- **Components** render UI and handle user interaction; they never call `fetch` directly.
- **Services** are plain TypeScript modules/classes that talk to the API (through the generated client) and contain client-side logic. They are created once in a composition root (`createServices(config)`) and provided through a React **context** (`ServicesProvider` / `useServices()`) – this is the frontend's **dependency injection**. Tests and Playwright component tests can provide fakes.
- **Hooks** wrap services with TanStack Query for caching, loading and error states.
- Each feature owns its routes and is lazy-loaded, so the public pages stay small.
- API base URL comes from build-time env (`VITE_API_BASE_URL`); locally Vite proxies `/api` to the Aspire-provided API URL so dev is same-origin.
- Every request uses `credentials: "include"` and sends the `X-Requested-With: tsk-site` header on unsafe methods (see §6).
- UI text in Norwegian bokmål; mobile-first; semantic HTML for accessibility.

## 5. Data and file storage

One **Standard LRS StorageV2 account** holds both Tables and Blobs. Aspire runs one Azurite container locally for both.

### 5.1 Tables (proposed partitioning)

| Table | PartitionKey | RowKey | Main queries |
|-------|--------------|--------|--------------|
| `Pages` | `page` | slug | get by slug; list all (small) |
| `PageRevisions` | slug | inverted ticks | latest N revisions of a page |
| `MediaAlbums` / `MediaItems` | `album` / albumId | albumId / mediaId | list albums; list items in album. Item kind `photo`/`file` (blob, visibility Member/Admin) or `externalVideo` (provider + id, visibility Public/Member/Admin) |
| `TilsynsvaktGuards` | `guard` | guardId | list active guards |
| `TilsynsvaktShifts` | season (`2026-27`) | `yyyy-MM-dd` | shifts in date range = one partition range query |
| `TilsynsvaktSwaps` | `swap` | `{date}_{targetDate}` | list pending |
| `FlaskeSeasons` | season | section (`collections`, `assignments`, `reception`, `housing` …) | get whole season = one partition query |
| `SpondEvents` (index) | `yyyy-MM` (Oslo start month) | spondEventId | events in month range; upsert on sync |
| `SyncState` | sync name | `state` | last run, cursor, etag |

Properties are JSON-serialised where structures are nested (Table property limit 64 KiB, entity 1 MiB). Large bodies (page HTML) go to blobs. Optimistic concurrency via entity ETags (replaces tilsynsvakt's `expectedGuardId` pattern where possible).

### 5.2 Blobs

**No container is publicly readable** – the account has `allowBlobPublicAccess = false`. Only externally hosted video (YouTube and similar, [ADR-0015](adr/0015-social-media-and-external-embeds.md)) can be Public; it is stored as metadata only.

| Container | Access | Contents |
|-----------|--------|----------|
| `pages` | private (served via API) | `{slug}/{revision}.html` sanitised HTML |
| `media` | private; `GET /api/media/{id}/content?size=thumb\|full` checks the cookie and album visibility (Member/Admin), then `302` → **user-delegation SAS** (single blob, read-only, ≤ 5 min, `Cache-Control: private, no-store`). Anonymous → `401` | all uploaded photos/files + thumbnails |
| `uploads` | private | browser uploads directly via short-lived write SAS (avoids streaming big files through ACA); API then validates, generates thumbnails, moves to `media` |
| `dataprotection` | private | ASP.NET Core Data Protection key ring (required so cookies survive restarts/redeploys) |

Public pages may not reference stored media (`400 public_page_member_media` on save); site design images ship as static assets in `web/public`.

The API's managed identity gets *Storage Table Data Contributor* and *Storage Blob Data Contributor* (+ *Storage Blob Delegator* for user-delegation SAS) via `WithRoleAssignments`. No connection strings or account keys in Azure.

## 6. Authentication and authorization

- `POST /api/auth/login` `{ password }` → compares against the **Member** and **Admin** passwords from configuration (plain text in ACA secrets – Leif provides them as GitHub `production` secrets and the deploy pipeline pushes them into ACA – and hashed in memory at startup) using constant-time comparison → signs in a cookie principal with role claim `Member` or `Admin` (Admin also gets `Member`). `POST /api/auth/logout`, `GET /api/auth/me` (role or anonymous).
- Policies: `Member` (role Member or Admin), `Admin` (role Admin). Public endpoints have no policy.
- Cookie: name `__Host-tsk_auth`, **HttpOnly, Secure, SameSite=Lax, Path=/, host-only on `api.tastaskolekorps.no`** (no `Domain` attribute – the `__Host-` prefix enforces this), sliding expiration (Member 30 days, Admin 12 hours – proposal). The SPA never reads the cookie; it asks `GET /api/auth/me`.
- Return `401/403` (not redirects) for API calls (`Events.OnRedirectToLogin` overridden).
- **CORS origins** come from `Frontend:Origins` (list): pre-launch `https://ny.tastaskolekorps.no`, during cutover `ny` + `www`, afterwards `https://www.tastaskolekorps.no` only. The cookie host (`api.`) never changes, so cutover does not log anyone out ([ADR-0007](adr/0007-frontend-api-communication-and-cookies.md)).
- **CSRF:** SameSite=Lax blocks cross-*site* POSTs, but sibling subdomains are same-site – including the **old site on apex/`www` until cutover** and `tilsynsvakt.` on GitHub Pages. Therefore unsafe methods require the custom header `X-Requested-With: tsk-site` (forces a CORS preflight that only our origins pass) and the API checks `Origin` against the allow-list. The `__Host-` prefix prevents those hosts from overwriting our cookie.
- Rate limiting on login (per IP, e.g. 10/min), mutations and admin routes (as in tilsynsvakt).
- Password rotation = change the secret and redeploy. A **password version** claim, checked on every request (`OnValidatePrincipal`), rejects old cookies for that role only.
- Logout removes the cookie from the browser. There is no server-side session list, so a copied cookie stays valid until it expires or the password changes.
- Data Protection keys persisted to Blob storage (see §5.2).

See [ADR-0008](adr/0008-cookie-auth-shared-passwords.md) and [ADR-0007](adr/0007-frontend-api-communication-and-cookies.md).

## 7. Hosting and deployment topology

```mermaid
flowchart LR
    subgraph Users
      B[Browser<br/>public / member / admin]
    end
    subgraph Azure["Azure (Visual Studio subscription)"]
      SWA["Static Web Apps (Free)<br/>ny.tastaskolekorps.no → www. after cutover<br/>React SPA"]
      subgraph ACAEnv["Container Apps environment (Consumption)"]
        API["Container App: api<br/>api.tastaskolekorps.no<br/>.NET 11 minimal API<br/>min 0 (1 from go-live) / max 1 replica"]
        JOB["Container Apps Job: spond-sync<br/>(scheduled, optional)"]
      end
      ST[("Storage account<br/>Tables + Blobs")]
      LA[(Log Analytics)]
      ACR[("Container registry<br/>(shared with sibling apps)")]
    end
    SPOND["Spond (unofficial API)"]
    GH["GitHub Actions"]
    EXT["YouTube / Facebook / Instagram / TikTok<br/>(embeds, after click)"]
    OLD["Old site<br/>apex/www until cutover"]

    B -- "HTML/JS/CSS" --> SWA
    B -- "fetch credentials:include<br/>CORS + cookie (same-site)" --> API
    B -- "302 → short-lived SAS (members' media)" --> ST
    B -. "click-to-load iframes" .-> EXT
    B -. "until cutover" .-> OLD
    API -- "managed identity" --> ST
    JOB -- "managed identity" --> ST
    API -- "Tilsynsvakt event create/update<br/>(admin 'sync now')" --> SPOND
    JOB -- "read index / roster sync" --> SPOND
    API --> LA
    GH -- "aspire deploy (OIDC)" --> ACAEnv
    GH -- "push image" --> ACR
    GH -- "upload build (deployment token)" --> SWA
    ACR -. "AcrPull" .-> API
```

Notes:

- Aspire has **no first-party Static Web Apps resource** (checked `microsoft/aspire` source on 2026-12-16). Plan: provision the SWA resource from the AppHost with `AddAzureInfrastructure(...)` using `Azure.Provisioning.AppService.StaticSite` (type exists in the SDK), and upload the `web/dist` build in the deploy workflow with the SWA CLI ([ADR-0009](adr/0009-iac-aspire.md), [deploy.md](deploy.md)).
- Container App: 0.25 vCPU / 0.5 GiB, `minReplicas = 0` during development (scales to zero; cold starts accepted), **back to 1 before go-live** (always on, Leif), `maxReplicas = 1` (single replica keeps in-memory rate limiting and tile cache simple).
- Aspire dashboard disabled in Azure (`WithDashboard(false)`) to keep cost down.
- Custom domain on ACA uses the **free managed certificate** (needs a CNAME directly to the app FQDN; app must be reachable during issuance/renewal – verified on Learn). SWA Free gives free TLS on custom domains.
- **Placement (decided by Leif 2026-12-23, plan question 14):** a Visual Studio subscription with a monthly credit, the site's own resource group, and the shared registry `leifssharedacr` in `rg-common`. All regional resources go in the same region as the shared registry, Norway East (confirmed in #34). They are deployment parameters, not hardcoded in the AppHost.
- **Static Web Apps** is a global service. Its location only places managed Functions, which we do not use: West Europe, because Azure does not offer it in Norway East (#34).
- **Limits of the subscription:** its terms cover development and testing, not production. There is no uptime guarantee, and everything stops for the rest of the billing period if the credit runs out. See [ADR-0006](adr/0006-hosting-aca-and-swa.md#consequences).

### 7.1 Domains, pre-launch and cutover

The dev team controls DNS; the old site keeps apex/`www` until cutover ([ADR-0007](adr/0007-frontend-api-communication-and-cookies.md)).

| Hostname | Before cutover | After cutover |
|----------|----------------|---------------|
| `api.tastaskolekorps.no` | ACA (CNAME + `asuid` TXT, managed cert) | unchanged |
| `ny.tastaskolekorps.no` | SWA (CNAME), `noindex` | removed (or kept as redirect if apex can't go on SWA) |
| `www.tastaskolekorps.no` | old site | SWA (canonical) |
| `tastaskolekorps.no` (apex) | old site | 301 → `www` (SWA apex domain with TXT + ALIAS/A ⚠️ DNS-provider dependent, or provider web-forwarding) |

Cutover steps (issue C1): set the API back to `minReplicas = 1` and deploy → lower TTLs → add `www` (+ apex) custom domain in SWA and wait for TLS *Ready* → deploy API with origins `ny` + `www` → switch DNS → remove `noindex` → smoke test incl. Safari → after 1–2 weeks drop `ny` from origins/SWA. The old site needs no action beyond the DNS switch (Leif); only apex/`www` records change. Rollback = point DNS back at the old host while it still runs.

## 8. Local development with Aspire

Prerequisites: .NET 11 SDK, Aspire CLI, Docker (or Podman), Node.js LTS.

```text
aspire run            # or: dotnet run --project aspire/Tsk.Site.AppHost
```

AppHost (local mode) starts:

1. **Azurite** (container + data volume, so data survives restarts) for Tables and Blobs via `AddAzureStorage("storage").RunAsEmulator(...)`.
2. **api** project with `WithReference(tables)`, `WithReference(blobs)`, `WaitFor(storage)`, dev-only Member/Admin passwords from user secrets/parameters.
3. **web** via `AddViteApp("web", "../../web")` (`Aspire.Hosting.JavaScript`) with `WithReference(api)`; Vite's dev proxy forwards `/api` to the API → same-origin locally, no CORS/cookie issues.
4. **Spond**: a fake Spond HTTP server (or `Spond:Mode=Fake`) by default – real Spond is never called from local dev unless explicitly configured.

The Aspire dashboard shows logs, traces and URLs. In publish mode the same AppHost emits Azure resources (ACA environment, Container App, Storage, role assignments, SWA), see [ADR-0009](adr/0009-iac-aspire.md).

## 9. Cross-cutting

- **Privacy (GDPR):** data minimisation rules from the sibling repos carry over (names only; no addresses, birth dates, parent contacts; phones only for Tilsynsvakt guards, E.164). Media with children: **all stored media is Member/Admin-only**; only external video embeds can be Public ([ADR-0005](adr/0005-file-storage-azure-blob.md)). Spond is read with a personal admin account; only the fields listed in [ADR-0010](adr/0010-spond-integration.md) are persisted. Third-party embeds load only after a click ([ADR-0015](adr/0015-social-media-and-external-embeds.md)). Privacy page on the site.
- **Secrets:** only in GitHub Actions secrets (environment `production`) and ACA secrets; never in the repo or frontend. Local: user secrets.
- **Accessibility:** WCAG 2.1 AA target; Playwright runs `@axe-core/playwright` on key pages.
- **Content security:** sanitize all WYSIWYG HTML server-side (`HtmlSanitizer`; iframes only from the embed allow-list), strict CSP headers via `staticwebapp.config.json` (`frame-src` limited to the same allow-list).
- **Backups:** Table/Blob soft delete + an admin "export all" (JSON + blobs) like flaskeinnsamling's season download.
