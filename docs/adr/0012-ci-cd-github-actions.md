# ADR-0012: CI/CD with GitHub Actions; production-only deploy on merge to `main`

Status: Accepted (production-only, PRs for all changes and `main` ruleset confirmed by Leif 2026-12-16) · Date: 2026-12-16

## Context

User requirements: GitHub Actions, PR checks that run tests, production only, deploy on merge to `main`.

## Decision

- `pr.yml`: required jobs `api`, `web`, `e2e`, `apphost` on every PR to `main` ([workflow.md §1](../workflow.md#1-pr-checks)).
- `deploy.yml`: on push to `main` → tests → OIDC login → `aspire deploy` (API + infra) → SWA upload → smoke test, in GitHub environment `production` restricted to `main`.
- Branch ruleset on `main`, **created by Leif**: PR required for **all** changes (code and docs), required checks `api`, `web`, `e2e`, `apphost`, squash-only, linear history.
- Dependabot for NuGet, npm, Actions.
- Trunk-based: short-lived branches → PR → squash-merge into `main`. **No `dev`/`preview` branches** (Leif: "Use PRs for all changes"; differs from the sibling repos' Squad workflow).
- Deploy secrets: Leif provides `MEMBER_PASSWORD`/`ADMIN_PASSWORD` (and the Spond credentials) as `production` environment secrets; `aspire deploy` pushes them into ACA secrets ([ADR-0008](0008-cookie-auth-shared-passwords.md)).

## Alternatives

- **Staging environment / SWA preview environments** – SWA Free gives 3 preview environments, but the API has no per-PR instance, so previews would hit production data. Not now.
- **Manual approval gate** on `production` – optional (required reviewer), can be switched on any time.

## Consequences

- Every merge goes live → PR checks and smoke tests are the safety net; rollback = revert PR (new deploy) or activate previous ACA revision.
- The repo is public, so standard GitHub-hosted runners are free. Its workflow logs are public too: secrets and Azure IDs must be masked.
