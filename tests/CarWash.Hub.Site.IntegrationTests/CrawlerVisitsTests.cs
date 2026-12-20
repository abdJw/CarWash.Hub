using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Http;

namespace CarWash.Hub.Site.IntegrationTests;

/// <summary>Which visitors count as crawlers in the site log (no database needed).</summary>
public sealed class CrawlerVisitsTests
{
    [Theory]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm) Chrome/116.0.1938.76 Safari/537.36", "Bingbot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; OAI-SearchBot/1.0; +https://openai.com/searchbot", "OAI-SearchBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; ChatGPT-User/1.0; +https://openai.com/bot", "ChatGPT-User")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; GPTBot/1.1; +https://openai.com/gptbot", "GPTBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; ClaudeBot/1.0; +claudebot@anthropic.com)", "ClaudeBot")]
    [InlineData("Mozilla/5.0 (compatible; Claude-SearchBot/1.0; +https://www.anthropic.com)", "Claude-SearchBot")]
    [InlineData("Mozilla/5.0 (Linux; Android 6.0.1; Nexus 5X Build/MMB29P) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Mobile Safari/537.36 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", "Googlebot")]
    [InlineData("Mozilla/5.0 (compatible; Google-InspectionTool/1.0;)", "Google-InspectionTool")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; PerplexityBot/1.0; +https://perplexity.ai/perplexitybot)", "PerplexityBot")]
    [InlineData("facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)", "facebookexternalhit")]
    [InlineData("WhatsApp/2.23.20.0 A", "WhatsApp")]
    public void A_crawler_is_named(string userAgent, string expected) =>
        CrawlerVisits.Identify(userAgent)!.ShouldStartWith(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1")]
    public void An_ordinary_visitor_is_not_logged(string? userAgent) => CrawlerVisits.Identify(userAgent).ShouldBeNull();

    [Theory]
    [InlineData("/preview/secret-token", "/preview/…")]
    [InlineData("/en/preview/secret-token", "/en/preview/…")]
    [InlineData("/en", "/en")]
    [InlineData("/llms.txt", "/llms.txt")]
    [InlineData("", "/")]
    public void Preview_tokens_never_reach_the_log(string path, string logged) =>
        CrawlerVisits.LoggedPath(new PathString(path)).ShouldBe(logged);
}
