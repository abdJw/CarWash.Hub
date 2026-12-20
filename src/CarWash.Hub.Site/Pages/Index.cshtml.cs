using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Site.Pages;

/// <summary>The home page: <c>/</c> in Arabic, <c>/en</c> in English.</summary>
/// <remarks>Layer: Site. Rendered from the live publication held in memory.</remarks>
/// <param name="content">The live publication.</param>
/// <param name="tokens">Signs the contact form's time.</param>
/// <param name="options">The site's canonical origin.</param>
public sealed class IndexModel(CachedSiteContent content, ContactFormTokens tokens, IOptions<SiteHostOptions> options) : SitePageModelBase(options)
{
    private static readonly HashSet<string> ContactOutcomes = new(StringComparer.Ordinal) { "sent", "limit", "expired", "invalid", "failed" };

    /// <summary>Gets a value indicating whether nothing has been published yet.</summary>
    public bool IsComingSoon { get; private set; }

    /// <summary>Renders the page.</summary>
    /// <param name="contact">The contact form's outcome after a submission without JavaScript.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync([FromQuery] string? contact, CancellationToken cancellationToken)
    {
        var current = await content.GetAsync(cancellationToken).ConfigureAwait(false);
        if (current is null)
        {
            IsComingSoon = true;
            Render(EmptySnapshot(), _ => string.Empty);
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            Response.Headers.RetryAfter = "600";
            ViewData["NoIndex"] = true;
            return Page();
        }

        Render(
            current.Snapshot,
            id => "/media/" + id.ToString("D"),
            timingToken: tokens.Issue(),
            contactStatus: contact is not null && ContactOutcomes.Contains(contact) ? contact : null,
            publishedAt: current.PublishedAt);
        return Page();
    }
}
