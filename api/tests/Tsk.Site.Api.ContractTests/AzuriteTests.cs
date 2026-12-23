using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Tsk.Site.Api.ContractTests;

// Proves that the test run reaches Azurite, until there are stores with contracts of their own.
public sealed class AzuriteTests
{
    [Fact]
    public async Task Table_entity_is_read_back()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var table = new TableClient(Azurite.ConnectionString(), $"contract{Guid.NewGuid():N}");
        await table.CreateAsync(cancellationToken);

        try
        {
            await table.AddEntityAsync(
                new TableEntity("partition", "row") { ["Value"] = "stored" }, cancellationToken);

            var entity = await table.GetEntityAsync<TableEntity>(
                "partition", "row", cancellationToken: cancellationToken);

            Assert.Equal("stored", entity.Value.GetString("Value"));
        }
        finally
        {
            await table.DeleteAsync(cancellationToken);
        }
    }

    [Fact]
    public async Task Blob_is_read_back_from_a_private_container()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var container = new BlobContainerClient(Azurite.ConnectionString(), $"contract{Guid.NewGuid():N}");
        await container.CreateAsync(cancellationToken: cancellationToken);

        try
        {
            var blob = container.GetBlobClient("blob.txt");
            await blob.UploadAsync(BinaryData.FromString("stored"), cancellationToken);

            var content = await blob.DownloadContentAsync(cancellationToken);
            var policy = await container.GetAccessPolicyAsync(cancellationToken: cancellationToken);

            Assert.Equal("stored", content.Value.Content.ToString());
            Assert.Equal(PublicAccessType.None, policy.Value.BlobPublicAccess);
        }
        finally
        {
            await container.DeleteAsync(cancellationToken: cancellationToken);
        }
    }
}
