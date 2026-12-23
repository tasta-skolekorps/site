# ADR-0009: IaC and local orchestration with Aspire; deploy with `aspire deploy`

Status: Proposed · Date: 2026-12-16

## Context

User requirement: Aspire for IaC, both local and deployment. The sibling repos use Aspire 13.6 AppHosts with Azurite locally and `aspire deploy` to ACA via OIDC, reusing a shared ACR (`leifssharedacr`) – a known-good recipe.

## Decision

- C# AppHost `aspire/Tsk.Site.AppHost` (Aspire 17.0, pinned) is the single source of truth for local topology and Azure resources:
  - `AddAzureContainerAppEnvironment("env").WithAzureContainerRegistry(acr).WithDashboard(false)`; `acr = AddAzureContainerRegistry("acr").PublishAsExisting(<registry>, <resource group>)`, with names from deployment parameters: the siblings' shared `leifssharedacr` in `rg-common` (decided by Leif 2026-12-23). Aspire creates no registry. Subscription and region: [ADR-0006](0006-hosting-aca-and-swa.md).
  - `AddAzureStorage("storage")` (Standard LRS) `.RunAsEmulator(…WithDataVolume())` → `AddTables("tables")`, `AddBlobs("blobs")`.
  - `AddDotnetProject("api", …)` (`AddProject<T>` is obsolete in Aspire 17) with references, role assignments, secret parameters (`member-password`, `admin-password`, `spond-*`), `PublishAsAzureContainerApp` (min 1 / max 1 replica, 0.25 vCPU), unique image tag in repository `tsk-site-api`.
  - `AddViteApp("web", "../../web")` for local dev.
  - SWA provisioned via `AddAzureInfrastructure` + `Azure.Provisioning.AppService.StaticSite` (no first-party Aspire SWA resource exists – checked Aspire source 2026-12-16). ⚠️ Spike S2.
  - Spond sync as `PublishAsScheduledAzureContainerAppJob(cron)` (API exists in `Aspire.Hosting.Azure.AppContainers` – verified in source) **or** GitHub Actions schedule (see ADR-0010).
- Deploy: `aspire deploy` from GitHub Actions with OIDC.

## Alternatives

- **azd (`azd up`) with Aspire** – also supported, but sibling repos standardised on `aspire deploy`; keeping one recipe reduces ops knowledge needed. Fallback.
- **Hand-written Bicep/Terraform** – more control, but duplicates the topology the AppHost already describes; not what the user asked for.

## Consequences

- Aspire versions must be upgraded together (CLI in workflow + packages); Dependabot groups them.
- The image name and tag APIs (`WithRemoteImageName`, `WithRemoteImageTag`) are still experimental in Aspire 17.0 (`ASPIREPIPELINES003`) – pin versions and suppress that warning deliberately.
- Custom domains/certificates may need one-time manual setup or extra provisioning code (spike S1/S2).
