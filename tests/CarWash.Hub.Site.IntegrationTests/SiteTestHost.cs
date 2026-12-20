using System.Collections.Concurrent;
using System.Net;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace CarWash.Hub.Site.IntegrationTests;

/// <summary>A clock a test can move forward - the contact form refuses anything sent within seconds.</summary>
public sealed class TestClock : IDateTimeProvider
{
    /// <summary>Gets or sets how far ahead of real time the clock runs.</summary>
    public TimeSpan Offset { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow + Offset;
}

/// <summary>The public site, hosted in memory against the test database.</summary>
/// <param name="connectionString">The database.</param>
/// <param name="settings">Extra configuration for this host.</param>
public sealed class SiteFactory(string connectionString, IReadOnlyDictionary<string, string?>? settings = null) : WebApplicationFactory<Program>
{
    /// <summary>The header a test sets to choose the visitor's address.</summary>
    public const string ClientHeader = "X-Test-Client";

    /// <summary>Gets the host's clock.</summary>
    public TestClock Clock { get; } = new();

    /// <summary>A browser on https, with cookies, that does not follow redirects.</summary>
    /// <returns>The client.</returns>
    public HttpClient Browser() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("AllowedHosts", "localhost");
        builder.UseSetting("Seed:ApplyMigrations", "true");
        builder.UseSetting("Seed:SeedData", "true");
        builder.UseSetting("SiteRateLimiting:Enabled", "false");
        builder.UseSetting("SiteContact:LimitsEnabled", "false");
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDateTimeProvider>();
            services.AddSingleton<IDateTimeProvider>(Clock);
            services.AddSingleton<IStartupFilter, ClientAddressFilter>();

            // Tests never reach the real IndexNow service: its client answers here and records what it was sent.
            services.AddHttpClient(IndexNowNotifier.ClientName).ConfigurePrimaryHttpMessageHandler(() => new RecordingHandler(IndexNowPosts));
        });
    }

    /// <summary>Gets what the site sent to IndexNow: the address, a space, then the body.</summary>
    public ConcurrentQueue<string> IndexNowPosts { get; } = new();

    private sealed class RecordingHandler(ConcurrentQueue<string> posts) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            posts.Enqueue($"{request.RequestUri} {body}");
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    // TestServer has no remote address; this gives each test the one it names, before the limiter runs.
    private sealed class ClientAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(ClientHeader, out var value) && IPAddress.TryParse(value, out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                return nextMiddleware(context);
            });
            next(app);
        };
    }
}

/// <summary>The test database: migrated and seeded once, shared by every test.</summary>
public sealed class SiteDatabaseFixture : IAsyncLifetime
{
    private const string ConnectionVariable = "CARWASH_TEST_CONNECTION";
    private const string DatabaseName = "carwash_hub_site_test";

    private MsSqlContainer? _container;

    /// <summary>Gets the connection string, or null when no database is available.</summary>
    public string? ConnectionString { get; private set; }

    /// <summary>Gets why no database is available.</summary>
    public string SkipReason { get; private set; } = string.Empty;

    /// <summary>Gets the shared host, with the default test settings.</summary>
    public SiteFactory Site { get; private set; } = null!;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            ConnectionString = new SqlConnectionStringBuilder(configured) { InitialCatalog = DatabaseName }.ConnectionString;
        }
        else
        {
            try
            {
                _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
                await _container.StartAsync();
                ConnectionString = new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = DatabaseName }.ConnectionString;
            }
            catch (Exception failure)
            {
                _container = null;
                SkipReason = $"No database: {ConnectionVariable} is not set and Docker could not start a container ({failure.GetType().Name}).";
                return;
            }
        }

        // The site never migrates or seeds by itself; the tests do it once, through its own services.
        Site = new SiteFactory(ConnectionString);
        await using var scope = Site.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDbInitializer>().InitializeAsync();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Site is not null)
        {
            await Site.DisposeAsync();
        }

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

/// <summary>Every site test shares one database and runs one at a time.</summary>
[CollectionDefinition(Name)]
public sealed class SiteCollection : ICollectionFixture<SiteDatabaseFixture>
{
    /// <summary>The collection name.</summary>
    public const string Name = "Site";
}
