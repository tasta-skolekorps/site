using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;

namespace Tsk.Site.Api.Infrastructure.Security;

// The Data Protection key ring lives in Blob storage, so cookies survive restarts and redeploys.
public static class KeyRing
{
    // Both the Aspire connection name and the container name.
    public const string Container = "dataprotection";

    public static IHostApplicationBuilder AddKeyRing(this IHostApplicationBuilder builder)
    {
        // A fixed name, so keys stay readable when the content root changes.
        var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Tsk.Site.Api");

        if (!string.IsNullOrEmpty(builder.Configuration.GetConnectionString(Container)))
        {
            builder.AddAzureBlobContainerClient(Container, settings => settings.DisableHealthChecks = true);
            dataProtection.PersistKeysToAzureBlobStorage(services =>
                services.GetRequiredService<BlobContainerClient>().GetBlobClient("keys.xml"));
        }
        else if (builder.Environment.IsProduction())
        {
            // Without it every restart would log everyone out.
            throw new InvalidOperationException($"ConnectionStrings:{Container} is required in Production.");
        }

        return builder;
    }
}
