using System.Globalization;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site.Rendering;

/// <summary>
/// The public home page in one language, ready to render: every value the design template computed
/// in its script, computed here instead.
/// </summary>
/// <remarks>
/// Layer: Application. Pure, so the rules - mirroring in Arabic, Arabic-Indic step numbers, the dual
/// "محطتان", station colours and shapes, directions links, counts - are unit-tested without a web
/// host. Every number meant for CSS, SVG or a data attribute goes through <see cref="Inv(decimal)"/>:
/// under Arabic culture 12.5 formats as <c>12٫5</c>, which no browser reads as a number.
/// </remarks>
public sealed class SitePageView
{
    // Colours and positions straight from the design template.
    private const string Sky = "#2EA8E6";
    private const string Gold = "#F5B81C";
    private const string Mint = "#7CE0B5";
    private const string White = "#F2F6F9";
    private const string Muted = "#B9CBD8";

    // Link previews fall back to the banner while the sharing picture is empty.
    private const string ShareFallbackSlot = "banner";

    private static readonly (decimal X, decimal Y)[] RouteStopPoints = [(12, 55), (50, 35), (86, 60)];
    private static readonly int[] BarHeights = [92, 72, 54, 32];
    private static readonly string[] BarColors = [Gold, Sky, "#2B7FC0", "#295C8E"];
    private static readonly string[] ArabicDigits = ["١", "٢", "٣", "٤", "٥", "٦", "٧", "٨", "٩"];

    private readonly Dictionary<string, SiteTextSnapshot> _texts;
    private readonly Dictionary<string, bool> _sections;
    private readonly ILookup<string, SiteListItemSnapshot> _topItems;
    private readonly ILookup<Guid, SiteListItemSnapshot> _children;
    private readonly Func<Guid, string> _mediaUrl;

