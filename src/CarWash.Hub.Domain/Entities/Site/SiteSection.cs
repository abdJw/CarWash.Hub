using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>One section of the public site's home page, which the owner can hide.</summary>
/// <remarks>
/// Layer: Domain. Part of the editable draft. The section keys are fixed by the page's design; a
/// hidden section is left out of the page together with its navigation links.
/// </remarks>
public class SiteSection : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest section key.</summary>
    public const int KeyMaxLength = 32;

    /// <summary>Gets or sets the section key, for example <c>washme</c>.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the section is shown.</summary>
    public bool IsVisible { get; set; } = true;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
