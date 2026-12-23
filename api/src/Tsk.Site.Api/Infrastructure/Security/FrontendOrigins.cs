namespace Tsk.Site.Api.Infrastructure.Security;

// The one allow-list behind both CORS and the Origin check.
public sealed class FrontendOrigins
{
    public const string Key = "Frontend:Origins";

    private readonly HashSet<string> _origins;

    public FrontendOrigins(IConfiguration configuration)
    {
        var configured = configuration.GetSection(Key).Get<string[]>() ?? [];
        _origins = configured
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(Normalise)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public string[] All => [.. _origins];

    public bool Contains(string origin) => _origins.Contains(origin);

    private static string Normalise(string origin)
    {
        var trimmed = origin.Trim().TrimEnd('/');

        // Browsers send scheme://host[:port] only, so anything else would silently never match.
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || !string.Equals(uri.GetLeftPart(UriPartial.Authority), trimmed, StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains('*', StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{Key} contains an invalid origin: '{origin}'.");
        }

        return trimmed;
    }
}
