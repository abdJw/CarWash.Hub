using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>A governorate the public site groups its locations by.</summary>
/// <remarks>
/// Layer: Domain. Part of the editable draft. It names a filter chip, a label on the illustrative
/// map and a footer link. Not related to the gas stations the machines belong to.
/// </remarks>
public class SiteGovernorate : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest slug.</summary>
    public const int SlugMaxLength = 32;

    /// <summary>The longest name, in either language.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Gets or sets the short lower-case identifier, for example <c>zarqa</c>.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Gets or sets the English name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic name.</summary>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>Gets or sets where its label sits on the illustrative map, in percent from the left.</summary>
    public decimal MapLabelX { get; set; }

    /// <summary>Gets or sets where its label sits on the illustrative map, in percent from the top.</summary>
    public decimal MapLabelY { get; set; }

    /// <summary>Gets or sets the position among the governorates; lower first.</summary>
    public int SortOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether it is shown.</summary>
    public bool IsVisible { get; set; } = true;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
