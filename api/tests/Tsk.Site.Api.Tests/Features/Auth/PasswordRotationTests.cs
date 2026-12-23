using System.Net;
using static Tsk.Site.Api.Tests.Features.Auth.AuthHttp;

namespace Tsk.Site.Api.Tests.Features.Auth;

public sealed class PasswordRotationTests
{
    [Theory]
    [InlineData("Member", "Admin")]
    [InlineData("Admin", "Member")]
    public async Task Changing_a_password_logs_out_that_role_only(string rotated, string kept)
    {
        var keys = new InMemoryKeys();
        var cookies = new Dictionary<string, string>();
        using (var before = new ApiFactory { Keys = keys })
        {
            foreach (var (role, password) in new[]
            {
                ("Member", ApiFactory.MemberPassword),
                ("Admin", ApiFactory.AdminPassword),
            })
            {
                using var login = before.CreateAnonymousClient(handleCookies: false);
                using var response = await ApiFactory.LoginAsync(login, password);
                cookies[role] = Pair(SetCookie(response)!);
            }
        }

        using var after = new ApiFactory
        {
            Keys = keys,
            Member = rotated == "Member" ? "new-member-password" : ApiFactory.MemberPassword,
            Admin = rotated == "Admin" ? "new-admin-password" : ApiFactory.AdminPassword,
        };
        using var client = after.CreateAnonymousClient(handleCookies: false);

        using var rejected = await GetAsync(client, "/test/member", cookies[rotated]);

        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.Equal(CookieName + "=", Pair(SetCookie(rejected)!));
        Assert.Equal(RoleJson("Anonymous"), await MeAsync(client, cookies[rotated]));
        Assert.Equal(RoleJson(kept), await MeAsync(client, cookies[kept]));
    }
}
