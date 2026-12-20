using System.Globalization;
using System.Security;
using System.Text;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Rendering;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace CarWash.Hub.Site.Hosting;

/// <summary>Pictures, robots.txt, the sitemap, llms.txt and the IndexNow key.</summary>
/// <remarks>Layer: Site.</remarks>
public static class SiteEndpoints
{
    /// <summary>Maps the picture, robots, sitemap, llms.txt and IndexNow key endpoints.</summary>
    /// <param name="app">The endpoint builder.</param>
    /// <returns>The endpoint builder.</returns>
    public static IEndpointRouteBuilder MapSiteEndpoints(this IEndpointRouteBuilder app)
    {
        // Only pictures the live version shows: an upload not yet published is not served here.
        app.MapGet("/media/{id:guid}", async (Guid id, CachedSiteContent content, SiteMediaCache media, HttpContext context) =>
        {
            var current = await content.GetAsync(context.RequestAborted).ConfigureAwait(false);
            if (current is null || !current.Snapshot.MediaIds().Contains(id))
            {
                return Results.NotFound();
            }

            var file = await media.GetAsync(id, context.RequestAborted).ConfigureAwait(false);
            return file is null ? Results.NotFound() : Picture(context, id, file, "public, max-age=31536000, immutable");
        });

        app.MapGet("/preview/{token}/media/{id:guid}", async (string token, Guid id, PreviewContent previews, SiteMediaCache media, HttpContext context) =>
        {
            var draft = await previews.GetAsync(token, context.RequestAborted).ConfigureAwait(false);
            if (draft is null || !draft.MediaIds().Contains(id))
            {
                return Results.NotFound();
            }

            var file = await media.GetAsync(id, context.RequestAborted).ConfigureAwait(false);
            return file is null ? Results.NotFound() : Picture(context, id, file, "no-store");
        });

        app.MapGet("/robots.txt", (HttpContext context, IOptions<SiteHostOptions> options) =>
        {
            context.Response.Headers.CacheControl = "public, max-age=3600";
            return Results.Text(RobotsText(Origin(context, options.Value)), "text/plain; charset=utf-8");
        });

        // The page as one markdown document for AI assistants, from the live version.
        app.MapGet("/llms.txt", async (HttpContext context, IOptions<SiteHostOptions> options, CachedSiteContent content) =>
        {
            var current = await content.GetAsync(context.RequestAborted).ConfigureAwait(false);
            if (current is null)
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "public, max-age=3600";
            return Results.Text(SiteLlmsText.Build(current.Snapshot, Origin(context, options.Value), current.PublishedAt), "text/markdown; charset=utf-8");
        });

        // IndexNow proves the site is ours by serving its key at /{key}.txt.
        var indexNowKey = app.ServiceProvider.GetRequiredService<IOptions<SiteHostOptions>>().Value.IndexNowKey;
        if (!string.IsNullOrWhiteSpace(indexNowKey))
        {
            app.MapGet("/" + indexNowKey + ".txt", () => Results.Text(indexNowKey, "text/plain; charset=utf-8"));
        }

        app.MapGet("/sitemap.xml", async (HttpContext context, IOptions<SiteHostOptions> options, CachedSiteContent content) =>
        {
            var origin = SecurityElement.Escape(Origin(context, options.Value));
            var current = await content.GetAsync(context.RequestAborted).ConfigureAwait(false);
            var modified = (current?.PublishedAt ?? DateTimeOffset.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var xml = new StringBuilder()
                .Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n")
                .Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">\n");
            foreach (var path in new[] { "/", "/en" })
            {
                xml.Append("  <url><loc>").Append(origin).Append(path).Append("</loc><lastmod>").Append(modified).Append("</lastmod>")
                    .Append("<xhtml:link rel=\"alternate\" hreflang=\"ar\" href=\"").Append(origin).Append("/\"/>")
                    .Append("<xhtml:link rel=\"alternate\" hreflang=\"en\" href=\"").Append(origin).Append("/en\"/>")
                    .Append("<xhtml:link rel=\"alternate\" hreflang=\"x-default\" href=\"").Append(origin).Append("/\"/></url>\n");
            }

            xml.Append("</urlset>\n");
            return Results.Text(xml.ToString(), "application/xml; charset=utf-8");
        });

        return app;
    }

