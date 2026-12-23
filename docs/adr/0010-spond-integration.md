# ADR-0010: Spond integration via own server-side client for the unofficial API

Status: Accepted (scope, account and risk accepted by Leif 2026-12-16) · Date: 2026-12-16

## Context

Requirement: read and index Spond data, and create/update Spond events. **Spond has no official public API.** Known options:

- Spond's private web API (`https://api.spond.com/core/v1/...`, login `POST /core/v1/auth2/login` → bearer token) – used by the web app; undocumented, can change without notice; use may conflict with Spond's terms (⚠️ not reviewed).
- [Olen/Spond](https://github.com/Olen/Spond) – Python, **GPL-3.0**, ~99 stars, active (pushed 2026-12). Read/update events, no create/delete in v1.2.1.
- [ArizonaGreenTea05/Spond.API](https://github.com/ArizonaGreenTea05/Spond.API) – C#, MIT, very small community (1 star). Read/update, no create/delete.
- **tilsynsvakt's own `Tilsynsvakt.SpondSync`** (.NET 10, this org) – login, group/subgroup lookup, list events with window splitting, create, update, delete, guardian invitations, ownership marker, dry-run default, extensive contract tests with mocks. Running in production every 15 minutes.

## Decision

- Port tilsynsvakt's `SpondClient` into `api/src/Tsk.Site.Api/Infrastructure/Spond` behind **`ISpondClient`**; features use it only through their own services (`SpondEvents`, `Tilsynsvakt` roster sync, …).
- **Account (Leif):** a **personal Spond admin account** – "reads everything, updates events for Tilsynsvakt. We accept the risk." Credentials `SPOND_USERNAME`/`SPOND_PASSWORD` only as GitHub environment secrets → ACA secrets; never in the repo, logs or frontend. Who owns the account is recorded with the board, not in this repo.
- **Read:** the client may read everything the account can see, but the site **stores only**:
  - `SpondEvents` index: for events in the band's group(s) in a rolling window (scheduled every 15–60 min, 06–23 Oslo): event id, heading, start/end, location, group/subgroup id, `ownedBySite` flag, site visibility (set by Admin) – for the calendar.
  - Tilsynsvakt: the Spond member/guardian **ids** needed for invitations, linked to existing guard records (name + phone are already stored by Tilsynsvakt).
  - **Not stored:** member/guardian profiles, contact details of others, attendance/responses, chat/posts, payments, birth dates. Member data needed for matching (e.g. phone → member id) is read in memory during a sync run and discarded; never logged.
- **Write:** **only create/update of Tilsynsvakt duty events** (today's roster sync behaviour – ownership marker in description, guardian invites, 48 h reminder, manual-event skip, dry-run default). Any other write – e.g. Flaskeinnsamling reception events, concerts – is out of scope until Leif decides otherwise. Today's sync also replaces/cancels its *own* owned events when a shift changes ⚠️ (confirm this counts as "updates"; behaviour is kept as-is). Fail closed on unexpected shapes.
- **Scheduling host:** start with a **GitHub Actions cron** that runs the sync job (as tilsynsvakt does today; standard runners are free because `site` is public). An **ACA scheduled job** (`PublishAsScheduledAzureContainerAppJob`) is the alternative if the cron does not work well enough.
- Tests never call Spond: fake `ISpondClient` + recorded payload fixtures.

## Alternatives

- **Use Olen/Spond** – Python sidecar + GPL licence; rejected.
- **Use Spond.API (C#)** – immature, lacks create/delete; rejected.
- **iCal export from Spond** (if available for the group ⚠️ unverified) – read-only, stable, no credentials; worth checking in a spike as a safer *read* path.
- **Manual only** – no integration; contradicts requirement.

## Consequences / risks

- Breakage risk when Spond changes its API → sync fails closed, admin sees last successful sync time; site keeps showing the cached index.
- Terms-of-service risk of the unofficial API: **accepted by Leif**. Mitigation: data minimisation, polite polling (≤ every 15 min, 06–23), fail closed.
- **Personal-account dependency / bus factor:** the integration works only while that person has a Spond admin role in the group. Mitigation (Leif: "Board members also have admin in Spond"): **another board member can take over** – either the integration switches to their admin account, or they edit the Tilsynsvakt events directly in Spond while it is down. Rotation runbook (issue 26): new owner logs in once, the dev team replaces both secrets and redeploys, run a dry-run sync to confirm the site still recognises and updates its owned events. Trigger it when the person leaves the board/band or changes password.
- **Login fragility:** the client cannot do 2FA/MFA or captcha. If the owner enables 2FA, changes password or Spond challenges the login, sync stops → fails closed, admin page shows last successful sync, the scheduled job fails visibly (Actions/ACA job failure alert). The owner must be told not to enable 2FA on this account.
- **GDPR:** a personal account with access to children's and guardians' data is used by a machine. The band is the controller; the privacy page must describe the Spond integration and its purpose; only the fields above are persisted; secrets are limited to the `production` environment; sync logs contain counts and event ids only.
- One shared Spond client replaces the separate tilsynsvakt workflow (Phase 5). Until then the old tilsynsvakt workflow keeps its own credentials; at the switch, only one sync may write.
