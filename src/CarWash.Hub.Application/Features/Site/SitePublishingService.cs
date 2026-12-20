using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Admin;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Where publishing stands: what is live, and whether the draft differs.</summary>
/// <param name="LiveVersion">The published version, or null before the first publish.</param>
/// <param name="PublishedAt">When it was published.</param>
/// <param name="PublishedBy">Who published it, or null for the initial seed.</param>
/// <param name="Note">The publisher's note.</param>
/// <param name="DraftChanged">Whether the draft differs from what is live.</param>
/// <param name="Placeholders">Draft values that still read like template placeholders.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SitePublishingStatusDto(int? LiveVersion, DateTimeOffset? PublishedAt, string? PublishedBy, string? Note, bool DraftChanged, IReadOnlyList<SitePlaceholderDto> Placeholders);

/// <summary>A draft value that still reads like a template placeholder.</summary>
/// <param name="Area">Where it is: a section key, <c>locations</c> or <c>settings</c>.</param>
/// <param name="Label">What it is, in the admin's language.</param>
/// <param name="Value">The value.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SitePlaceholderDto(string Area, string Label, string Value);

/// <summary>A published version, for the history list.</summary>
/// <param name="Version">The version.</param>
/// <param name="PublishedAt">When.</param>
/// <param name="PublishedBy">Who, or null for the initial seed.</param>
/// <param name="Note">The note.</param>
/// <param name="RestoredFromVersion">The version it restored, if any.</param>
/// <param name="IsLive">Whether it is the one the site serves.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SitePublicationDto(int Version, DateTimeOffset PublishedAt, string? PublishedBy, string? Note, int? RestoredFromVersion, bool IsLive);

/// <summary>A link that shows the draft for a short while.</summary>
/// <param name="Token">The token to put in the link.</param>
/// <param name="ExpiresAt">When it stops working.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SitePreviewTokenDto(string Token, DateTimeOffset ExpiresAt);

/// <summary>Publishes the public site's draft, restores earlier versions and issues preview links.</summary>
/// <remarks>Layer: Application. Super Admins only.</remarks>
public interface ISitePublishingService
{
    /// <summary>Returns what is live and whether the draft differs.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The status.</returns>
    Task<SitePublishingStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists the published versions, newest first.</summary>
    /// <param name="take">How many.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The versions.</returns>
    Task<IReadOnlyList<SitePublicationDto>> ListPublicationsAsync(int take = 30, CancellationToken cancellationToken = default);

    /// <summary>Publishes the draft as a new version.</summary>
    /// <param name="note">An optional note.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new version.</returns>
    Task<int> PublishAsync(string? note, CancellationToken cancellationToken = default);

    /// <summary>Puts an earlier version back: into the draft, and live as a new version.</summary>
    /// <param name="version">The version to restore.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new version.</returns>
    Task<int> RestoreAsync(int version, CancellationToken cancellationToken = default);

