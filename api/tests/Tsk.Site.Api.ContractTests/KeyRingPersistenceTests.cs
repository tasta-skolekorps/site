using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Xml.Linq;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Tsk.Site.Api.ContractTests;

public sealed class KeyRingPersistenceTests
{
    private const string Container = "dataprotection";

    [Fact]
    public async Task Cookie_still_works_after_a_restart_from_another_directory()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = Azurite.ConnectionString();
        var container = new BlobContainerClient(connectionString, Container);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        string cookie;
        string contentRoot;
        await using (var first = new ProductionApi(connectionString))
        {
            using var client = first.CreateHttpsClient();
            using var login = await client.PostAsJsonAsync(
                "/api/auth/login", new { password = ProductionApi.MemberPassword }, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).Split(';')[0];
            contentRoot = first.Services.GetRequiredService<IHostEnvironment>().ContentRootPath;
        }

        // A protected payload names its key after a four byte header, so this proves the ring in Blob was used.
        var payload = Base64Url.DecodeFromChars(cookie.AsSpan(cookie.IndexOf('=', StringComparison.Ordinal) + 1));
        var keyId = new Guid(payload.AsSpan(4, 16));
        var ring = await container.GetBlobClient("keys.xml").DownloadContentAsync(cancellationToken);
        Assert.Contains(
            XDocument.Parse(ring.Value.Content.ToString().TrimStart('\uFEFF')).Root!.Elements("key"),
            key => (Guid?)key.Attribute("id") == keyId);

        // A new image may put the app elsewhere, which must not change what the keys belong to.
        await using var second = new ProductionApi(connectionString, AppContext.BaseDirectory);
        using var restarted = second.CreateHttpsClient();
        Assert.NotEqual(contentRoot, second.Services.GetRequiredService<IHostEnvironment>().ContentRootPath);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", cookie);
        using var me = await restarted.SendAsync(request, cancellationToken);

        Assert.Equal("""{"role":"Member"}""", await me.Content.ReadAsStringAsync(cancellationToken));
    }

    private sealed class ProductionApi(string storage, string? contentRoot = null) : WebApplicationFactory<Program>
    {
        public const string MemberPassword = "test-member-password";

        public HttpClient CreateHttpsClient()
        {
            var client = CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = false,
            });
            client.DefaultRequestHeaders.Add("X-Requested-With", "tsk-site");
            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSetting("Auth:MemberPassword", MemberPassword);
            builder.UseSetting("Auth:AdminPassword", "test-admin-password");
            builder.UseSetting($"ConnectionStrings:{Container}", $"{storage.TrimEnd(';')};ContainerName={Container}");
            if (contentRoot is not null)
            {
                builder.UseContentRoot(contentRoot);
            }
        }
    }
}
