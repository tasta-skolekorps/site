# Testing strategy

Decision: [ADR-0011](adr/0011-testing-strategy.md). Principle: test the **contract** (HTTP behaviour, UI behaviour) rather than implementation details; every feature issue lists the tests that prove it.

## 1. Test pyramid

| Layer | Tool | Location | What it proves | Runs |
|-------|------|----------|----------------|------|
| Backend unit | xUnit | `api/tests/Tsk.Site.Api.Tests` (`Unit/` folders per feature) | Pure domain rules (shift calendar, collection schedule, phone normalisation, Spond sync planner) | Every PR |
| Backend integration | xUnit + **`WebApplicationFactory<Program>`** (`Microsoft.AspNetCore.Mvc.Testing`) | `api/tests/Tsk.Site.Api.Tests` (`Features/<Feature>/`) | Real HTTP pipeline: routing, auth policies, validation, ProblemDetails codes, CORS, rate limits – with in-memory stores and fake Spond | Every PR |
| Store contract | xUnit against **Azurite** | `api/tests/Tsk.Site.Api.ContractTests` | Table/Blob store implementations behave like the in-memory fakes (same test suite run against both) | Every PR (Azurite as a service container) |
| Frontend unit/component | Vitest + React Testing Library | next to code in `web/src/**` (`*.test.tsx`) | Components and services with fake services from the DI context | Every PR |
| End-to-end | **Playwright** (`@playwright/test`, TypeScript) | `web/tests/e2e` | Critical user journeys in a real browser against the real API + Azurite | Every PR |
| Accessibility | `@axe-core/playwright` | inside E2E specs | No serious/critical axe violations on key pages | Every PR |
| Smoke (prod) | Playwright `@smoke` subset or `curl /health` | same | Deployed site answers and login page loads; anonymous container listing on the storage account is refused (public access disabled); after cutover also `www` serves the SPA and apex/`ny` redirect | After deploy |

## 2. WebApplicationFactory integration tests

- A shared `ApiFactory : WebApplicationFactory<Program>` fixture:
  - sets environment `Testing` and test configuration (Member/Admin test passwords, `Frontend:Origins`),
  - replaces stores via `ConfigureTestServices` with **in-memory fakes** (`InMemoryPagesStore`, `InMemoryTilsynsvaktStore` …) and `ISpondClient` with a fake. The environment name does not choose the store: storage has its own setting, so E2E can use `Testing` with Azurite,
  - replaces `TimeProvider` with `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) for date rules,
  - uses ephemeral Data Protection keys.
- Helpers: `CreateAnonymousClient()`, `CreateMemberClientAsync()`, `CreateAdminClientAsync()` – log in through the real `/api/auth/login` and keep the cookie (`HandleCookies = true`), so auth is tested the way the browser uses it.
- Each endpoint gets at least: happy path, validation failure (`400` + `code`), unauthenticated (`401`), wrong role (`403`) where applicable, and concurrency conflict (`409/412`) where applicable.
- **Media visibility (must-have, [ADR-0005](adr/0005-file-storage-azure-blob.md)):**
  - anonymous `GET /api/media/{id}/content` for any stored item → `401`; Member on an Admin-only album → `403`; Member on a Member album → `302` whose `Location` is a SAS for exactly that blob with `sp=r`, expiry ≤ 5 min, `spr=https`, and `Cache-Control: private, no-store`;
  - anonymous album/item listing returns only Public `externalVideo` items – never blob-backed items or their ids;
  - saving a Public page whose HTML references `/api/media/...` → `400 public_page_member_media`; iframes from non-allow-listed hosts are stripped by the sanitiser;
  - Azurite contract test: every container's access level is private (`PublicAccessType.None`).
- **Origins/CSRF:** requests with `Origin` `https://ny.tastaskolekorps.no` or `https://www.tastaskolekorps.no` (per configured `Frontend:Origins`) pass preflight; any other origin (incl. the apex/old site) gets no CORS headers and unsafe methods without `X-Requested-With` → `403`.
- Program must be visible to tests (`public partial class Program;`).
- Contract tests: an abstract `XxxStoreContract` test class with two subclasses – in-memory and Azurite (a service container in CI; locally the one the Aspire AppHost starts). The Azurite tests read the connection string from `TSK_AZURITE_CONNECTION_STRING` (`UseDevelopmentStorage=true` for the default ports). Without it they are skipped locally, and **fail in CI** (`CI=true`), so CI never skips them.

