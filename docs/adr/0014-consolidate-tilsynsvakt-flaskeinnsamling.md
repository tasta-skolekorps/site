# ADR-0014: Consolidate Tilsynsvakt and Flaskeinnsamling into the site

Status: Proposed · Date: 2026-12-16

## Context

Requirement: "All features from Tilsynsvakt" and "All features from Flaskeinnsamling". Both are separate public repos with their own static frontend (GitHub Pages), .NET 10 minimal API on ACA, Table Storage, and auth scheme (shared-password API key / admin key). Both already follow our target conventions closely (Aspire, Table Storage, ProblemDetails, tests).

## Decision

- Port both as **feature slices** (`Features/Tilsynsvakt`, `Features/Flaskeinnsamling`) in the site API and as feature folders in the React app, reusing their domain code and tests.
- Unify auth on site roles: guard actions → Member, admin actions → Admin. Public views stay public.
- Migrate data with a one-off tool in `tools/` (Table → Table copy, both already Table Storage) after a JSON backup.
- Redirect old URLs (`tilsynsvakt.tastaskolekorps.no`, `tasta-skolekorps.github.io/flaskeinnsamling/...`) to the new routes; keep printed/Spond links working.
- Archive old repos and delete their Azure resources after a full season runs on the new site (Phase 7).

## Alternatives

- **Keep them as separate apps and link/embed** – no porting work, but three logins, three deployments, three sets of docs; contradicts "all features" on one site.
- **Rewrite from scratch** – loses proven, tested behaviour (e.g. Spond edge cases, Rodeark tile retries).

## Consequences

- Ports are mostly mechanical; risk is in auth change and data migration – both covered by tests and a dry-run migration.
- Until Phase 7, the ACA free grant and Spond account are shared by three apps.
