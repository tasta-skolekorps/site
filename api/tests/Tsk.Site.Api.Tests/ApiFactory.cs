using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Tsk.Site.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string MemberPassword = "test-member-password";
    public const string AdminPassword = "test-admin-password";
    public const string Origin = "https://ny.tastaskolekorps.no";
    public const string SecondOrigin = "https://www.tastaskolekorps.no";

    private static int _lastAddress;

    public string EnvironmentName { get; init; } = "Testing";

    // A null password leaves the setting out altogether.
    public string? Member { get; init; } = MemberPassword;

    public string? Admin { get; init; } = AdminPassword;

    // Share it between two factories to let the second one read the first one's cookies.
    public IXmlRepository Keys { get; init; } = new InMemoryKeys();

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

    public LogSink Logs { get; } = new();

    // Each client gets its own address, so tests do not share a login rate limit.
    public static string NewAddress()
    {
        var n = Interlocked.Increment(ref _lastAddress);
        return $"10.{(n >> 16) & 255}.{(n >> 8) & 255}.{n & 255}";
    }

    public HttpClient CreateAnonymousClient(string? forwardedFor = null, bool handleCookies = true)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies,
        });
        client.DefaultRequestHeaders.Add("X-Requested-With", "tsk-site");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor ?? NewAddress());
        return client;
    }

    public Task<HttpClient> CreateMemberClientAsync() => CreateLoggedInClientAsync(MemberPassword);

    public Task<HttpClient> CreateAdminClientAsync() => CreateLoggedInClientAsync(AdminPassword);

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { password }, TestContext.Current.CancellationToken);

    private async Task<HttpClient> CreateLoggedInClientAsync(string password)
    {
        var client = CreateAnonymousClient();
        using var response = await LoginAsync(client, password);
        response.EnsureSuccessStatusCode();
        return client;
    }

    // Program runs on its own thread. If it fails to start and disposes the host before the test thread
    // is waiting for it, the test gets ObjectDisposedException instead of the reason. So hold it until then.
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var listening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        builder.ConfigureServices(services => services.AddSingleton<IHostLifetime>(new HeldStart(listening.Task)));

        var host = builder.Build();
        var started = host.StartAsync();
        listening.SetResult();
        started.GetAwaiter().GetResult();
        return host;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("Frontend:Origins:0", Origin);
        builder.UseSetting("Frontend:Origins:1", SecondOrigin);
        // What ASPNETCORE_FORWARDEDHEADERS_ENABLED=true becomes in configuration.
        builder.UseSetting("ForwardedHeaders_Enabled", "true");
        if (Member is not null)
        {
            builder.UseSetting("Auth:MemberPassword", Member);
        }

        if (Admin is not null)
        {
            builder.UseSetting("Auth:AdminPassword", Admin);
        }

        // Production requires it. The repository below replaces Blob storage, so nothing connects.
        builder.UseSetting("ConnectionStrings:dataprotection", "UseDevelopmentStorage=true;ContainerName=dataprotection");

        builder.ConfigureLogging(logging => logging
            .AddProvider(Logs)
            .AddFilter<LogSink>(null, LogLevel.Trace));

        builder.ConfigureTestServices(services =>
        {
            services.Configure<KeyManagementOptions>(options => options.XmlRepository = Keys);
            services.AddSingleton<TimeProvider>(Time);
            services.AddSingleton<IStartupFilter, PolicyEndpoints>();
        });
    }

    // The host awaits its lifetime before it validates options or starts anything.
    private sealed class HeldStart(Task release) : IHostLifetime
    {
        public Task WaitForStartAsync(CancellationToken cancellationToken) => release.WaitAsync(cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    // Endpoints that exist only in the test host, so the policies can be tried over HTTP.
    private sealed class PolicyEndpoints : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);

            app.UseEndpoints(routes =>
            {
                routes.MapGet("/test/member", () => Results.Ok()).RequireAuthorization("Member");
                routes.MapGet("/test/admin", () => Results.Ok()).RequireAuthorization("Admin");
                routes.MapMethods("/test/unsafe", ["PUT", "PATCH", "DELETE"], () => Results.Ok());
            });
        };
    }
}

public sealed class InMemoryKeys : IXmlRepository
{
    private readonly ConcurrentQueue<XElement> _elements = new();

    public IReadOnlyCollection<XElement> GetAllElements() => [.. _elements.Select(e => new XElement(e))];

    public void StoreElement(XElement element, string friendlyName) => _elements.Enqueue(new XElement(element));
}

public sealed record LogEntry(string Category, LogLevel Level, string Text);

public sealed class LogSink : ILoggerProvider
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();

    public IReadOnlyCollection<LogEntry> Entries => _entries;

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _entries);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<LogEntry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            Add(LogLevel.None, state);
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Add(logLevel, state, formatter(state, exception) + exception);

        // Structured values are kept too: they reach a log store even when the message leaves them out.
        private void Add<TState>(LogLevel level, TState state, string message = "")
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(';', pairs.Select(p => $"{p.Key}={p.Value}"))
                : state?.ToString();
            entries.Enqueue(new(category, level, $"{message} {values}"));
        }
    }
}
