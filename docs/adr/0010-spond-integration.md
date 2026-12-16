# ADR-0010: Spond integration via own server-side client for the unofficial API

Status: Proposed · Date: 2026-12-16

## Context

Requirement: read and index Spond data, and create/update Spond events. **Spond has no official public API.** Known options:

- Spond's private web API (`https://api.spond.com/core/v1/...`, login `POST /core/v1/auth2/login` → bearer token) – used by the web app; undocumented, can change without notice; use may conflict with Spond's terms (⚠️ not reviewed).
- [Olen/Spond](https://github.com/Olen/Spond) – Python, **GPL-3.0**, ~99 stars, active (pushed 2026-12). Read/update events, no create/delete in v1.2.1.
- [ArizonaGreenTea05/Spond.API](https://github.com/ArizonaGreenTea05/Spond.API) – C#, MIT, very small community (1 star). Read/update, no create/delete.
- **tilsynsvakt's own `Tilsynsvakt.SpondSync`** (.NET 10, this org) – login, group/subgroup lookup, list events with window splitting, create, update, delete, guardian invitations, ownership marker, dry-run default, extensive contract tests with mocks. Running in production every 15 minutes.

## Decision

- Port tilsynsvakt's `SpondClient` into `api/src/Tsk.Site.Api/Infrastructure/Spond` behind **`ISpondClient`**; features use it only through their own services (`SpondEvents`, `Tilsynsvakt` roster sync, …).
- **Read/index:** scheduled job (every 15–60 min, 06–23 Oslo) reads events for group "Tasta Skolekorps - Medlemmer" in a rolling window and upserts a minimal projection (id, heading, start/end, location, public flag) into `SpondEvents`. No member/guardian personal data persisted.
- **Write:** only **owned** events (ownership marker in description, as today), always with dry-run preview in admin UI, fail-closed on unexpected shapes.
- **Scheduling host:** start with a **GitHub Actions cron** that runs the sync job (as tilsynsvakt does today; ⚠️ minutes count against the org plan because `site` is private), and move to an **ACA scheduled job** (`PublishAsScheduledAzureContainerAppJob`) if minutes become an issue.
- Credentials: dedicated Spond service account; `SPOND_USERNAME`/`SPOND_PASSWORD` only in secrets. No MFA support → account must not require it (⚠️ risk).
- Tests never call Spond: fake `ISpondClient` + recorded payload fixtures.

## Alternatives

- **Use Olen/Spond** – Python sidecar + GPL licence; rejected.
- **Use Spond.API (C#)** – immature, lacks create/delete; rejected.
- **iCal export from Spond** (if available for the group ⚠️ unverified) – read-only, stable, no credentials; worth checking in a spike as a safer *read* path.
- **Manual only** – no integration; contradicts requirement.

## Consequences / risks

- Breakage risk when Spond changes its API → sync fails closed, admin sees last successful sync time; site keeps showing the cached index.
- Terms-of-service and GDPR risk → data minimisation, Leif to confirm acceptance (open question 6).
- One shared Spond client replaces the separate tilsynsvakt workflow (Phase 5).
