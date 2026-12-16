# ADR-0007: SWA ↔ API – same-site custom domains + credentialed CORS

Status: Proposed · Date: 2026-12-16

## Context

The SPA is on SWA Free; the API is on ACA. SWA Free **cannot** link/proxy to a Container App (Standard only). Auth uses cookies. If the SPA runs on `*.azurestaticapps.net` and the API on `*.azurecontainerapps.io`, they are different **sites** (both are on the Public Suffix List), so the auth cookie is a *third-party* cookie: it needs `SameSite=None` and is blocked by Safari (ITP) and by browsers that restrict third-party cookies. That breaks login for many users.

## Decision

1. Put both on the same registrable domain: **`www.tastaskolekorps.no` → SWA** and **`api.tastaskolekorps.no` → Container App** (free managed certs on both).
2. The SPA calls `https://api.tastaskolekorps.no/api/...` with `fetch(..., { credentials: "include" })`.
3. API CORS: allow exactly `https://www.tastaskolekorps.no` (configurable `Frontend:Origin`), `AllowCredentials()`, allow header `X-Requested-With`, `Content-Type`.
4. Auth cookie `__Host-tsk_auth`: `HttpOnly; Secure; SameSite=Lax; Path=/`, host-only on `api.` – it is **first-party/same-site** for requests from `www.`, so all browsers send it.
5. CSRF: require `X-Requested-With: tsk-site` on unsafe methods (custom header ⇒ CORS preflight ⇒ only our origin passes) and check `Origin`. Sibling subdomains (e.g. `tilsynsvakt.` on GitHub Pages) are same-site, so SameSite alone is not enough.
6. Locally: Vite dev server proxies `/api` to the API → same-origin, no CORS needed.

## Alternatives

| Option | Cost | Cookie behaviour | Verdict |
|--------|------|------------------|---------|
| Default Azure hostnames + `SameSite=None` | 0 | Third-party cookie → blocked in Safari/when 3P cookies are off | ❌ Rejected |
| **Same-site custom domains + CORS** | 0 | First-party, `SameSite=Lax` | ✅ Chosen |
| SWA Standard linked backend (`/api` proxy) | ~USD 9/month ⚠️ | Same-origin; simplest | Fallback |
| SPA served by the API container | 0 | Same-origin | Fallback (loses CDN, cold start on page loads) |
| Token in `localStorage` (as tilsynsvakt does today) | 0 | No cookies | ❌ User asked for cookies; XSS-exposed tokens |

## Consequences

- **Requires DNS control of `tastaskolekorps.no`** (open question 2) before auth works in production; Phase 0 includes the domain setup.
- Every API call is cross-origin → CORS preflight for unsafe methods (one extra round trip; cache with `Access-Control-Max-Age`).
- Spike S1 verifies the cookie in Safari (iOS + macOS), Chrome and Firefox before building on it.
