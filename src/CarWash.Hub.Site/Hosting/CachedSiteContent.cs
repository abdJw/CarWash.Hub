using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Features.Site;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Keeps the live publication in memory and notices a new one within half a minute.</summary>
/// <remarks>
/// Layer: Site. Every page is rendered from this copy; the database is asked only for the newest
/// version number, at most every <see cref="CheckInterval"/>, and the snapshot is re-read only when
/// that number changed. If the database is unreachable, the copy already held keeps the site up.
/// </remarks>
/// <param name="scopeFactory">Creates a scope per database read.</param>
/// <param name="clock">The current time.</param>
/// <param name="indexNow">Told about each new version, for search engines.</param>
/// <param name="logger">Logger.</param>
public sealed class CachedSiteContent(IServiceScopeFactory scopeFactory, IDateTimeProvider clock, IndexNowNotifier indexNow, ILogger<CachedSiteContent> logger) : IDisposable
{
    /// <summary>How long the held copy is trusted before the version is checked again.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private SitePublishedContent? _current;
    private DateTimeOffset _checkedAt = DateTimeOffset.MinValue;

    /// <summary>Returns the live publication, or null before the first publish.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The publication.</returns>
    public async Task<SitePublishedContent?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (clock.UtcNow - _checkedAt < CheckInterval)
        {
            return _current;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (clock.UtcNow - _checkedAt < CheckInterval)
            {
                return _current;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<ISitePublicContentService>();
            var version = await service.GetCurrentVersionAsync(cancellationToken).ConfigureAwait(false);

            if (version is null)
            {
                _current = null;
            }
            else if (_current?.Version != version)
            {
                var previous = _current;
                _current = await service.GetPublicationAsync(version.Value, cancellationToken).ConfigureAwait(false) ?? _current;
                logger.LogInformation("Serving published version {Version}", _current?.Version);

                // A publish is news for search engines; a restart is not, unless the publish just happened.
                if (_current is not null && _current.Version == version
                    && (previous is not null || clock.UtcNow - _current.PublishedAt < IndexNowNotifier.FreshPublication))
                {
                    indexNow.Notify(_current.Version);
                }
            }

            _checkedAt = clock.UtcNow;
            return _current;
        }
        catch (Exception exception) when (exception is not OperationCanceledException && _current is not null)
        {
            logger.LogWarning(exception, "Could not check for a newer published version; serving version {Version}", _current.Version);
            _checkedAt = clock.UtcNow;
            return _current;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Forgets the held copy, so the next request reads the database. For tests.</summary>
    public void Invalidate() => _checkedAt = DateTimeOffset.MinValue;

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();
}
