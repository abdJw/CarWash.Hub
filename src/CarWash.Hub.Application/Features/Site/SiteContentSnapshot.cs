using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Everything the public site shows, frozen: what a publication stores as JSON.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// It carries the draft rows' ids, so restoring a version can write the draft back exactly, and it
/// leaves out audit columns, so the same content always serialises to the same bytes and hash. Hidden
/// rows are included for the same reason; the page leaves them out when it renders.
/// </para>
/// </remarks>
public sealed record SiteContentSnapshot
{
    /// <summary>The shape written today. A reader seeing a higher number is older than the writer.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Gets the shape version.</summary>
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Gets the contact details and page wording.</summary>
    public required SiteSettingsSnapshot Settings { get; init; }

    /// <summary>Gets the sections' visibility.</summary>
    public IReadOnlyList<SiteSectionSnapshot> Sections { get; init; } = [];

    /// <summary>Gets the texts.</summary>
    public IReadOnlyList<SiteTextSnapshot> Texts { get; init; } = [];

    /// <summary>Gets the list entries, children included.</summary>
    public IReadOnlyList<SiteListItemSnapshot> ListItems { get; init; } = [];

    /// <summary>Gets the governorates.</summary>
    public IReadOnlyList<SiteGovernorateSnapshot> Governorates { get; init; } = [];

    /// <summary>Gets the locations.</summary>
    public IReadOnlyList<SiteLocationSnapshot> Locations { get; init; } = [];

    /// <summary>Gets the image slots and their pictures.</summary>
    public IReadOnlyList<SiteImageSnapshot> Images { get; init; } = [];

    /// <summary>Gets every picture this snapshot shows.</summary>
    /// <returns>The media ids.</returns>
    public IReadOnlySet<Guid> MediaIds() => Images.Select(image => image.MediaId).ToHashSet();
}

/// <summary>The contact details and page wording in a snapshot.</summary>
/// <param name="Id">The settings row.</param>
/// <param name="PhoneE164">The phone in international form.</param>
/// <param name="PhoneDisplay">The phone as written locally.</param>
/// <param name="PhoneDisplayIntl">The phone as written internationally.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="FacebookUrl">The Facebook page.</param>
/// <param name="MetaTitle">The English page title.</param>
/// <param name="MetaTitleAr">The Arabic page title.</param>
/// <param name="MetaDescription">The English page description.</param>
/// <param name="MetaDescriptionAr">The Arabic page description.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteSettingsSnapshot(
    Guid Id, string PhoneE164, string PhoneDisplay, string PhoneDisplayIntl, string Email, string FacebookUrl,
    string MetaTitle, string MetaTitleAr, string MetaDescription, string MetaDescriptionAr);

/// <summary>A section's visibility in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="Key">The section.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteSectionSnapshot(Guid Id, string Key, bool IsVisible);

/// <summary>A text in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="Key">The key.</param>
/// <param name="Value">English.</param>
/// <param name="ValueAr">Arabic.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteTextSnapshot(Guid Id, string Key, string Value, string ValueAr);

/// <summary>A list entry in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="ListKey">The list.</param>
/// <param name="ParentId">The parent entry, for a child.</param>
/// <param name="Title">English title.</param>
/// <param name="TitleAr">Arabic title.</param>
/// <param name="Subtitle">English subtitle.</param>
/// <param name="SubtitleAr">Arabic subtitle.</param>
/// <param name="Detail">English detail.</param>
/// <param name="DetailAr">Arabic detail.</param>
/// <param name="Value">Language-neutral value.</param>
/// <param name="Number">Number.</param>
/// <param name="Status">Route status.</param>
/// <param name="Flag">Flag.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListItemSnapshot(
    Guid Id, string ListKey, Guid? ParentId, string Title, string TitleAr, string? Subtitle, string? SubtitleAr,
    string? Detail, string? DetailAr, string? Value, decimal? Number, SiteItemStatus? Status, bool Flag, int SortOrder, bool IsVisible);

/// <summary>A governorate in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="Slug">The identifier.</param>
/// <param name="Name">English.</param>
/// <param name="NameAr">Arabic.</param>
/// <param name="MapLabelX">Label left, percent.</param>
/// <param name="MapLabelY">Label top, percent.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteGovernorateSnapshot(Guid Id, string Slug, string Name, string NameAr, decimal MapLabelX, decimal MapLabelY, int SortOrder, bool IsVisible);

/// <summary>A location in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="GovernorateId">The governorate.</param>
/// <param name="Name">English name.</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="Area">English area.</param>
/// <param name="AreaAr">Arabic area.</param>
/// <param name="Status">Open, new or coming soon.</param>
/// <param name="Hours">English hours, or null for the default.</param>
/// <param name="HoursAr">Arabic hours, or null for the default.</param>
/// <param name="MapX">Pin left, percent.</param>
/// <param name="MapY">Pin top, percent.</param>
/// <param name="Latitude">Latitude.</param>
/// <param name="Longitude">Longitude.</param>
/// <param name="MapUrl">Directions link.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsPublished">Whether it is shown.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteLocationSnapshot(
    Guid Id, Guid? GovernorateId, string Name, string NameAr, string Area, string AreaAr, SiteLocationStatus Status,
    string? Hours, string? HoursAr, decimal MapX, decimal MapY, decimal? Latitude, decimal? Longitude, string? MapUrl, int SortOrder, bool IsPublished);

/// <summary>An image slot in a snapshot.</summary>
/// <param name="Id">The row.</param>
/// <param name="Slot">The slot.</param>
/// <param name="MediaId">The picture.</param>
/// <param name="ContentType">Its content type.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteImageSnapshot(Guid Id, string Slot, Guid MediaId, string ContentType, int Width, int Height);

/// <summary>A picture's description, without its bytes.</summary>
/// <param name="Id">The picture.</param>
/// <param name="ContentType">Its content type.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteMediaInfo(Guid Id, string ContentType, int Width, int Height);
