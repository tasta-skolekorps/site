# ADR-0011: Testing – WebApplicationFactory + Azurite contract tests + Playwright

Status: Proposed · Date: 2026-12-16

## Context

User requirements: automated tests with WebApplicationFactory and Playwright, run on PRs. Sibling repos use xUnit + `Microsoft.AspNetCore.Mvc.Testing` with in-memory stores, opt-in Azurite contract tests, and ad-hoc Playwright scripts (`node tests/*.cjs`) against mocked APIs.

## Decision

- **xUnit** + **WebApplicationFactory** integration tests for every endpoint (auth matrix: anonymous/member/admin), in-memory stores, fake Spond, `FakeTimeProvider`.
- Store **contract tests** run the same suite against in-memory fakes and **Azurite**; Azurite runs as a service container in CI and through the Aspire AppHost locally, so they are always executed on PRs (improvement over the sibling repos' opt-in).
- **Playwright Test** (TypeScript, `@playwright/test`) E2E against the real API (Azurite) + built frontend, Chromium + WebKit, with axe accessibility checks.
- Vitest + React Testing Library for component/service tests.
- Details in [testing.md](../testing.md).

## Alternatives

- **Testcontainers for Azurite** instead of a CI service container – works locally too without Aspire, but adds a second way to run Azurite. Not chosen.
- **Aspire.Hosting.Testing** for full-stack E2E – most realistic but slower; evaluate in spike S4.
- **Mock API for Playwright** (sibling approach) – fast, but doesn't catch contract/cookie/CORS issues. Use only for edge cases hard to produce for real.

## Consequences

- E2E job needs Docker (Azurite) and browsers → slower PRs (~5–10 min ⚠️ estimate); acceptable.
- The repo is public, so standard runners are free; the browser matrix stays at Chromium + WebKit to keep PRs fast.
