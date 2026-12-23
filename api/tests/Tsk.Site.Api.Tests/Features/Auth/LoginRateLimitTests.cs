using System.Globalization;
using System.Net;
using static Tsk.Site.Api.Tests.Features.Auth.AuthHttp;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class LoginRateLimitTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Eleventh_attempt_is_refused_for_that_client_only()
    {
        using var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Add("Origin", ApiFactory.Origin);
        for (var i = 0; i < 10; i++)
        {
            using var response = await ApiFactory.LoginAsync(client, "wrong");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // Even the right password is refused.
        using var limited = await ApiFactory.LoginAsync(client, ApiFactory.MemberPassword);
        using var other = factory.CreateAnonymousClient();
        using var unaffected = await ApiFactory.LoginAsync(other, ApiFactory.MemberPassword);

        await AssertProblemAsync(limited, HttpStatusCode.TooManyRequests, "too_many_attempts");
        Assert.InRange(
            int.Parse(Assert.Single(limited.Headers.GetValues("Retry-After")), CultureInfo.InvariantCulture), 1, 60);
        Assert.Null(SetCookie(limited));
        Assert.Equal(
            ApiFactory.Origin, Assert.Single(limited.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal(
            "true", Assert.Single(limited.Headers.GetValues("Access-Control-Allow-Credentials")));
        Assert.Equal(HttpStatusCode.OK, unaffected.StatusCode);
    }

    [Fact]
    public async Task Forged_forwarded_addresses_do_not_escape_the_limit()
    {
        // The ingress appends the real address to whatever the client sent.
        var address = ApiFactory.NewAddress();
        for (var i = 0; i < 10; i++)
        {
            using var attempt = factory.CreateAnonymousClient($"198.51.100.{i}, {address}");
            using var response = await ApiFactory.LoginAsync(attempt, "wrong");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var client = factory.CreateAnonymousClient($"198.51.100.200, {address}");
        using var limited = await ApiFactory.LoginAsync(client, "wrong");

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }
}
