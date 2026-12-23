using System.Globalization;
using Aspire.Hosting.Azure;
using Azure.Provisioning;
using Azure.Provisioning.AppContainers;
using Azure.Provisioning.AppService;
using Azure.Provisioning.Storage;

var builder = DistributedApplication.CreateBuilder(args);

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(emulator => emulator.WithDataVolume())
    .ConfigureInfrastructure(infrastructure =>
    {
        var account = infrastructure.GetProvisionableResources().OfType<StorageAccount>().Single();
        account.Sku = new StorageSku { Name = StorageSkuName.StandardLrs };
        account.AllowBlobPublicAccess = false;
    });
var tables = storage.AddTables("tables");
var blobs = storage.AddBlobs("blobs");
// Holds the key ring that encrypts auth cookies. Private, like every container in this account.
var dataProtection = storage.AddBlobContainer("dataprotection");

var memberPassword = builder.AddParameter("member-password", secret: true);
var adminPassword = builder.AddParameter("admin-password", secret: true);

var api = builder.AddDotnetProject("api", "../../api/src/Tsk.Site.Api/Tsk.Site.Api.csproj")
    .WithReference(tables)
    .WithReference(blobs)
    .WithReference(dataProtection)
    .WaitFor(storage)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithEnvironment("Auth__MemberPassword", memberPassword)
    .WithEnvironment("Auth__AdminPassword", adminPassword)
    // Container Apps probes when publishing; the readiness probe is also the dashboard health check locally.
    .WithHttpProbe(ProbeType.Liveness, "/alive")
    .WithHttpProbe(ProbeType.Readiness, "/health")
    .WithExternalHttpEndpoints();

if (builder.ExecutionContext.IsRunMode)
{
    // Local only: Aspire fails a publish that has an unconsumed Vite app, and hosting it in Azure comes with SWA.
    var web = builder.AddViteApp("web", "../../web")
        .WithReference(api)
        .WaitFor(api)
        .WithHttpHealthCheck("/");

    // The Vite proxy forwards the browser's Origin header, so the API must allow the dev server.
    api.WithEnvironment("Frontend__Origins__0", web.GetEndpoint("http"));
}
else
{
    // The deploy passes the comma-separated FRONTEND_ORIGINS; the API reads the list Frontend:Origins.
    var origins = (builder.Configuration["FRONTEND_ORIGINS"] ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    for (var i = 0; i < origins.Length; i++)
    {
        api.WithEnvironment($"Frontend__Origins__{i}", origins[i]);
    }

    // Aspire already sets this; stated here because without it every visitor shares one login rate limit.
    // Only the Container Apps ingress can reach the app, so the client address it appends is trusted.
    api.WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");

    // Azure resources are declared only when publishing, so running locally needs no Azure settings.
    var registryName = builder.AddParameter("registry-name");
    var registryResourceGroup = builder.AddParameter("registry-resource-group");
    var registry = builder.AddAzureContainerRegistry("acr")
        .PublishAsExisting(registryName, registryResourceGroup);

    builder.AddAzureContainerAppEnvironment("env")
        .WithAzureContainerRegistry(registry)
        .WithDashboard(false);

    // Static Web Apps is not offered in the site's region, so it has a location of its own.
    var swaLocation = builder.AddParameter("swa-location");
    builder.AddAzureInfrastructure("swa", infrastructure =>
    {
        var site = new StaticSite("site")
        {
            Location = swaLocation.AsProvisioningParameter(infrastructure),
            Sku = new AppServiceSkuDescription { Name = "Free", Tier = "Free" },
            // At least one property must be set, or the Bicep has no `properties` block and Azure rejects it.
            AllowConfigFileUpdates = true,
        };
        infrastructure.Add(site);
    });

#pragma warning disable ASPIREPIPELINES003 // Image name and tag APIs are experimental in Aspire 17.0.2.
    api.WithRemoteImageName("tsk-site-api")
        // A repeated tag does not start a new Container Apps revision.
        .WithRemoteImageTag(DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
#pragma warning restore ASPIREPIPELINES003

    api.WithRoleAssignments(
            storage,
            StorageBuiltInRole.StorageTableDataContributor,
            StorageBuiltInRole.StorageBlobDataContributor,
            StorageBuiltInRole.StorageBlobDelegator)
        .PublishAsAzureContainerApp((_, app) =>
        {
            // Development only: scale to zero saves money. Set back to 1 before go-live (ADR-0007, cutover plan).
            app.Template.Scale.MinReplicas = 0;
            app.Template.Scale.MaxReplicas = 1;

            var container = app.Template.Containers.Single().Value!;
            container.Resources.Cpu = 0.25;
            container.Resources.Memory = "0.5Gi";

            // Aspire turns on Container Apps' own Data Protection setup for .NET; the API has its own key ring.
            ((BicepValue<bool>)app.Configuration.ProvisionableProperties["AutoConfigureDataProtection"]).Assign(false);
        });
}

builder.Build().Run();
