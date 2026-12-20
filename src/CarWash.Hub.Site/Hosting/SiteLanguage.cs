using System.Globalization;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Infrastructure.Localization;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Sets the request's language from its URL: <c>/en...</c> is English, everything else Arabic.</summary>
/// <remarks>
/// Layer: Site. The URL decides - no cookie, no header - so each language has its own address search
/// engines can index, and Arabic, the default, sits at the root. Placed before the exception handler
/// and the rate limiter, so error pages, validation messages and the "too many requests" answer all
/// come back in the page's language. The cultures are the shared instances (Arabic with the Gregorian
/// calendar), which is also the name the Arabic .resx files carry.
/// </remarks>
public static class SiteLanguage
{
    private const string ItemKey = "site.language";
    private static readonly CultureInfo English = LocalizationExtensions.SupportedCultures.First(c => c.Name == LocalizationExtensions.DefaultCulture);
    private static readonly CultureInfo Arabic = LocalizationExtensions.SupportedCultures.First(c => c.Name == LocalizationExtensions.ArabicCulture);

    /// <summary>The language a path is in.</summary>
    /// <param name="path">The request path.</param>
    /// <returns><c>en</c> or <c>ar</c>.</returns>
    public static string FromPath(PathString path) => path.StartsWithSegments("/en") ? SiteCatalog.English : SiteCatalog.Arabic;

    /// <summary>The request's language, as the middleware set it.</summary>
    /// <param name="context">The request.</param>
    /// <returns><c>en</c> or <c>ar</c>.</returns>
    public static string Of(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(ItemKey, out var value) && value is string language ? language : FromPath(context.Request.Path);
    }

    /// <summary>The path prefix of a language: empty for Arabic, <c>/en</c> for English.</summary>
    /// <param name="language">The language.</param>
    /// <returns>The prefix.</returns>
    public static string Prefix(string language) => language == SiteCatalog.English ? "/en" : string.Empty;

    /// <summary>Adds the middleware.</summary>
    /// <param name="app">The pipeline.</param>
    /// <returns>The pipeline.</returns>
    public static IApplicationBuilder UseSiteLanguage(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var language = FromPath(context.Request.Path);
            var culture = language == SiteCatalog.English ? English : Arabic;
            context.Items[ItemKey] = language;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            context.Response.Headers.ContentLanguage = language;
            await next().ConfigureAwait(false);
        });
}
