using Azure.Data.Tables;

namespace Tsk.Site.Api;

// SPIKE #36: temporary endpoints, removed before merge.
internal static class Spike
{
    private const string CookieName = "__Host-tsk_spike";

    public static void AddSpike(this WebApplicationBuilder builder) =>
        builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
            .WithOrigins(builder.Configuration["Frontend:Origins"]?.Split(',') ?? [])
            .AllowCredentials()
            .WithHeaders("X-Requested-With", "Content-Type")));

    public static void MapSpike(this WebApplication app)
    {
        app.UseCors();

        app.MapGet("/api/spike/storage", async (IConfiguration config, ILogger<TableServiceClient> logger) =>
        {
            var tables = new TableServiceClient(
                config.GetConnectionString("tables") ?? "UseDevelopmentStorage=true");
            await tables.CreateTableIfNotExistsAsync("spike");
#pragma warning disable CA1848, CA1873
            logger.LogInformation("Spike: Azurite answered");
#pragma warning restore CA1848, CA1873
            return TypedResults.Ok("azurite ok");
        });

        app.MapPost("/api/spike/login", (HttpContext context) =>
        {
            context.Response.Cookies.Append(CookieName, "1", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/",
            });
            return TypedResults.NoContent();
        });

        app.MapGet("/api/spike/me", (HttpContext context) =>
            TypedResults.Ok(context.Request.Cookies.ContainsKey(CookieName)));
    }
}