    /// <summary>The crawlers of AI assistants and AI search, named so the site's welcome is explicit.</summary>
    /// <remarks>
    /// Search (OpenAI, Anthropic, Perplexity, Bing, DuckDuckGo) and training (GPTBot, ClaudeBot,
    /// Google-Extended, Applebot-Extended, CCBot and others) alike: the owner wants the company known
    /// to every assistant. A crawler that finds its own name follows only that group, so the group
    /// repeats every rule of the general one.
    /// </remarks>
    public static readonly IReadOnlyList<string> AiCrawlers =
    [
        "GPTBot", "OAI-SearchBot", "ChatGPT-User",
        "ClaudeBot", "Claude-SearchBot", "Claude-User",
        "PerplexityBot", "Perplexity-User",
        "Google-Extended", "Applebot-Extended", "Bingbot",
        "CCBot", "Amazonbot", "meta-externalagent", "DuckAssistBot", "Bytespider",
    ];

    private static readonly string[] Disallowed = ["/preview/", "/en/preview/", "/health"];

    /// <summary>The robots.txt text.</summary>
    /// <param name="origin">The site's origin.</param>
    /// <returns>The general group, the AI crawlers' group and the sitemap line.</returns>
    public static string RobotsText(string origin)
    {
        var body = new StringBuilder();
        body.Append("User-agent: *\n");
        Rules(body);
        body.Append('\n');
        foreach (var crawler in AiCrawlers)
        {
            body.Append("User-agent: ").Append(crawler).Append('\n');
        }

        Rules(body);
        body.Append('\n').Append("Sitemap: ").Append(origin).Append("/sitemap.xml\n");
        return body.ToString();

        static void Rules(StringBuilder text)
        {
            text.Append("Allow: /\n");
            foreach (var path in Disallowed)
            {
                text.Append("Disallow: ").Append(path).Append('\n');
            }
        }
    }

    /// <summary>The site's own origin, without a trailing slash.</summary>
    /// <param name="context">The request.</param>
    /// <param name="options">The configured canonical origin, if any.</param>
    /// <returns>For example <c>https://cloudroute-jo.com</c>.</returns>
    public static string Origin(HttpContext context, SiteHostOptions options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        return !string.IsNullOrWhiteSpace(options.CanonicalOrigin)
            ? options.CanonicalOrigin.TrimEnd('/')
            : $"{context.Request.Scheme}://{context.Request.Host}";
    }

    private static IResult Picture(HttpContext context, Guid id, SiteMediaFile file, string cacheControl)
    {
        var extension = file.ContentType switch { SiteImageInspector.Png => "png", SiteImageInspector.WebP => "webp", _ => "jpg" };
        context.Response.Headers.CacheControl = cacheControl;
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{id:N}.{extension}\"";
        var tag = new EntityTagHeaderValue("\"" + Convert.ToHexStringLower(file.Sha256) + "\"");
        return Results.File(file.Data, file.ContentType, entityTag: tag);
    }
}

/// <summary>Builds a preview's draft, briefly cached so the page and its pictures read the draft once.</summary>
/// <remarks>Layer: Site. Only valid, unexpired tokens produce a draft; the cache lasts seconds.</remarks>
/// <param name="scopeFactory">Creates a scope per database read.</param>
/// <param name="cache">The shared memory cache.</param>
public sealed class PreviewContent(IServiceScopeFactory scopeFactory, IMemoryCache cache)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(15);

    /// <summary>Returns the draft for a preview token.</summary>
    /// <param name="token">The token from the link.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The draft, or null when the token is not valid.</returns>
    public async Task<SiteContentSnapshot?> GetAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 128)
        {
            return null;
        }

        var key = "site-preview:" + token;
        if (cache.TryGetValue(key, out SiteContentSnapshot? cached))
        {
            return cached;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var draft = await scope.ServiceProvider.GetRequiredService<ISitePublicContentService>().GetPreviewAsync(token, cancellationToken).ConfigureAwait(false);
        if (draft is not null)
        {
            cache.Set(key, draft, Lifetime);
        }

        return draft;
    }
}
