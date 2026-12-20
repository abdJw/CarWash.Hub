using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Site.Pages;

/// <summary>The unpublished draft, for an admin holding a preview link: <c>/preview/{token}</c>, <c>/en/preview/{token}</c>.</summary>
/// <remarks>
/// Layer: Site. The token is checked against the database (hash and expiry); anything else is a
/// plain 404. The contact form does not send here, and the page is never indexed or cached.
/// </remarks>
/// <param name="previews">Builds the draft for a valid token.</param>
/// <param name="options">The site's canonical origin.</param>
public sealed class PreviewModel(PreviewContent previews, IOptions<SiteHostOptions> options) : SitePageModelBase(options)
{
    /// <summary>Renders the draft.</summary>
    /// <param name="token">The token from the link.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page, or 404.</returns>
    public async Task<IActionResult> OnGetAsync(string token, CancellationToken cancellationToken)
    {
        var draft = await previews.GetAsync(token, cancellationToken).ConfigureAwait(false);
        if (draft is null)
        {
            return NotFound();
        }

        var escaped = Uri.EscapeDataString(token);
        Render(draft, id => "/preview/" + escaped + "/media/" + id.ToString("D"), isPreview: true, contactEnabled: false);
        return Page();
    }
}
