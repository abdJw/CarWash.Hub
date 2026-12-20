using System.ComponentModel.DataAnnotations;

namespace CarWash.Hub.Application.Common.Options;

/// <summary>Limits on the public site's contact form that survive a restart.</summary>
/// <remarks>
/// Layer: Application. Bound by the public site host. The in-memory rate limiter in front of the form
/// forgets everything when IIS recycles the site; these daily caps are counted in the database, so
/// they hold regardless.
/// </remarks>
public sealed class SiteContactOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "SiteContact";

    /// <summary>Gets or sets a value indicating whether the daily caps apply.</summary>
    public bool LimitsEnabled { get; set; } = true;

    /// <summary>Gets or sets how many requests one phone number may send in 24 hours.</summary>
    [Range(1, 100)]
    public int PerPhonePerDay { get; set; } = 3;

    /// <summary>Gets or sets how many requests one IP address may send in 24 hours.</summary>
    [Range(1, 1000)]
    public int PerIpPerDay { get; set; } = 20;

    /// <summary>Gets or sets how many links a message may hold before it is filed as spam.</summary>
    [Range(0, 50)]
    public int MaxLinks { get; set; } = 2;
}
