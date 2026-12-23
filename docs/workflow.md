# Development workflow and CI/CD

Decisions: [ADR-0012 CI/CD](adr/0012-ci-cd-github-actions.md), [ADR-0013 issue-driven development](adr/0013-issue-driven-development.md).

## 1. PR checks

Workflow [`.github/workflows/pr.yml`](../.github/workflows/pr.yml), trigger: `pull_request` to `main` (+ `workflow_dispatch`). Path filters are **not** used on required jobs (skipped required checks block merging); jobs are fast enough to always run. `api`, `web` and `apphost` exist; `e2e` is still to be added (issue 3, part 3c).

| Job | Runner | Steps | Required |
|-----|--------|-------|----------|
| `api` | ubuntu-latest, Azurite service container | checkout → setup-dotnet (from `global.json`) → `dotnet restore` → `dotnet format --verify-no-changes` → `dotnet build -warnaserror` → `dotnet test` (unit, WebApplicationFactory, Azurite contract tests) → publish test summary | ✅ |
| `web` | ubuntu-latest | checkout → setup-node (version from `web/.nvmrc`, npm cache) → `npm ci` → `npm run lint` → `npm run typecheck` → `npm test` (Vitest) → `npm run build` → OpenAPI drift check | ✅ |
| `e2e` | ubuntu-latest, Azurite service container | setup .NET + Node → build API + web → `npx playwright install --with-deps chromium webkit` → `npm run test:e2e` → upload Playwright report on failure | ✅ |
| `apphost` | ubuntu-latest | setup-dotnet → install the Aspire CLI (`ASPIRE_VERSION` in the workflow, bumped together with the `Aspire.*` packages) → `dotnet build aspire/Tsk.Site.AppHost -warnaserror` + `aspire publish --apphost aspire/Tsk.Site.AppHost -o <dir> --non-interactive` with dummy `Parameters__registry_name` and `Parameters__registry_resource_group` to catch IaC breakage (needs no Azure login) | ✅ |
| `openapi-drift` | (part of `web`) | setup-dotnet → build the API, which writes the OpenAPI 3.1 document → `npm run generate:api` → fail if `web/src/api` changes | ✅ |

