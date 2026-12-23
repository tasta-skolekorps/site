using System.Globalization;
using Aspire.Hosting.Azure;
using Azure.Provisioning.AppContainers;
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

var api = builder.AddDotnetProject("api", "../../api/src/Tsk.Site.Api/Tsk.Site.Api.csproj")
    .WithReference(tables)
    .WithReference(blobs)
    .WaitFor(storage)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    // Container Apps probes when publishing; the readiness probe is also the dashboard health check locally.
    .WithHttpProbe(ProbeType.Liveness, "/alive")
    .WithHttpProbe(ProbeType.Readiness, "/health")
    .WithExternalHttpEndpoints();

if (builder.ExecutionContext.IsRunMode)
{
    // Local only: Aspire fails a publish that has an unconsumed Vite app, and hosting it in Azure comes with SWA.
    builder.AddViteApp("web", "../../web")
        .WithReference(api)
        .WaitFor(api)
        .WithHttpHealthCheck("/");
}
else
{
    builder.AddViteApp("web", "../../web"); // Deliberate breakage, reverted in the next commit.
    // Azure resources are declared only when publishing, so running locally needs no Azure settings.
    var registryName = builder.AddParameter("registry-name");
    var registryResourceGroup = builder.AddParameter("registry-resource-group");
    var registry = builder.AddAzureContainerRegistry("acr")
        .PublishAsExisting(registryName, registryResourceGroup);

    builder.AddAzureContainerAppEnvironment("env")
        .WithAzureContainerRegistry(registry)
        .WithDashboard(false);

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
            app.Template.Scale.MinReplicas = 1;
            app.Template.Scale.MaxReplicas = 1;

            var container = app.Template.Containers.Single().Value!;
            container.Resources.Cpu = 0.25;
            container.Resources.Memory = "0.5Gi";
        });
}

builder.Build().Run();
