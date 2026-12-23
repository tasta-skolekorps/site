using System.Net;
using System.Text.Json;

namespace Tsk.Site.Api.Tests.Features.Auth;

internal static class AuthHttp
{
    public const string CookieName = "__Host-tsk_auth";

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string path, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, path);
        foreach (var (name, value) in headers)
        {
            request.Headers.Add(name, value);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string? cookie = null) =>
        cookie is null
            ? SendAsync(client, HttpMethod.Get, path)
            : SendAsync(client, HttpMethod.Get, path, ("Cookie", cookie));

    public static async Task<string> MeAsync(HttpClient client, string? cookie = null)
    {
        using var response = await GetAsync(client, "/api/auth/me", cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    public static string RoleJson(string role) => $$"""{"role":"{{role}}"}""";

    public static string? SetCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? Assert.Single(values, v => v.StartsWith(CookieName + "=", StringComparison.Ordinal))
            : null;

    // The name=value pair, as a browser would send it back.
    public static string Pair(string setCookie) => setCookie.Split(';')[0];

    public static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(code, problem.RootElement.GetProperty("code").GetString());
    }
}
