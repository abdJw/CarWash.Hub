using System.ComponentModel.DataAnnotations;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Where the public site lives.</summary>
/// <remarks>Layer: Site.</remarks>
public sealed class SiteHostOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "SiteHost";

    /// <summary>
    /// Gets or sets the site's own address, for example <c>https://cloudroute-jo.com</c>. Used in the
    /// canonical link, the language alternates, the sitemap and social previews. Null: the request's
    /// own address.
    /// </summary>
    [Url]
    public string? CanonicalOrigin { get; set; }

    /// <summary>
    /// Gets or sets the IndexNow key: when set (and <see cref="CanonicalOrigin"/> is too), the site
    /// serves it at <c>/{key}.txt</c> and tells Bing and the other IndexNow engines about each new
    /// published version. Null or empty: off. Kept in the server-only settings file.
    /// </summary>
    [RegularExpression("^[A-Za-z0-9-]{8,128}$")]
    public string? IndexNowKey { get; set; }
}

/// <summary>The in-memory rate limits in front of the public site.</summary>
/// <remarks>
/// Layer: Site. Forgotten when IIS recycles the site; the contact form's daily caps in the database
/// (<c>SiteContact</c>) hold regardless.
/// </remarks>
public sealed class SiteRateLimitingOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "SiteRateLimiting";

    /// <summary>The contact form's policy name.</summary>
    public const string ContactPolicy = "site-contact";

    /// <summary>Gets or sets a value indicating whether the limits apply.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets how many contact messages one address may send per window.</summary>
    [Range(1, 1000)]
    public int ContactPermitLimit { get; set; } = 5;

    /// <summary>Gets or sets the contact window, in minutes.</summary>
    [Range(1, 1440)]
    public int ContactWindowMinutes { get; set; } = 15;

    /// <summary>Gets or sets how many page requests one address may make per window.</summary>
    [Range(10, 100000)]
    public int PagePermitLimit { get; set; } = 240;

    /// <summary>Gets or sets the page window, in seconds.</summary>
    [Range(1, 3600)]
    public int PageWindowSeconds { get; set; } = 60;
}
