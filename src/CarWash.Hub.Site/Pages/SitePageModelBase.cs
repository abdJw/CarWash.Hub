using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Rendering;
using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Site.Pages;

/// <summary>What every page of the site shares: the content to render and the site's origin.</summary>
/// <remarks>Layer: Site.</remarks>
/// <param name="options">The site's canonical origin.</param>
public abstract class SitePageModelBase(IOptions<SiteHostOptions> options) : PageModel
{
    /// <summary>Gets the page's content, for the sections and the layout.</summary>
    public SiteRenderModel Site { get; protected set; } = null!;

    /// <summary>An empty snapshot: the template's wording, no pictures.</summary>
    /// <returns>The snapshot.</returns>
    protected static SiteContentSnapshot EmptySnapshot() =>
        SiteSnapshotFactory.Create(null, [], [], [], [], [], [], new Dictionary<Guid, SiteMediaInfo>());

    /// <summary>Builds the render model and hands it to the layout.</summary>
    /// <param name="snapshot">The content.</param>
    /// <param name="mediaUrl">Where pictures load from.</param>
    /// <param name="isPreview">Whether this is a draft preview.</param>
    /// <param name="contactEnabled">Whether the contact form sends.</param>
    /// <param name="timingToken">The contact form's signed time.</param>
    /// <param name="contactStatus">A whitelisted contact outcome, if any.</param>
    /// <param name="publishedAt">When the live version was published.</param>
    protected void Render(SiteContentSnapshot snapshot, Func<Guid, string> mediaUrl, bool isPreview = false, bool contactEnabled = true, string? timingToken = null, string? contactStatus = null, DateTimeOffset? publishedAt = null)
    {
        Site = new SiteRenderModel
        {
            Page = new SitePageView(snapshot, SiteLanguage.Of(HttpContext), mediaUrl, isPreview),
            Origin = SiteEndpoints.Origin(HttpContext, options.Value),
            PublishedAt = publishedAt,
            ContactEnabled = contactEnabled,
            TimingToken = timingToken,
            ContactStatus = contactStatus,
        };
        ViewData["Site"] = Site;
    }
}
