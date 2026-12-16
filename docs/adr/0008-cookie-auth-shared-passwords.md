# ADR-0008: Auth – cookie authentication with shared Member and Admin passwords

Status: Proposed (model confirmed by Leif) · Date: 2026-12-16

## Context

Three roles: Public (no auth), Member (cookie, common password), Admin (cookie, different password). Volunteers and families; no appetite for per-person accounts. Tilsynsvakt today uses a shared password → HMAC-derived `X-Api-Key` in `localStorage`; Flaskeinnsamling uses an `X-Admin-Key` header.

## Decision

- ASP.NET Core **cookie authentication** (`AddAuthentication().AddCookie()`), roles `Member`, `Admin` (Admin ⇒ Member), policies `Member`/`Admin`.
- `POST /api/auth/login { password }`: compare (constant time) with configured **Member** and **Admin** password hashes; issue cookie with role + `pwv` (password version) claim. `POST /api/auth/logout`, `GET /api/auth/me`.
- Passwords are ACA secrets populated from GitHub environment secrets via Aspire parameters; the API refuses to start in production without them.
- Cookie attributes and CSRF per [ADR-0007](0007-frontend-api-communication-and-cookies.md); API returns 401/403 instead of redirects.
- Rotation: changing a password changes `pwv` → `OnValidatePrincipal` rejects old cookies → everyone re-logs in.
- Login rate limited per IP; failed attempts logged (without the password).
- Data Protection key ring persisted in Blob storage so cookies survive scale-to-zero/redeploys.

## Alternatives

- **Per-user accounts with Entra External ID / social login** – audit trail and individual revocation, but onboarding friction for families and more setup. Revisit if "who changed what" becomes important.
- **API keys in headers/localStorage** (current sibling apps) – vulnerable to XSS exfiltration, not what was requested.
- **SWA built-in auth** – Free plan only has pre-configured providers (GitHub/Entra) and role invitations (max 25) – doesn't model a shared password.

## Consequences

- No individual accountability: anyone with the admin password is "Admin". Page revisions record only role + timestamp.
- Leaked member password ⇒ rotate and redistribute (via Spond, as today).
- Tilsynsvakt guards will use the Member password instead of the separate tilsynsvakt password (open question 10).
