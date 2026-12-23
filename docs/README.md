# TSK 2027 site – planning docs

Planning and architecture documents for `tasta-skolekorps/site`, the general website for Tasta Skolekorps. "TSK 2027" = **Tasta Skolekorps 2027**.

> **Status:** proposal / plan (2026-12-16). No code has been written yet. Everything here is open for discussion – see [Open questions](plan.md#open-questions-for-leif). Each feature is planned in detail when implementation starts (in its issue).

| Document | Contents |
|----------|----------|
| [plan.md](plan.md) | Goals, roles, feature inventory (incl. Tilsynsvakt and Flaskeinnsamling), phased roadmap, open questions |
| [architecture.md](architecture.md) | Tech stack, repo layout, backend and frontend conventions, auth, storage, hosting topology, local dev |
| [testing.md](testing.md) | Test strategy: WebApplicationFactory integration tests, Playwright E2E, local and CI runs |
| [workflow.md](workflow.md) | GitHub Actions (PR checks, deploy), issue-driven development, proposed initial backlog |
| [deploy.md](deploy.md) | Azure setup, environment values, rollback, password rotation, export and restore, moving subscription |
| [adr/](adr/README.md) | Architecture Decision Records – one per significant decision |

## Conventions for these docs

- Developer docs, code, identifiers and commit messages: **English**. User-facing text (UI, error messages, emails): **Norwegian bokmål** – same as the sibling repos `tilsynsvakt` and `flaskeinnsamling`.
- Facts checked against vendor docs on 2026-12-16 are stated plainly. Anything not verified is marked **⚠️ Unverified** and should be confirmed in a spike issue before we rely on it.
