using CarWash.Hub.Domain.Common;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>A place on the public site's map where people can wash their car.</summary>
/// <remarks>
/// Layer: Domain. Part of the editable draft.
/// <para>
/// Deliberately separate from <see cref="GasStation"/>: the public list is marketing - it shows
/// stations coming soon and wording chosen for visitors - while gas stations are operational records
/// the machines report to.
/// </para>
/// </remarks>
public class SiteLocation : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest name or area, in either language.</summary>
    public const int NameMaxLength = 200;

    /// <summary>The longest opening-hours text, in either language.</summary>
    public const int HoursMaxLength = 200;

    /// <summary>The longest directions link.</summary>
    public const int MapUrlMaxLength = 500;

    /// <summary>Gets or sets the governorate, or null when not decided yet.</summary>
    public Guid? GovernorateId { get; set; }

    /// <summary>Gets or sets the English name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic name.</summary>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>Gets or sets the English area or street.</summary>
    public string Area { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic area or street.</summary>
    public string AreaAr { get; set; } = string.Empty;

    /// <summary>Gets or sets whether it is open, new or coming soon.</summary>
    public SiteLocationStatus Status { get; set; } = SiteLocationStatus.Live;

    /// <summary>Gets or sets English opening hours; null for the site's default wording.</summary>
    public string? Hours { get; set; }

    /// <summary>Gets or sets Arabic opening hours; null for the site's default wording.</summary>
    public string? HoursAr { get; set; }

    /// <summary>Gets or sets its pin on the illustrative map, in percent from the left.</summary>
    public decimal MapX { get; set; }

    /// <summary>Gets or sets its pin on the illustrative map, in percent from the top.</summary>
    public decimal MapY { get; set; }

    /// <summary>Gets or sets the latitude for directions, or null to search by name.</summary>
    public decimal? Latitude { get; set; }

    /// <summary>Gets or sets the longitude for directions, or null to search by name.</summary>
    public decimal? Longitude { get; set; }

    /// <summary>Gets or sets an explicit https directions link, which wins over the coordinates.</summary>
    public string? MapUrl { get; set; }

    /// <summary>Gets or sets the position in the list; lower first.</summary>
    public int SortOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether it is shown on the site.</summary>
    public bool IsPublished { get; set; } = true;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
