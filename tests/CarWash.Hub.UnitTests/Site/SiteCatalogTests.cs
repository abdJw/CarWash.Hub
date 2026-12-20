using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.UnitTests.Site;

/// <summary>The site catalog: every slot of the design has its template wording in both languages and a label.</summary>
public sealed class SiteCatalogTests
{
    [Fact]
    public void Every_text_has_both_languages_both_labels_and_fits_its_limit()
    {
        SiteCatalog.Texts.Select(t => t.Key).ShouldBeUnique();
        foreach (var text in SiteCatalog.Texts)
        {
            text.Default.ShouldNotBeNullOrWhiteSpace(text.Key);
            text.DefaultAr.ShouldNotBeNullOrWhiteSpace(text.Key);
            text.Label.ShouldNotBeNullOrWhiteSpace(text.Key);
            text.LabelAr.ShouldNotBeNullOrWhiteSpace(text.Key);
            text.Default.Length.ShouldBeLessThanOrEqualTo(text.MaxLength, text.Key);
            text.DefaultAr.Length.ShouldBeLessThanOrEqualTo(text.MaxLength, text.Key);
            text.MaxLength.ShouldBeLessThanOrEqualTo(SiteText.ValueMaxLength, text.Key);
            SiteCatalog.FindSection(text.Section).ShouldNotBeNull(text.Key);
        }
    }

    [Fact]
    public void Every_list_seeds_within_its_limits_with_both_languages()
    {
        SiteCatalog.Lists.Select(l => l.Key).ShouldBeUnique();
        foreach (var list in SiteCatalog.Lists)
        {
            list.Defaults.Count.ShouldBeInRange(list.MinItems, list.MaxItems, list.Key);
            list.Label.ShouldNotBeNullOrWhiteSpace(list.Key);
            list.LabelAr.ShouldNotBeNullOrWhiteSpace(list.Key);
            SiteCatalog.FindSection(list.Section).ShouldNotBeNull(list.Key);
            foreach (var item in list.Defaults)
            {
                item.Title.ShouldNotBeNullOrWhiteSpace(list.Key);
                item.TitleAr.ShouldNotBeNullOrWhiteSpace(list.Key);
                item.Children.Count.ShouldBeLessThanOrEqualTo(list.MaxChildren, list.Key);
                if (list.Uses(SiteListField.Value))
                {
                    item.Value.ShouldNotBeNullOrWhiteSpace(list.Key);
                }
            }
        }
    }

    [Fact]
    public void The_layouts_fixed_lists_have_exactly_the_entries_it_draws()
    {
        SiteCatalog.FindList("washme.steps")!.Defaults.Count.ShouldBe(4);
        SiteCatalog.FindList("system.bars")!.Defaults.Count.ShouldBe(4);
        SiteCatalog.FindList("hero.route")!.Defaults.Count.ShouldBe(3);
    }

    [Fact]
    public void Every_image_slot_has_its_seed_picture_in_the_build()
    {
        var assembly = typeof(CarWash.Hub.Persistence.Seeding.SiteContentSeeder).Assembly;
        foreach (var slot in SiteCatalog.ImageSlots)
        {
            using var stream = assembly.GetManifestResourceStream("SiteSeed." + slot.SeedResource);
            stream.ShouldNotBeNull(slot.SeedResource);
            if (slot.AltTextKey is { } key)
            {
                SiteCatalog.FindText(key).ShouldNotBeNull(slot.Slot);
            }
        }
    }

    [Fact]
    public void The_template_locations_point_at_template_governorates()
    {
        var slugs = SiteCatalog.Governorates.Select(g => g.Slug).ToHashSet();
        SiteCatalog.Locations.Count.ShouldBe(11);
        SiteCatalog.Locations.Where(l => l.GovernorateSlug is not null).ShouldAllBe(l => slugs.Contains(l.GovernorateSlug!));
        SiteCatalog.Locations.ShouldAllBe(l => l.MapX >= 0 && l.MapX <= 100 && l.MapY >= 0 && l.MapY <= 100);
    }
}
