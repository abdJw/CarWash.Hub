using System.Diagnostics;

namespace CarWash.Hub.Site.Hosting;

/// <summary>
/// Writes one log line for every request from a search engine, AI assistant or link-preview crawler,
/// so the owner can see when Bing, ChatGPT, Google and the others start reading the site.
/// </summary>
/// <remarks>
/// Layer: Site. Crawlers are recognised by their User-Agent, which anyone can copy: a line says who
/// the visitor claims to be, not proof (Bing's and Google's can be confirmed by a reverse DNS lookup of
/// the address). Ordinary visitors are never logged. A preview address holds its token, so its path is
/// written as <c>/preview/…</c>, as the rate limiter does. Grep the site log for "Crawler".
/// </remarks>
public static class CrawlerVisits
{
    /// <summary>The log category of the visit lines.</summary>
    public const string Category = "CarWash.Hub.Site.Crawlers";

    // Most specific first: the first token found in the User-Agent names the crawler.
    private static readonly (string Token, string Name)[] Crawlers =
    [
        ("OAI-SearchBot", "OAI-SearchBot (ChatGPT search)"),
        ("ChatGPT-User", "ChatGPT-User (ChatGPT reading a page for a user)"),
        ("GPTBot", "GPTBot (OpenAI training)"),
        ("Claude-SearchBot", "Claude-SearchBot (Claude search)"),
        ("Claude-User", "Claude-User (Claude reading a page for a user)"),
        ("ClaudeBot", "ClaudeBot (Anthropic training)"),
        ("Perplexity-User", "Perplexity-User (Perplexity reading a page for a user)"),
        ("PerplexityBot", "PerplexityBot (Perplexity search)"),
        ("bingbot", "Bingbot (Bing, Copilot, ChatGPT search)"),
        ("BingPreview", "BingPreview (Bing page preview)"),
        ("Google-InspectionTool", "Google-InspectionTool (Search Console test)"),
        ("Googlebot", "Googlebot (Google Search)"),
        ("GoogleOther", "GoogleOther (Google research and products)"),
        ("Applebot", "Applebot (Siri, Spotlight, Apple Intelligence)"),
        ("DuckAssistBot", "DuckAssistBot (DuckDuckGo AI answers)"),
        ("DuckDuckBot", "DuckDuckBot (DuckDuckGo)"),
        ("YandexBot", "YandexBot (Yandex)"),
        ("Amazonbot", "Amazonbot (Alexa, Amazon)"),
        ("meta-externalagent", "meta-externalagent (Meta AI)"),
        ("facebookexternalhit", "facebookexternalhit (Facebook and WhatsApp link preview)"),
        ("WhatsApp", "WhatsApp (link preview)"),
        ("Twitterbot", "Twitterbot (X link preview)"),
        ("LinkedInBot", "LinkedInBot (LinkedIn link preview)"),
        ("CCBot", "CCBot (Common Crawl, used to train many AI models)"),
        ("Bytespider", "Bytespider (ByteDance)"),
    ];

    /// <summary>Names the crawler a User-Agent belongs to.</summary>
    /// <param name="userAgent">The request's User-Agent header.</param>
    /// <returns>A readable name, or null for an ordinary visitor.</returns>
    public static string? Identify(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return null;
        }

        foreach (var (token, name) in Crawlers)
        {
            if (userAgent.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return null;
    }

    /// <summary>The path as it may be logged: preview tokens are left out.</summary>
    /// <param name="path">The request path.</param>
    /// <returns>The path, or <c>/preview/…</c> for a preview address.</returns>
    public static string LoggedPath(PathString path) =>
        path.StartsWithSegments("/preview") ? "/preview/…"
        : path.StartsWithSegments("/en/preview") ? "/en/preview/…"
        : path.HasValue ? path.Value! : "/";

    /// <summary>Adds the middleware. Placed first, so redirects and error pages are logged with their real status.</summary>
    /// <param name="app">The pipeline.</param>
    /// <returns>The pipeline.</returns>
    public static IApplicationBuilder UseCrawlerVisitLog(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger(Category);

        return app.Use(async (context, next) =>
        {
            var crawler = Identify(context.Request.Headers.UserAgent);
            if (crawler is null)
            {
                await next().ConfigureAwait(false);
                return;
            }

            var started = Stopwatch.GetTimestamp();
            try
            {
                await next().ConfigureAwait(false);
            }
            finally
            {
                logger.LogInformation(
                    "Crawler {Crawler}: {Method} {Path} answered {Status} in {Elapsed:0} ms from {Address}",
                    crawler,
                    context.Request.Method,
                    LoggedPath(context.Request.Path),
                    context.Response.StatusCode,
                    Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                    ClientAddress.Of(context));
            }
        });
    }
}
