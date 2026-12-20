using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site.Rendering;

/// <summary>A list entry in the page's language.</summary>
/// <param name="Id">The entry.</param>
/// <param name="Title">The title.</param>
/// <param name="Subtitle">The subtitle.</param>
/// <param name="Detail">The detail.</param>
/// <param name="Value">The value, tokens filled in.</param>
/// <param name="Number">The number.</param>
/// <param name="Status">The route status.</param>
/// <param name="Flag">The flag.</param>
/// <param name="Children">The visible children.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteItemView(Guid Id, string Title, string? Subtitle, string? Detail, string? Value, decimal? Number, SiteItemStatus? Status, bool Flag, IReadOnlyList<SiteItemView> Children);

/// <summary>A hero figure.</summary>
/// <param name="Value">The figure.</param>
/// <param name="Label">Its label.</param>
/// <param name="Color">Its colour.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteHeroStatView(string Value, string Label, string Color);

/// <summary>A stop on the solutions route.</summary>
/// <param name="Name">The stop's name.</param>
/// <param name="Status">Its status wording.</param>
/// <param name="IsLive">Whether it is available now.</param>
/// <param name="X">Left position, percent (mirrored in Arabic).</param>
/// <param name="Y">Top position, percent.</param>
/// <param name="Color">The status colour.</param>
/// <param name="NameColor">The name's colour.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteRouteStopView(string Name, string Status, bool IsLive, decimal X, decimal Y, string Color, string NameColor);

/// <summary>A solution still to come.</summary>
/// <param name="Title">Its name.</param>
/// <param name="Badge">Its status wording.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteUpcomingView(string Title, string Badge);

/// <summary>A wash step.</summary>
/// <param name="Number">The number, in the page's digits.</param>
/// <param name="Label">The step.</param>
/// <param name="Description">Its detail.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteStepView(string Number, string Label, string Description);

/// <summary>A bar of the dashboard illustration.</summary>
/// <param name="Label">Its label.</param>
/// <param name="Height">Its height, percent.</param>
/// <param name="Color">Its colour.</param>
/// <param name="Delay">Its animation delay, seconds (invariant).</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteBarView(string Label, int Height, string Color, string Delay);

/// <summary>A numbered card.</summary>
/// <param name="Number">The number, <c>01</c>...</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The text.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteNumberedView(string Number, string Title, string Description);

/// <summary>A partnership option.</summary>
/// <param name="Title">Its name.</param>
/// <param name="Ratio">The big ratio text.</param>
/// <param name="Share">The company share, percent (invariant).</param>
/// <param name="CompanyLabel">The company part of the bar.</param>
/// <param name="StationLabel">The station part of the bar.</param>
/// <param name="Points">Its bullet points.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteOptionView(string Title, string Ratio, string Share, string CompanyLabel, string StationLabel, IReadOnlyList<string> Points);

/// <summary>A governorate on the page.</summary>
/// <param name="Slug">Its identifier (the filter key).</param>
/// <param name="Name">Its name.</param>
/// <param name="MapLabelX">Map label left, percent.</param>
/// <param name="MapLabelY">Map label top, percent.</param>
/// <param name="OpenCount">Its open stations.</param>
/// <param name="CountLabel">The footer's count wording.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteGovernorateView(string Slug, string Name, decimal MapLabelX, decimal MapLabelY, int OpenCount, string CountLabel);

/// <summary>A station filter chip.</summary>
/// <param name="Key">The filter key.</param>
/// <param name="Label">Its wording.</param>
/// <param name="IsDefault">Whether it is selected when the page opens.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteFilterView(string Key, string Label, bool IsDefault);

/// <summary>A frequently asked question with its answer.</summary>
/// <param name="Question">The question.</param>
/// <param name="Answer">The answer, with the counts filled in.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteFaqView(string Question, string Answer);

/// <summary>A picture on the page.</summary>
/// <param name="Url">Where it loads from.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="Alt">Its description.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteImageView(string Url, int Width, int Height, string Alt);

/// <summary>A location as the map, the list and the detail panel show it.</summary>
/// <param name="Id">The location.</param>
/// <param name="Index">Its two-digit position.</param>
/// <param name="Name">Its name.</param>
/// <param name="Area">Its area.</param>
/// <param name="CityName">Its governorate's name.</param>
/// <param name="FilterKey">The filter that shows it.</param>
/// <param name="StatusLabel">Its status wording.</param>
/// <param name="Color">Its colour.</param>
/// <param name="Radius">Its pin's corner radius.</param>
/// <param name="Rotation">Its pin's rotation.</param>
/// <param name="Info">Its hours.</param>
/// <param name="Action">Its button's wording.</param>
/// <param name="Href">Its button's link.</param>
/// <param name="MapX">Pin left, percent.</param>
/// <param name="MapY">Pin top, percent.</param>
/// <param name="IsSoon">Whether it is coming soon.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteLocationView(
    Guid Id, string Index, string Name, string Area, string CityName, string FilterKey, string StatusLabel, string Color,
    string Radius, string Rotation, string Info, string Action, string Href, decimal MapX, decimal MapY, bool IsSoon)
{
    /// <summary>The filter key of coming-soon locations.</summary>
    public const string SoonFilter = "soon";
}
