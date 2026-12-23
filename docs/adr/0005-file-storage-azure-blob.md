# ADR-0005: File storage – Azure Blob Storage, all stored media private (Member/Admin), served via API-checked short-lived SAS

Status: Accepted (visibility rule decided by Leif 2026-12-16) · Date: 2026-12-16

## Context

User requirement: Azure Storage for files. Needs: media library (photos, maybe video), images inside WYSIWYG pages, page HTML bodies, Rodeark map tile cache (optional), Data Protection keys. ACA bandwidth/CPU is free only within the grant; streaming large files through the API wastes it.

Leif (2026-12-16): **"Only youtube-videos and the likes should be public."** Photos of children need guardian consent; keeping every stored file behind login avoids publishing them by mistake.

## Decision

- **Nothing in Blob storage is publicly readable.** The storage account has `allowBlobPublicAccess = false`; every container is private. There is no `media-public` container.
- Containers in the shared storage account (see [architecture.md §5.2](../architecture.md#52-blobs)): `pages`, `media`, `uploads`, `dataprotection`.
- **Visibility of stored media:** `Member` (default) or `Admin` (e.g. drafts, unreleased albums) per album, enforced by the API. "Public" is not an option for stored files.
- **Public media = external embeds only** – YouTube (and similar providers on an allow-list, see [ADR-0015](0015-social-media-and-external-embeds.md)). The media library stores only metadata for these (provider, video id, title, visibility) in Tables; the file lives with the provider.
- **Serving stored media:** `GET /api/media/{id}/content?size=thumb|full` → cookie auth + visibility check → `302` to a **user-delegation SAS** URL for that single blob (read-only, expiry ≤ 5 min, HTTPS only), with `Cache-Control: private, no-store` on the redirect. Anonymous → `401`, Member requesting Admin-only media → `403`. Gallery list responses return the same API URLs (not raw SAS), so stored page HTML never contains expiring URLs. `<img>` requests from `ny.`/`www.` to `api.` carry the same-site cookie ([ADR-0007](0007-frontend-api-communication-and-cookies.md)).
- **Public pages may not embed stored media.** The page save endpoint rejects a page with visibility Public whose HTML references `/api/media/...` (`400`, code `public_page_member_media`); the editor warns first. Site design images (logo, header graphics) are static assets in `web/public`, not media-library items.
- **Uploads** go browser → `uploads` directly using a short-lived, single-blob, write-only user-delegation SAS issued by the API to Admins; the API then validates type/size, generates thumbnails and moves the result into `media`, recording metadata in Tables.
- API managed identity roles: Storage Blob Data Contributor + Storage Blob Delegator. Blob CORS rule allows the `Frontend:Origins` list for `PUT` (uploads).
- Locally: same containers in Azurite.

## Alternatives

- **Anonymous-read `media-public` container** (previous proposal) – cheapest to serve, but contradicts Leif's rule and requires enabling account-level public access. Rejected.
- **Proxy all file bytes through the API** – simplest auth, but costs ACA compute/bandwidth and hits request size limits for video. Used only as a fallback for thumbnails if redirect + SAS causes problems.
- **Long-lived SAS URLs embedded in pages** – no API hop, but leaked URLs stay valid and can't be revoked per user. Rejected.
- **Azure Front Door / CDN in front of blobs** – faster globally, but not free; unnecessary for a local band.
- **Store media on SWA** – 250 MB app limit, requires redeploy per upload and would be public. Rejected.

## Consequences

- Every stored image costs one API request (redirect) – cheap; from go-live the API is always on (ADR-0006), so no cold start.
- A leaked SAS URL is valid for at most 5 minutes; logging out does not revoke URLs already issued (accepted).
- Public pages can only show text, static site assets and allow-listed external embeds; if the board later wants public photos, that needs a new decision (plan question 22, deferred to issue 13).
- Need a blob CORS configuration in the AppHost (verify it can be set through `ConfigureInfrastructure` ⚠️).
- Thumbnail generation in the API (e.g. ImageSharp – ⚠️ check its licence; SkiaSharp as MIT alternative).
