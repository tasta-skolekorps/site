# ADR-0005: File storage – Azure Blob Storage with SAS for uploads and member media

Status: Proposed · Date: 2026-12-16

## Context

User requirement: Azure Storage for files. Needs: media library (photos, maybe video), images inside WYSIWYG pages, page HTML bodies, Rodeark map tile cache (optional), Data Protection keys. Some media is public, some member-only. ACA bandwidth/CPU is free only within the grant; streaming large files through the API wastes it.

## Decision

- Blob containers `pages`, `media-public`, `media-members`, `uploads`, `dataprotection` in the shared storage account (see [architecture.md §5.2](../architecture.md#52-blobs)).
- **Uploads** go browser → Blob directly using a short-lived, single-blob **user-delegation SAS** issued by the API to Admins; the API then validates type/size, generates thumbnails and records metadata in Tables.
- **Public media** served directly from `media-public` (anonymous read) – ⚠️ requires `allowBlobPublicAccess` on the account; if Aspire/Azure policy disallows it, serve public media through short-lived SAS too.
- **Member media** served via short-lived read SAS URLs returned only to authenticated Members.
- API managed identity roles: Storage Blob Data Contributor + Storage Blob Delegator. Blob CORS rule allows `https://www.tastaskolekorps.no` for PUT (uploads).
- Locally: same containers in Azurite.

## Alternatives

- **Proxy all files through the API** – simpler auth, but costs ACA compute/bandwidth and hits request size limits for video.
- **Azure Front Door / CDN in front of blobs** – faster globally, but not free; unnecessary for a local band.
- **Store media on SWA** – 250 MB app limit and requires redeploy per upload. Rejected.

## Consequences

- SAS URLs expire, so the frontend must refresh them (TanStack Query handles refetch).
- Need a blob CORS configuration in the AppHost (verify it can be set through `ConfigureInfrastructure` ⚠️).
- Thumbnail generation in the API (e.g. ImageSharp – ⚠️ check its licence; SkiaSharp as MIT alternative).
