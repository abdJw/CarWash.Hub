using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Reads the whole draft - every editable site table - and builds its snapshot.</summary>
/// <remarks>Layer: Application. Shared by publishing, preview and the status check.</remarks>
internal static class SiteDraft
{
    /// <summary>Builds the draft's snapshot.</summary>
    /// <param name="unitOfWork">Data access.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The snapshot.</returns>
    public static async Task<SiteContentSnapshot> BuildAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var settings = (await unitOfWork.Repository<SiteSettings, Guid>().ListAsync(new SiteRowsSpecification<SiteSettings>(), cancellationToken).ConfigureAwait(false)).FirstOrDefault();
        var sections = await unitOfWork.Repository<SiteSection, Guid>().ListAsync(new SiteRowsSpecification<SiteSection>(), cancellationToken).ConfigureAwait(false);
        var texts = await unitOfWork.Repository<SiteText, Guid>().ListAsync(new SiteRowsSpecification<SiteText>(), cancellationToken).ConfigureAwait(false);
        var items = await unitOfWork.Repository<SiteListItem, Guid>().ListAsync(new SiteRowsSpecification<SiteListItem>(), cancellationToken).ConfigureAwait(false);
        var governorates = await unitOfWork.Repository<SiteGovernorate, Guid>().ListAsync(new SiteRowsSpecification<SiteGovernorate>(), cancellationToken).ConfigureAwait(false);
        var locations = await unitOfWork.Repository<SiteLocation, Guid>().ListAsync(new SiteRowsSpecification<SiteLocation>(), cancellationToken).ConfigureAwait(false);
        var images = await unitOfWork.Repository<SiteImage, Guid>().ListAsync(new SiteRowsSpecification<SiteImage>(), cancellationToken).ConfigureAwait(false);
        var media = await MediaInfoAsync(unitOfWork, images.Select(image => image.MediaId), cancellationToken).ConfigureAwait(false);

        // A child whose parent was deleted is not part of the page.
        var liveIds = items.Select(item => item.Id).ToHashSet();
        var visibleItems = items.Where(item => item.ParentId is null || liveIds.Contains(item.ParentId.Value));

        return SiteSnapshotFactory.Create(settings, sections, texts, visibleItems, governorates, locations, images, media);
    }

    /// <summary>Describes pictures without loading their bytes.</summary>
    /// <param name="unitOfWork">Data access.</param>
    /// <param name="ids">The pictures.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The descriptions by id.</returns>
    public static async Task<Dictionary<Guid, SiteMediaInfo>> MediaInfoAsync(IUnitOfWork unitOfWork, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var rows = await unitOfWork.Repository<SiteMedia, Guid>()
            .ListAsync(
                new SiteRowsSpecification<SiteMedia>(media => wanted.Contains(media.Id)),
                media => new SiteMediaInfo(media.Id, media.ContentType, media.Width, media.Height),
                cancellationToken)
            .ConfigureAwait(false);

        return rows.ToDictionary(row => row.Id);
    }
}