    /// <summary>Issues a link that shows the draft for 30 minutes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token and its expiry.</returns>
    Task<SitePreviewTokenDto> CreatePreviewTokenAsync(CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="ISitePublishingService"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>Restore rewrites the draft.</b> Publishing an old snapshot alone would leave the newer edits in
/// the draft, and the next Publish would quietly bring them back. Restore therefore writes the old
/// version into the draft tables, by row id, and publishes that.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="currentUser">Must be a Super Admin.</param>
/// <param name="clock">Stamps publications and tokens.</param>
/// <param name="localizer">Picks labels in the admin's language.</param>
public sealed partial class SitePublishingService(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    ILocalizationService localizer) : ISitePublishingService
{
    /// <summary>How long a preview link works.</summary>
    public static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(30);

    /// <inheritdoc />
    public async Task<SitePublishingStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var live = (await unitOfWork.Repository<SitePublication, int>()
                .ListAsync(
                    new SiteNewestSpecification<SitePublication>(p => p.Version, 1),
                    p => new { p.Version, p.PublishedAt, p.PublishedBy, p.Note, p.ContentHash },
                    cancellationToken)
                .ConfigureAwait(false))
            .FirstOrDefault();

        var draft = await SiteDraft.BuildAsync(unitOfWork, cancellationToken).ConfigureAwait(false);
        var (_, draftHash) = SiteSnapshotFactory.Serialize(draft);
        var names = await UserNamesAsync(live?.PublishedBy is { } by ? [by] : [], cancellationToken).ConfigureAwait(false);

        return new SitePublishingStatusDto(
            live?.Version,
            live?.PublishedAt,
            live?.PublishedBy is { } publisher ? names.GetValueOrDefault(publisher) : null,
            live?.Note,
            live is null || !live.ContentHash.AsSpan().SequenceEqual(draftHash),
            FindPlaceholders(draft));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SitePublicationDto>> ListPublicationsAsync(int take = 30, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var rows = await unitOfWork.Repository<SitePublication, int>()
            .ListAsync(
                new SiteNewestSpecification<SitePublication>(p => p.Version, Math.Clamp(take, 1, 200)),
                p => new { p.Version, p.PublishedAt, p.PublishedBy, p.Note, p.RestoredFromVersion },
                cancellationToken)
            .ConfigureAwait(false);
        var names = await UserNamesAsync(rows.Where(r => r.PublishedBy is not null).Select(r => r.PublishedBy!.Value), cancellationToken).ConfigureAwait(false);
        var liveVersion = rows.Count > 0 ? rows[0].Version : 0;

        return
        [
            .. rows.Select(r => new SitePublicationDto(
                r.Version, r.PublishedAt, r.PublishedBy is { } by ? names.GetValueOrDefault(by) : null, r.Note, r.RestoredFromVersion, r.Version == liveVersion)),
        ];
    }

    /// <inheritdoc />
    public async Task<int> PublishAsync(string? note, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);
        var cleanNote = CleanNote(note);

        var version = 0;
        await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var draft = await SiteDraft.BuildAsync(unitOfWork, ct).ConfigureAwait(false);
                version = await AddPublicationAsync(draft, cleanNote, null, ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        return version;
    }

    /// <inheritdoc />
    public async Task<int> RestoreAsync(int version, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var json = (await unitOfWork.Repository<SitePublication, int>()
                .ListAsync(new SiteRowsSpecification<SitePublication>(p => p.Version == version), p => p.ContentJson, cancellationToken)
                .ConfigureAwait(false))
            .FirstOrDefault()
            ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldPublication), version);
        var snapshot = SiteSnapshotFactory.Deserialize(json);

        var newVersion = 0;
        await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await WriteDraftAsync(snapshot, ct).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);

                var draft = await SiteDraft.BuildAsync(unitOfWork, ct).ConfigureAwait(false);
                newVersion = await AddPublicationAsync(draft, null, version, ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        return newVersion;
    }

