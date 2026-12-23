using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class ProductionStartupTests
{
    [Theory]
    [InlineData(null, ApiFactory.AdminPassword, "Auth:MemberPassword is missing or empty.")]
    [InlineData("", ApiFactory.AdminPassword, "Auth:MemberPassword is missing or empty.")]
    [InlineData("  \t", ApiFactory.AdminPassword, "Auth:MemberPassword is missing or empty.")]
    [InlineData(ApiFactory.MemberPassword, null, "Auth:AdminPassword is missing or empty.")]
    [InlineData(ApiFactory.MemberPassword, "", "Auth:AdminPassword is missing or empty.")]
    [InlineData(ApiFactory.MemberPassword, "  \t", "Auth:AdminPassword is missing or empty.")]
    [InlineData("same-password", "same-password", "must be different")]
    public void Production_refuses_to_start_with_unusable_passwords(string? member, string? admin, string reason)
    {
        using var factory = new ApiFactory
        {
            EnvironmentName = Environments.Production,
            Member = member,
            Admin = admin,
        };

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Auth:MemberPassword")]
    [InlineData("Auth:AdminPassword")]
    public void Production_refuses_to_start_when_a_later_chained_source_empties_a_password(string key)
    {
        using var factory = new ApiFactory { EnvironmentName = Environments.Production };
        var later = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = "" })
            .Build();
        using var chained = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddConfiguration(later)));

        var exception = Assert.Throws<OptionsValidationException>(() => chained.CreateClient());

        Assert.Contains($"{key} is missing or empty.", exception.Message, StringComparison.Ordinal);
    }
}
