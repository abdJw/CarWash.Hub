using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Site.Pages;

/// <summary>The site's "not found" and "something went wrong" pages, in the request's language.</summary>
/// <remarks>Layer: Site. Never shows exception details; never indexed.</remarks>
/// <param name="content">The live publication, for the wording and the logo.</param>
/// <param name="options">The site's canonical origin.</param>
[IgnoreAntiforgeryToken]
public sealed class ErrorModel(CachedSiteContent content, IOptions<SiteHostOptions> options) : SitePageModelBase(options)
{
    /// <summary>Gets the heading.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Gets the explanation.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Renders the page.</summary>
    /// <param name="code">The status code being explained.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync(int? code, CancellationToken cancellationToken)
    {
        CarWash.Hub.Application.Features.Site.SitePublishedContent? current = null;
        try
        {
            current = await content.GetAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The error page must render even when the database is the error.
        }

        Render(current?.Snapshot ?? EmptySnapshot(), id => "/media/" + id.ToString("D"));
        ViewData["NoIndex"] = true;

        if (Response.StatusCode == StatusCodes.Status200OK)
        {
            // Reached directly (/error, /error/abc, /error/200): there is no page here.
            Response.StatusCode = code is >= 400 and <= 599 ? code.Value : StatusCodes.Status404NotFound;
        }

        var notFound = Response.StatusCode == StatusCodes.Status404NotFound;
        Title = Site.T(notFound ? "common.notFoundTitle" : "common.errorTitle");
        Body = Site.T(notFound ? "common.notFoundBody" : "common.errorBody");
        ViewData["Title"] = Title;

        return Page();
    }

    /// <summary>Renders the page for a failed POST (the status code is re-executed with the original method).</summary>
    /// <param name="code">The status code being explained.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    public Task<IActionResult> OnPostAsync(int? code, CancellationToken cancellationToken) => OnGetAsync(code, cancellationToken);
}
