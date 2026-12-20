using System.Text.Json;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Application.Features.Site.Rendering;

namespace CarWash.Hub.UnitTests.Site;

/// <summary>The page's schema.org description, and the llms.txt digest built from the same content.</summary>
public sealed class SiteStructuredDataTests
{
    private const string Origin = "https://cloudroute-jo.com";
    private static readonly SiteContentSnapshot Template = SitePageViewTests.Seeded();

    [Fact]
    public void The_graph_describes_the_company_site_page_service_stations_and_questions()
    {
        var graph = Graph(Build("en"));
        var types = graph.Select(n => n.GetProperty("@type").GetString()).ToList();

        types.ShouldContain("Organization");
        types.ShouldContain("WebSite");
        types.ShouldContain("WebPage");
        types.ShouldContain("Service");
        types.ShouldContain("FAQPage");
        types.Count(t => t == "AutoWash").ShouldBe(10, "every open station, and not the one coming soon");

        var organization = Node(graph, "Organization");
        organization.GetProperty("name").GetString().ShouldBe("Cloud Route Tech");
        organization.GetProperty("alternateName").GetString().ShouldBe("مسار السحاب لماكينات البيع الذاتي");
        organization.GetProperty("logo").GetProperty("url").GetString().ShouldBe(Origin + SiteStructuredData.LogoPath);
        organization.GetProperty("telephone").GetString().ShouldBe("+962790383666");
        organization.TryGetProperty("email", out _).ShouldBeFalse("the template's example address is never published as fact");
    }

    [Fact]
    public void Text_is_in_the_pages_language_but_the_company_keeps_one_name()
    {
        var arabic = Graph(Build("ar"));
        Node(arabic, "Organization").GetProperty("name").GetString().ShouldBe("Cloud Route Tech");
        Node(arabic, "WebPage").GetProperty("inLanguage").GetString().ShouldBe("ar");
        Node(arabic, "WebPage").GetProperty("@id").GetString().ShouldBe(Origin + "/#webpage");
        Node(arabic, "FAQPage").GetProperty("mainEntity")[0].GetProperty("name").GetString().ShouldBe("ما هي ماكينة اغسلني؟");

        var english = Graph(Build("en"));
        Node(english, "WebPage").GetProperty("@id").GetString().ShouldBe(Origin + "/en#webpage");
        Node(english, "Organization").GetProperty("@id").GetString().ShouldBe(Node(arabic, "Organization").GetProperty("@id").GetString());
    }

    [Fact]
    public void The_service_lists_the_prices_in_jod()
    {
        var offers = Node(Graph(Build("en")), "Service").GetProperty("offers").EnumerateArray().ToList();
        offers.Count.ShouldBe(4);
        offers[0].GetProperty("price").GetString().ShouldBe("0.5");
        offers[0].GetProperty("priceCurrency").GetString().ShouldBe("JOD");
        offers[3].GetProperty("price").GetString().ShouldBe("0.25");
    }

    [Fact]
    public void A_station_gets_coordinates_only_when_it_has_them()
    {
        var located = Template.Locations[0] with { Latitude = 32.0728m, Longitude = 36.0880m };
        var snapshot = Template with { Locations = [located, .. Template.Locations.Skip(1)] };
        var stations = Graph(Build("en", snapshot)).Where(n => n.GetProperty("@type").GetString() == "AutoWash").ToList();

        var first = stations.Single(s => s.GetProperty("@id").GetString()!.EndsWith(located.Id.ToString("N"), StringComparison.Ordinal));
        first.GetProperty("geo").GetProperty("latitude").GetDecimal().ShouldBe(32.0728m);
        first.GetProperty("hasMap").GetString().ShouldEndWith("query=32.0728,36.088");
        first.GetProperty("name").GetString().ShouldBe("WASH ME – Al-Markaziya Station");
        first.GetProperty("address").GetProperty("addressLocality").GetString().ShouldBe("Zarqa");
        first.GetProperty("openingHours").GetString().ShouldBe("Mo-Su 00:00-23:59");
        first.GetProperty("priceRange").GetString().ShouldBe("0.25–0.5 JOD");

        stations.Count(s => s.TryGetProperty("geo", out _)).ShouldBe(1);
        foreach (var station in stations)
        {
            if (station.GetProperty("address").TryGetProperty("streetAddress", out var street))
            {
                street.GetString()!.ShouldNotStartWith("[", customMessage: "a placeholder area is left out");
            }
        }
    }

