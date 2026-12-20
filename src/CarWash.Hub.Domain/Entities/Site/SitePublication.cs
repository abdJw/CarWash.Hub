using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>A published version of the public site: everything it shows, frozen as JSON.</summary>
/// <remarks>
/// Layer: Domain. The public site serves the publication with the highest <see cref="Version"/>.
/// Rows are never changed or deleted, so any version can be restored.
/// </remarks>
public class SitePublication : BaseEntity<int>
{
    /// <summary>The longest note.</summary>
    public const int NoteMaxLength = 200;

    /// <summary>Gets or sets the version number: 1, 2, 3...</summary>
    public int Version { get; set; }

    /// <summary>Gets or sets the content snapshot as JSON.</summary>
    public string ContentJson { get; set; } = string.Empty;

    /// <summary>Gets or sets the SHA-256 of <see cref="ContentJson"/>, to tell whether the draft differs.</summary>
    public byte[] ContentHash { get; set; } = [];

    /// <summary>Gets or sets when it was published.</summary>
    public DateTimeOffset PublishedAt { get; set; }

    /// <summary>Gets or sets who published it; null for the initial seed.</summary>
    public Guid? PublishedBy { get; set; }

    /// <summary>Gets or sets the publisher's note.</summary>
    public string? Note { get; set; }

    /// <summary>Gets or sets the version this one restored, if it was a restore.</summary>
    public int? RestoredFromVersion { get; set; }
}
