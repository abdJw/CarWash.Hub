using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Tells Bing and the other IndexNow engines that the site changed, after each publish.</summary>
/// <remarks>
/// Layer: Site. Bing's index feeds ChatGPT search and Copilot, so a new version should reach it in
/// minutes, not whenever the crawler next comes by. <see cref="CachedSiteContent"/> calls
/// <see cref="Notify"/> when it picks up a new published version; one POST then goes out in the
/// background with the pages that change. A failure is logged and forgotten: the sitemap still
/// works the slow way. Off in Development and until <see cref="SiteHostOptions.IndexNowKey"/> and
/// <see cref="SiteHostOptions.CanonicalOrigin"/> are both set.
/// </remarks>
/// <param name="httpClientFactory">Creates the IndexNow client.</param>
/// <param name="options">The key and the site's origin.</param>
/// <param name="environment">The hosting environment.</param>
/// <param name="logger">Logger.</param>
public sealed class IndexNowNotifier(IHttpClientFactory httpClientFactory, IOptions<SiteHostOptions> options, IHostEnvironment environment, ILogger<IndexNowNotifier> logger) : BackgroundService
{
    /// <summary>The named HTTP client.</summary>
    public const string ClientName = "indexnow";

    /// <summary>The shared IndexNow endpoint; it passes the news to every participating engine.</summary>
    public static readonly Uri Endpoint = new("https://api.indexnow.org/indexnow");

    /// <summary>
    /// After a restart, a version published this recently still counts as news: an idle site may
    /// have been asleep when it was published, so the first request after the publish starts it.
    /// </summary>
    public static readonly TimeSpan FreshPublication = TimeSpan.FromMinutes(15);

    private readonly Channel<int> _queue = Channel.CreateBounded<int>(new BoundedChannelOptions(4)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
    });

    /// <summary>Gets a value indicating whether notifications go out.</summary>
    public bool IsEnabled =>
        !environment.IsDevelopment()
        && !string.IsNullOrWhiteSpace(options.Value.IndexNowKey)
        && !string.IsNullOrWhiteSpace(options.Value.CanonicalOrigin);

    /// <summary>Queues a notification for a newly published version.</summary>
    /// <param name="version">The version.</param>
    public void Notify(int version)
    {
        if (IsEnabled)
        {
            _queue.Writer.TryWrite(version);
        }
    }

    /// <summary>The request body for the site's pages.</summary>
    /// <param name="origin">The site's origin, for example <c>https://cloudroute-jo.com</c>.</param>
    /// <param name="key">The IndexNow key.</param>
    /// <returns>The body.</returns>
    public static IndexNowRequest Body(string origin, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        origin = origin.TrimEnd('/');
        return new IndexNowRequest(
            new Uri(origin).Host,
            key,
            $"{origin}/{key}.txt",
            [origin + "/", origin + "/en", origin + "/llms.txt"]);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var version in _queue.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                await SendAsync(version, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
    }

    private async Task SendAsync(int version, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        try
        {
            using var client = httpClientFactory.CreateClient(ClientName);
            using var response = await client.PostAsJsonAsync(Endpoint, Body(settings.CanonicalOrigin!, settings.IndexNowKey!), cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation("IndexNow accepted version {Version} (HTTP {Status})", version, (int)response.StatusCode);
            }
            else
            {
                logger.LogWarning("IndexNow refused version {Version} (HTTP {Status})", version, (int)response.StatusCode);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not tell IndexNow about version {Version}", version);
        }
    }
}

/// <summary>An IndexNow submission.</summary>
/// <param name="Host">The site's host name.</param>
/// <param name="Key">The key.</param>
/// <param name="KeyLocation">Where the key file is served.</param>
/// <param name="UrlList">The pages that changed.</param>
/// <remarks>Layer: Site.</remarks>
public sealed record IndexNowRequest(
    [property: JsonPropertyName("host")] string Host,
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("keyLocation")] string KeyLocation,
    [property: JsonPropertyName("urlList")] IReadOnlyList<string> UrlList);
