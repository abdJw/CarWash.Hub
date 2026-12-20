using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Application.Features.Site.Rendering;

namespace CarWash.Hub.Site.Pages;

/// <summary>Everything the page's sections render from.</summary>
/// <remarks>Layer: Site.</remarks>
public sealed class SiteRenderModel
{
    /// <summary>Gets the content, in the page's language.</summary>
    public required SitePageView Page { get; init; }

    /// <summary>Gets the site's own origin, for absolute links.</summary>
    public required string Origin { get; init; }

    /// <summary>Gets when the live version was published (null in preview and before the first publish).</summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>Gets a value indicating whether the contact form sends (not in preview).</summary>
    public bool ContactEnabled { get; init; } = true;

    /// <summary>Gets the signed time the contact form was served.</summary>
    public string? TimingToken { get; init; }

    /// <summary>Gets the contact form's outcome after a submission without JavaScript.</summary>
    public string? ContactStatus { get; init; }

    /// <summary>Gets the page's language.</summary>
    public string Lang => Page.Lang;

    /// <summary>Gets the home page in this language.</summary>
    public string HomeHref => Page.IsArabic ? "/" : "/en";

    /// <summary>Gets the home page in the other language.</summary>
    public string OtherLanguageHref => Page.IsArabic ? "/en" : "/";

    /// <summary>Gets the other language's code.</summary>
    public string OtherLang => Page.IsArabic ? SiteCatalog.English : SiteCatalog.Arabic;

    /// <summary>Gets where the contact form posts.</summary>
    public string ContactAction => Page.IsArabic ? "/contact" : "/en/contact";

    /// <summary>Gets the canonical address of this page.</summary>
    public string CanonicalUrl => Origin + (Page.IsArabic ? "/" : "/en");

    /// <summary>Gets the wording for the no-JavaScript contact outcome, if any.</summary>
    public string? ContactStatusText => ContactStatus switch
    {
        "sent" => Page.T("contact.sent"),
        "limit" => Page.T("contact.tooMany"),
        "expired" => Page.T("contact.expired"),
        "invalid" or "failed" => Page.T("contact.failed"),
        _ => null,
    };

    /// <summary>A text in the page's language.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    public string T(string key) => Page.T(key);

    /// <summary>Formats a number for CSS or SVG.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Invariant text.</returns>
    public static string N(decimal value) => SitePageView.Inv(value);

    /// <summary>Whether this page is in English.</summary>
    public bool IsEnglish => Page.Lang == SiteCatalog.English;
}

/// <summary>A short message page: coming soon, not found, error.</summary>
/// <param name="Site">The page's content.</param>
/// <param name="Title">The heading.</param>
/// <param name="Body">The explanation.</param>
/// <remarks>Layer: Site.</remarks>
public sealed record SiteMessageModel(SiteRenderModel Site, string Title, string? Body);
