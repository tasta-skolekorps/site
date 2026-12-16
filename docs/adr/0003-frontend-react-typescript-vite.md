# ADR-0003: Frontend – React + TypeScript + Vite with feature folders and service DI

Status: Proposed · Date: 2026-12-16

## Context

User requirements: React with TypeScript, feature folders, components and services, DI. Hosted as static files on Static Web Apps; orchestrated locally by Aspire.

## Decision

- **Vite** SPA (React + TS strict), React Router, TanStack Query.
- `web/src/features/<feature>/{components,services,hooks,routes.tsx}`; shared design-system components in `web/src/shared/components`.
- **Services** (API access + client logic) are created in one composition root and injected via a React context (`ServicesProvider`/`useServices`). Components never call `fetch`.
- API types generated from the backend OpenAPI document (`openapi-typescript` + `openapi-fetch`).
- Aspire runs it with `AddViteApp` from `Aspire.Hosting.JavaScript` (verified in Aspire docs); Vite dev proxy for `/api`.

## Alternatives

- **Next.js / Remix (SSR)** – needs a Node server (not static SWA Free friendly), more moving parts. SEO for public pages is acceptable with an SPA for a band site; revisit if needed (e.g. pre-rendering public pages).
- **Create React App** – deprecated.
- **Hand-written API client** – drift-prone.
- **Inversify-style DI container** – overkill; React context is idiomatic.

## Consequences

- Public pages are client-rendered; social previews (Open Graph) need either static meta defaults or a later pre-render step – open item.
- Lazy-loaded feature routes keep the public bundle small.
