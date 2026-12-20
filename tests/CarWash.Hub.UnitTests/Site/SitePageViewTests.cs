using System.Globalization;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Application.Features.Site.Rendering;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.UnitTests.Site;

/// <summary>What the template computed in its script, computed by the page view instead.</summary>
public sealed class SitePageViewTests
{
    private static readonly SiteContentSnapshot Template = Seeded();

    [Fact]
    public void Arabic_mirrors_the_route_and_bars_while_english_does_not()
    {
        var arabic = Page("ar");
        var english = Page("en");

        arabic.Dir.ShouldBe("rtl");
        arabic.Flip.ShouldBe("scaleX(-1)");
        arabic.Origin.ShouldBe("right");
        english.Flip.ShouldBe("none");
        english.Origin.ShouldBe("left");

        arabic.RouteStops.Select(s => s.X).ShouldBe([88m, 50m, 14m]);
        english.RouteStops.Select(s => s.X).ShouldBe([12m, 50m, 86m]);
        arabic.RouteStops[0].IsLive.ShouldBeTrue();
        arabic.RouteStops[1].Color.ShouldBe("#F5B81C");
    }

    [Fact]
    public void Steps_are_numbered_in_the_pages_digits()
    {
        Page("ar").Steps.Select(s => s.Number).ShouldBe(["١", "٢", "٣", "٤"]);
        Page("en").Steps.Select(s => s.Number).ShouldBe(["1", "2", "3", "4"]);
    }

    [Fact]
    public void Counts_come_from_the_open_locations_and_fill_the_tokens()
    {
        var page = Page("ar");
        page.StationCount.ShouldBe(10);
        page.GovernorateCount.ShouldBe(3);
        page.HeroStats[0].Value.ShouldBe("10");
        page.HeroStats[1].Value.ShouldBe("3");
        page.T("stations.sub").ShouldStartWith("10 محطات في 3 محافظات");
    }

    [Fact]
    public void The_footer_names_two_stations_with_the_arabic_dual()
    {
        Page("ar").StationCountLabel(2).ShouldBe("محطتان");
        Page("ar").StationCountLabel(5).ShouldBe("5 محطات");
        Page("en").StationCountLabel(2).ShouldBe("2 stations");
        Page("ar").Governorates.Select(g => g.OpenCount).ShouldBe([5, 3, 2]);
    }

    [Fact]
    public void Locations_take_the_templates_colours_shapes_and_actions()
    {
        var page = Page("en");
        var live = page.Locations[0];
        live.Color.ShouldBe("#2EA8E6");
        live.Radius.ShouldBe("50%");
        live.Href.ShouldStartWith("https://www.google.com/maps/search/?api=1&query=");
        live.Index.ShouldBe("01");

        var fresh = page.Locations.Single(l => l.Name == "Total Station");
        fresh.Color.ShouldBe("#7CE0B5");
        fresh.StatusLabel.ShouldBe("New · Open now");

        var soon = page.Locations.Single(l => l.IsSoon);
        soon.Rotation.ShouldBe("rotate(45deg)");
        soon.Href.ShouldBe("#partners");
        soon.FilterKey.ShouldBe(SiteLocationView.SoonFilter);
        soon.CityName.ShouldBe("[Governorate]");

        page.Selected!.Id.ShouldBe(live.Id);
        page.Filters.Select(f => f.Key).ShouldBe(["all", "zarqa", "amman", "irbid", "soon"]);
    }

