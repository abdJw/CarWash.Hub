using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>A short-lived permission to view the public site's unpublished draft.</summary>
/// <remarks>
/// Layer: Domain. Only the SHA-256 of the token is stored; the token itself exists only in the link
/// the dashboard hands the admin.
/// </remarks>
public class SitePreviewToken : BaseEntity<long>
{
    /// <summary>Gets or sets the SHA-256 of the token.</summary>
    public byte[] TokenHash { get; set; } = [];

    /// <summary>Gets or sets when the token stops working.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Gets or sets when it was created.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets or sets who created it.</summary>
    public Guid? CreatedBy { get; set; }
}
