using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>Which uploaded picture fills one of the public site's image slots.</summary>
/// <remarks>Layer: Domain. Part of the editable draft. The slots are fixed by the page's design.</remarks>
public class SiteImage : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest slot name.</summary>
    public const int SlotMaxLength = 32;

    /// <summary>Gets or sets the slot, for example <c>hero</c>.</summary>
    public string Slot { get; set; } = string.Empty;

    /// <summary>Gets or sets the picture.</summary>
    public Guid MediaId { get; set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
