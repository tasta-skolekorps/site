using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace Tsk.Site.Api.Tests;

public sealed class HealthTests
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task Endpoint_in_production_returns_only_the_status(string path)
    {
        using var production = new ApiFactory { EnvironmentName = Environments.Production };
        using var client = production.CreateClient();

        using var response = await client.GetAsync(
            new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/health", HttpStatusCode.ServiceUnavailable, "Unhealthy")]
    [InlineData("/alive", HttpStatusCode.OK, "Healthy")]
    public async Task Failing_dependency_in_production_affects_health_only_and_leaks_no_details(
        string path, HttpStatusCode expectedStatus, string expectedBody)
    {
        using var factory = new ApiFactory { EnvironmentName = Environments.Production };
        using var production = factory.WithWebHostBuilder(builder => builder
            .ConfigureServices(services => services.AddHealthChecks().AddCheck(
                "dependency",
                () => HealthCheckResult.Unhealthy("secret description", new InvalidOperationException("secret error")))));
        using var client = production.CreateClient();

        using var response = await client.GetAsync(
            new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(expectedBody, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
