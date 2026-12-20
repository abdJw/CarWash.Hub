using System.Security.Cryptography;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Auth;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;
using CarWash.Hub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Hub.IntegrationTests.Site;

/// <summary>
/// The public site's CMS against the real database: the template seed, publishing, restoring,
/// preview links, the rules that keep the layout whole, uploads, and who may do any of it.
/// </summary>
/// <remarks>
/// The site's draft and publications are one global state, and the database is never reset, so
/// each test sets the values it checks and never assumes the version numbers it starts from.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class SiteCmsTests(DatabaseFixture database) : IAsyncLifetime
{
    private static readonly AuthenticatedUser Admin = DashboardDriver.User(UserRole.SuperAdmin);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(database.IsAvailable, database.SkipReason);
        _ = database.SharedApi.Services; // starts the host, which migrates and seeds
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_template_is_seeded_once_and_published_as_a_first_version()
    {
        await using var context = database.CreateContext();
        var keys = await context.Set<SiteText>().IgnoreQueryFilters().Select(t => t.Key).ToListAsync(Token);
        SiteCatalog.Texts.Select(t => t.Key).ShouldBeSubsetOf(keys);
        (await context.Set<SitePublication>().AnyAsync(p => p.Version == 1, Token)).ShouldBeTrue();
        (await context.Set<SiteLocation>().IgnoreQueryFilters().CountAsync(Token)).ShouldBeGreaterThanOrEqualTo(SiteCatalog.Locations.Count);

        var before = await CountsAsync();
        await using (var scope = database.SharedApi.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IDbInitializer>().InitializeAsync(Token);
        }

        (await CountsAsync()).ShouldBe(before, "seeding again must add nothing");
    }

    [Fact]
    public async Task The_questions_and_the_sharing_picture_are_seeded_into_the_draft_and_go_live_with_a_publish()
    {
        await using (var context = database.CreateContext())
        {
            (await context.Set<SiteSection>().IgnoreQueryFilters().AnyAsync(s => s.Key == SiteCatalog.FaqSection, Token)).ShouldBeTrue();
            (await context.Set<SiteListItem>().IgnoreQueryFilters().CountAsync(i => i.ListKey == SiteCatalog.FaqList, Token))
                .ShouldBeGreaterThanOrEqualTo(SiteCatalog.FindList(SiteCatalog.FaqList)!.Defaults.Count);
            (await context.Set<SiteImage>().AnyAsync(i => i.Slot == SiteCatalog.SocialImageSlot, Token)).ShouldBeTrue("the embedded seed picture fills the slot");
        }

        var version = await AdminAsync<ISitePublishingService, int>(s => s.PublishAsync("questions", Token));

        var live = await PublicAsync(s => s.GetPublicationAsync(version, Token));
        live!.Snapshot.ListItems.Count(i => i.ListKey == SiteCatalog.FaqList && i.IsVisible).ShouldBeGreaterThan(0);
        live.Snapshot.Images.ShouldContain(i => i.Slot == SiteCatalog.SocialImageSlot && i.Width == 1200 && i.Height == 630 && i.ContentType == SiteImageInspector.Jpeg);
        live.Snapshot.Sections.ShouldContain(s => s.Key == SiteCatalog.FaqSection && s.IsVisible);
    }

    [Fact]
    public async Task Publishing_takes_the_draft_live_and_the_status_follows()
    {
        var marker = $"Published {Guid.NewGuid():N}"[..30];
        await SaveTextAsync("hero.lead", marker, "عنوان " + marker);
        (await AdminAsync<ISitePublishingService, SitePublishingStatusDto>(s => s.GetStatusAsync(Token))).DraftChanged.ShouldBeTrue();

        var version = await AdminAsync<ISitePublishingService, int>(s => s.PublishAsync("integration", Token));

        var status = await AdminAsync<ISitePublishingService, SitePublishingStatusDto>(s => s.GetStatusAsync(Token));
        status.LiveVersion.ShouldBe(version);
        status.DraftChanged.ShouldBeFalse();

        var live = await PublicAsync(s => s.GetPublicationAsync(version, Token));
        live.ShouldNotBeNull();
        live.Snapshot.Texts.Single(t => t.Key == "hero.lead").Value.ShouldBe(marker);
        (await PublicAsync(s => s.GetCurrentVersionAsync(Token))).ShouldBe(version);
    }

    [Fact]
    public async Task Restoring_rewrites_the_draft_so_the_next_publish_keeps_the_restored_content()
    {
        var first = $"First {Guid.NewGuid():N}"[..24];
        var second = $"Second {Guid.NewGuid():N}"[..24];

        await SaveTextAsync("hero.lead", first, first);
        var firstVersion = await AdminAsync<ISitePublishingService, int>(s => s.PublishAsync(null, Token));
        await SaveTextAsync("hero.lead", second, second);
        await AdminAsync<ISitePublishingService, int>(s => s.PublishAsync(null, Token));

        var restoredAs = await AdminAsync<ISitePublishingService, int>(s => s.RestoreAsync(firstVersion, Token));

        var live = await PublicAsync(s => s.GetPublicationAsync(restoredAs, Token));
        live!.Snapshot.Texts.Single(t => t.Key == "hero.lead").Value.ShouldBe(first);

        // The draft is the restored version too: publishing again does not bring "second" back.
        var again = await AdminAsync<ISitePublishingService, int>(s => s.PublishAsync(null, Token));
        (await PublicAsync(s => s.GetPublicationAsync(again, Token)))!.Snapshot.Texts.Single(t => t.Key == "hero.lead").Value.ShouldBe(first);

        var history = await AdminAsync<ISitePublishingService, IReadOnlyList<SitePublicationDto>>(s => s.ListPublicationsAsync(10, Token));
        history.Single(p => p.Version == restoredAs).RestoredFromVersion.ShouldBe(firstVersion);
    }

    [Fact]
    public async Task A_preview_link_shows_the_draft_until_it_expires()
    {
        var marker = $"Draft {Guid.NewGuid():N}"[..24];
        await SaveTextAsync("hero.h1a", marker, marker);
        var preview = await AdminAsync<ISitePublishingService, SitePreviewTokenDto>(s => s.CreatePreviewTokenAsync(Token));

        var draft = await PublicAsync(s => s.GetPreviewAsync(preview.Token, Token));
        draft.ShouldNotBeNull();
        draft.Texts.Single(t => t.Key == "hero.h1a").Value.ShouldBe(marker);

        (await PublicAsync(s => s.GetPreviewAsync(Base64Url.Encode(RandomNumberGenerator.GetBytes(32)), Token))).ShouldBeNull();
        (await PublicAsync(s => s.GetPreviewAsync("not a token", Token))).ShouldBeNull();

        await using (var context = database.CreateContext())
        {
            var hash = SHA256.HashData(Base64Url.TryDecode(preview.Token)!);
            await context.Set<SitePreviewToken>().Where(t => t.TokenHash == hash)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Token);
        }

        (await PublicAsync(s => s.GetPreviewAsync(preview.Token, Token))).ShouldBeNull();
    }

    [Fact]
    public async Task A_list_keeps_the_entries_its_layout_needs()
    {
        var editor = await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token));
        var steps = editor.Sections.SelectMany(s => s.Lists).Single(l => l.Definition.Key == "washme.steps");
        var step = steps.Items[0];

        await Should.ThrowAsync<BusinessRuleException>(() => AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
            new SaveSiteListItemRequest { Id = step.Id, ListKey = "washme.steps", Title = step.Title, TitleAr = step.TitleAr, Subtitle = step.Subtitle, SubtitleAr = step.SubtitleAr, IsVisible = false, RowVersion = step.RowVersion },
            Token)));

        await Should.ThrowAsync<BusinessRuleException>(() => AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
            new SaveSiteListItemRequest { ListKey = "washme.steps", Title = "Extra", TitleAr = "إضافي", Subtitle = "x", SubtitleAr = "س" },
            Token)));

        await Should.ThrowAsync<ValidationException>(() => AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
            new SaveSiteListItemRequest { ListKey = "no.such.list", Title = "x", TitleAr = "س" },
            Token)));
    }

    [Fact]
    public async Task Deleting_an_option_deletes_its_points_with_it()
    {
        var optionId = await AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
            new SaveSiteListItemRequest { ListKey = "contact.topics", Title = "Temporary topic", TitleAr = "موضوع مؤقت" }, Token));
        var editor = await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token));
        var options = editor.Sections.SelectMany(s => s.Lists).Single(l => l.Definition.Key == "partners.options");
        if (options.Items.Count < options.Definition.MaxItems)
        {
            var parent = await AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
                new SaveSiteListItemRequest { ListKey = "partners.options", Title = "Option three", TitleAr = "الخيار الثالث", Value = "70 / 30", Number = 70 }, Token));
            var child = await AdminAsync<ISiteContentAdminService, Guid>(s => s.SaveListItemAsync(
                new SaveSiteListItemRequest { ListKey = "partners.options", ParentId = parent, Title = "A point", TitleAr = "نقطة" }, Token));

            var reloaded = await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token));
            var item = reloaded.Sections.SelectMany(s => s.Lists).Single(l => l.Definition.Key == "partners.options").Items.Single(i => i.Id == parent);
            await AdminAsync<ISiteContentAdminService, bool>(async s => { await s.DeleteListItemAsync(parent, item.RowVersion, Token); return true; });

            await using var context = database.CreateContext();
            (await context.Set<SiteListItem>().IgnoreQueryFilters().SingleAsync(i => i.Id == child, Token)).IsDeleted.ShouldBeTrue();
        }

        var topic = (await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token)))
            .Sections.SelectMany(s => s.Lists).Single(l => l.Definition.Key == "contact.topics").Items.Single(i => i.Id == optionId);
        await AdminAsync<ISiteContentAdminService, bool>(async s => { await s.DeleteListItemAsync(optionId, topic.RowVersion, Token); return true; });
    }

    [Fact]
    public async Task A_governorate_with_locations_cannot_be_deleted_and_locations_archive_and_restore()
    {
        var slug = $"it-{Guid.NewGuid():N}"[..20];
        var governorateId = await AdminAsync<ISiteLocationAdminService, Guid>(s => s.SaveGovernorateAsync(
            new SaveSiteGovernorateRequest { Slug = slug, Name = "Test", NameAr = "اختبار", MapLabelX = 10, MapLabelY = 10 }, Token));
        var locationId = await AdminAsync<ISiteLocationAdminService, Guid>(s => s.SaveLocationAsync(
            new SaveSiteLocationRequest { GovernorateId = governorateId, Name = "Test station", NameAr = "محطة اختبار", Area = "Somewhere", AreaAr = "مكان ما", MapX = 12.5m, MapY = 40, IsPublished = false }, Token));

        var governorates = await AdminAsync<ISiteLocationAdminService, IReadOnlyList<SiteGovernorateDto>>(s => s.ListGovernoratesAsync(Token));
        var governorate = governorates.Single(g => g.Id == governorateId);
        governorate.LocationCount.ShouldBe(1);
        await Should.ThrowAsync<BusinessRuleException>(() => AdminAsync<ISiteLocationAdminService, bool>(async s => { await s.DeleteGovernorateAsync(governorateId, governorate.RowVersion, Token); return true; }));

        var location = (await AdminAsync<ISiteLocationAdminService, IReadOnlyList<SiteLocationDto>>(s => s.ListLocationsAsync(false, Token))).Single(l => l.Id == locationId);
        location.MapX.ShouldBe(12.5m);
        await AdminAsync<ISiteLocationAdminService, bool>(async s => { await s.ArchiveLocationAsync(locationId, location.RowVersion, Token); return true; });
        (await AdminAsync<ISiteLocationAdminService, IReadOnlyList<SiteLocationDto>>(s => s.ListLocationsAsync(true, Token))).ShouldContain(l => l.Id == locationId);

        governorate = (await AdminAsync<ISiteLocationAdminService, IReadOnlyList<SiteGovernorateDto>>(s => s.ListGovernoratesAsync(Token))).Single(g => g.Id == governorateId);
        await AdminAsync<ISiteLocationAdminService, bool>(async s => { await s.DeleteGovernorateAsync(governorateId, governorate.RowVersion, Token); return true; });

        // Its governorate went while it was archived: restored, it simply has none.
        await AdminAsync<ISiteLocationAdminService, bool>(async s => { await s.RestoreLocationAsync(locationId, Token); return true; });
        var restored = (await AdminAsync<ISiteLocationAdminService, IReadOnlyList<SiteLocationDto>>(s => s.ListLocationsAsync(false, Token))).Single(l => l.Id == locationId);
        restored.GovernorateId.ShouldBeNull();

        await AdminAsync<ISiteLocationAdminService, bool>(async s => { await s.ArchiveLocationAsync(locationId, restored.RowVersion, Token); return true; });
    }

    [Fact]
    public async Task Uploads_are_checked_by_their_bytes_and_stored_once()
    {
        var editor = await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token));
        var emblem = editor.Images.Single(i => i.Slot == "emblem");
        var current = await AdminAsync<ISiteContentAdminService, SiteMediaFile?>(s => s.GetMediaAsync(emblem.MediaId!.Value, Token));
        current.ShouldNotBeNull();

        // The same picture again: no new media row, the same id.
        var sameId = await AdminAsync<ISiteContentAdminService, Guid>(s => s.UploadImageAsync(
            new UploadSiteImageRequest { Slot = "emblem", FileName = "emblem.webp", Data = current.Data, RowVersion = emblem.RowVersion }, Token));
        sameId.ShouldBe(emblem.MediaId!.Value);

        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"u8.ToArray();
        var refused = await Should.ThrowAsync<ValidationException>(() => AdminAsync<ISiteContentAdminService, Guid>(s => s.UploadImageAsync(
            new UploadSiteImageRequest { Slot = "emblem", FileName = "logo.png", Data = svg }, Token)));
        refused.Errors.ShouldContainKey(nameof(UploadSiteImageRequest.Data));
    }

    [Fact]
    public async Task A_station_user_is_refused_everywhere_in_the_cms()
    {
        var stationUser = DashboardDriver.User(UserRole.StationUser, await database.CreateStationAsync());

        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<ISiteContentAdminService, SiteEditorDto>(stationUser, s => s.GetEditorAsync(Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<ISiteLocationAdminService, IReadOnlyList<SiteLocationDto>>(stationUser, s => s.ListLocationsAsync(false, Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<ISitePublishingService, int>(stationUser, s => s.PublishAsync(null, Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<ISitePublishingService, SitePreviewTokenDto>(stationUser, s => s.CreatePreviewTokenAsync(Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IContactRequestService, ContactRequestListDto>(stationUser, s => s.ListAsync(new ContactRequestQuery(), Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IContactRequestService, int>(stationUser, s => s.GetUnreadCountAsync(Token)));
    }

    private Task<T> AdminAsync<TService, T>(Func<TService, Task<T>> call)
        where TService : notnull =>
        database.SharedApi.AsUserAsync(Admin, call);

    private async Task<T> PublicAsync<T>(Func<ISitePublicContentService, Task<T>> call)
    {
        await using var scope = database.SharedApi.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<ISitePublicContentService>());
    }

    private async Task SaveTextAsync(string key, string english, string arabic)
    {
        var editor = await AdminAsync<ISiteContentAdminService, SiteEditorDto>(s => s.GetEditorAsync(Token));
        var text = editor.Sections.SelectMany(s => s.Texts).Single(t => t.Key == key);
        await AdminAsync<ISiteContentAdminService, bool>(async s =>
        {
            await s.SaveTextsAsync(new SaveSiteTextsRequest { Texts = [new SiteTextChange(key, english, arabic, text.RowVersion)] }, Token);
            return true;
        });
    }

    private async Task<(int Texts, int Items, int Locations, int Media, int Publications)> CountsAsync()
    {
        await using var context = database.CreateContext();
        return (
            await context.Set<SiteText>().IgnoreQueryFilters().CountAsync(Token),
            await context.Set<SiteListItem>().IgnoreQueryFilters().CountAsync(Token),
            await context.Set<SiteLocation>().IgnoreQueryFilters().CountAsync(Token),
            await context.Set<SiteMedia>().CountAsync(Token),
            await context.Set<SitePublication>().CountAsync(Token));
    }
}
