using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using static Tsk.Site.Api.Tests.Features.Auth.AuthHttp;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class LoginTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData(ApiFactory.MemberPassword, "Member", 30 * 24)]
    [InlineData(ApiFactory.AdminPassword, "Admin", 12)]
    public async Task Correct_password_returns_the_role_and_a_persistent_host_cookie(
        string password, string role, int lifetimeHours)
    {
        using var client = factory.CreateAnonymousClient();

        using var response = await ApiFactory.LoginAsync(client, password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(RoleJson(role), await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var attributes = SetCookie(response)!.Split(';', StringSplitOptions.TrimEntries).Skip(1)
            .Select(a => a.ToLowerInvariant()).ToList();
        var expires = Assert.Single(attributes, a => a.StartsWith("expires=", StringComparison.Ordinal));
        // Exactly these: in particular no Domain.
        Assert.Equal(
            ["httponly", "path=/", "samesite=lax", "secure"],
            attributes.Except([expires]).Order(StringComparer.Ordinal));
        Assert.Equal(
            factory.Time.GetUtcNow().AddHours(lifetimeHours),
            DateTimeOffset.Parse(expires["expires=".Length..], CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(ApiFactory.MemberPassword, "Member", 30 * 24)]
    [InlineData(ApiFactory.AdminPassword, "Admin", 12)]
    public async Task Session_is_renewed_with_use_and_expires_when_unused(
        string password, string role, int lifetimeHours)
    {
        using var clock = new ApiFactory();
        using var client = clock.CreateAnonymousClient(handleCookies: false);
        var lifetime = TimeSpan.FromHours(lifetimeHours);
        using var login = await ApiFactory.LoginAsync(client, password);
        var original = Pair(SetCookie(login)!);

        clock.Time.Advance(lifetime * 0.6);
        using var used = await GetAsync(client, "/api/auth/me", original);
        var renewed = SetCookie(used);
        Assert.NotNull(renewed);

        // Past the first cookie's expiry, but within the renewed one.
        clock.Time.Advance(lifetime * 0.6);
        Assert.Equal(RoleJson("Anonymous"), await MeAsync(client, original));
        Assert.Equal(RoleJson(role), await MeAsync(client, Pair(renewed)));

        clock.Time.Advance(lifetime);
        Assert.Equal(RoleJson("Anonymous"), await MeAsync(client, Pair(renewed)));
    }

    [Theory]
    [InlineData("completely-wrong")]
    [InlineData("TEST-MEMBER-PASSWORD")]
    [InlineData("test-member-password ")]
    [InlineData("test-admin-passwor")]
    public async Task Wrong_password_returns_a_Norwegian_problem_and_no_cookie(string password)
    {
        using var client = factory.CreateAnonymousClient();

        using var response = await ApiFactory.LoginAsync(client, password);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "wrong_password");
        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Feil passord.", problem.RootElement.GetProperty("title").GetString());
        Assert.Null(SetCookie(response));
    }

    [Theory]
    [InlineData("""{"password":""}""")]
    [InlineData("""{"password":null}""")]
    [InlineData("{}")]
    public async Task Login_without_a_password_is_a_validation_failure(string body)
    {
        using var client = factory.CreateAnonymousClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(
            new Uri("/api/auth/login", UriKind.Relative), content, TestContext.Current.CancellationToken);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "password_required");
    }

    [Fact]
    public async Task Failed_attempt_is_logged_and_no_log_contains_a_password()
    {
        using var logged = new ApiFactory();
        using var client = logged.CreateAnonymousClient();
        const string wrong = "hunter2-should-never-be-logged";

        using var failed = await ApiFactory.LoginAsync(client, wrong);
        using var succeeded = await ApiFactory.LoginAsync(client, ApiFactory.AdminPassword);

        Assert.Contains(
            logged.Logs.Entries,
            e => e.Level == LogLevel.Warning
                && e.Category.StartsWith("Tsk.Site.Api.Features.Auth", StringComparison.Ordinal)
                && e.Text.Contains("Login failed", StringComparison.Ordinal));
        Assert.DoesNotContain(
            logged.Logs.Entries,
            e => e.Text.Contains(wrong, StringComparison.Ordinal)
                || e.Text.Contains(ApiFactory.AdminPassword, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Me_is_anonymous_without_a_login()
    {
        using var client = factory.CreateAnonymousClient();

        Assert.Equal(RoleJson("Anonymous"), await MeAsync(client));
    }

    [Theory]
    [InlineData(ApiFactory.MemberPassword, "Member")]
    [InlineData(ApiFactory.AdminPassword, "Admin")]
    public async Task Me_returns_the_role_and_logout_clears_the_session(string password, string role)
    {
        using var client = factory.CreateAnonymousClient();
        using var login = await ApiFactory.LoginAsync(client, password);
        Assert.Equal(RoleJson(role), await MeAsync(client));

        using var logout = await SendAsync(client, HttpMethod.Post, "/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        var cleared = SetCookie(logout)!;
        Assert.Equal(CookieName + "=", Pair(cleared));
        Assert.Contains("expires=Thu, 01 Jan 1970", cleared, StringComparison.OrdinalIgnoreCase);
        // A browser rejects a __Host- cookie, also a removal, without these.
        Assert.Contains("; secure", cleared, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; path=/", cleared, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(RoleJson("Anonymous"), await MeAsync(client));
    }
}
