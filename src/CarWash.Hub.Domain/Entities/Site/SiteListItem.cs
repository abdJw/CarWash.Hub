using CarWash.Hub.Domain.Common;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>One entry of a repeating list on the public site: a feature, a price, a step, a stat.</summary>
/// <remarks>
/// Layer: Domain. Part of the editable draft.
/// <para>
/// One generic shape serves every list; the site catalog says which fields a given list uses and
/// how many entries it may have. A partnership option's bullet points are its children, through
/// <see cref="ParentId"/>.
/// </para>
/// </remarks>
public class SiteListItem : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest list key.</summary>
    public const int ListKeyMaxLength = 64;

    /// <summary>The longest title, in either language.</summary>
    public const int TitleMaxLength = 300;

    /// <summary>The longest subtitle, in either language.</summary>
    public const int SubtitleMaxLength = 1000;

    /// <summary>The longest detail, in either language.</summary>
    public const int DetailMaxLength = 300;

    /// <summary>The longest value.</summary>
    public const int ValueMaxLength = 64;

    /// <summary>Gets or sets the list the entry belongs to, for example <c>washme.prices</c>.</summary>
    public string ListKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the entry this one belongs under, or null for a top-level entry.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Gets or sets the English title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic title.</summary>
    public string TitleAr { get; set; } = string.Empty;

    /// <summary>Gets or sets the English subtitle or description.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Gets or sets the Arabic subtitle or description.</summary>
    public string? SubtitleAr { get; set; }

    /// <summary>Gets or sets a third English text, such as a table's second column.</summary>
    public string? Detail { get; set; }

    /// <summary>Gets or sets a third Arabic text.</summary>
    public string? DetailAr { get; set; }

    /// <summary>Gets or sets a language-neutral value, such as a price or <c>24/7</c>.</summary>
    public string? Value { get; set; }

    /// <summary>Gets or sets a number, such as a revenue share in percent.</summary>
    public decimal? Number { get; set; }

    /// <summary>Gets or sets a status, for a stop on the solutions route.</summary>
    public SiteItemStatus? Status { get; set; }

    /// <summary>Gets or sets a flag, such as an example table's highlighted row.</summary>
    public bool Flag { get; set; }

    /// <summary>Gets or sets the position within the list; lower first.</summary>
    public int SortOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether the entry is shown.</summary>
    public bool IsVisible { get; set; } = true;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
