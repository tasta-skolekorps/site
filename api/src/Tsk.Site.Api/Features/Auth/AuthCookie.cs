using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Tsk.Site.Api.Infrastructure.Problems;

namespace Tsk.Site.Api.Features.Auth;

public static class AuthCookie
{
    public const string Name = "__Host-tsk_auth";

    private const string PasswordVersionClaim = "pwv";

    // Both lifetimes slide with use.
    private static readonly TimeSpan MemberLifetime = TimeSpan.FromDays(30);
    private static readonly TimeSpan AdminLifetime = TimeSpan.FromHours(12);

    public static void Configure(CookieAuthenticationOptions options)
    {
        // The __Host- prefix requires Secure, Path=/ and no Domain.
        options.Cookie.Name = Name;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = context => ApiProblems.WriteAsync(
            context.HttpContext, StatusCodes.Status401Unauthorized, "not_authenticated", "Du må logge inn.");
        options.Events.OnRedirectToAccessDenied = context => ApiProblems.WriteAsync(
            context.HttpContext, StatusCodes.Status403Forbidden, "forbidden", "Du har ikke tilgang.");
        options.Events.OnValidatePrincipal = ValidatePasswordVersionAsync;
    }

    public static Task SignInAsync(HttpContext context, Role role, SharedPasswords passwords, TimeProvider time)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Role, nameof(Role.Member)),
            new(PasswordVersionClaim, passwords.Version(role)!),
        };
        if (role == Role.Admin)
        {
            claims.Add(new(ClaimTypes.Role, nameof(Role.Admin)));
        }

        var now = time.GetUtcNow();
        var properties = new AuthenticationProperties
        {
            IsPersistent = true,
            // Sliding renewal keeps the span between these two, so each role keeps its own lifetime.
            IssuedUtc = now,
            ExpiresUtc = now + (role == Role.Admin ? AdminLifetime : MemberLifetime),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return context.SignInAsync(new ClaimsPrincipal(identity), properties);
    }

    public static Role RoleOf(ClaimsPrincipal user) =>
        user.IsInRole(nameof(Role.Admin)) ? Role.Admin
        : user.IsInRole(nameof(Role.Member)) ? Role.Member
        : Role.Anonymous;

    private static async Task ValidatePasswordVersionAsync(CookieValidatePrincipalContext context)
    {
        var passwords = context.HttpContext.RequestServices.GetRequiredService<SharedPasswords>();
        var principal = context.Principal!;
        var expected = passwords.Version(RoleOf(principal));

        if (expected is null || principal.FindFirstValue(PasswordVersionClaim) != expected)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
