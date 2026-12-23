using System.Net;
using static Tsk.Site.Api.Tests.Features.Auth.AuthHttp;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class PolicyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData(null, "/test/member", HttpStatusCode.Unauthorized, "not_authenticated")]
    [InlineData(null, "/test/admin", HttpStatusCode.Unauthorized, "not_authenticated")]
    [InlineData(ApiFactory.MemberPassword, "/test/member", HttpStatusCode.OK, null)]
    [InlineData(ApiFactory.MemberPassword, "/test/admin", HttpStatusCode.Forbidden, "forbidden")]
    [InlineData(ApiFactory.AdminPassword, "/test/member", HttpStatusCode.OK, null)]
    [InlineData(ApiFactory.AdminPassword, "/test/admin", HttpStatusCode.OK, null)]
    public async Task Policy_answers_with_a_status_and_never_a_redirect(
        string? password, string path, HttpStatusCode status, string? code)
    {
        using var client = factory.CreateAnonymousClient();
        if (password is not null)
        {
            using var login = await ApiFactory.LoginAsync(client, password);
        }

        // What a browser navigation sends, which is when cookie authentication would redirect.
        using var response = await SendAsync(client, HttpMethod.Get, path, ("Accept", "text/html"));

        Assert.Equal(status, response.StatusCode);
        Assert.Null(response.Headers.Location);
        if (code is not null)
        {
            await AssertProblemAsync(response, status, code);
        }
    }

    [Fact]
    public async Task Tampered_cookie_is_anonymous()
    {
        using var client = factory.CreateAnonymousClient(handleCookies: false);
        using var login = await ApiFactory.LoginAsync(client, ApiFactory.MemberPassword);
        var cookie = Pair(SetCookie(login)!);
        var middle = cookie.Length / 2;
        var tampered = cookie[..middle] + (cookie[middle] == 'A' ? 'B' : 'A') + cookie[(middle + 1)..];

        using var response = await GetAsync(client, "/test/member", tampered);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
