using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Tsk.Site.Api.Infrastructure.Problems;

namespace Tsk.Site.Api.Infrastructure.Security;

public static class LoginRateLimit
{
    public const string Policy = "login";

    private const int PermitsPerWindow = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // The address is the real client only with forwarded headers behind the ingress.
            // In memory is enough: the app runs as a single replica.
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PermitsPerWindow, Window = Window }));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (rejected, _) =>
            {
                var context = rejected.HttpContext;
                if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                await ApiProblems.WriteAsync(
                    context,
                    StatusCodes.Status429TooManyRequests,
                    "too_many_attempts",
                    "For mange forsøk. Vent litt og prøv igjen.");
            };
        });
}
