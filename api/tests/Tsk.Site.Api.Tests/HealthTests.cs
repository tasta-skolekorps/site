using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tsk.Site.Api.Tests;

public sealed class HealthTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Health_request_returns_200()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
