# ADR-0012: CI/CD with GitHub Actions; production-only deploy on merge to `main`

Status: Proposed (production-only confirmed by Leif) · Date: 2026-12-16

## Context

User requirements: GitHub Actions, PR checks that run tests, production only, deploy on merge to `main`.

## Decision

- `pr.yml`: required jobs `api`, `web`, `e2e`, `apphost` on every PR to `main` ([workflow.md §1](../workflow.md#1-pr-checks)).
- `deploy.yml`: on push to `main` → tests → OIDC login → `aspire deploy` (API + infra) → SWA upload → smoke test, in GitHub environment `production` restricted to `main`.
- Branch ruleset on `main`: PR required, required checks, squash-only, linear history.
- Dependabot for NuGet, npm, Actions.
- Trunk-based: short-lived branches → PR → squash-merge into `main`. No `dev`/`preview` branches (differs from the sibling repos' Squad workflow – open question 17).

## Alternatives

- **Staging environment / SWA preview environments** – SWA Free gives 3 preview environments, but the API has no per-PR instance, so previews would hit production data. Not now.
- **Manual approval gate** on `production` – optional (required reviewer), can be switched on any time.

## Consequences

- Every merge goes live → PR checks and smoke tests are the safety net; rollback = revert PR (new deploy) or activate previous ACA revision.
- Private repo ⇒ Actions minutes usage should be monitored.
