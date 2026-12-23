using Microsoft.AspNetCore.Authentication.Cookies;

namespace Tsk.Site.Api.Features.Auth;

public static class AuthFeature
{
    public static IHostApplicationBuilder AddAuthFeature(this IHostApplicationBuilder builder)
    {
        var options = builder.Services.AddOptions<AuthOptions>()
            .Bind(builder.Configuration.GetSection(AuthOptions.Section));

        if (builder.Environment.IsProduction())
        {
            options
                .Validate(
                    o => !string.IsNullOrWhiteSpace(o.MemberPassword),
                    "Auth:MemberPassword is missing or empty.")
                .Validate(
                    o => !string.IsNullOrWhiteSpace(o.AdminPassword),
                    "Auth:AdminPassword is missing or empty.")
                .Validate(
                    o => o.MemberPassword != o.AdminPassword,
                    "Auth:MemberPassword and Auth:AdminPassword must be different.")
                .ValidateOnStart();
        }

        builder.Services.AddSingleton<SharedPasswords>();
        builder.Services.AddSingleton(TimeProvider.System);

        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(AuthCookie.Configure);

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Member, policy => policy.RequireRole(nameof(Role.Member)))
            .AddPolicy(AuthPolicies.Admin, policy => policy.RequireRole(nameof(Role.Admin)));

        return builder;
    }
}

public static class AuthPolicies
{
    public const string Member = "Member";
    public const string Admin = "Admin";
}
