using System.ComponentModel.DataAnnotations;

namespace CarWash.Hub.Web.Site;

/// <summary>Where the public site lives, for the CMS's preview and "open the live site" links.</summary>
/// <remarks>Layer: Web.</remarks>
public sealed class SiteLinkOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "Site";

    /// <summary>Gets or sets the public site's address, for example <c>https://cloudroute-jo.com</c>.</summary>
    [Url]
    public string? PublicBaseUrl { get; set; }

    /// <summary>The public site's address without a trailing slash, or null when not configured.</summary>
    public string? BaseUrl => string.IsNullOrWhiteSpace(PublicBaseUrl) ? null : PublicBaseUrl.TrimEnd('/');
}
