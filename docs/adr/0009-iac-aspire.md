# ADR-0009: IaC and local orchestration with Aspire; deploy with `aspire deploy`

Status: Proposed · Date: 2026-12-16

## Context

User requirement: Aspire for IaC, both local and deployment. The sibling repos use Aspire 13.6 AppHosts with Azurite locally and `aspire deploy` to ACA via OIDC, reusing a shared ACR (`leifssharedacr`) – a known-good recipe.

## Decision

- C# AppHost `aspire/Tsk.Site.AppHost` (Aspire 17.0, pinned) is the single source of truth for local topology and Azure resources:
  - `AddAzureContainerAppEnvironment("env").WithAzureContainerRegistry(acr).WithDashboard(false)`; `acr = AddAzureContainerRegistry("acr").PublishAsExisting(<registry>, <resource group>)`, with names from deployment parameters: the siblings' shared `leifssharedacr` in `rg-common` (decided by Leif 2026-12-23). Aspire creates no registry. Subscription and region: [ADR-0006](0006-hosting-aca-and-swa.md).
  - `AddAzureStorage("storage")` (Standard LRS) `.RunAsEmulator(…WithDataVolume())` → `AddTables("tables")`, `AddBlobs("blobs")`.
  - `AddDotnetProject("api", …)` (`AddProject<T>` is obsolete in Aspire 17) with references, role assignments, secret parameters (`member-password`, `admin-password`, `spond-*`), `PublishAsAzureContainerApp` (min 0 during development, 1 from go-live / max 1 replica, 0.25 vCPU), unique image tag in repository `tsk-site-api`.
  - `AddViteApp("web", "../../web")` for local dev only, inside `ExecutionContext.IsRunMode`.
  - SWA provisioned via `AddAzureInfrastructure` + `Azure.Provisioning.AppService.StaticSite` (no first-party Aspire SWA resource exists). Verified by spike S2, see below.
  - Spond sync as `PublishAsScheduledAzureContainerAppJob(cron)` (API exists in `Aspire.Hosting.Azure.AppContainers` – verified in source) **or** GitHub Actions schedule (see ADR-0010).
- Deploy: `aspire deploy` from GitHub Actions with OIDC.

## Spike S2: Static Web Apps from Aspire (#34, 2026-12-23)

Passed from a local machine with Aspire 17.0.2 and `Azure.Provisioning.AppService` 1.3.1. No fallback is needed. The deploy from GitHub Actions is set up in #5 ([deploy.md](../deploy.md)).

```csharp
// Publish mode only.
var swaLocation = builder.AddParameter("swa-location");   // westeurope
builder.AddAzureInfrastructure("swa", infra =>
{
    var site = new StaticSite("site")
    {
        Location = swaLocation.AsProvisioningParameter(infra),
        Sku = new AppServiceSkuDescription { Name = "Free", Tier = "Free" },
        AllowConfigFileUpdates = true,
    };
    infra.Add(site);
    infra.Add(new ProvisioningOutput("name", typeof(string)) { Value = site.Name });
    infra.Add(new ProvisioningOutput("hostname", typeof(string)) { Value = site.DefaultHostname });
});
```

- **At least one property must be set.** Without one, the Bicep has no `properties` block and the deployment fails with `InvalidName`.
- **SWA needs its own location.** `norwayeast` is rejected (`LocationNotAvailableForResourceType`); use `westeurope`. Do not follow the error's advice to change `Azure__Location`, which would move everything.
- **Upload:** SWA CLI (`@azure/static-web-apps-cli`), with the token from `az staticwebapp secrets list` passed in `SWA_CLI_DEPLOYMENT_TOKEN`. `Azure/static-web-apps-deploy` was not needed. A second `aspire deploy` keeps the uploaded content.
- **Vite in publish:** an unconsumed `AddViteApp` fails publish. `DisableBuildOnlyContainerValidation()` makes publish pass, but deploy still builds a container image, so declare the resource in run mode only.
- **Cached state wins locally:** parameter values saved by an earlier `aspire deploy` override `Parameters__*` environment variables. Use `--clear-cache` after changing one. A new CI runner has no cache.
- **Tenant policy:** an audit diagnostic setting that sends logs outside the subscription was added to the container registry the spike created.

## Alternatives

- **azd (`azd up`) with Aspire** – also supported, but sibling repos standardised on `aspire deploy`; keeping one recipe reduces ops knowledge needed. Fallback.
- **Hand-written Bicep/Terraform** – more control, but duplicates the topology the AppHost already describes; not what the user asked for.

## Consequences

- Aspire versions must be upgraded together (CLI in workflow + packages); Dependabot groups them.
- The image name and tag APIs (`WithRemoteImageName`, `WithRemoteImageTag`) are still experimental in Aspire 17.0 (`ASPIREPIPELINES003`) – pin versions and suppress that warning deliberately.
- Custom domains/certificates may need one-time manual setup or extra provisioning code (spike S1/S2).