    /// <inheritdoc />
    public async Task<SitePreviewTokenDto> CreatePreviewTokenAsync(CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var now = clock.UtcNow;
        var repository = unitOfWork.Repository<SitePreviewToken, long>();
        var expired = await repository.ListAsync(new SiteRowsSpecification<SitePreviewToken>(t => t.ExpiresAt < now, track: true), cancellationToken).ConfigureAwait(false);
        repository.RemoveRange(expired);

        var token = RandomNumberGenerator.GetBytes(32);
        var expiresAt = now + PreviewLifetime;
        await repository.AddAsync(new SitePreviewToken { TokenHash = SHA256.HashData(token), ExpiresAt = expiresAt, CreatedAt = now, CreatedBy = currentUser.UserId }, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new SitePreviewTokenDto(Base64Url.Encode(token), expiresAt);
    }

    private static string? CleanNote(string? note)
    {
        var cleaned = SiteTextRules.CleanOptional(note);
        return cleaned is null ? null : cleaned[..Math.Min(cleaned.Length, SitePublication.NoteMaxLength)];
    }

    private async Task<int> AddPublicationAsync(SiteContentSnapshot snapshot, string? note, int? restoredFrom, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.Repository<SitePublication, int>();
        var latest = await repository.ListAsync(new SiteNewestSpecification<SitePublication>(p => p.Version, 1), p => p.Version, cancellationToken).ConfigureAwait(false);
        var version = latest.Count == 0 ? 1 : latest[0] + 1;
        var (json, hash) = SiteSnapshotFactory.Serialize(snapshot);

        await repository.AddAsync(
            new SitePublication
            {
                Version = version,
                ContentJson = json,
                ContentHash = hash,
                PublishedAt = clock.UtcNow,
                PublishedBy = currentUser.UserId,
                Note = note,
                RestoredFromVersion = restoredFrom,
            },
            cancellationToken).ConfigureAwait(false);

        // A concurrent publish takes the same number; the unique index turns that into a 409.
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return version;
    }

    // Texts, sections and image slots are matched by key: keys are the design's slots, and a key added
    // since the version was published keeps its current value. Lists, governorates and locations are
    // matched by row id; rows the version did not have are deleted (softly).
    private async Task WriteDraftAsync(SiteContentSnapshot snapshot, CancellationToken cancellationToken)
    {
        var settingsRepository = unitOfWork.Repository<SiteSettings, Guid>();
        var settings = await settingsRepository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteSettings>(track: true), cancellationToken).ConfigureAwait(false);
        if (settings is null)
        {
            settings = new SiteSettings { Id = Guid.CreateVersion7() };
            await settingsRepository.AddAsync(settings, cancellationToken).ConfigureAwait(false);
        }

        var s = snapshot.Settings;
        (settings.PhoneE164, settings.PhoneDisplay, settings.PhoneDisplayIntl, settings.Email, settings.FacebookUrl) = (s.PhoneE164, s.PhoneDisplay, s.PhoneDisplayIntl, s.Email, s.FacebookUrl);
        (settings.MetaTitle, settings.MetaTitleAr, settings.MetaDescription, settings.MetaDescriptionAr) = (s.MetaTitle, s.MetaTitleAr, s.MetaDescription, s.MetaDescriptionAr);

        var sectionRepository = unitOfWork.Repository<SiteSection, Guid>();
        var sections = (await sectionRepository.ListAsync(new SiteRowsSpecification<SiteSection>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Key, StringComparer.Ordinal);
        foreach (var section in snapshot.Sections)
        {
            if (!sections.TryGetValue(section.Key, out var row))
            {
                row = new SiteSection { Id = Guid.CreateVersion7(), Key = section.Key };
                await sectionRepository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            row.IsDeleted = false;
            row.IsVisible = section.IsVisible;
        }

        var textRepository = unitOfWork.Repository<SiteText, Guid>();
        var texts = (await textRepository.ListAsync(new SiteRowsSpecification<SiteText>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Key, StringComparer.Ordinal);
        foreach (var text in snapshot.Texts)
        {
            if (!texts.TryGetValue(text.Key, out var row))
            {
                row = new SiteText { Id = Guid.CreateVersion7(), Key = text.Key };
                await textRepository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            row.IsDeleted = false;
            row.Value = text.Value;
            row.ValueAr = text.ValueAr;
        }

        var imageRepository = unitOfWork.Repository<SiteImage, Guid>();
        var images = (await imageRepository.ListAsync(new SiteRowsSpecification<SiteImage>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Slot, StringComparer.Ordinal);
        foreach (var image in snapshot.Images)
        {
            if (!images.TryGetValue(image.Slot, out var row))
            {
                row = new SiteImage { Id = Guid.CreateVersion7(), Slot = image.Slot };
                await imageRepository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            row.IsDeleted = false;
            row.MediaId = image.MediaId;
        }

        await WriteGovernoratesAsync(snapshot, cancellationToken).ConfigureAwait(false);
        await WriteLocationsAsync(snapshot, cancellationToken).ConfigureAwait(false);
        await WriteListItemsAsync(snapshot, cancellationToken).ConfigureAwait(false);
    }

    private async Task WriteGovernoratesAsync(SiteContentSnapshot snapshot, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.Repository<SiteGovernorate, Guid>();
        var rows = (await repository.ListAsync(new SiteRowsSpecification<SiteGovernorate>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id);
        var wanted = snapshot.Governorates.Select(g => g.Id).ToHashSet();

        foreach (var g in snapshot.Governorates)
        {
            if (!rows.TryGetValue(g.Id, out var row))
            {
                row = new SiteGovernorate { Id = g.Id };
                await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            Undelete(row);
            (row.Slug, row.Name, row.NameAr, row.MapLabelX, row.MapLabelY, row.SortOrder, row.IsVisible) = (g.Slug, g.Name, g.NameAr, g.MapLabelX, g.MapLabelY, g.SortOrder, g.IsVisible);
        }

        repository.RemoveRange(rows.Values.Where(r => !r.IsDeleted && !wanted.Contains(r.Id)));
    }

    private async Task WriteLocationsAsync(SiteContentSnapshot snapshot, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.Repository<SiteLocation, Guid>();
        var rows = (await repository.ListAsync(new SiteRowsSpecification<SiteLocation>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id);
        var wanted = snapshot.Locations.Select(l => l.Id).ToHashSet();

        foreach (var l in snapshot.Locations)
        {
            if (!rows.TryGetValue(l.Id, out var row))
            {
                row = new SiteLocation { Id = l.Id };
                await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            Undelete(row);
            row.GovernorateId = l.GovernorateId;
            (row.Name, row.NameAr, row.Area, row.AreaAr, row.Status) = (l.Name, l.NameAr, l.Area, l.AreaAr, l.Status);
            (row.Hours, row.HoursAr, row.MapX, row.MapY) = (l.Hours, l.HoursAr, l.MapX, l.MapY);
            (row.Latitude, row.Longitude, row.MapUrl, row.SortOrder, row.IsPublished) = (l.Latitude, l.Longitude, l.MapUrl, l.SortOrder, l.IsPublished);
        }

        repository.RemoveRange(rows.Values.Where(r => !r.IsDeleted && !wanted.Contains(r.Id)));
    }

    private async Task WriteListItemsAsync(SiteContentSnapshot snapshot, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.Repository<SiteListItem, Guid>();
        var rows = (await repository.ListAsync(new SiteRowsSpecification<SiteListItem>(track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id);
        var wanted = snapshot.ListItems.Select(i => i.Id).ToHashSet();
        var listsInSnapshot = snapshot.ListItems.Select(i => i.ListKey).ToHashSet(StringComparer.Ordinal);

        // Parents before children, so a re-created child finds its parent.
        foreach (var i in snapshot.ListItems.OrderBy(i => i.ParentId.HasValue))
        {
            if (!rows.TryGetValue(i.Id, out var row))
            {
                row = new SiteListItem { Id = i.Id };
                await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            Undelete(row);
            (row.ListKey, row.ParentId, row.Title, row.TitleAr) = (i.ListKey, i.ParentId, i.Title, i.TitleAr);
            (row.Subtitle, row.SubtitleAr, row.Detail, row.DetailAr) = (i.Subtitle, i.SubtitleAr, i.Detail, i.DetailAr);
            (row.Value, row.Number, row.Status, row.Flag, row.SortOrder, row.IsVisible) = (i.Value, i.Number, i.Status, i.Flag, i.SortOrder, i.IsVisible);
        }

        // Only lists the version knew about: a list added to the design since keeps its entries.
        repository.RemoveRange(rows.Values.Where(r => !r.IsDeleted && !wanted.Contains(r.Id) && listsInSnapshot.Contains(r.ListKey)));
    }

    private static void Undelete<T>(T row)
        where T : Domain.Common.AuditableEntity<Guid>
    {
        row.IsDeleted = false;
        row.DeletedAt = null;
        row.DeletedBy = null;
    }

    private async Task<Dictionary<Guid, string>> UserNamesAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var users = await unitOfWork.Repository<User, Guid>()
            .ListAsync(new SiteRowsSpecification<User>(u => wanted.Contains(u.Id), includeDeleted: true), u => new { u.Id, u.DisplayName }, cancellationToken)
            .ConfigureAwait(false);
        return users.ToDictionary(u => u.Id, u => u.DisplayName);
    }

    // Template placeholders are written in square brackets - "[Email address]", "[Date]" - and the
    // template's e-mail is example.com. Listing them keeps a half-filled page from going live unnoticed.
    private List<SitePlaceholderDto> FindPlaceholders(SiteContentSnapshot draft)
    {
        var found = new List<SitePlaceholderDto>();
        var arabic = localizer.IsArabic;

        void Check(string area, string label, params string?[] values)
        {
            foreach (var value in values)
            {
                if (!string.IsNullOrEmpty(value) && (Bracketed().IsMatch(value) || value.Contains("example.com", StringComparison.OrdinalIgnoreCase)))
                {
                    found.Add(new SitePlaceholderDto(area, label, value));
                    return;
                }
            }
        }

        foreach (var text in draft.Texts)
        {
            var entry = SiteCatalog.FindText(text.Key);
            if (entry is not null)
            {
                Check(entry.Section, arabic ? entry.LabelAr : entry.Label, text.ValueAr, text.Value);
            }
        }

        foreach (var item in draft.ListItems.Where(i => i.IsVisible))
        {
            var list = SiteCatalog.FindList(item.ListKey);
            if (list is not null)
            {
                Check(list.Section, (arabic ? list.LabelAr : list.Label) + ": " + (arabic ? item.TitleAr : item.Title), item.TitleAr, item.Title, item.SubtitleAr, item.Subtitle, item.DetailAr, item.Detail);
            }
        }

        foreach (var location in draft.Locations.Where(l => l.IsPublished))
        {
            Check("locations", arabic ? location.NameAr : location.Name, location.NameAr, location.Name, location.AreaAr, location.Area, location.HoursAr, location.Hours);
        }

        Check("settings", localizer.GetString(ResourceKeys.Fields.Email), draft.Settings.Email);
        return found;
    }

    [GeneratedRegex(@"\[[^\]\n]{1,60}\]", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex Bracketed();
}

/// <summary>URL-safe base64 without padding, for tokens in links.</summary>
/// <remarks>Layer: Application.</remarks>
public static class Base64Url
{
    /// <summary>Encodes bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The text.</returns>
    public static string Encode(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Decodes text, or returns null when it is not valid.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes, or null.</returns>
    public static byte[]? TryDecode(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 128)
        {
            return null;
        }

        var padded = text.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", 0 => string.Empty, _ => "!" };
        try
        {
            return Convert.FromBase64String(padded);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
