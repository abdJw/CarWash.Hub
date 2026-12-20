using CarWash.Hub.Application.Features.Site;
using Microsoft.Extensions.Caching.Memory;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Keeps recently served pictures in memory, so each visit does not read them from the database.</summary>
/// <remarks>
/// Layer: Site. Pictures never change once stored, so an entry never goes stale; the cache is bounded
/// by size and the least-used pictures fall out.
/// </remarks>
/// <param name="scopeFactory">Creates a scope per database read.</param>
public sealed class SiteMediaCache(IServiceScopeFactory scopeFactory) : IDisposable
{
    private const long SizeLimitBytes = 64L * 1024 * 1024;

    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = SizeLimitBytes });

    /// <summary>Returns a picture.</summary>
    /// <param name="mediaId">The picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The picture, or null.</returns>
    public async Task<SiteMediaFile?> GetAsync(Guid mediaId, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(mediaId, out SiteMediaFile? cached))
        {
            return cached;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var file = await scope.ServiceProvider.GetRequiredService<ISitePublicContentService>().GetMediaAsync(mediaId, cancellationToken).ConfigureAwait(false);
        if (file is not null)
        {
            _cache.Set(mediaId, file, new MemoryCacheEntryOptions { Size = file.Data.Length, SlidingExpiration = TimeSpan.FromHours(6) });
        }

        return file;
    }

    /// <inheritdoc />
    public void Dispose() => _cache.Dispose();
}
