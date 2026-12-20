using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site.Catalog;

/// <summary>How a site text is edited.</summary>
/// <remarks>Layer: Application.</remarks>
public enum SiteTextKind
{
    /// <summary>A short, single line.</summary>
    Line = 1,

    /// <summary>A paragraph; line breaks are kept.</summary>
    Paragraph = 2,
}

/// <summary>A field a site list uses.</summary>
/// <remarks>Layer: Application.</remarks>
public enum SiteListField
{
    /// <summary>The title, in both languages.</summary>
    Title = 1,

    /// <summary>The subtitle or description, in both languages.</summary>
    Subtitle = 2,

    /// <summary>A third text, in both languages.</summary>
    Detail = 3,

    /// <summary>A language-neutral value.</summary>
    Value = 4,

    /// <summary>A number.</summary>
    Number = 5,

    /// <summary>A route status.</summary>
    Status = 6,

    /// <summary>A yes/no flag.</summary>
    Flag = 7,

    /// <summary>Child entries (bullet points).</summary>
    Children = 8,
}

/// <summary>A section of the public site's home page.</summary>
/// <param name="Key">The section key.</param>
/// <param name="Label">The English name the admin sees.</param>
/// <param name="LabelAr">The Arabic name the admin sees.</param>
/// <param name="CanHide">Whether the owner may hide it.</param>
/// <param name="Numbered">Whether it carries one of the 01-06 numbers.</param>
/// <param name="Anchor">The element id the navigation links to, or null.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteSectionDefinition(string Key, string Label, string LabelAr, bool CanHide, bool Numbered, string? Anchor);

/// <summary>One editable text of the public site, with its template wording.</summary>
/// <param name="Key">The key, <c>section.name</c>.</param>
/// <param name="Section">The section it is edited under.</param>
/// <param name="Kind">Line or paragraph.</param>
/// <param name="MaxLength">The longest value accepted, in either language.</param>
/// <param name="Label">The English field label.</param>
/// <param name="LabelAr">The Arabic field label.</param>
/// <param name="Default">The template's English wording.</param>
/// <param name="DefaultAr">The template's Arabic wording.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteTextEntry(string Key, string Section, SiteTextKind Kind, int MaxLength, string Label, string LabelAr, string Default, string DefaultAr);

/// <summary>How one field of a list is labelled and limited.</summary>
/// <param name="Field">The field.</param>
/// <param name="Label">The English label.</param>
/// <param name="LabelAr">The Arabic label.</param>
/// <param name="MaxLength">The longest value accepted, for text fields.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListFieldSpec(SiteListField Field, string Label, string LabelAr, int MaxLength = 300);

/// <summary>The template's content for one list entry.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListSeed
{
    /// <summary>Gets the English title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the Arabic title.</summary>
    public required string TitleAr { get; init; }

    /// <summary>Gets the English subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Gets the Arabic subtitle.</summary>
    public string? SubtitleAr { get; init; }

    /// <summary>Gets the English detail.</summary>
    public string? Detail { get; init; }

    /// <summary>Gets the Arabic detail.</summary>
    public string? DetailAr { get; init; }

    /// <summary>Gets the language-neutral value.</summary>
    public string? Value { get; init; }

    /// <summary>Gets the number.</summary>
    public decimal? Number { get; init; }

    /// <summary>Gets the route status.</summary>
    public SiteItemStatus? Status { get; init; }

    /// <summary>Gets the flag.</summary>
    public bool Flag { get; init; }

    /// <summary>Gets the child entries.</summary>
    public IReadOnlyList<SiteListSeed> Children { get; init; } = [];
}

/// <summary>A repeating list on the public site.</summary>
/// <param name="Key">The list key, <c>section.name</c>.</param>
/// <param name="Section">The section it is edited under.</param>
/// <param name="Label">The English name the admin sees.</param>
/// <param name="LabelAr">The Arabic name the admin sees.</param>
/// <param name="Fields">The fields it uses, labelled.</param>
/// <param name="MinItems">The fewest visible entries the design works with.</param>
/// <param name="MaxItems">The most entries the design works with.</param>
/// <param name="Defaults">The template's entries.</param>
/// <param name="ChildLabel">The English label of a child entry, when it has children.</param>
/// <param name="ChildLabelAr">The Arabic label of a child entry.</param>
/// <param name="MaxChildren">The most children per entry.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListDefinition(
    string Key,
    string Section,
    string Label,
    string LabelAr,
    IReadOnlyList<SiteListFieldSpec> Fields,
    int MinItems,
    int MaxItems,
    IReadOnlyList<SiteListSeed> Defaults,
    string? ChildLabel = null,
    string? ChildLabelAr = null,
    int MaxChildren = 0)
{
    /// <summary>Whether the list uses a field.</summary>
    /// <param name="field">The field.</param>
    /// <returns>True when it does.</returns>
    public bool Uses(SiteListField field) => Fields.Any(spec => spec.Field == field) || (field == SiteListField.Children && MaxChildren > 0);
}

/// <summary>An image slot of the public site.</summary>
/// <param name="Slot">The slot name.</param>
/// <param name="Label">The English name the admin sees.</param>
/// <param name="LabelAr">The Arabic name the admin sees.</param>
/// <param name="AltTextKey">The text key holding its description, or null when decorative or fixed.</param>
/// <param name="SeedResource">The embedded seed file's name.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteImageSlotDefinition(string Slot, string Label, string LabelAr, string? AltTextKey, string SeedResource);

/// <summary>A governorate the template ships with.</summary>
/// <param name="Slug">The identifier.</param>
/// <param name="Name">The English name.</param>
/// <param name="NameAr">The Arabic name.</param>
/// <param name="MapLabelX">The map label's left position, percent.</param>
/// <param name="MapLabelY">The map label's top position, percent.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteGovernorateSeed(string Slug, string Name, string NameAr, decimal MapLabelX, decimal MapLabelY);

/// <summary>A location the template ships with.</summary>
/// <param name="GovernorateSlug">Its governorate, or null when not decided.</param>
/// <param name="Name">The English name.</param>
/// <param name="NameAr">The Arabic name.</param>
/// <param name="Area">The English area.</param>
/// <param name="AreaAr">The Arabic area.</param>
/// <param name="Status">Open, new or coming soon.</param>
/// <param name="MapX">The pin's left position, percent.</param>
/// <param name="MapY">The pin's top position, percent.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteLocationSeed(string? GovernorateSlug, string Name, string NameAr, string Area, string AreaAr, SiteLocationStatus Status, decimal MapX, decimal MapY);
