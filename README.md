# site
Contains the website for TSK 2027 with all components

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/11.0) | 11.0.101 (later 11.0.1xx patches also work) | Pinned in `global.json` |
| [Aspire CLI](https://aspire.dev/get-started/install-cli/) | 17.0.2 | Required by Aspire 17, also for `dotnet run`. `dotnet tool install --global Aspire.Cli --version 17.0.2` |
| [Docker](https://docs.docker.com/get-started/get-docker/) | Any current version | Runs local containers (Azurite) |
| [Node.js](https://nodejs.org/) | 26 | Pinned in `web/.nvmrc` and `web/package.json` |

## Run locally

The first time, choose a local Member and Admin password. Any text will do, but the two must differ. They are stored in your user secrets, outside the repository. Never use the real ones here.

```text
aspire secret set Parameters:member-password <choose-one> --apphost aspire/Tsk.Site.AppHost
aspire secret set Parameters:admin-password <choose-another> --apphost aspire/Tsk.Site.AppHost
```

Without them the dashboard asks for the values before it starts the API.

Start Docker, then run from the repository root:

```text
aspire run
```

This starts Azurite (Tables and Blobs), the API and the Vite dev server, and runs `npm install` first. Open the dashboard link printed in the terminal to see each resource's address, logs and traces. The web app forwards `/api` to the API.

Stop with `Ctrl+C`. To run in the background instead, use `aspire start` and `aspire stop`.

Azurite data is kept in a Docker volume and survives restarts. To start empty, stop the app, find the volume with `docker volume ls` (its name ends in `-storage-data`) and remove it with `docker volume rm <name>`.

`aspire run --watch` does not reload the API yet. After a C# change, restart the `api` resource in the dashboard.

## Publish preview

This writes the Azure Bicep to a folder without signing in to Azure and without creating anything. The parameter values can be any dummy text. Aspire saves them under `~/.aspire/deployments`, so delete that saved file before you ever deploy from the same checkout.

```powershell
$env:Parameters__registry_name = 'dummyregistry'
$env:Parameters__registry_resource_group = 'rg-dummy'
aspire publish --apphost aspire/Tsk.Site.AppHost -o <folder> --non-interactive
```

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

`npm run test:e2e` runs the Playwright tests against a local API and Azurite (Docker must be running; see [docs/testing.md](docs/testing.md)). `npm run test:smoke` runs the read-only `@smoke` tests against the deployed site at `SMOKE_BASE_URL`.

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
- [Deploy: Azure setup, rollback, rotation, export](docs/deploy.md)
- [Workflow, CI/CD and initial backlog](docs/workflow.md)
- [Architecture Decision Records](docs/adr/README.md)
