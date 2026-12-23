# ADR-0007: SWA ↔ API – same-site custom domains + credentialed CORS (pre-launch on `ny.`, cutover to `www.`)

Status: Accepted (DNS ownership and `ny.` hostname confirmed by Leif 2026-12-16) · Date: 2026-12-16

## Context

The SPA is on SWA Free; the API is on ACA. SWA Free **cannot** link/proxy to a Container App (Standard only). Auth uses cookies. If the SPA runs on `*.azurestaticapps.net` and the API on `*.azurecontainerapps.io`, they are different **sites** (both are on the Public Suffix List), so the auth cookie is a *third-party* cookie: it needs `SameSite=None` and is blocked by Safari (ITP) and by browsers that restrict third-party cookies. That breaks login for many users.

Leif (2026-12-16): the **dev team controls DNS** for `tastaskolekorps.no`, but the **existing site keeps the domain for now** (apex/`www`). Leif: "ny. is OK, nvm the current site" – the old site needs no action from us beyond the DNS switch. The new site must run in production *before* it takes over `www`.

## Decision

### Hostnames

| Phase | Frontend (SWA) | API (ACA) | Apex / `www` |
|-------|----------------|-----------|--------------|
| **Pre-launch** | `https://ny.tastaskolekorps.no` | `https://api.tastaskolekorps.no` | Old site (untouched) |
| **After cutover** | `https://www.tastaskolekorps.no` (canonical) | `https://api.tastaskolekorps.no` (unchanged) | Apex → 301 to `www` |

Why `ny.` + `api.`:

- Both are on the registrable domain `tastaskolekorps.no` → requests from the SPA to the API are **same-site**, so a `SameSite=Lax` first-party cookie works in Safari/ITP, Chrome and Firefox, before and after cutover.
- Neither record collides with the old site, so the dev team can create them now (Phase 0) without touching apex/`www`.
- **`api.` never changes.** The cookie is host-only on `api.`, so the cutover changes only the frontend origin: existing logins survive, and the API URL baked into the frontend build stays the same.
- `ny` ("new") is short, Norwegian and self-explanatory for testers; it is temporary and retired after cutover. Alternatives considered: `beta.`/`test.` (sound unfinished or non-production), `nett.`/`app.` (would become permanent clutter).

### Cookies, CORS and CSRF

1. The SPA calls `https://api.tastaskolekorps.no/api/...` with `fetch(..., { credentials: "include" })` (`VITE_API_BASE_URL`).
2. API CORS allows exactly the origins in **`Frontend:Origins`** (list), `AllowCredentials()`, headers `X-Requested-With`, `Content-Type`. Pre-launch: `https://ny.tastaskolekorps.no`. During cutover: `ny` + `www`. After cutover: `https://www.tastaskolekorps.no` only (plus apex only if it serves the SPA instead of redirecting). The same list drives the `Origin` check and the Blob CORS rule for uploads ([ADR-0005](0005-file-storage-azure-blob.md)).
3. Auth cookie `__Host-tsk_auth`: `HttpOnly; Secure; SameSite=Lax; Path=/`, **host-only on `api.tastaskolekorps.no`**, no `Domain` attribute. It is same-site for requests from `ny.` and `www.`, so all browsers send it.
4. CSRF: require `X-Requested-With: tsk-site` on unsafe methods (custom header ⇒ CORS preflight ⇒ only allow-listed origins pass) and check `Origin`. SameSite alone is not enough because **other hosts under `tastaskolekorps.no` are same-site** – the old site on apex/`www` until cutover, `tilsynsvakt.` on GitHub Pages. The `__Host-` prefix also stops those hosts from overwriting our cookie with a `Domain=tastaskolekorps.no` cookie ("cookie tossing").
5. Locally: the Vite dev server proxies `/api` to the API → same-origin, no CORS needed.
6. Pre-launch only: `ny.` serves `X-Robots-Tag: noindex` and a `robots.txt` that disallows crawling, so search engines don't index a second copy. Both are removed in the cutover PR.

### Cutover plan (`www`/apex → new site)

Backlog item C1 ([workflow.md § Backlog](../workflow.md#5-proposed-initial-backlog)). Timing is decided in C1 (default: when Phase 1 is done and the board has approved the content).

1. **Prepare (≥ 48 h before):** **set the API back to `minReplicas = 1`** in the AppHost and deploy (it is 0 during development, [ADR-0006](0006-hosting-aca-and-swa.md)); lower the TTL of the apex/`www` records to 300 s. Change only these web records; leave all other records (e.g. mail) untouched. No backup or redirect map of the old site (Leif: "nvm the current site").
2. **Add the custom domain in SWA:** add `www.tastaskolekorps.no` to the SWA resource (CNAME validation needs the CNAME to point at the SWA hostname, so do it in the change window) and, if used, the apex (TXT validation + ALIAS/ANAME or A record – ⚠️ depends on the DNS provider supporting apex aliasing). SWA issues free TLS certificates automatically; wait until the domain shows *Ready* and `https://www.` serves the new site.
3. **SWA Free allows 2 custom domains** (verified, ADR-0006). Pre-launch uses 1 (`ny`). After cutover use `www` + apex; remove `ny` (if apex can't be hosted on SWA, keep `ny` and redirect the apex with the DNS provider's web forwarding ⚠️ HTTPS support varies). A small SPA guard redirects any non-canonical host to `https://www.tastaskolekorps.no` + path, and every page sets `<link rel="canonical">`.
4. **CORS/origins:** deploy with `FRONTEND_ORIGINS=https://ny…,https://www…` before switching DNS; after cutover and a grace period (1–2 weeks), deploy with `www` only. `api.` and its managed certificate are untouched.
5. **Remove pre-launch noindex**, submit the sitemap, smoke-test (`@smoke` against `www`, login in Safari/iOS).
6. **Rollback:** point `www`/apex records back to the old host (TTL 300 s makes this quick) – possible as long as the old site is still running.
7. **Old site's fate:** not handled by this project – no action beyond the DNS switch (Leif). Historic content comes from lydenavtasta.no instead (issue 12).

## Alternatives

| Option | Cost | Cookie behaviour | Verdict |
|--------|------|------------------|---------|
| Default Azure hostnames + `SameSite=None` | 0 | Third-party cookie → blocked in Safari/when 3P cookies are off | ❌ Rejected |
| **Same-site custom domains + CORS (`ny.`/`api.` → `www.`/`api.`)** | 0 | First-party, `SameSite=Lax` | ✅ Chosen |
| Wait for cutover before deploying anything | 0 | Same | ❌ Blocks testing in production for months |
| Pre-launch pair on a different domain (e.g. a spare `.no`) | ~NOK 100/yr | Same-site within that domain, but the API host and cookie change at cutover | ❌ Everyone re-logs in; double DNS/TLS work |
| SWA Standard linked backend (`/api` proxy) | ~USD 9/month ⚠️ | Same-origin; simplest | Fallback |
| SPA served by the API container | 0 | Same-origin | Fallback (loses CDN, couples deploys) |
| Token in `localStorage` (as tilsynsvakt does today) | 0 | No cookies | ❌ User asked for cookies; XSS-exposed tokens |

## Consequences

- Phase 0 needs only two new DNS records (`ny`, `api`) plus the ACA `asuid` TXT record – no change to the old site.
- Every API call is cross-origin → CORS preflight for unsafe methods (one extra round trip; cache with `Access-Control-Max-Age`).
- The allowed-origins list is configuration, not code; cutover is a config deploy + DNS change.
- Spike S1 verifies the cookie on `ny.`/`api.` in Safari (iOS + macOS), Chrome and Firefox before building on it.
