using System.Security.Cryptography;
using System.Text.Json;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Domain.Entities.Site;
using Microsoft.Extensions.Logging;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>A published version, read back.</summary>
/// <param name="Version">The version.</param>
/// <param name="PublishedAt">When it was published.</param>
/// <param name="Snapshot">Its content.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SitePublishedContent(int Version, DateTimeOffset PublishedAt, SiteContentSnapshot Snapshot);

/// <summary>What the public site reads: the live version, a draft preview, a picture.</summary>
/// <remarks>
/// Layer: Application. Anonymous by design - the public site has no signed-in users - so it exposes
/// only published content, a preview behind an unguessable short-lived token, and pictures by id. It
/// caches nothing; the site host does.
/// </remarks>
public interface ISitePublicContentService
{
    /// <summary>Returns the live version number, or null before the first publish.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The version.</returns>
    Task<int?> GetCurrentVersionAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads a published version.</summary>
    /// <param name="version">The version.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Its content, or null when missing or unreadable.</returns>
    Task<SitePublishedContent?> GetPublicationAsync(int version, CancellationToken cancellationToken = default);

    /// <summary>Builds the draft for a preview link.</summary>
    /// <param name="token">The token from the link.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The draft, or null when the token is unknown or expired.</returns>
    Task<SiteContentSnapshot?> GetPreviewAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Reads a picture.</summary>
    /// <param name="mediaId">The picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The picture, or null.</returns>
    Task<SiteMediaFile?> GetMediaAsync(Guid mediaId, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="ISitePublicContentService"/>.</summary>
/// <remarks>Layer: Application.</remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="clock">Checks token expiry.</param>
/// <param name="logger">Logger.</param>
public sealed class SitePublicContentService(IUnitOfWork unitOfWork, IDateTimeProvider clock, ILogger<SitePublicContentService> logger) : ISitePublicContentService
{
    /// <inheritdoc />
    public async Task<int?> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        var latest = await unitOfWork.Repository<SitePublication, int>()
            .ListAsync(new SiteNewestSpecification<SitePublication>(p => p.Version, 1), p => p.Version, cancellationToken)
            .ConfigureAwait(false);
        return latest.Count == 0 ? null : latest[0];
    }

    /// <inheritdoc />
    public async Task<SitePublishedContent?> GetPublicationAsync(int version, CancellationToken cancellationToken = default)
    {
        var row = (await unitOfWork.Repository<SitePublication, int>()
                .ListAsync(new SiteRowsSpecification<SitePublication>(p => p.Version == version), p => new { p.Version, p.PublishedAt, p.ContentJson }, cancellationToken)
                .ConfigureAwait(false))
            .FirstOrDefault();
        if (row is null)
        {
            return null;
        }

        try
        {
            return new SitePublishedContent(row.Version, row.PublishedAt, SiteSnapshotFactory.Deserialize(row.ContentJson));
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "Published version {Version} could not be read", version);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<SiteContentSnapshot?> GetPreviewAsync(string token, CancellationToken cancellationToken = default)
    {
        var raw = Base64Url.TryDecode(token);
        if (raw is not { Length: 32 })
        {
            return null;
        }

        var hash = SHA256.HashData(raw);
        var now = clock.UtcNow;
        var valid = await unitOfWork.Repository<SitePreviewToken, long>()
            .ExistsAsync(t => t.TokenHash == hash && t.ExpiresAt > now, cancellationToken)
            .ConfigureAwait(false);

        return valid ? await SiteDraft.BuildAsync(unitOfWork, cancellationToken).ConfigureAwait(false) : null;
    }

    /// <inheritdoc />
    public Task<SiteMediaFile?> GetMediaAsync(Guid mediaId, CancellationToken cancellationToken = default) =>
        SiteMediaReader.ReadAsync(unitOfWork, mediaId, cancellationToken);
}
