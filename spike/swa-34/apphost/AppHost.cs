using Azure.Provisioning;
using Azure.Provisioning.AppService;

var builder = DistributedApplication.CreateBuilder(args);

// No existing registry: the spike must not add role assignments to the shared one.
builder.AddAzureContainerAppEnvironment("env").WithDashboard(false);

builder.AddAzureStorage("storage");

var swaLocation = builder.AddParameter("swa-location");

builder.AddAzureInfrastructure("swa", infra =>
    {
        var site = new StaticSite("site")
        {
            Location = swaLocation.AsProvisioningParameter(infra),
            Sku = new AppServiceSkuDescription { Name = "Free", Tier = "Free" },
            // Also required: without any property Bicep emits no `properties` block and Azure returns InvalidName.
            AllowConfigFileUpdates = true,
        };
        infra.Add(site);

        infra.Add(new ProvisioningOutput("name", typeof(string)) { Value = site.Name });
        infra.Add(new ProvisioningOutput("hostname", typeof(string)) { Value = site.DefaultHostname });
    });

// Run mode only: Static Web Apps hosts the frontend. In publish an unconsumed Vite resource fails validation,
// and Pipeline.DisableBuildOnlyContainerValidation() still builds a container image on deploy.
if (builder.ExecutionContext.IsRunMode)
{
    builder.AddViteApp("web", "../web");
}

builder.Build().Run();
