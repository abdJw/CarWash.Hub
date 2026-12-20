using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Persistence.Context;
using CarWash.Hub.Site.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Hub.Site.IntegrationTests;

/// <summary>
/// What search engines and AI assistants get: structured data, robots rules for AI crawlers,
/// llms.txt, compression, one address per page, and IndexNow after a publish.
/// </summary>
public sealed partial class SiteTests
{
    private const string IndexNowKey = "0123456789abcdef0123456789abcdef";

    [Fact]
    public async Task The_home_page_describes_itself_for_search_engines()
    {
        using var browser = database.Site.Browser();
        foreach (var (path, other) in new[] { ("/", "/en"), ("/en", "/") })
        {
            var html = await browser.GetStringAsync(new Uri(path, UriKind.Relative), Token);

            var graph = JsonDocument.Parse(LdJson(html)).RootElement.GetProperty("@graph").EnumerateArray().Select(n => n.GetProperty("@type").GetString()).ToList();
            graph.ShouldContain("Organization");
            graph.ShouldContain("WebPage");
            graph.ShouldContain("AutoWash");

            html.ShouldContain("<meta name=\"robots\" content=\"index, follow, max-image-preview:large");
            html.ShouldContain("<meta property=\"og:locale:alternate\"");
            html.ShouldContain("<link rel=\"manifest\" href=\"/site.webmanifest\">");
            html.ShouldContain("<main>");
            html.ShouldContain($"href=\"{other}\" hreflang=\"{(other == "/" ? "ar" : "en")}\"", customMessage: "the other language is a link crawlers can follow");
            html.ShouldNotContain("<form method=\"get\"");
        }
    }

    [Fact]
    public async Task Previews_and_error_pages_carry_no_structured_data()
    {
        using var browser = database.Site.Browser();
        using var missing = await browser.GetAsync(new Uri("/no-such-page", UriKind.Relative), Token);
        (await missing.Content.ReadAsStringAsync(Token)).ShouldNotContain("application/ld+json");

        var raw = RandomNumberGenerator.GetBytes(32);
        await using (var scope = database.Site.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            context.Set<SitePreviewToken>().Add(new SitePreviewToken { TokenHash = SHA256.HashData(raw), ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10), CreatedAt = DateTimeOffset.UtcNow });
            await context.SaveChangesAsync(Token);
        }

        var preview = await browser.GetStringAsync(new Uri("/preview/" + Base64Url.Encode(raw), UriKind.Relative), Token);
        preview.ShouldNotContain("application/ld+json");