    [Fact]
    public void No_questions_means_no_faq_page()
    {
        var snapshot = Template with { ListItems = [.. Template.ListItems.Where(i => i.ListKey != SiteCatalog.FaqList)] };
        Graph(Build("en", snapshot)).ShouldNotContain(n => n.GetProperty("@type").GetString() == "FAQPage");
    }

    [Fact]
    public void Text_cannot_close_the_script_block()
    {
        var question = new SiteListItemSnapshot(Guid.NewGuid(), SiteCatalog.FaqList, null, "</script><script>alert(1)</script>", "س", "A & B < C", "ج", null, null, null, null, null, false, 1, true);
        var json = Build("en", Template with { ListItems = [question] });

        json.ShouldNotContain("</script>");
        json.ShouldNotContain("<");
        json.ShouldContain("\\u003C/script\\u003E");
        json.ShouldContain("مسار السحاب", Case.Sensitive, "Arabic stays readable");
        JsonDocument.Parse(json).RootElement.GetProperty("@context").GetString().ShouldBe("https://schema.org");
    }

    [Fact]
    public void Pictures_and_the_publish_date_appear_when_present()
    {
        var social = new SiteImageSnapshot(Guid.NewGuid(), SiteCatalog.SocialImageSlot, Guid.NewGuid(), SiteImageInspector.Jpeg, 1200, 630);
        var page = new SitePageView(Template with { Images = [social] }, "en", id => "/media/" + id);
        var graph = Graph(SiteStructuredData.Build(page, Origin, Origin + "/en", new DateTimeOffset(2026, 12, 20, 15, 30, 0, TimeSpan.FromHours(3))));

        var webPage = Node(graph, "WebPage");
        webPage.GetProperty("dateModified").GetString().ShouldBe("2026-12-20T12:30:00Z");
        webPage.GetProperty("primaryImageOfPage").GetProperty("width").GetInt32().ShouldBe(1200);
        Node(graph, "Organization").GetProperty("image").GetString().ShouldBe(Origin + "/media/" + social.MediaId);
    }

    [Fact]
    public void Llms_text_digests_the_page_in_both_languages()
    {
        var text = SiteLlmsText.Build(Template, Origin + "/", new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero));

        text.ShouldStartWith("# Cloud Route Tech (مسار السحاب لماكينات البيع الذاتي)\n\n> ");
        text.ShouldContain("- Website, English: https://cloudroute-jo.com/en\n");
        text.ShouldContain("- Last updated: 2026-12-20\n");
        text.ShouldContain("- Water wash: 0.50 JOD\n");
        text.ShouldContain("- Al-Markaziya Station — Al-Karama St (Al-Wink), Zarqa — Open now — Open 24/7 — [Get directions](https://www.google.com/maps/search/?api=1&query=");
        text.ShouldContain("### Where can I find a WASH ME machine?\n\nAt 10 fuel and EV charging stations");
        text.ShouldContain("## بالعربية");
        text.ShouldContain("#### أين أجد ماكينة اغسلني؟");
        text.ShouldNotContain("[Location]");
        text.ShouldNotContain("[Upcoming station]");
        text.ShouldNotContain("example.com");
        text.ShouldContain("- Contact form: https://cloudroute-jo.com/en#contact\n");
    }

    [Fact]
    public void Llms_text_leaves_out_hidden_sections()
    {
        var snapshot = Template with { Sections = [.. Template.Sections.Select(s => s.Key == "partners" ? s with { IsVisible = false } : s)] };
        var text = SiteLlmsText.Build(snapshot, Origin, null);
        text.ShouldNotContain("## Partnership");
        text.ShouldNotContain("Last updated");
    }

    private static string Build(string language, SiteContentSnapshot? snapshot = null)
    {
        var page = new SitePageView(snapshot ?? Template, language, id => "/media/" + id);
        return SiteStructuredData.Build(page, Origin, Origin + (language == "en" ? "/en" : "/"), null);
    }

    private static List<JsonElement> Graph(string json) =>
        [.. JsonDocument.Parse(json).RootElement.GetProperty("@graph").EnumerateArray()];

    private static JsonElement Node(List<JsonElement> graph, string type) =>
        graph.Single(n => n.GetProperty("@type").GetString() == type);
}
