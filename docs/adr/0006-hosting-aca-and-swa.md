# ADR-0006: Hosting – Azure Container Apps (Consumption) + Static Web Apps (Free)

Status: Proposed (hosting choice confirmed by Leif) · Date: 2026-12-16

## Context

Leif chose ACA Consumption for the API and SWA Free for the React frontend. Goal: ~0 NOK/month, production only.

Verified facts (2026-12-16):

- **ACA Consumption**: first 180,000 vCPU-seconds, 360,000 GiB-seconds and 2 million requests per **subscription** per month are free; scale-to-zero has no usage charge (Azure pricing page). Free managed TLS certificates for custom domains (CNAME directly to the app FQDN, app reachable for validation) (Learn).
- **SWA Free**: 100 GB bandwidth/month (no overage – hard cap), 250 MB per environment, 500 MB total, 2 custom domains, 3 preview environments, no SLA (Learn plans/quotas). **Linking a Container App as backend requires the Standard plan** (Learn "API support … with Azure Container Apps").

## Decision

- API: one Container App, 0.25 vCPU / 0.5 GiB, `minReplicas 0`, `maxReplicas 1`. Subscription, region, resource group and container registry are **decided at first deployment** (Leif: "ask when deploying" – open question 14); they are deployment parameters, never hardcoded in the AppHost.
- Frontend: SWA Free, `staticwebapp.config.json` with SPA `navigationFallback`, security headers and long cache for hashed assets.
- Both on custom domains under `tastaskolekorps.no`: pre-launch `ny.` (SWA) + `api.` (ACA) while the old site keeps apex/`www`; at cutover SWA takes `www` (+ apex). SWA Free's **2 custom domains** limit fits: `ny` before, `www` + apex after (see [ADR-0007](0007-frontend-api-communication-and-cookies.md) for the cutover plan).

## Alternatives

- **SWA Standard (~USD 9/month ⚠️ verify) with linked ACA backend** – same-origin `/api` proxy, simplest cookies; but costs money and SWA PR environments don't support linked backends. Kept as fallback.
- **Serve the SPA from the API container** – $0 and same-origin, but loses CDN, couples deploys, every page view wakes the container (cold start on the home page). Kept as fallback if the cookie approach fails.
- **App Service Free (F1)** – 60 CPU-min/day quota, no custom-domain TLS on Free. Rejected.

## Consequences

- Cold start of a few seconds after idle on the first API call; the public shell renders immediately from SWA, so only data loads wait. UI shows a loading state.
- The ACA free grant is shared with the sibling apps until they are decommissioned (ADR-0014).
- SWA's 100 GB cap is ample because media is served from Blob storage, not SWA.
- DNS is controlled by the dev team (confirmed by Leif); custom-domain validation records (`asuid` TXT for ACA, CNAME/TXT for SWA) are a manual, documented step in issue 6 and the cutover issue C1.
