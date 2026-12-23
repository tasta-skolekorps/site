using System.Reflection;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Hosting;

var appHost = Assembly.Load("Tsk.Site.AppHost").EntryPoint!.DeclaringType!;
var builder = await DistributedApplicationTestingBuilder.CreateAsync(appHost, ["--environment=Testing"]);

var api = builder.CreateResourceBuilder((IResourceWithEndpoints)builder.Resources.Single(r => r.Name == "api"));
var web = builder.CreateResourceBuilder((IResourceWithEndpoints)builder.Resources.Single(r => r.Name == "web"));
builder.CreateResourceBuilder((IResourceWithEnvironment)api.Resource)
    .WithEnvironment("Frontend__Origins", web.GetEndpoint("http"));
builder.CreateResourceBuilder((IResourceWithEnvironment)web.Resource)
    .WithEnvironment("VITE_API_BASE_URL", api.GetEndpoint("http"));

await using var app = await builder.BuildAsync();
await app.StartAsync();

using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(4));
await app.ResourceNotifications.WaitForResourceHealthyAsync("web", timeout.Token);

Console.WriteLine($"E2E web={app.GetEndpoint("web", "http")} api={app.GetEndpoint("api", "http")}");
await app.WaitForShutdownAsync();