        // The draft holds the seeded questions, so the preview shows the section.
        preview.ShouldContain("<section id=\"faq\"");
        preview.ShouldContain("<details class=\"faq\" open=\"open\"");
        preview.ShouldContain("<h3 class=\"hd\"");
    }

    [Fact]
    public async Task Robots_welcome_ai_crawlers_and_keep_previews_private()
    {
        using var browser = database.Site.Browser();
        using var response = await browser.GetAsync(new Uri("/robots.txt", UriKind.Relative), Token);
        response.Headers.CacheControl!.MaxAge.ShouldBe(TimeSpan.FromHours(1));
        var robots = await response.Content.ReadAsStringAsync(Token);

        foreach (var crawler in new[] { "GPTBot", "OAI-SearchBot", "ClaudeBot", "PerplexityBot", "Google-Extended" })
        {
            robots.ShouldContain($"User-agent: {crawler}\n");
        }

        // A crawler that finds its own name follows only that group, so every group keeps previews out.
        var groups = robots.Split("\n\n").Where(g => g.Contains("User-agent:", StringComparison.Ordinal)).ToList();
        groups.Count.ShouldBe(2);
        groups.ShouldAllBe(g => g.Contains("Disallow: /preview/\n") && g.Contains("Disallow: /en/preview/\n") && g.Contains("Allow: /\n"));
        robots.ShouldEndWith("Sitemap: https://localhost/sitemap.xml\n");
    }

    [Fact]
    public async Task Llms_text_digests_the_live_page()
    {
        using var browser = database.Site.Browser();
        using var response = await browser.GetAsync(new Uri("/llms.txt", UriKind.Relative), Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/markdown");
        var text = await response.Content.ReadAsStringAsync(Token);
        text.ShouldStartWith("# Cloud Route Tech (");
        text.ShouldContain("Al-Markaziya Station");
        text.ShouldContain("## بالعربية");
        text.ShouldContain("محطة المركزية");
    }

    [Fact]
    public async Task Pages_go_out_compressed()
    {
        using var browser = database.Site.Browser();
        foreach (var (encoding, path) in new[] { ("br", "/"), ("gzip", "/en"), ("br", "/llms.txt") })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
            request.Headers.AcceptEncoding.ParseAdd(encoding);
            using var response = await browser.SendAsync(request, Token);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Content.Headers.ContentEncoding.ShouldBe([encoding], $"{path} with {encoding}");
        }
    }

    [Fact]
    public async Task Other_spellings_of_the_home_page_move_for_good()
    {
        using var browser = database.Site.Browser();
        foreach (var (from, to) in new[] { ("/Index", "/"), ("/index/", "/"), ("/en/", "/en"), ("/EN", "/en"), ("/en/index", "/en"), ("/Index?contact=sent", "/?contact=sent") })
        {
            using var response = await browser.GetAsync(new Uri(from, UriKind.Relative), Token);
            response.StatusCode.ShouldBe(HttpStatusCode.MovedPermanently, from);
            response.Headers.Location!.OriginalString.ShouldBe(to, from);
        }

        using var home = await browser.GetAsync(new Uri("/en", UriKind.Relative), Token);
        home.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_error_address_on_its_own_is_not_found()
    {
        using var browser = database.Site.Browser();
        using var bare = await browser.GetAsync(new Uri("/error", UriKind.Relative), Token);
        bare.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bare.Content.ReadAsStringAsync(Token)).ShouldContain("هذه الصفحة غير موجودة");

        using var server = await browser.GetAsync(new Uri("/error/500", UriKind.Relative), Token);
        server.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Nothing_from_the_request_is_echoed_back()
    {
        // Compression is only safe while no page reflects request input next to the antiforgery token (BREACH).
        const string Marker = "zq7reflect93x";
        using var browser = database.Site.Browser();
        foreach (var path in new[] { $"/?contact={Marker}&q={Marker}", $"/en?{Marker}={Marker}", $"/{Marker}", $"/en/{Marker}?x={Marker}", $"/error/{Marker}" })
        {
            using var response = await browser.GetAsync(new Uri(path, UriKind.Relative), Token);
            (await response.Content.ReadAsStringAsync(Token)).ShouldNotContain(Marker, Case.Insensitive, path);
        }
    }

    [Fact]
    public async Task A_new_publish_is_announced_to_index_now()
    {
        // Without a key there is nothing to serve.
        using (var plain = database.Site.Browser())
        {
            using var none = await plain.GetAsync(new Uri($"/{IndexNowKey}.txt", UriKind.Relative), Token);
            none.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        await using var site = new SiteFactory(database.ConnectionString!, new Dictionary<string, string?>
        {
            ["SiteHost:CanonicalOrigin"] = "https://cloudroute-jo.com",
            ["SiteHost:IndexNowKey"] = IndexNowKey,
        });
        using var browser = site.Browser();
        (await browser.GetStringAsync(new Uri($"/{IndexNowKey}.txt", UriKind.Relative), Token)).ShouldBe(IndexNowKey);

        // The first load after a start is news only when the publish is fresh; whatever it did, start counting after it.
        (await browser.GetAsync(new Uri("/", UriKind.Relative), Token)).Dispose();
        await Task.Delay(800, Token);
        var before = site.IndexNowPosts.Count;

        // Publish: the same content again, as the next version.
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var latest = await context.Set<SitePublication>().AsNoTracking().OrderByDescending(p => p.Version).FirstAsync(Token);
            context.Set<SitePublication>().Add(new SitePublication
            {
                Version = latest.Version + 1,
                ContentJson = latest.ContentJson,
                ContentHash = latest.ContentHash,
                PublishedAt = DateTimeOffset.UtcNow,
                Note = "IndexNow test",
            });
            await context.SaveChangesAsync(Token);
        }

        site.Services.GetRequiredService<CachedSiteContent>().Invalidate();
        (await browser.GetAsync(new Uri("/", UriKind.Relative), Token)).Dispose();

        for (var i = 0; i < 50 && site.IndexNowPosts.Count == before; i++)
        {
            await Task.Delay(100, Token);
        }

        site.IndexNowPosts.Count.ShouldBe(before + 1);
        var post = site.IndexNowPosts.Last();
        post.ShouldStartWith(IndexNowNotifier.Endpoint + " ");
        var body = JsonDocument.Parse(post[(post.IndexOf(' ', StringComparison.Ordinal) + 1)..]).RootElement;
        body.GetProperty("host").GetString().ShouldBe("cloudroute-jo.com");
        body.GetProperty("key").GetString().ShouldBe(IndexNowKey);
        body.GetProperty("keyLocation").GetString().ShouldBe($"https://cloudroute-jo.com/{IndexNowKey}.txt");
        body.GetProperty("urlList").EnumerateArray().Select(u => u.GetString()).ShouldBe(["https://cloudroute-jo.com/", "https://cloudroute-jo.com/en", "https://cloudroute-jo.com/llms.txt"]);
    }

    private static string LdJson(string html)
    {
        var match = Regex.Match(html, "<script type=\"application/ld\\+json\">(?<json>.*?)</script>", RegexOptions.Singleline);
        match.Success.ShouldBeTrue("the page has a JSON-LD block, its type written plainly");
        return match.Groups["json"].Value;
    }
}
