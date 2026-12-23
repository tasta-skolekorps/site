# Architecture Decision Records

Format: short [MADR](https://adr.github.io/madr/)-style – Context, Decision, Alternatives, Consequences. Status values: *Proposed* → *Accepted* (after Leif agrees) → *Superseded by ADR-NNNN*.

| ADR | Title | Status |
|-----|-------|--------|
| [0001](0001-repository-layout.md) | Monorepo with separate `api/`, `web/` and `aspire/` folders | Proposed |
| [0002](0002-backend-minimal-apis-vertical-slices.md) | Backend: ASP.NET Core minimal APIs with vertical slices and DI | Proposed |
| [0003](0003-frontend-react-typescript-vite.md) | Frontend: React + TypeScript + Vite with feature folders and service DI | Proposed |
| [0004](0004-data-store-azure-table-storage.md) | Data store: Azure Table Storage | Proposed |
| [0005](0005-file-storage-azure-blob.md) | File storage: Azure Blob Storage; all stored media private, served via API-checked SAS | Accepted |
| [0006](0006-hosting-aca-and-swa.md) | Hosting: Azure Container Apps (Consumption, always-on API from go-live) + Static Web Apps (Free) | Accepted |
| [0007](0007-frontend-api-communication-and-cookies.md) | SWA ↔ API: same-site custom domains + credentialed CORS; pre-launch `ny.`, cutover to `www.` | Accepted |
| [0008](0008-cookie-auth-shared-passwords.md) | Auth: cookie auth with shared Member and Admin passwords | Accepted |
| [0009](0009-iac-aspire.md) | IaC and local orchestration with Aspire; deploy with `aspire deploy` | Proposed |
| [0010](0010-spond-integration.md) | Spond integration via own server-side client for the unofficial API (personal admin account) | Accepted |
| [0011](0011-testing-strategy.md) | Testing: WebApplicationFactory + Azurite contract tests + Playwright | Proposed |
| [0012](0012-ci-cd-github-actions.md) | CI/CD with GitHub Actions; production-only deploy on merge to `main`; PRs for all changes | Accepted |
| [0013](0013-issue-driven-development.md) | Issue-driven development with linked PRs | Proposed |
| [0014](0014-consolidate-tilsynsvakt-flaskeinnsamling.md) | Consolidate Tilsynsvakt and Flaskeinnsamling into the site | Accepted |
| [0015](0015-social-media-and-external-embeds.md) | Social media and external video: official embeds behind click-to-load, no Meta/TikTok API | Proposed |
