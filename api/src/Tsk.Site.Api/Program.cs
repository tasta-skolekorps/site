using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
// openapi-typescript supports 3.0 and 3.1, while .NET 11 defaults to 3.2.
builder.Services.AddOpenApi(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);

var app = builder.Build();

app.MapDefaultEndpoints();
// Deliberate contract change for issue 3, to be reverted.
app.MapGet("/api/temporary", () => "temporary");

app.Run();

public partial class Program;
