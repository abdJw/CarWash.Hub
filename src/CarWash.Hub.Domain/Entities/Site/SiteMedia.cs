using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>An uploaded picture for the public site. Never changed once stored.</summary>
/// <remarks>
/// Layer: Domain.
/// <para>
/// Kept in the database so both web sites - the dashboard that uploads it and the public site that
/// shows it - read the same bytes. Immutable, so a published snapshot that refers to it always finds
/// the picture it was published with; the same file uploaded twice is stored once.
/// </para>
/// </remarks>
public class SiteMedia : BaseEntity<Guid>
{
    /// <summary>The largest file accepted, in bytes.</summary>
    public const int MaxBytes = 3 * 1024 * 1024;

    /// <summary>The widest or tallest picture accepted, in pixels.</summary>
    public const int MaxDimension = 4000;

    /// <summary>The longest content type.</summary>
    public const int ContentTypeMaxLength = 32;

    /// <summary>The longest original file name kept.</summary>
    public const int FileNameMaxLength = 200;

    /// <summary>Gets or sets the SHA-256 of <see cref="Data"/>.</summary>
    public byte[] Sha256 { get; set; } = [];

    /// <summary>Gets or sets the content type: <c>image/png</c>, <c>image/jpeg</c> or <c>image/webp</c>.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Gets or sets the width in pixels.</summary>
    public int Width { get; set; }

    /// <summary>Gets or sets the height in pixels.</summary>
    public int Height { get; set; }

    /// <summary>Gets or sets the size in bytes.</summary>
    public int Length { get; set; }

    /// <summary>Gets or sets the uploaded file's name, for the admin's reference only.</summary>
    public string? FileName { get; set; }

    /// <summary>Gets or sets the file's bytes, metadata removed.</summary>
    public byte[] Data { get; set; } = [];

    /// <summary>Gets or sets when it was uploaded.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets or sets who uploaded it; null for the seed.</summary>
    public Guid? CreatedBy { get; set; }
}
