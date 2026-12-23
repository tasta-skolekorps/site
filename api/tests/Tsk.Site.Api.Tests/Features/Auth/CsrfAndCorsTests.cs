using System.Net;
using System.Net.Http.Json;
using static Tsk.Site.Api.Tests.Features.Auth.AuthHttp;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class CsrfAndCorsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    public static TheoryData<string> DisallowedOrigins =>
    [
        "https://tastaskolekorps.no",
        "https://tilsynsvakt.tastaskolekorps.no",
        "http://ny.tastaskolekorps.no",
        "https://ny.tastaskolekorps.no.evil.example",
        "null",
    ];

    [Theory]
    [InlineData(null)]
    [InlineData("XMLHttpRequest")]
    public async Task Login_without_the_CSRF_header_value_is_rejected(string? value)
    {
        using var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Remove("X-Requested-With");
        if (value is not null)
        {
            client.DefaultRequestHeaders.Add("X-Requested-With", value);
        }

        using var response = await ApiFactory.LoginAsync(client, ApiFactory.MemberPassword);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "csrf_rejected");
        Assert.Null(SetCookie(response));
    }

    [Theory]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("PUT", "/test/unsafe")]
    [InlineData("PATCH", "/test/unsafe")]
    [InlineData("DELETE", "/test/unsafe")]
    public async Task Unsafe_method_without_the_CSRF_header_is_rejected_and_changes_nothing(string method, string path)
    {
        using var client = await factory.CreateMemberClientAsync();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        using var response = await SendAsync(client, new HttpMethod(method), path);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "csrf_rejected");
        Assert.Equal(RoleJson("Member"), await MeAsync(client));
    }

    [Theory]
    [MemberData(nameof(DisallowedOrigins))]
    public async Task Unsafe_request_from_an_origin_off_the_list_is_rejected_without_CORS_headers(string origin)
    {
        using var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        using var response = await ApiFactory.LoginAsync(client, ApiFactory.MemberPassword);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "csrf_rejected");
        Assert.Null(SetCookie(response));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData(ApiFactory.Origin)]
    [InlineData(ApiFactory.SecondOrigin)]
    public async Task Unsafe_request_from_a_listed_origin_passes_with_CORS_headers(string origin)
    {
        using var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        using var response = await ApiFactory.LoginAsync(client, ApiFactory.MemberPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertCorsAllows(response, origin);
    }

    [Theory]
    [InlineData(ApiFactory.Origin)]
    [InlineData(ApiFactory.SecondOrigin)]
    public async Task Preflight_from_a_listed_origin_allows_credentials_and_the_headers(string origin)
    {
        using var client = factory.CreateAnonymousClient();

        using var response = await PreflightAsync(client, origin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertCorsAllows(response, origin);
        var headers = string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers"));
        Assert.Contains("X-Requested-With", headers, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Content-Type", headers, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(DisallowedOrigins))]
    public async Task Preflight_from_an_origin_off_the_list_gets_no_CORS_headers(string origin)
    {
        using var client = factory.CreateAnonymousClient();

        using var response = await PreflightAsync(client, origin);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task CSRF_rejection_is_readable_by_a_listed_origin()
    {
        using var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Remove("X-Requested-With");
        client.DefaultRequestHeaders.Add("Origin", ApiFactory.Origin);

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { password = "x" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AssertCorsAllows(response, ApiFactory.Origin);
    }

    private static Task<HttpResponseMessage> PreflightAsync(HttpClient client, string origin) =>
        SendAsync(
            client,
            HttpMethod.Options,
            "/api/auth/login",
            ("Origin", origin),
            ("Access-Control-Request-Method", "POST"),
            ("Access-Control-Request-Headers", "content-type,x-requested-with"));

    private static void AssertCorsAllows(HttpResponseMessage response, string origin)
    {
        Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
    }
}
