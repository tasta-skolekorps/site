using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tsk.Site.Api.Infrastructure.Problems;
using Tsk.Site.Api.Infrastructure.Security;

namespace Tsk.Site.Api.Features.Auth;

internal static partial class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", LoginAsync)
            .RequireRateLimiting(LoginRateLimit.Policy)
            // Anonymous callers must not be able to make the small replica buffer large bodies.
            .WithMetadata(new RequestSizeLimitAttribute(4096))
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // The cast makes the returned result count; a lone HttpContext parameter would otherwise discard it.
        group.MapPost("/logout", (Delegate)LogoutAsync)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/me", Me);

        return endpoints;
    }

    private static async Task<Results<Ok<SessionResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        HttpContext context,
        [FromServices] SharedPasswords passwords,
        [FromServices] TimeProvider time,
        [FromServices] ILoggerFactory loggers)
    {
        if (string.IsNullOrEmpty(request.Password))
        {
            return TypedResults.Problem(ApiProblems.Create(
                StatusCodes.Status400BadRequest, "password_required", "Skriv inn et passord."));
        }

        var logger = loggers.CreateLogger(typeof(AuthEndpoints));
        if (passwords.Match(request.Password) is not { } role)
        {
            LogLoginFailed(logger);
            return TypedResults.Problem(ApiProblems.Create(
                StatusCodes.Status401Unauthorized, "wrong_password", "Feil passord."));
        }

        await AuthCookie.SignInAsync(context, role, passwords, time);
        LogLoggedIn(logger, role);
        return TypedResults.Ok(new SessionResponse(role));
    }

    private static async Task<NoContent> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }

    private static Ok<SessionResponse> Me(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(new SessionResponse(AuthCookie.RoleOf(context.User)));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login failed: wrong password")]
    private static partial void LogLoginFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Logged in as {Role}")]
    private static partial void LogLoggedIn(ILogger logger, Role role);
}