Run locally:

```text
dotnet test Tsk.Site.slnx
```

## 3. Playwright E2E

- Config in `web/playwright.config.ts`; projects: Chromium (required in CI), WebKit + mobile viewport (Pixel/iPhone emulation) – WebKit matters because Safari is strictest on cookies.
- **Stack under test:** Playwright `webServer` starts the API (`dotnet run`, `Testing` environment, storage setting pointing at Azurite, fake Spond) and the built frontend (`vite preview`). Chosen over `Aspire.Hosting.Testing` in spike S4 ([#36](https://github.com/tasta-skolekorps/site/issues/36)).
  - **HTTPS**, with the .NET development certificate exported to PEM (`dotnet dev-certs https --export-path … --format PEM --no-password`, into the git-ignored `web/.certs/`) for both Kestrel and `vite preview`. The certificate does not have to be trusted: Playwright sets `ignoreHTTPSErrors`. Plain HTTP does not work: WebKit does not send back a `Secure` `__Host-` cookie set over `http://localhost` (Chromium does). Never relax the production cookie settings for tests.
  - **Two origins**, frontend `https://localhost:4173` and API `https://localhost:5199`, with `VITE_API_BASE_URL` and `Frontend:Origins` set to match. E2E then uses real CORS, as in production ([ADR-0007](adr/0007-frontend-api-communication-and-cookies.md)), not the dev proxy.
  - **Azurite:** a service container in CI. Locally (`CI` unset) Playwright starts the same image with `docker run`, or reuses one already listening on the default ports. Docker must be running. A small reporter removes the container afterwards, also when startup fails.
  - **API logs** are piped to the Playwright output (`stdout: 'pipe'`), so they are in the CI job log.
- Test data: seeded through admin API calls in `globalSetup` (no direct storage access), each spec uses unique names to stay independent.
- Auth: a `setup` project logs in as Member and Admin once and saves `storageState` files reused by specs. The `request` fixture sends `Secure` cookies even where the browser would not, so cookie behaviour is only proven by a test that goes through a page.
- Page objects per feature in `web/tests/e2e/pages/`.
- Initial journeys:
  - Public: front page loads, navigate to an info page, social embeds show the click-to-load placeholder and **no request goes to Meta/TikTok/YouTube before the click** (assert via `page.on('request')`), public video album shows only external-video placeholders.
  - Member: login with member password, see member-only page and member photo album (images load), sign up for a Tilsynsvakt shift, swap request flow.
  - Admin: login with admin password, create + publish page in WYSIWYG editor, see it as Public; upload image; edit rode assignment; download Rodeark PDF (assert `application/pdf`).
  - Negative: wrong password message (Norwegian), member cannot reach admin routes; **anonymous user cannot see photos** – gallery shows login prompt, and a media URL captured while logged in returns `401` after logout (new context, no cookie).
- Artifacts on failure: trace, screenshots, video – uploaded by the workflow.

Run locally:

```text
cd web
npx playwright install --with-deps   # first time
npm run test:e2e                      # starts servers via webServer config
npx playwright test --ui              # interactive
```

## 4. In CI

See [workflow.md § PR checks](workflow.md#1-pr-checks). Summary: `api` job (build, format, unit + integration + contract tests with Azurite service), `web` job (lint, typecheck, Vitest, build), `e2e` job (Playwright, Chromium + WebKit, with Azurite service), `apphost` job (build and publish check of the AppHost). All four are **required status checks** on `main`. Test results are published as JUnit/TRX summaries; Playwright report uploaded as an artifact.

## 5. Rules

- No test calls real Spond, Kartverket, Geonorge, Meta, TikTok or YouTube. Use fakes or recorded fixtures (`Rodeark__Tiles=off` as in flaskeinnsamling); E2E blocks those hosts with `page.route` so an accidental load fails the test.
- A bug fix PR includes a test that fails without the fix.
- Flaky tests are quarantined with an issue, not retried silently (Playwright `retries: 1` in CI only, failures still reported).
