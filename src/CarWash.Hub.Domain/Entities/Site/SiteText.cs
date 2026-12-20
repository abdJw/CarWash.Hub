using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>One piece of the public site's wording, in English and Arabic.</summary>
/// <remarks>
/// Layer: Domain. Part of the editable draft. The keys are fixed by the page's design and listed in
/// the site catalog; the owner edits only the values. Plain text: the site never renders it as HTML.
/// </remarks>
public class SiteText : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest key.</summary>
    public const int KeyMaxLength = 100;

    /// <summary>The longest value, in either language.</summary>
    public const int ValueMaxLength = 2000;

    /// <summary>Gets or sets the key, for example <c>hero.lead</c>.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets the English value.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic value.</summary>
    public string ValueAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