    /// <summary>Builds the page.</summary>
    /// <param name="snapshot">The content.</param>
    /// <param name="language"><c>ar</c> or <c>en</c>.</param>
    /// <param name="mediaUrl">Turns a picture id into the URL the page loads it from.</param>
    /// <param name="isPreview">Whether this is a draft preview.</param>
    public SitePageView(SiteContentSnapshot snapshot, string language, Func<Guid, string> mediaUrl, bool isPreview = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(mediaUrl);

        Snapshot = snapshot;
        IsArabic = !string.Equals(language, SiteCatalog.English, StringComparison.OrdinalIgnoreCase);
        IsPreview = isPreview;
        _mediaUrl = mediaUrl;
        _texts = snapshot.Texts.GroupBy(t => t.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _sections = snapshot.Sections.GroupBy(s => s.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().IsVisible, StringComparer.Ordinal);
        _topItems = snapshot.ListItems.Where(i => i.ParentId is null && i.IsVisible).OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToLookup(i => i.ListKey, StringComparer.Ordinal);
        _children = snapshot.ListItems.Where(i => i.ParentId is not null && i.IsVisible).OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToLookup(i => i.ParentId!.Value);

        var governorates = snapshot.Governorates.Where(g => g.IsVisible).OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToList();
        var byId = snapshot.Governorates.ToDictionary(g => g.Id);
        var published = snapshot.Locations.Where(l => l.IsPublished).OrderBy(l => l.SortOrder).ThenBy(l => l.Id).ToList();
        var open = published.Where(l => l.Status != SiteLocationStatus.ComingSoon).ToList();

        StationCount = open.Count;
        GovernorateCount = open.Where(l => l.GovernorateId is not null && byId.ContainsKey(l.GovernorateId.Value)).Select(l => l.GovernorateId).Distinct().Count();
        Locations = [.. published.Select((location, index) => BuildLocation(location, index, byId))];
        Governorates = [.. governorates.Select(g => BuildGovernorate(g, open.Count(l => l.GovernorateId == g.Id)))];
    }

    /// <summary>Gets the content.</summary>
    public SiteContentSnapshot Snapshot { get; }

    /// <summary>Gets a value indicating whether the page is in Arabic.</summary>
    public bool IsArabic { get; }

    /// <summary>Gets a value indicating whether this is a draft preview.</summary>
    public bool IsPreview { get; }

    /// <summary>Gets the page language code.</summary>
    public string Lang => IsArabic ? SiteCatalog.Arabic : SiteCatalog.English;

    /// <summary>Gets the text direction.</summary>
    public string Dir => IsArabic ? "rtl" : "ltr";

    /// <summary>Gets the transform that mirrors the route and footer lines in Arabic.</summary>
    public string Flip => IsArabic ? "scaleX(-1)" : "none";

    /// <summary>Gets the side the growing bars start from.</summary>
    public string Origin => IsArabic ? "right" : "left";

    /// <summary>Gets the contact details and page wording.</summary>
    public SiteSettingsSnapshot Settings => Snapshot.Settings;

    /// <summary>Gets the page title.</summary>
    public string MetaTitle => IsArabic ? Settings.MetaTitleAr : Settings.MetaTitle;

    /// <summary>Gets the page description.</summary>
    public string MetaDescription => IsArabic ? Settings.MetaDescriptionAr : Settings.MetaDescription;

    /// <summary>Gets the number of open stations (open and new).</summary>
    public int StationCount { get; }

    /// <summary>Gets the number of governorates with an open station.</summary>
    public int GovernorateCount { get; }

    /// <summary>Gets the published locations, in list order.</summary>
    public IReadOnlyList<SiteLocationView> Locations { get; }

    /// <summary>Gets the location selected when the page opens: the first one.</summary>
    public SiteLocationView? Selected => Locations.Count > 0 ? Locations[0] : null;

    /// <summary>Gets the visible governorates, with their open-station counts.</summary>
    public IReadOnlyList<SiteGovernorateView> Governorates { get; }

    /// <summary>Gets the station filter chips: all, each governorate, coming soon.</summary>
    public IReadOnlyList<SiteFilterView> Filters =>
    [
        new("all", T("stations.all"), true),
        .. Governorates.Select(g => new SiteFilterView(g.Slug, g.Name, false)),
        new(SiteLocationView.SoonFilter, T("common.soon"), false),
    ];

    /// <summary>Gets the hero figures, coloured as the template colours them.</summary>
    public IReadOnlyList<SiteHeroStatView> HeroStats =>
    [
        .. List("hero.stats").Select((item, index) => new SiteHeroStatView(item.Value ?? string.Empty, item.Title, index switch { 0 => Sky, 1 => Gold, _ => White })),
    ];

    /// <summary>Gets the solutions route stops, mirrored in Arabic.</summary>
    public IReadOnlyList<SiteRouteStopView> RouteStops =>
    [
        .. List("hero.route").Take(RouteStopPoints.Length).Select((item, index) =>
        {
            var (x, y) = RouteStopPoints[index];
            var live = item.Status is null or SiteItemStatus.Live;
            return new SiteRouteStopView(item.Title, StatusLabel(item.Status), live, IsArabic ? 100 - x : x, y, live ? Sky : Gold, live ? White : Muted);
        }),
    ];

    /// <summary>Gets the stops still to come, for the WASH ME section's "soon" line.</summary>
    public IReadOnlyList<SiteUpcomingView> Upcoming =>
    [
        .. List("hero.route").Where(item => item.Status is SiteItemStatus.Soon or SiteItemStatus.OnTheWay).Select(item => new SiteUpcomingView(item.Title, StatusLabel(item.Status))),
    ];

    /// <summary>Gets the moving strip's phrases, repeated four times as the template does.</summary>
    public IReadOnlyList<string> Marquee
    {
        get
        {
            var phrases = List("marquee.items").Select(item => item.Title).ToList();
            return [.. Enumerable.Repeat(phrases, 4).SelectMany(p => p)];
        }
    }

    /// <summary>Gets the wash steps, numbered in the page's digits.</summary>
    public IReadOnlyList<SiteStepView> Steps =>
    [
        .. List("washme.steps").Select((item, index) => new SiteStepView(StepNumber(index + 1), item.Title, item.Subtitle ?? string.Empty)),
    ];

    /// <summary>Gets the dashboard illustration's bars.</summary>
    public IReadOnlyList<SiteBarView> Bars =>
    [
        .. List("system.bars").Take(BarHeights.Length).Select((item, index) => new SiteBarView(item.Title, BarHeights[index], BarColors[index], Inv(0.3m + (index * 0.15m)))),
    ];

    /// <summary>Gets the partnership values, numbered 01, 02...</summary>
    public IReadOnlyList<SiteNumberedView> PartnerValues =>
    [
        .. List("partners.values").Select((item, index) => new SiteNumberedView(Pad(index + 1), item.Title, item.Subtitle ?? string.Empty)),
    ];

    /// <summary>Gets the partnership options with their share bars.</summary>
    public IReadOnlyList<SiteOptionView> Options =>
    [
        .. List("partners.options").Select(item =>
        {
            var share = Math.Clamp(item.Number ?? 50, 0, 100);
            return new SiteOptionView(
                item.Title,
                item.Value ?? string.Empty,
                Inv(share),
                $"{Inv(share)}% {T("partners.companyLabel")}",
                $"{Inv(100 - share)}% {T("partners.stationLabel")}",
                [.. item.Children.Select(child => child.Title)]);
        }),
    ];

    /// <summary>Formats a number for CSS, SVG or a data attribute: invariant, no exponent.</summary>
    /// <param name="value">The number.</param>
    /// <returns>For example <c>12.5</c>.</returns>
    public static string Inv(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>Formats a whole number invariantly.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Its digits.</returns>
    public static string Inv(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Returns a text in the page's language, with the count tokens filled in.</summary>
    /// <param name="key">The text key.</param>
    /// <returns>The text; the catalog default when the snapshot predates the key.</returns>
    public string T(string key) => TextIn(key, IsArabic);

    /// <summary>Returns a text in a given language, whatever the page's language.</summary>
    /// <param name="key">The text key.</param>
    /// <param name="arabic">True for the Arabic wording.</param>
    /// <returns>The text, with the count tokens filled in.</returns>
    public string TextIn(string key, bool arabic)
    {
        string value;
        if (_texts.TryGetValue(key, out var text))
        {
            value = arabic ? text.ValueAr : text.Value;
        }
        else
        {
            var entry = SiteCatalog.FindText(key);
            value = entry is null ? key : arabic ? entry.DefaultAr : entry.Default;
        }

        return FillTokens(value);
    }

    /// <summary>Gets the picture link previews show: the sharing picture, else the banner.</summary>
    public SiteImageView? ShareImage => Image(SiteCatalog.SocialImageSlot) ?? Image(ShareFallbackSlot);

    /// <summary>Gets the share picture's content type, for example <c>image/jpeg</c>.</summary>
    public string? ShareImageType =>
        (Snapshot.Images.FirstOrDefault(i => i.Slot == SiteCatalog.SocialImageSlot) ?? Snapshot.Images.FirstOrDefault(i => i.Slot == ShareFallbackSlot))?.ContentType;

    /// <summary>Whether a section is shown.</summary>
    /// <param name="sectionKey">The section.</param>
    /// <returns>True unless the owner hid it; the questions section also needs a question.</returns>
    /// <remarks>
    /// An empty questions section would be a heading over nothing - and would still take a section
    /// number, leaving a gap before Contact. A snapshot from before the section existed has no
    /// questions, so it renders exactly as it did.
    /// </remarks>
    public bool Shows(string sectionKey) =>
        (SiteCatalog.FindSection(sectionKey) is not { CanHide: true } || _sections.GetValueOrDefault(sectionKey, true))
        && (sectionKey != SiteCatalog.FaqSection || Faq.Count > 0);

    /// <summary>Gets the frequently asked questions that have both a question and an answer, counts filled in.</summary>
    public IReadOnlyList<SiteFaqView> Faq =>
    [
        .. List(SiteCatalog.FaqList)
            .Where(item => !string.IsNullOrWhiteSpace(item.Title) && !string.IsNullOrWhiteSpace(item.Subtitle))
            .Select(item => new SiteFaqView(FillTokens(item.Title.Trim()), FillTokens(item.Subtitle!.Trim()))),
    ];

    /// <summary>The section's two-digit number among the visible numbered sections.</summary>
    /// <param name="sectionKey">The section.</param>
    /// <returns><c>01</c> to <c>06</c>, or empty for an unnumbered or hidden section.</returns>
    public string SectionNumber(string sectionKey)
    {
        var index = 0;
        foreach (var section in SiteCatalog.Sections.Where(s => s.Numbered && Shows(s.Key)))
        {
            index++;
            if (section.Key == sectionKey)
            {
                return Pad(index);
            }
        }

        return string.Empty;
    }

    /// <summary>A list's visible entries in the page's language.</summary>
    /// <param name="listKey">The list.</param>
    /// <returns>The entries, in order.</returns>
    public IReadOnlyList<SiteItemView> List(string listKey) => [.. _topItems[listKey].Select(Item)];

    /// <summary>An image slot's picture.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The picture, or null when the slot is empty.</returns>
    public SiteImageView? Image(string slot)
    {
        var image = Snapshot.Images.FirstOrDefault(i => i.Slot == slot);
        if (image is null)
        {
            return null;
        }

        var altKey = SiteCatalog.FindImageSlot(slot)?.AltTextKey;
        return new SiteImageView(_mediaUrl(image.MediaId), image.Width, image.Height, altKey is null ? string.Empty : T(altKey));
    }

    /// <summary>The stop's or upcoming entry's status wording.</summary>
    /// <param name="status">The status.</param>
    /// <returns>Available now, coming soon or on the way.</returns>
    public string StatusLabel(SiteItemStatus? status) => status switch
    {
        SiteItemStatus.Soon => T("common.soon"),
        SiteItemStatus.OnTheWay => T("common.onWay"),
        _ => T("common.liveNow"),
    };

    /// <summary>A step number in the page's digits.</summary>
    /// <param name="number">1 to 9.</param>
    /// <returns>Arabic-Indic in Arabic, Latin in English.</returns>
    public string StepNumber(int number) =>
        IsArabic && number is >= 1 and <= 9 ? ArabicDigits[number - 1] : Inv(number);

    /// <summary>How the footer names a governorate's station count.</summary>
    /// <param name="count">The count.</param>
    /// <returns>For example "5 محطات", "محطتان" or "2 stations".</returns>
    public string StationCountLabel(int count) =>
        IsArabic && count == 2 ? T("footer.stationsDual") : $"{Inv(count)} {T("footer.stationsUnit")}";

    private static string Pad(int number) => number.ToString("00", CultureInfo.InvariantCulture);

    private string FillTokens(string value) =>
        value.Contains('{', StringComparison.Ordinal)
            ? value.Replace(SiteCatalog.StationsToken, Inv(StationCount), StringComparison.Ordinal).Replace(SiteCatalog.GovernoratesToken, Inv(GovernorateCount), StringComparison.Ordinal)
            : value;

    private SiteItemView Item(SiteListItemSnapshot item) => new(
        item.Id,
        IsArabic ? item.TitleAr : item.Title,
        IsArabic ? item.SubtitleAr : item.Subtitle,
        IsArabic ? item.DetailAr : item.Detail,
        item.Value is null ? null : FillTokens(item.Value),
        item.Number,
        item.Status,
        item.Flag,
        [.. _children[item.Id].Select(Item)]);

    private SiteGovernorateView BuildGovernorate(SiteGovernorateSnapshot governorate, int openCount) =>
        new(governorate.Slug, IsArabic ? governorate.NameAr : governorate.Name, governorate.MapLabelX, governorate.MapLabelY, openCount, StationCountLabel(openCount));

    private SiteLocationView BuildLocation(SiteLocationSnapshot location, int index, Dictionary<Guid, SiteGovernorateSnapshot> governorates)
    {
        var governorate = location.GovernorateId is { } id ? governorates.GetValueOrDefault(id) : null;
        var soon = location.Status == SiteLocationStatus.ComingSoon;
        var isNew = location.Status == SiteLocationStatus.New;
        var hours = IsArabic ? location.HoursAr : location.Hours;

        return new SiteLocationView(
            Id: location.Id,
            Index: Pad(index + 1),
            Name: IsArabic ? location.NameAr : location.Name,
            Area: IsArabic ? location.AreaAr : location.Area,
            CityName: governorate is null ? T("stations.unknownGovernorate") : IsArabic ? governorate.NameAr : governorate.Name,
            FilterKey: soon ? SiteLocationView.SoonFilter : governorate?.Slug ?? string.Empty,
            StatusLabel: soon ? T("common.soon") : isNew ? $"{T("common.new")} · {T("common.live")}" : T("common.live"),
            Color: soon ? Gold : isNew ? Mint : Sky,
            Radius: soon ? "1px" : isNew ? "2px" : "50%",
            Rotation: soon ? "rotate(45deg)" : "none",
            Info: !string.IsNullOrWhiteSpace(hours) ? hours : T(soon ? "stations.hoursSoon" : "stations.hours247"),
            Action: T(soon ? "stations.joinUs" : "stations.directions"),
            Href: soon ? "#partners" : DirectionsUrl(location, governorate),
            MapX: location.MapX,
            MapY: location.MapY,
            IsSoon: soon);
    }

    /// <summary>The directions link: an explicit one, else coordinates, else a search by name as the template does.</summary>
    /// <param name="location">The location.</param>
    /// <param name="governorate">Its governorate.</param>
    /// <returns>An https link to Google Maps (or the explicit link).</returns>
    public static string DirectionsUrl(SiteLocationSnapshot location, SiteGovernorateSnapshot? governorate)
    {
        ArgumentNullException.ThrowIfNull(location);

        if (!string.IsNullOrWhiteSpace(location.MapUrl))
        {
            return location.MapUrl;
        }

        const string Base = "https://www.google.com/maps/search/?api=1&query=";
        if (location.Latitude is { } latitude && location.Longitude is { } longitude)
        {
            return Base + Inv(latitude) + "," + Inv(longitude);
        }

        var area = location.AreaAr.StartsWith('[') ? string.Empty : location.AreaAr + " ";
        var query = $"{location.NameAr} {area}{governorate?.NameAr ?? string.Empty} الأردن";
        return Base + Uri.EscapeDataString(query);
    }
}
