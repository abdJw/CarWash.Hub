using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Hub.Site.IntegrationTests;

/// <summary>
/// The public site end to end: the two languages, the security headers, every protection on the
/// contact form, pictures served only when published, and preview links.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed partial class SiteTests(SiteDatabaseFixture database) : IAsyncLifetime
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(database.ConnectionString is not null, database.SkipReason);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Arabic_is_the_root_and_english_lives_under_en()
    {
        using var browser = database.Site.Browser();

        var arabic = await browser.GetStringAsync(new Uri("/", UriKind.Relative), Token);
        arabic.ShouldContain("<html lang=\"ar\" dir=\"rtl\">");
        arabic.ShouldContain("حلول غسيل ذاتي", customMessage: "Arabic must be written as itself, not as entities");
        arabic.ShouldContain("hreflang=\"en\"");

        var english = await browser.GetStringAsync(new Uri("/en", UriKind.Relative), Token);
        english.ShouldContain("<html lang=\"en\" dir=\"ltr\">");
        english.ShouldContain("Self-service wash");
    }

    [Fact]
    public async Task Every_page_carries_the_security_headers()
    {
        using var browser = database.Site.Browser();
        using var response = await browser.GetAsync(new Uri("/", UriKind.Relative), Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var headers = response.Headers;
        headers.GetValues("Content-Security-Policy").Single().ShouldContain("script-src 'self';");
        headers.GetValues("Content-Security-Policy").Single().ShouldContain("frame-ancestors 'none'");
        headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        headers.GetValues("X-Frame-Options").Single().ShouldBe("DENY");
        headers.GetValues("Strict-Transport-Security").Single().ShouldBe("max-age=31536000", "the apex must not force HTTPS on every subdomain");
        headers.Contains("Server").ShouldBeFalse();
        response.Headers.GetValues("Set-Cookie").ShouldContain(cookie => cookie.StartsWith("__Host-crt-af=", StringComparison.Ordinal) && cookie.Contains("secure", StringComparison.OrdinalIgnoreCase) && cookie.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_valid_message_is_stored()
    {
        var phone = UniquePhone();
        using var browser = database.Site.Browser();
        var form = await FormAsync(browser, "/");
        database.Site.Clock.Offset += TimeSpan.FromSeconds(5);

        using var response = await PostAsync(browser, "/contact", form, phone, "203.0.113.10");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("ok").GetBoolean().ShouldBeTrue();
        (await StoredAsync(phone)).ShouldNotBeNull();
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_is_refused()
    {
        using var browser = database.Site.Browser();
        var form = await FormAsync(browser, "/");
        database.Site.Clock.Offset += TimeSpan.FromSeconds(5);
        form.Remove("__RequestVerificationToken");

        using var response = await PostAsync(browser, "/contact", form, UniquePhone(), "203.0.113.11");
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Scripts_are_thanked_and_nothing_is_stored()
    {
        var honeypot = UniquePhone();
        var tooFast = UniquePhone();
        using var browser = database.Site.Browser();
        var form = await FormAsync(browser, "/");

        // Sent at once: faster than anyone can fill in the form.
        using (var response = await PostAsync(browser, "/contact", form, tooFast, "203.0.113.12"))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        database.Site.Clock.Offset += TimeSpan.FromSeconds(5);
        form["website"] = "https://spam.example";
        using (var response = await PostAsync(browser, "/contact", form, honeypot, "203.0.113.12"))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await StoredAsync(tooFast)).ShouldBeNull();
        (await StoredAsync(honeypot)).ShouldBeNull();
    }

    [Fact]
    public async Task A_forged_timing_token_asks_for_a_reload_in_the_pages_language()
    {
        using var browser = database.Site.Browser();
        var form = await FormAsync(browser, "/en");
        form["ts"] = "forged";

        using var response = await PostAsync(browser, "/en/contact", form, UniquePhone(), "203.0.113.13");
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("message").GetString().ShouldBe("The form has expired. Reload the page and try again.");
    }

    [Fact]
    public async Task The_rate_limit_answers_in_the_pages_language()
    {
        await using var limited = new SiteFactory(database.ConnectionString!, new Dictionary<string, string?>
        {
            ["SiteRateLimiting:Enabled"] = "true",
            ["SiteRateLimiting:ContactPermitLimit"] = "2",
        });
        using var browser = limited.Browser();
        var address = $"198.51.100.{Random.Shared.Next(1, 250)}";
        var form = await FormAsync(browser, "/");
        limited.Clock.Offset += TimeSpan.FromSeconds(5);

        for (var i = 0; i < 2; i++)
        {
            using var accepted = await PostAsync(browser, "/contact", form, UniquePhone(), address);
            accepted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var arabic = await PostAsync(browser, "/contact", form, UniquePhone(), address);
        arabic.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        arabic.Headers.Contains("Retry-After").ShouldBeTrue();
        (await arabic.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("message").GetString().ShouldBe("تم إرسال رسائل كثيرة من اتصالك. حاول لاحقاً أو اتصل بنا.");

        using var english = await PostAsync(browser, "/en/contact", form, UniquePhone(), address);
        english.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await english.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("message").GetString()!.ShouldStartWith("Too many messages");
    }

    [Fact]
    public async Task Only_published_pictures_are_served()
    {
        using var browser = database.Site.Browser();
        var page = await browser.GetStringAsync(new Uri("/", UriKind.Relative), Token);
        var picture = MediaPath().Match(page).Value;
        picture.ShouldNotBeNullOrEmpty();

        using var published = await browser.GetAsync(new Uri(picture, UriKind.Relative), Token);
        published.StatusCode.ShouldBe(HttpStatusCode.OK);
        published.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        published.Headers.CacheControl!.ToString().ShouldContain("immutable");

        using var unknown = await browser.GetAsync(new Uri("/media/" + Guid.NewGuid(), UriKind.Relative), Token);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_preview_link_shows_the_draft_and_is_never_indexed()
    {
        var raw = RandomNumberGenerator.GetBytes(32);
        await using (var scope = database.Site.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            context.Set<SitePreviewToken>().Add(new SitePreviewToken { TokenHash = SHA256.HashData(raw), ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10), CreatedAt = DateTimeOffset.UtcNow });
            await context.SaveChangesAsync(Token);
        }

        using var browser = database.Site.Browser();
        var token = Base64Url.Encode(raw);
        using var preview = await browser.GetAsync(new Uri("/en/preview/" + token, UriKind.Relative), Token);
        preview.StatusCode.ShouldBe(HttpStatusCode.OK);
        preview.Headers.GetValues("X-Robots-Tag").Single().ShouldContain("noindex");
        preview.Headers.CacheControl!.NoStore.ShouldBeTrue();
        preview.Headers.GetValues("Referrer-Policy").Single().ShouldBe("no-referrer");
        var html = await preview.Content.ReadAsStringAsync(Token);
        html.ShouldContain("preview-strip");

        var picture = Regex.Match(html, "/preview/[^\"]+/media/[0-9a-f-]{36}").Value;
        using var media = await browser.GetAsync(new Uri(picture, UriKind.Relative), Token);
        media.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var bogus = await browser.GetAsync(new Uri("/preview/" + Base64Url.Encode(RandomNumberGenerator.GetBytes(32)), UriKind.Relative), Token);
        bogus.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Robots_sitemap_and_errors_are_in_place()
    {
        using var browser = database.Site.Browser();
        (await browser.GetStringAsync(new Uri("/robots.txt", UriKind.Relative), Token)).ShouldContain("Disallow: /preview/");
        (await browser.GetStringAsync(new Uri("/sitemap.xml", UriKind.Relative), Token)).ShouldContain("hreflang=\"ar\"");

        using var missing = await browser.GetAsync(new Uri("/en/no-such-page", UriKind.Relative), Token);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await missing.Content.ReadAsStringAsync(Token)).ShouldContain("This page does not exist");
    }

    private static string UniquePhone() => "078" + Random.Shared.Next(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);

    // The form's hidden fields and the first topic, as the browser would post them.
    private static async Task<Dictionary<string, string>> FormAsync(HttpClient browser, string path)
    {
        var html = await browser.GetStringAsync(new Uri(path, UriKind.Relative), Token);
        return new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(Field(html, "__RequestVerificationToken")),
            ["ts"] = WebUtility.HtmlDecode(Field(html, "ts")),
            ["topic"] = TopicOption().Match(html).Groups["id"].Value,
            ["website"] = string.Empty,
        };
    }

    private static string Field(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        return Regex.Match(input, "value=\"(?<value>[^\"]*)\"").Groups["value"].Value;
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient browser, string path, Dictionary<string, string> form, string phone, string address)
    {
        var fields = new Dictionary<string, string>(form) { ["name"] = "زائر الاختبار", ["phone"] = phone, ["message"] = "رسالة من اختبار الموقع" };
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative)) { Content = new FormUrlEncodedContent(fields) };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Add(SiteFactory.ClientHeader, address);
        return await browser.SendAsync(request, Token);
    }

    private async Task<ContactRequest?> StoredAsync(string phone)
    {
        await using var scope = database.Site.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Set<ContactRequest>().AsNoTracking().FirstOrDefaultAsync(r => r.Phone == phone, Token);
    }

    [GeneratedRegex("/media/[0-9a-f-]{36}")]
    private static partial Regex MediaPath();

    [GeneratedRegex("<option value=\"(?<id>[0-9a-f-]{36})\"")]
    private static partial Regex TopicOption();
}
