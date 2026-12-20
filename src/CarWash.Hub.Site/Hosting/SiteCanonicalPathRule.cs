using Microsoft.AspNetCore.Rewrite;
using Microsoft.Net.Http.Headers;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Moves the home page's other spellings to its one address, for good.</summary>
/// <remarks>
/// Layer: Site. Razor Pages also answers <c>/Index</c>, routing accepts <c>/en/</c>, and the language
/// is read without regard to case, so <c>/EN</c> is English too. Each would be a second copy of a page
/// for search engines; the canonical link already says which one counts, and this rule makes the
/// copies redirect there (301), keeping the query string. Only GET and HEAD are moved: the contact
/// form's POST and the preview links are never touched.
/// </remarks>
public sealed class SiteCanonicalPathRule : IRule
{
    /// <summary>The address a path should move to, or null when it is already right.</summary>
    /// <param name="path">The request path.</param>
    /// <returns><c>/</c>, <c>/en</c> or null.</returns>
    public static string? Target(string? path)
    {
        if (string.IsNullOrEmpty(path) || path == "/" || path == "/en")
        {
            return null;
        }

        var trimmed = path.Length > 1 ? path.TrimEnd('/') : path;
        if (trimmed.Length == 0 || trimmed.Equals("/index", StringComparison.OrdinalIgnoreCase))
        {
            return "/";
        }

        return trimmed.Equals("/en", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("/en/index", StringComparison.OrdinalIgnoreCase)
            ? "/en"
            : null;
    }

    /// <inheritdoc />
    public void ApplyRule(RewriteContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var request = context.HttpContext.Request;
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
        {
            return;
        }

        var target = Target(request.Path.Value);
        if (target is null)
        {
            return;
        }

        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status301MovedPermanently;
        response.Headers[HeaderNames.Location] = request.PathBase + target + request.QueryString;
        context.Result = RuleResult.EndResponse;
    }
}
