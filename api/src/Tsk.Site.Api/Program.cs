using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
// openapi-typescript supports 3.0 and 3.1, while .NET 11 defaults to 3.2.
builder.Services.AddOpenApi(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);

Tsk.Site.Api.Spike.AddSpike(builder);

var app = builder.Build();

Tsk.Site.Api.Spike.MapSpike(app);
app.MapDefaultEndpoints();

app.Run();

public partial class Program;
