using System.Security.Cryptography;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Persistence.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CarWash.Hub.Persistence.Seeding;

/// <summary>
/// Fills the public site's draft with the design template's content and publishes it once, so the
/// site has something to show on its first start.
/// </summary>
/// <remarks>
/// Layer: Persistence.
/// <para>
/// <b>Insert-only, and only where nothing was ever there.</b> Every check ignores the soft-delete
/// filter, so content the owner deleted is never put back:
/// </para>
/// <list type="bullet">
///   <item>a text key the database lacks is added - which is how a later release's new slot gets its default;</item>
///   <item>a list is seeded only if its key never had an entry;</item>
///   <item>governorates and locations only if those tables never had a row;</item>
///   <item>the settings row, sections and image slots only if missing;</item>
///   <item>version 1 is published only if nothing has been published yet.</item>
/// </list>
/// <para>
/// Runs under a lease, so two processes starting together (an overlapped IIS recycle) cannot both
/// seed the lists, whose checks have no unique key to fall back on.
/// </para>
/// </remarks>
/// <param name="context">The database context.</param>
/// <param name="lease">Keeps two processes from seeding at once.</param>
/// <param name="clock">Stamps the seeded rows.</param>
/// <param name="logger">Logger.</param>
public sealed class SiteContentSeeder(
    ApplicationDbContext context,
    IWorkerLease lease,
    IDateTimeProvider clock,
    ILogger<SiteContentSeeder> logger)
{
    /// <summary>The lease seeding runs under.</summary>
    public const string LeaseName = "carwash-hub:site-seed";

    /// <summary>The note on the first publication.</summary>
    public const string InitialNote = "Initial content from the design template";

    /// <summary>Seeds what is missing.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when done (or skipped because another process holds the lease).</returns>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var handle = await lease.TryAcquireAsync(LeaseName, cancellationToken).ConfigureAwait(false);
        if (handle is null)
        {
            logger.LogInformation("Another process is seeding the public site; skipping");
            return;
        }

        await using (handle.ConfigureAwait(false))
        {
            await StepAsync("texts", SeedTextsAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("sections", SeedSectionsAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("settings", SeedSettingsAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("lists", SeedListsAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("locations", SeedLocationsAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("images", SeedImagesAsync, cancellationToken).ConfigureAwait(false);
            await StepAsync("first publication", PublishFirstAsync, cancellationToken).ConfigureAwait(false);
        }
    }

    // Each step saves on its own and leaves the tracker empty, so one step losing a race to another
    // process does not take the others down with it.
    private async Task StepAsync(string name, Func<CancellationToken, Task<int>> step, CancellationToken cancellationToken)
    {
        try
        {
            var added = await step(cancellationToken).ConfigureAwait(false);
            if (added > 0)
            {
                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Seeded public site {Step}: {Count} row(s)", name, added);
            }
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            logger.LogInformation("Public site {Step} were seeded concurrently", name);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }

    private async Task<int> SeedTextsAsync(CancellationToken cancellationToken)
    {
        var existing = (await context.Set<SiteText>().IgnoreQueryFilters().Select(t => t.Key).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = SiteCatalog.Texts.Where(entry => !existing.Contains(entry.Key)).ToList();
        foreach (var entry in missing)
        {
            context.Set<SiteText>().Add(new SiteText { Id = Guid.CreateVersion7(), Key = entry.Key, Value = entry.Default, ValueAr = entry.DefaultAr });
        }

        return missing.Count;
    }

    private async Task<int> SeedSectionsAsync(CancellationToken cancellationToken)
    {
        var existing = (await context.Set<SiteSection>().IgnoreQueryFilters().Select(s => s.Key).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = SiteCatalog.Sections.Where(s => s.CanHide && !existing.Contains(s.Key)).ToList();
        foreach (var section in missing)
        {
            context.Set<SiteSection>().Add(new SiteSection { Id = Guid.CreateVersion7(), Key = section.Key, IsVisible = true });
        }

        return missing.Count;
    }

    private async Task<int> SeedSettingsAsync(CancellationToken cancellationToken)
    {
        if (await context.Set<SiteSettings>().IgnoreQueryFilters().AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        var seed = SiteCatalog.Settings;
        context.Set<SiteSettings>().Add(new SiteSettings
        {
            Id = Guid.CreateVersion7(),
            PhoneE164 = seed.PhoneE164,
            PhoneDisplay = seed.PhoneDisplay,
            PhoneDisplayIntl = seed.PhoneDisplayIntl,
            Email = seed.Email,
            FacebookUrl = seed.FacebookUrl,
            MetaTitle = seed.MetaTitle,
            MetaTitleAr = seed.MetaTitleAr,
            MetaDescription = seed.MetaDescription,
            MetaDescriptionAr = seed.MetaDescriptionAr,
        });
        return 1;
    }

    private async Task<int> SeedListsAsync(CancellationToken cancellationToken)
    {
        var seeded = (await context.Set<SiteListItem>().IgnoreQueryFilters().Select(i => i.ListKey).Distinct().ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;

        foreach (var list in SiteCatalog.Lists.Where(l => !seeded.Contains(l.Key)))
        {
            var order = 0;
            foreach (var seed in list.Defaults)
            {
                order += 10;
                var item = NewItem(list.Key, null, seed, order);
                context.Set<SiteListItem>().Add(item);
                added++;

                var childOrder = 0;
                foreach (var child in seed.Children)
                {
                    childOrder += 10;
                    context.Set<SiteListItem>().Add(NewItem(list.Key, item.Id, child, childOrder));
                    added++;
                }
            }
        }

        return added;
    }

    private static SiteListItem NewItem(string listKey, Guid? parentId, SiteListSeed seed, int order) => new()
    {
        Id = Guid.CreateVersion7(),
        ListKey = listKey,
        ParentId = parentId,
        Title = seed.Title,
        TitleAr = seed.TitleAr,
        Subtitle = seed.Subtitle,
        SubtitleAr = seed.SubtitleAr,
        Detail = seed.Detail,
        DetailAr = seed.DetailAr,
        Value = seed.Value,
        Number = seed.Number,
        Status = seed.Status,
        Flag = seed.Flag,
        SortOrder = order,
        IsVisible = true,
    };

    private async Task<int> SeedLocationsAsync(CancellationToken cancellationToken)
    {
        var added = 0;
        var governorates = await context.Set<SiteGovernorate>().IgnoreQueryFilters().ToListAsync(cancellationToken).ConfigureAwait(false);
        if (governorates.Count == 0)
        {
            var order = 0;
            foreach (var seed in SiteCatalog.Governorates)
            {
                order += 10;
                var governorate = new SiteGovernorate
                {
                    Id = Guid.CreateVersion7(), Slug = seed.Slug, Name = seed.Name, NameAr = seed.NameAr,
                    MapLabelX = seed.MapLabelX, MapLabelY = seed.MapLabelY, SortOrder = order, IsVisible = true,
                };
                context.Set<SiteGovernorate>().Add(governorate);
                governorates.Add(governorate);
                added++;
            }
        }

        if (await context.Set<SiteLocation>().IgnoreQueryFilters().AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return added;
        }

        var bySlug = governorates.Where(g => !g.IsDeleted).ToDictionary(g => g.Slug, StringComparer.OrdinalIgnoreCase);
        var position = 0;
        foreach (var seed in SiteCatalog.Locations)
        {
            position += 10;
            context.Set<SiteLocation>().Add(new SiteLocation
            {
                Id = Guid.CreateVersion7(),
                GovernorateId = seed.GovernorateSlug is not null && bySlug.TryGetValue(seed.GovernorateSlug, out var g) ? g.Id : null,
                Name = seed.Name,
                NameAr = seed.NameAr,
                Area = seed.Area,
                AreaAr = seed.AreaAr,
                Status = seed.Status,
                MapX = seed.MapX,
                MapY = seed.MapY,
                SortOrder = position,
                IsPublished = true,
            });
            added++;
        }

        return added;
    }

    private async Task<int> SeedImagesAsync(CancellationToken cancellationToken)
    {
        var filled = (await context.Set<SiteImage>().IgnoreQueryFilters().Select(i => i.Slot).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;

        foreach (var slot in SiteCatalog.ImageSlots.Where(s => !filled.Contains(s.Slot)))
        {
            var bytes = ReadSeedResource(slot.SeedResource);
            if (bytes is null)
            {
                logger.LogWarning("The seed picture {Resource} is missing from the build", slot.SeedResource);
                continue;
            }

            var inspection = SiteImageInspector.Inspect(bytes);
            if (inspection.Problem != SiteImageProblem.None)
            {
                logger.LogWarning("The seed picture {Resource} was refused: {Problem}", slot.SeedResource, inspection.Problem);
                continue;
            }

            var hash = SHA256.HashData(inspection.Data);
            var mediaId = await context.Set<SiteMedia>().Where(m => m.Sha256 == hash).Select(m => (Guid?)m.Id).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            if (mediaId is null)
            {
                mediaId = Guid.CreateVersion7();
                context.Set<SiteMedia>().Add(new SiteMedia
                {
                    Id = mediaId.Value,
                    Sha256 = hash,
                    ContentType = inspection.ContentType,
                    Width = inspection.Width,
                    Height = inspection.Height,
                    Length = inspection.Data.Length,
                    FileName = slot.SeedResource,
                    Data = inspection.Data,
                    CreatedAt = clock.UtcNow,
                });
                added++;
            }

            context.Set<SiteImage>().Add(new SiteImage { Id = Guid.CreateVersion7(), Slot = slot.Slot, MediaId = mediaId.Value });
            added++;
        }

        return added;
    }

    private async Task<int> PublishFirstAsync(CancellationToken cancellationToken)
    {
        if (await context.Set<SitePublication>().AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        var images = await context.Set<SiteImage>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var mediaIds = images.Select(i => i.MediaId).ToList();
        var media = await context.Set<SiteMedia>().AsNoTracking()
            .Where(m => mediaIds.Contains(m.Id))
            .Select(m => new SiteMediaInfo(m.Id, m.ContentType, m.Width, m.Height))
            .ToDictionaryAsync(m => m.Id, cancellationToken)
            .ConfigureAwait(false);
        var items = await context.Set<SiteListItem>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var liveIds = items.Select(i => i.Id).ToHashSet();

        var snapshot = SiteSnapshotFactory.Create(
            await context.Set<SiteSettings>().AsNoTracking().FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false),
            await context.Set<SiteSection>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false),
            await context.Set<SiteText>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false),
            items.Where(i => i.ParentId is null || liveIds.Contains(i.ParentId.Value)),
            await context.Set<SiteGovernorate>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false),
            await context.Set<SiteLocation>().AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false),
            images,
            media);
        var (json, hash) = SiteSnapshotFactory.Serialize(snapshot);

        context.Set<SitePublication>().Add(new SitePublication
        {
            Version = 1,
            ContentJson = json,
            ContentHash = hash,
            PublishedAt = clock.UtcNow,
            Note = InitialNote,
        });
        return 1;
    }

    private static byte[]? ReadSeedResource(string fileName)
    {
        using var stream = typeof(SiteContentSeeder).Assembly.GetManifestResourceStream("SiteSeed." + fileName);
        if (stream is null)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
