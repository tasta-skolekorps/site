using Tsk.Site.Api.Infrastructure.Problems;

namespace Tsk.Site.Api.Infrastructure.Security;

public static class CsrfProtection
{
    public const string HeaderName = "X-Requested-With";
    public const string HeaderValue = "tsk-site";

    // SameSite=Lax does not stop sibling subdomains, which are same-site. See ADR-0007.
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app)
    {
        var origins = app.ApplicationServices.GetRequiredService<FrontendOrigins>();

        return app.Use((context, next) =>
        {
            var request = context.Request;
            if (HttpMethods.IsGet(request.Method)
                || HttpMethods.IsHead(request.Method)
                || HttpMethods.IsOptions(request.Method)
                || HttpMethods.IsTrace(request.Method))
            {
                return next(context);
            }

            // Browsers send Origin on every unsafe request; a client without it is not a browser to protect.
            var origin = request.Headers.Origin;
            if (request.Headers[HeaderName] != HeaderValue
                || (origin.Count > 0 && !origins.Contains(origin.ToString())))
            {
                return ApiProblems.WriteAsync(
                    context, StatusCodes.Status403Forbidden, "csrf_rejected", "Forespørselen ble avvist.");
            }

            return next(context);
        });
    }
}
