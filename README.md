# site
Contains the website for TSK 2027 with all components

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/11.0) | 11.0.101 (later 11.0.1xx patches also work) | Pinned in `global.json` |
| [Aspire CLI](https://aspire.dev/get-started/install-cli/) | 17.0.2 | Required by Aspire 17, also for `dotnet run`. `dotnet tool install --global Aspire.Cli --version 17.0.2` |
| [Docker](https://docs.docker.com/get-started/get-docker/) | Any current version | Runs local containers (Azurite) |
| [Node.js](https://nodejs.org/) | 26 | Pinned in `web/.nvmrc` and `web/package.json` |

## Build and test

Backend, from the repository root:

```text
dotnet build Tsk.Site.slnx -warnaserror
dotnet test Tsk.Site.slnx
dotnet format --verify-no-changes
```

Frontend, from `web/`:

```text
npm ci
npm run lint
npm run typecheck
npm test
npm run build
```

`npm run dev` starts the Vite dev server. NuGet package versions belong in `Directory.Packages.props`, never in a project file.

The Azurite contract tests are skipped unless `TSK_AZURITE_CONNECTION_STRING` is set, for example to `UseDevelopmentStorage=true` with Azurite on its default ports.

`web/src/api/schema.d.ts` is generated from the API. After changing the API contract, run this and commit the result:

```text
dotnet build api/src/Tsk.Site.Api
npm --prefix web run generate:api
```

## Documentation

The plan, tech stack and architecture are in [docs/](docs/README.md):

- [Plan, feature inventory, roadmap and open questions](docs/plan.md)
- [Architecture and tech stack](docs/architecture.md)
- [Testing strategy](docs/testing.md)
- [Workflow, CI/CD and initial backlog](docs/workflow.md)
- [Architecture Decision Records](docs/adr/README.md)
