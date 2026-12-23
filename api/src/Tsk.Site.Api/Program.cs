using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.OpenApi;
using Tsk.Site.Api.Features.Auth;
using Tsk.Site.Api.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
// openapi-typescript supports 3.0 and 3.1, while .NET 11 defaults to 3.2.
builder.Services.AddOpenApi(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);

// Building the API also runs this file to generate the OpenAPI document, without any configuration.
var generatingOpenApi = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
if (generatingOpenApi)
{
    builder.Environment.EnvironmentName = Environments.Development;
}

builder.AddKeyRing();
builder.AddAuthFeature();
builder.Services.AddSingleton<FrontendOrigins>();
builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>().Configure<FrontendOrigins>((cors, origins) =>
    cors.AddDefaultPolicy(policy => policy
        .WithOrigins(origins.All)
        .AllowCredentials()
        .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
        .WithHeaders(CsrfProtection.HeaderName, "Content-Type")
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));
builder.Services.AddLoginRateLimit();

var app = builder.Build();

// CORS first, so the frontend can also read the 403 and 429 answers below.
app.UseCors();
app.UseCsrfProtection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapAuthEndpoints();

app.Run();

public partial class Program;