Also: `concurrency: pr-${{ github.ref }}` with `cancel-in-progress: true`; Dependabot for NuGet, npm and GitHub Actions (weekly, grouped); CodeQL (free, because the repo is public – ⚠️ support for this repo's SHA-256 object format is unverified; checked in issue 3).

### Branch protection on `main` (ruleset – created by Leif)

**All changes – code and docs – go via PR to `main`; there is no `dev`/`preview` branch** (Leif). Leif creates the ruleset; the dev team only supplies the check names below.

- Require PR, 0–1 approvals (solo maintainer: 0, but require conversation resolution), squash merge only, linear history.
- Required status checks (job names from `pr.yml`): **`api`**, **`web`** (includes `openapi-drift`), **`e2e`**, **`apphost`**. Add them to the ruleset once issue 3 has merged `pr.yml` – a required check that never runs blocks every PR. Until then the ruleset requires a PR only.
- Block force pushes and deletions. Auto-delete head branches.

## 2. Deploy on merge to `main`

Setup, roles and runbooks: [deploy.md](deploy.md). Workflow [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml), trigger: `push` to `main` + `workflow_dispatch`. Environment **`production`** (deployment branch policy: `main` only). `concurrency: deploy-production` (no cancel).

The jobs are `test` → `deploy` → `web` → `publish`; only `deploy` and `publish` use environment `production` and may sign in to Azure ([deploy.md](deploy.md)).

1. `test`: re-run fast tests (`dotnet test`, `npm run test`) – guards against merge skew.
2. `deploy`: `azure/login` with **OIDC** (federated credential for `repo:tasta-skolekorps@334118641/site@1499733147:environment:production`), no client secrets. Repos created after 2026-07-15 use this ID-based subject ([GitHub docs](https://docs.github.com/en/actions/reference/security/oidc)); the form without IDs is rejected. Before anything is changed, a guard stops the run if the active subscription or tenant is not the expected one.
3. `aspire deploy` (Aspire CLI, pinned `ASPIRE_VERSION`) – provisions/updates ACA environment, Container App, Storage, role assignments, SWA resource; builds and pushes the API image to the shared registry `leifssharedacr` under repository `tsk-site-api` with a unique tag. Secrets (`MEMBER_PASSWORD`, `ADMIN_PASSWORD`, `SPOND_*`) are passed as Aspire parameters and land as **ACA secrets**: set `Parameters__member_password` and `Parameters__admin_password` from the two passwords, and pass `FRONTEND_ORIGINS` through as an environment variable of the same name. The API refuses to start if a password is missing or both are equal.
4. `web` builds `web` with `VITE_API_BASE_URL` set to the API's address, without Azure access or secrets, and hands `web/dist` over as an artifact. `publish` signs in again (same guard), fetches the deployment token with `az staticwebapp secrets list`, signs out, and uploads with the SWA CLI locked in `.github/swa-cli` ([ADR-0009](adr/0009-iac-aspire.md)).
5. Smoke test: the new API revision is ready, `GET /health` returns 200, and the frontend serves this commit's `version.txt` and app shell. The browser login smoke test is added with the frontend shell (issue 8).
   Steps 4 and 5 use the default Azure hostnames unless the variables `API_BASE_URL` and `FRONTEND_BASE_URL` are set (issue 6).
6. Job summary: API URL, SWA URL, image tag, commit.

Why `aspire deploy` rather than `azd`: the sibling repos already deploy successfully with `aspire deploy` + OIDC + shared ACR, so we reuse that known-good recipe and identity setup ([ADR-0009](adr/0009-iac-aspire.md)). `azd` remains a fallback.

### Deploy identity (same pattern as flaskeinnsamling `docs/deploy.md`)

- User-assigned managed identity in `rg-common` with a federated credential for the `production` environment. It belongs to this site only and needs no app registration.

> **Placement (decided by Leif 2026-12-23, plan question 14):** a Visual Studio subscription with a monthly credit, the site's own resource group, and the siblings' shared registry. Everything regional, including this identity, goes in the same region as the shared registry, Norway East (confirmed in #34). Limits of the subscription: [ADR-0006](adr/0006-hosting-aca-and-swa.md#consequences).

- *Contributor* + *Role Based Access Control Administrator* on `<site resource group>`, the latter constrained to the storage roles the API needs (*Storage Table Data Contributor*, *Storage Blob Data Contributor*, *Storage Blob Delegator*).
- *AcrPush* + constrained RBAC admin (AcrPull only) on `leifssharedacr`; custom *Resource Group Deployment Operator* on `rg-common` (as in the sibling repos).

### Secrets and variables

| Name | Type | Scope |
|------|------|-------|
| `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | secrets – not passwords, but this repo's logs are public and GitHub masks only secrets | environment `production` |
| `AZURE_LOCATION`, `AZURE_RESOURCE_GROUP`, `REGISTRY_NAME`, `REGISTRY_RESOURCE_GROUP`, `SWA_LOCATION` | variables ([deploy.md](deploy.md#github-environment-production)) | environment `production` |
| `MEMBER_PASSWORD`, `ADMIN_PASSWORD` | secrets – **provided by Leif**; the deploy passes them as Aspire parameters → ACA secrets. Rotate by updating the secret and re-running the deploy (logs everyone out) | environment `production` |
| `SPOND_USERNAME`, `SPOND_PASSWORD` | secrets – personal Spond admin account ([ADR-0010](adr/0010-spond-integration.md)); rotate when the owner changes | environment `production` (Phase 5) |
| `FRONTEND_ORIGINS` (comma-separated; SWA's default hostname until issue 6 is done, pre-launch `https://ny.tastaskolekorps.no`, cutover `ny` + `www`, then `https://www.tastaskolekorps.no`) | variable | environment `production` |

## 3. Issue-driven development

Every change starts as a GitHub issue; every PR closes (or references) an issue.

### Issue types

Feature, Bug and Spike have issue forms in [`.github/ISSUE_TEMPLATE/`](../.github/ISSUE_TEMPLATE/). Epic, Chore and Docs have no form: open a blank issue, write the sections below and set the Type field and label yourself.

| Issue | Type | Label | Sections |
|----------|------|-------|----------|
| Feature | `Feature` | `type:feature` | User story ("Som medlem vil jeg … slik at …"), role(s), acceptance criteria (checkboxes, Given/When/Then), API endpoints affected, UI screens, tests required (integration/E2E), privacy notes, out of scope |
| Bug | `Bug` | `type:bug` | Steps to reproduce, expected, actual, role, browser/device, screenshot |
| Spike | `Spike` | `type:spike` | Question to answer, time box, deliverable (ADR update / doc), decision needed from |
| Epic | `Epic` | `type:epic` | Goal, sub-issues checklist (GitHub sub-issues), exit criteria |
| Chore/Docs | `Chore` / `Docs` | `type:chore` / `type:docs` | What and why |

Every issue gets **both** GitHub's **Type** field and exactly one `type:*` label. They must match, as in the table. GitHub's built-in `Task` type is not used.

```bash
gh issue create --title "<title>" --body-file <file> --type Feature --label "type:feature"
gh issue edit 23 --type Chore --add-label "type:chore"   # existing issue; remove any other type:* label
```

Templates must set both too: `type:` and `labels:` as top-level keys in issue forms, or in the front matter of Markdown templates ([GitHub docs](https://docs.github.com/en/communities/using-templates-to-encourage-useful-issues-and-pull-requests/configuring-issue-templates-for-your-repository)).

### Labels (reuse existing ones in the repo)

- Type (exactly one, in addition to the Type field): `type:feature`, `type:bug`, `type:spike`, `type:chore`, `type:docs`, `type:epic`.
- Priority: `priority:p0` (blocking), `priority:p1` (now), `priority:p2` (next).
- Decision: `go:yes`, `go:no`, `go:needs-research`.
- Area/feature labels (created with the backlog): `area:api`, `area:web`, `area:infra`, `area:ci`, `feature:pages`, `feature:media`, `feature:tilsynsvakt`, `feature:flaskeinnsamling`, `feature:spond`, `feature:social`, `feature:auth`.
- Milestones = roadmap phases (`Phase 0 – Foundations` … `Phase 7 – Decommission`).

### Project board Status

The Status field in the [Tasta skolekorps website](https://github.com/orgs/tasta-skolekorps/projects/1) project must always match the real state of the issue. GitHub's built-in project automations cover part of this; whoever works on the issue (agent or person) does the rest.

| Event | Status | How |
|-------|--------|-----|
| Issue added to the project | `Todo` | Automatic |
| Work starts | `In Progress` | **Manual**, before the first edit |
| PR linked to the issue (`Closes #N`) | `In Progress` | Automatic |
| Work stops without finishing | `Todo` | **Manual** |
| Issue closed | `Done` | Automatic; check it, and set it manually if it did not change |
| Issue reopened | `In Progress` if work resumes at once, otherwise `Todo` | **Manual** (it stays `Done` otherwise) |

**Agents** use the `projects_write` tool from the `github-projects` MCP server (configured in `.mcp.json`) when it is available. The client may add a server prefix to the tool name. If the tool is missing or the call fails, use the `gh` command below.

```json
{
  "method": "update_project_item",
  "owner": "tasta-skolekorps",
  "project_number": 1,
  "item_owner": "tasta-skolekorps",
  "item_repo": "site",
  "issue_number": 23,
  "updated_field": { "name": "Status", "value": "In Progress" }
}
```

One-time setup: after pulling the config, restart the session and sign in to `github-projects` from your client, with an account that has the `project` scope. In the Copilot app: **Settings > the project > Repository customizations > MCP servers > Sign in**.

**People** use `gh`:

```bash
# Set Status: "Todo", "In Progress" or "Done". Prints nothing on success.
gh project item-edit 1 --owner tasta-skolekorps --url https://github.com/tasta-skolekorps/site/issues/23 --field Status --value "In Progress"

# Check Status
gh issue view 23 --json projectItems --jq '.projectItems[0].status.name'
```

Setting Status with `gh` needs the `project` token scope. Add it once with `gh auth refresh -s project`.

### Branches, commits, PRs

- Branch: `squad/{issue-number}-{slug}`, e.g. `squad/23-member-login`, `squad/41-swap-accept-409`, `squad/7-swa-provisioning`. The issue type is shown by its Type field and `type:*` label, not the branch name.
- Commits: English, imperative ("Add member login endpoint"). Conventional Commits prefixes optional.
- PR title: same as the issue title; PR body starts with **`Closes #N`** (or `Refs #N` for partial work) so the issue is linked and auto-closed on merge.
- Always write the PR body with the `pr` skill ([Agent skills](#agent-skills-apm)): the `Closes #N`/`Refs #N` line stays first, followed by the skill's Summary, Evidence (screenshots, tests added) and Merge Danger sections, then the template's checklist.
- PR template ([`.github/pull_request_template.md`](../.github/pull_request_template.md)): `Closes #N`, Summary, Evidence (screenshots for UI, which tests added), Merge Danger, checklist (docs updated, no secrets, Norwegian UI texts reviewed, privacy rules respected) and the [definition of done](#4-definition-of-done).
- Squash merge → deploy. Small PRs (one issue each). No direct pushes to `main`, including docs.

### Agent skills (APM)

[APM](https://microsoft.github.io/apm/) (Agent Package Manager) manages the third-party agent skills declared in `apm.yml`: `pr`, `grill-me` and `grilling` (required by `grill-me`) from [mattpocock/skills](https://github.com/mattpocock/skills). `apm.lock.yaml` and the deployed files in `.agents/skills/` are committed, so the skills work on a fresh clone without APM. Do not edit the deployed files by hand. The skills in `.github/skills/` and `.squad/skills/` are Squad's, not APM's.

| Task | How |
|------|-----|
| Use | `/grill-me <plan or idea>` to be interviewed about a plan before building it; `/pr` (or ask Copilot to "use the pr skill") to write a PR body |
| Restore | `apm install --frozen` |
| Verify | `apm install --frozen`, then `apm audit --ci` (the audit needs the downloaded packages in `apm_modules/`) |
| Update | `apm outdated`, change `ref` in `apm.yml` to the new tag, then `apm install` |
| Add a skill | `apm install mattpocock/skills#<current ref> --skill <name>` (keeps the existing ones) |

After an update or addition, review the diff in `.agents/skills/` and commit it together with `apm.yml` and `apm.lock.yaml`.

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
