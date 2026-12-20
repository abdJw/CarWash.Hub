using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Turns the draft rows into a snapshot, and a snapshot into JSON and back.</summary>
/// <remarks>
/// Layer: Application. Pure: no I/O, no clock, no services. The seeder, the publishing service and
/// restore all build snapshots through here, so the same content always produces the same JSON and
/// therefore the same hash - which is how "the draft has unpublished changes" is decided.
/// </remarks>
public static class SiteSnapshotFactory
{
    /// <summary>The serializer settings every snapshot is written and read with.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Builds a snapshot from draft rows. Deleted rows must already be left out.</summary>
    /// <param name="settings">The settings row, or null for the template's.</param>
    /// <param name="sections">The section rows.</param>
    /// <param name="texts">The text rows.</param>
    /// <param name="listItems">The list entries, children included.</param>
    /// <param name="governorates">The governorates.</param>
    /// <param name="locations">The locations.</param>
    /// <param name="images">The image slots.</param>
    /// <param name="media">Descriptions of the pictures the slots use.</param>
    /// <returns>The snapshot, in a stable order.</returns>
    public static SiteContentSnapshot Create(
        SiteSettings? settings,
        IEnumerable<SiteSection> sections,
        IEnumerable<SiteText> texts,
        IEnumerable<SiteListItem> listItems,
        IEnumerable<SiteGovernorate> governorates,
        IEnumerable<SiteLocation> locations,
        IEnumerable<SiteImage> images,
        IReadOnlyDictionary<Guid, SiteMediaInfo> media)
    {
        ArgumentNullException.ThrowIfNull(media);
        var seed = SiteCatalog.Settings;

        return new SiteContentSnapshot
        {
            Settings = settings is null
                ? new SiteSettingsSnapshot(Guid.Empty, seed.PhoneE164, seed.PhoneDisplay, seed.PhoneDisplayIntl, seed.Email, seed.FacebookUrl, seed.MetaTitle, seed.MetaTitleAr, seed.MetaDescription, seed.MetaDescriptionAr)
                : new SiteSettingsSnapshot(settings.Id, settings.PhoneE164, settings.PhoneDisplay, settings.PhoneDisplayIntl, settings.Email, settings.FacebookUrl, settings.MetaTitle, settings.MetaTitleAr, settings.MetaDescription, settings.MetaDescriptionAr),
            Sections = [.. sections.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => new SiteSectionSnapshot(s.Id, s.Key, s.IsVisible))],
            Texts = [.. texts.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => new SiteTextSnapshot(t.Id, t.Key, t.Value, t.ValueAr))],
            ListItems =
            [
                .. listItems
                    .OrderBy(i => i.ListKey, StringComparer.Ordinal)
                    .ThenBy(i => i.ParentId.HasValue)
                    .ThenBy(i => i.ParentId)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new SiteListItemSnapshot(i.Id, i.ListKey, i.ParentId, i.Title, i.TitleAr, i.Subtitle, i.SubtitleAr, i.Detail, i.DetailAr, i.Value, i.Number, i.Status, i.Flag, i.SortOrder, i.IsVisible)),
            ],
            Governorates = [.. governorates.OrderBy(g => g.SortOrder).ThenBy(g => g.Id).Select(g => new SiteGovernorateSnapshot(g.Id, g.Slug, g.Name, g.NameAr, g.MapLabelX, g.MapLabelY, g.SortOrder, g.IsVisible))],
            Locations =
            [
                .. locations
                    .OrderBy(l => l.SortOrder)
                    .ThenBy(l => l.Id)
                    .Select(l => new SiteLocationSnapshot(l.Id, l.GovernorateId, l.Name, l.NameAr, l.Area, l.AreaAr, l.Status, l.Hours, l.HoursAr, l.MapX, l.MapY, l.Latitude, l.Longitude, l.MapUrl, l.SortOrder, l.IsPublished)),
            ],
            Images =
            [
                .. images
                    .Where(i => media.ContainsKey(i.MediaId))
                    .OrderBy(i => i.Slot, StringComparer.Ordinal)
                    .Select(i => new SiteImageSnapshot(i.Id, i.Slot, i.MediaId, media[i.MediaId].ContentType, media[i.MediaId].Width, media[i.MediaId].Height)),
            ],
        };
    }

    /// <summary>Writes a snapshot as JSON and hashes it.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The JSON and its SHA-256.</returns>
    public static (string Json, byte[] Hash) Serialize(SiteContentSnapshot snapshot)
    {
        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        return (json, SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    /// <summary>Reads a snapshot from JSON.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The snapshot.</returns>
    /// <exception cref="JsonException">The JSON is not a snapshot.</exception>
    public static SiteContentSnapshot Deserialize(string json) =>
        JsonSerializer.Deserialize<SiteContentSnapshot>(json, JsonOptions) ?? throw new JsonException("Empty snapshot.");
}
