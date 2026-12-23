# ADR-0006: Hosting – Azure Container Apps (Consumption) + Static Web Apps (Free)

Status: Accepted (hosting choice, always-on API and deploy-time placement confirmed by Leif 2026-12-16) · Date: 2026-12-16

## Context

Leif chose ACA Consumption for the API and SWA Free for the React frontend. Goal: as cheap as possible, production only. Leif (2026-12-16): **"Delay is not ok, keep APIs running"** – scale-to-zero cold starts are not acceptable.

Verified facts (2026-12-16):

- **ACA Consumption**: first 180,000 vCPU-seconds, 360,000 GiB-seconds and 2 million requests per **subscription** per month are free; scale-to-zero has no usage charge (Azure pricing page). With a minimum replica count, the replica is billed at the **idle rate** while inactive and the **active rate** while starting, processing requests, or above the thresholds (vCPU > 0.01 cores or > 1,000 bytes/s received) (Azure pricing page). Free managed TLS certificates for custom domains (CNAME directly to the app FQDN, app reachable for validation) (Learn).
- **ACA rates** (Azure Retail Prices API, Consumption "Standard" meters, USD; regions are *examples* – the real region is chosen at first deployment):

  | Meter | Norway East | West Europe |
  |-------|-------------|-------------|
  | vCPU idle, per s | 0.000003 | 0.000004 |
  | vCPU active, per s | 0.000024 | 0.000034 |
  | Memory idle = active, per GiB-s | 0.000003 | 0.000004 |

- **SWA Free**: 100 GB bandwidth/month (no overage – hard cap), 250 MB per environment, 500 MB total, 2 custom domains, 3 preview environments, no SLA (Learn plans/quotas). **Linking a Container App as backend requires the Standard plan** (Learn "API support … with Azure Container Apps").

## Decision

- API: one Container App, 0.25 vCPU / 0.5 GiB, **`minReplicas 1`, `maxReplicas 1`** (always on – no cold starts). Subscription, region, resource group and container registry are **decided at first deployment** (Leif: "ask when deploying" – open question 14); they are deployment parameters, never hardcoded in the AppHost.
- **Cost of always-on** (one replica, 30.4-day month = 657,000 vCPU-s + 1,314,000 GiB-s; after the free grant 477,000 vCPU-s + 954,000 GiB-s billable): mostly idle ≈ **USD 4.3/month** (Norway East) / ≈ USD 5.7 (West Europe); 100 % active ≈ USD 14.3 / ≈ USD 20.0. Realistic for a small band: **≈ USD 4–6/month**. ⚠️ Assumes the free grant is not already consumed by other apps in the same subscription (the sibling apps until retired), and that the app stays below the idle thresholds when nobody uses it (no busy background loops; health probes are light) – check the first invoice.
- Frontend: SWA Free, `staticwebapp.config.json` with SPA `navigationFallback`, security headers and long cache for hashed assets.
- Both on custom domains under `tastaskolekorps.no`: pre-launch `ny.` (SWA) + `api.` (ACA) while the old site keeps apex/`www`; at cutover SWA takes `www` (+ apex). SWA Free's **2 custom domains** limit fits: `ny` before, `www` + apex after (see [ADR-0007](0007-frontend-api-communication-and-cookies.md) for the cutover plan).

## Alternatives

- **SWA Standard (~USD 9/month ⚠️ verify) with linked ACA backend** – same-origin `/api` proxy, simplest cookies; but costs money and SWA PR environments don't support linked backends. Kept as fallback.
- **Serve the SPA from the API container** – $0 extra and same-origin, but loses CDN and couples deploys. Kept as fallback if the cookie approach fails.
- **Scale to zero (`minReplicas 0`)** – ~USD 0, but a few seconds' cold start after idle. Rejected by Leif ("Delay is not ok").
- **App Service Free (F1)** – 60 CPU-min/day quota, no custom-domain TLS on Free. Rejected.

## Consequences

- No cold starts: the API answers immediately at any time; costs ≈ USD 4–6/month instead of ~0.
- One always-running replica means in-process state (rate limiting, tile cache) stays warm; still `maxReplicas 1`, so restarts/redeploys are the only interruptions (Data Protection keys in Blob keep cookies valid).
- The ACA free grant is shared with the sibling apps until they are decommissioned (ADR-0014).
- SWA's 100 GB cap is ample because media is served from Blob storage, not SWA.
- DNS is controlled by the dev team (confirmed by Leif); custom-domain validation records (`asuid` TXT for ACA, CNAME/TXT for SWA) are a manual, documented step in issue 6 and the cutover issue C1.