    [Fact]
    public void Directions_prefer_an_explicit_link_then_coordinates_then_a_search()
    {
        var baseLocation = new SiteLocationSnapshot(Guid.NewGuid(), null, "A", "أ", "Street", "شارع", SiteLocationStatus.Live, null, null, 1, 1, null, null, null, 0, true);
        SitePageView.DirectionsUrl(baseLocation with { MapUrl = "https://maps.app.goo.gl/x" }, null).ShouldBe("https://maps.app.goo.gl/x");
        SitePageView.DirectionsUrl(baseLocation with { Latitude = 32.0728m, Longitude = 36.0880m }, null).ShouldEndWith("query=32.0728,36.088");
        SitePageView.DirectionsUrl(baseLocation with { AreaAr = "[الموقع]" }, null).ShouldBe("https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString("أ  الأردن"));
    }

    [Fact]
    public void Numbers_for_css_stay_invariant_under_arabic_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            SitePageView.Inv(12.5m).ShouldBe("12.5");
            SitePageView.Inv(-4m).ShouldBe("-4");
            Page("ar").Bars.Select(b => b.Delay).ShouldBe(["0.3", "0.45", "0.6", "0.75"]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Hidden_sections_drop_out_of_the_numbering()
    {
        var snapshot = Template with { Sections = [.. Template.Sections.Select(s => s.Key == "washme" ? s with { IsVisible = false } : s)] };
        var page = new SitePageView(snapshot, "ar", id => "/media/" + id);
        page.Shows("washme").ShouldBeFalse();
        page.SectionNumber("about").ShouldBe("01");
        page.SectionNumber("system").ShouldBe("02");
        page.SectionNumber("faq").ShouldBe("05");
        page.SectionNumber("contact").ShouldBe("06");
        page.Shows("header").ShouldBeTrue("the header cannot be hidden");
    }

    [Fact]
    public void The_questions_section_shows_only_while_it_has_a_question()
    {
        // A snapshot from before the section existed: no section row, no questions.
        var older = Template with
        {
            Sections = [.. Template.Sections.Where(s => s.Key != SiteCatalog.FaqSection)],
            ListItems = [.. Template.ListItems.Where(i => i.ListKey != SiteCatalog.FaqList)],
        };
        var page = new SitePageView(older, "en", id => "/media/" + id);
        page.Shows(SiteCatalog.FaqSection).ShouldBeFalse();
        page.SectionNumber(SiteCatalog.FaqSection).ShouldBeEmpty();
        page.SectionNumber("contact").ShouldBe("06", "no gap where the empty section would be");

        // A question without an answer does not count either.
        var unanswered = older with { ListItems = [.. older.ListItems, new SiteListItemSnapshot(Guid.NewGuid(), SiteCatalog.FaqList, null, "Q?", "س؟", " ", null, null, null, null, null, null, false, 10, true)] };
        new SitePageView(unanswered, "en", id => string.Empty).Shows(SiteCatalog.FaqSection).ShouldBeFalse();

        Page("en").Shows(SiteCatalog.FaqSection).ShouldBeTrue();
        Page("en").SectionNumber("contact").ShouldBe("07");
    }

    [Fact]
    public void Answers_fill_in_the_live_counts()
    {
        var where = Page("en").Faq.Single(f => f.Question.StartsWith("Where", StringComparison.Ordinal));
        where.Answer.ShouldStartWith("At 10 fuel and EV charging stations in 3 governorates");
        Page("ar").Faq.ShouldAllBe(f => !f.Answer.Contains('{'));
    }

    [Fact]
    public void Link_previews_use_the_sharing_picture_else_the_banner()
    {
        var banner = new SiteImageSnapshot(Guid.NewGuid(), "banner", Guid.NewGuid(), SiteImageInspector.WebP, 820, 360);
        var social = new SiteImageSnapshot(Guid.NewGuid(), SiteCatalog.SocialImageSlot, Guid.NewGuid(), SiteImageInspector.Jpeg, 1200, 630);

        var bannerOnly = new SitePageView(Template with { Images = [banner] }, "en", id => "/media/" + id);
        bannerOnly.ShareImage!.Width.ShouldBe(820);
        bannerOnly.ShareImageType.ShouldBe(SiteImageInspector.WebP);

        var both = new SitePageView(Template with { Images = [banner, social] }, "en", id => "/media/" + id);
        both.ShareImage!.Url.ShouldBe("/media/" + social.MediaId);
        both.ShareImage.Alt.ShouldBe(SiteCatalog.FindText("common.shareImageAlt")!.Default);
        both.ShareImageType.ShouldBe(SiteImageInspector.Jpeg);

        Page("en").ShareImage.ShouldBeNull();
    }

    [Fact]
    public void A_text_can_be_read_in_either_language()
    {
        var english = Page("en");
        english.TextIn("footer.name", arabic: true).ShouldBe("مسار السحاب لماكينات البيع الذاتي");
        english.TextIn("footer.name", arabic: false).ShouldBe("Cloud Route Tech");
        english.TextIn("stations.sub", arabic: true).ShouldStartWith("10 محطات");
    }

    [Fact]
    public void A_key_missing_from_an_older_snapshot_falls_back_to_the_template()
    {
        var snapshot = Template with { Texts = [.. Template.Texts.Where(t => t.Key != "contact.sent")] };
        new SitePageView(snapshot, "en", id => string.Empty).T("contact.sent").ShouldBe(SiteCatalog.FindText("contact.sent")!.Default);
    }

    [Fact]
    public void The_same_content_always_serialises_to_the_same_hash()
    {
        var (json, hash) = SiteSnapshotFactory.Serialize(Template);
        var (again, hashAgain) = SiteSnapshotFactory.Serialize(SiteSnapshotFactory.Deserialize(json));
        again.ShouldBe(json);
        hashAgain.ShouldBe(hash);
    }

    private static SitePageView Page(string language) => new(Template, language, id => "/media/" + id);

    /// <summary>The template's content as the seeder writes it, without a database.</summary>
    /// <returns>The snapshot.</returns>
    internal static SiteContentSnapshot Seeded()
    {
        var governorates = SiteCatalog.Governorates.Select((g, i) => new SiteGovernorate { Id = Guid.NewGuid(), Slug = g.Slug, Name = g.Name, NameAr = g.NameAr, MapLabelX = g.MapLabelX, MapLabelY = g.MapLabelY, SortOrder = (i + 1) * 10 }).ToList();
        var locations = SiteCatalog.Locations.Select((l, i) => new SiteLocation
        {
            Id = Guid.NewGuid(),
            GovernorateId = governorates.FirstOrDefault(g => g.Slug == l.GovernorateSlug)?.Id,
            Name = l.Name, NameAr = l.NameAr, Area = l.Area, AreaAr = l.AreaAr, Status = l.Status, MapX = l.MapX, MapY = l.MapY, SortOrder = (i + 1) * 10,
        }).ToList();
        var items = new List<SiteListItem>();
        foreach (var list in SiteCatalog.Lists)
        {
            var order = 0;
            foreach (var seed in list.Defaults)
            {
                var parent = new SiteListItem { Id = Guid.NewGuid(), ListKey = list.Key, Title = seed.Title, TitleAr = seed.TitleAr, Subtitle = seed.Subtitle, SubtitleAr = seed.SubtitleAr, Detail = seed.Detail, DetailAr = seed.DetailAr, Value = seed.Value, Number = seed.Number, Status = seed.Status, Flag = seed.Flag, SortOrder = order += 10 };
                items.Add(parent);
                items.AddRange(seed.Children.Select((c, i) => new SiteListItem { Id = Guid.NewGuid(), ListKey = list.Key, ParentId = parent.Id, Title = c.Title, TitleAr = c.TitleAr, SortOrder = (i + 1) * 10 }));
            }
        }

        return SiteSnapshotFactory.Create(
            null,
            SiteCatalog.Sections.Where(s => s.CanHide).Select(s => new SiteSection { Id = Guid.NewGuid(), Key = s.Key }),
            SiteCatalog.Texts.Select(t => new SiteText { Id = Guid.NewGuid(), Key = t.Key, Value = t.Default, ValueAr = t.DefaultAr }),
            items,
            governorates,
            locations,
            [],
            new Dictionary<Guid, SiteMediaInfo>());
    }
}
