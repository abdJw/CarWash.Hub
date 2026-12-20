using System.Collections.Frozen;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site.Catalog;

/// <summary>
/// Everything the public site's design has room for - sections, texts, lists, image slots - and the
/// design template's own content, which is the seed.
/// </summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// The design fixes the slots; the owner fills them. That is why keys live in code rather than in the
/// database: a text the page never shows is useless, and a slot with no text would be a hole in the
/// page. The seeder inserts any key the database is missing, so a later release that adds a slot
/// fills it with its default automatically.
/// </para>
/// </remarks>
public static partial class SiteCatalog
{
    /// <summary>The English language code.</summary>
    public const string English = "en";

    /// <summary>The Arabic language code; the site's default.</summary>
    public const string Arabic = "ar";

    /// <summary>The frequently-asked-questions section.</summary>
    public const string FaqSection = "faq";

    /// <summary>The frequently asked questions: a question (title) and its answer (subtitle).</summary>
    public const string FaqList = "faq.items";

    /// <summary>The picture link previews show (og:image); the banner stands in while it is empty.</summary>
    public const string SocialImageSlot = "social";

    /// <summary>The token replaced by the number of open stations.</summary>
    public const string StationsToken = "{stations}";

    /// <summary>The token replaced by the number of governorates with an open station.</summary>
    public const string GovernoratesToken = "{governorates}";

    private static readonly SiteSectionDefinition[] SectionEntries =
    [
        new("header", "Header and menu", "الترويسة والقائمة", CanHide: false, Numbered: false, Anchor: null),
        new("hero", "Hero", "القسم الرئيسي", CanHide: false, Numbered: false, Anchor: "top"),
        new("marquee", "Moving strip", "الشريط المتحرك", CanHide: true, Numbered: false, Anchor: null),
        new("banner", "Banner", "البانر", CanHide: true, Numbered: false, Anchor: null),
        new("about", "About us", "من نحن", CanHide: true, Numbered: true, Anchor: "about"),
        new("washme", "WASH ME", "اغسلني", CanHide: true, Numbered: true, Anchor: "washme"),
        new("system", "Smart management", "نظام الإدارة الذكي", CanHide: true, Numbered: true, Anchor: "system"),
        new("stations", "Stations", "المحطات", CanHide: true, Numbered: true, Anchor: "stations"),
        new("partners", "Partnership", "الشراكة", CanHide: true, Numbered: true, Anchor: "partners"),
        new(FaqSection, "Frequently asked questions", "الأسئلة الشائعة", CanHide: true, Numbered: true, Anchor: "faq"),
        new("contact", "Contact", "تواصل معنا", CanHide: true, Numbered: true, Anchor: "contact"),
        new("footer", "Footer", "التذييل", CanHide: false, Numbered: false, Anchor: null),
        new("common", "Shared labels and pages", "تسميات وصفحات مشتركة", CanHide: false, Numbered: false, Anchor: null),
    ];

    private static readonly SiteImageSlotDefinition[] ImageSlotEntries =
    [
        new("logo", "Logo (white, for the dark header)", "الشعار (أبيض، للترويسة الداكنة)", null, "logo.webp"),
        new("emblem", "Spinning coin", "العملة الدوّارة", null, "emblem.webp"),
        new("hero", "Hero photo", "الصورة الرئيسية", "hero.imageAlt", "hero.jpg"),
        new("banner", "Banner", "البانر", "banner.imageAlt", "banner.webp"),
        new("about", "About photo", "صورة من نحن", "about.imageAlt", "about.jpg"),
        new("machine", "Machine photo", "صورة الماكينة", "washme.imageAlt", "machine.jpg"),
        new(SocialImageSlot, "Sharing picture for social media and chat apps (1200 × 630, JPEG or PNG)", "صورة المشاركة في مواقع التواصل وتطبيقات المحادثة (1200 × 630، JPEG أو PNG)", "common.shareImageAlt", "social.jpg"),
    ];

    private static readonly SiteGovernorateSeed[] GovernorateEntries =
    [
        new("zarqa", "Zarqa", "الزرقاء", 70, 55),
        new("amman", "Amman", "عمّان", 47, 82),
        new("irbid", "Irbid", "إربد", 38, 21),
    ];

    private static readonly SiteLocationSeed[] LocationEntries =
    [
        new("zarqa", "Al-Markaziya Station", "محطة المركزية", "Al-Karama St (Al-Wink)", "شارع الكرامة (الوينك)", SiteLocationStatus.Live, 65, 40),
        new("zarqa", "Makkah Station", "محطة مكة", "Makkah Al-Mukarramah St", "شارع مكة المكرمة", SiteLocationStatus.Live, 71, 47),
        new("zarqa", "Lusail Station", "محطة لوسيل", "Madinat Al-Sharq", "مدينة الشرق", SiteLocationStatus.Live, 74, 37),
        new("zarqa", "Al-Arouri Station", "محطة العاروري", "Al-Qadisiya district", "حي القادسية", SiteLocationStatus.Live, 63, 51),
        new("zarqa", "Malmo Station", "محطة مالمو", "Al-Masane district", "حي المصانع", SiteLocationStatus.Live, 69, 31),
        new("amman", "Al-Quwaysimah Station", "محطة القويسمة", "Al-Quwaysimah", "القويسمة", SiteLocationStatus.Live, 46, 77),
        new("amman", "Rawaea Amman Station", "محطة روائع عمّان", "Ain Ghazal rise", "طلوع عين غزال", SiteLocationStatus.Live, 50, 63),
        new("amman", "JoPetrol Al-Mushairfeh", "محطة جوبترول المشيرفة", "Near Marka bridge", "قرب جسر ماركا", SiteLocationStatus.Live, 54, 57),
        new("irbid", "Total Station", "محطة توتال", "University St", "شارع الجامعة", SiteLocationStatus.New, 35, 12),
        new("irbid", "YallaCharge Station", "محطة YallaCharge", "[Location]", "[الموقع]", SiteLocationStatus.New, 41, 18),
        new(null, "[Upcoming station]", "[محطة قادمة]", "[Location]", "[الموقع]", SiteLocationStatus.ComingSoon, 20, 44),
    ];

    /// <summary>Gets the page's sections, in page order.</summary>
    public static IReadOnlyList<SiteSectionDefinition> Sections => SectionEntries;

    /// <summary>Gets every editable text, in page order.</summary>
    public static IReadOnlyList<SiteTextEntry> Texts => TextEntries;

    /// <summary>Gets every repeating list, in page order.</summary>
    public static IReadOnlyList<SiteListDefinition> Lists => ListEntries;

    /// <summary>Gets the image slots.</summary>
    public static IReadOnlyList<SiteImageSlotDefinition> ImageSlots => ImageSlotEntries;

    /// <summary>Gets the template's governorates.</summary>
    public static IReadOnlyList<SiteGovernorateSeed> Governorates => GovernorateEntries;

    /// <summary>Gets the template's locations, in list order.</summary>
    public static IReadOnlyList<SiteLocationSeed> Locations => LocationEntries;

    /// <summary>Gets the template's contact details and page wording.</summary>
    public static SiteSettingsSeed Settings { get; } = new(
        PhoneE164: "+962790383666",
        PhoneDisplay: "079 038 3666",
        PhoneDisplayIntl: "+962 79 038 3666",
        Email: "info@example.com",
        FacebookUrl: "https://www.facebook.com/profile.php?id=61589765864003",
        // Search results show about 60 characters of a title and 155 of a description: what it is and
        // where first, the brand last.
        MetaTitle: "WASH ME Self-Service Car Wash in Jordan | Cloud Route Tech",
        MetaTitleAr: "اغسلني | غسيل سيارات ذاتي الخدمة في الأردن – مسار السحاب",
        MetaDescription: "Self-service car wash machines made in Jordan for fuel and EV charging stations. Wash your car 24/7, or add WASH ME to your station with no purchase cost.",
        MetaDescriptionAr: "ماكينات غسيل سيارات ذاتية الخدمة بصناعة أردنية لمحطات الوقود والشحن الكهربائي. اغسل سيارتك على مدار الساعة، أو أضف اغسلني لمحطتك دون تكلفة شراء.");

    /// <summary>Finds a text by key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The entry, or null for an unknown key.</returns>
    public static SiteTextEntry? FindText(string key) => Index.Texts.GetValueOrDefault(key);

    /// <summary>Finds a list by key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The definition, or null for an unknown key.</returns>
    public static SiteListDefinition? FindList(string key) => Index.Lists.GetValueOrDefault(key);

    /// <summary>Finds a section by key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The definition, or null for an unknown key.</returns>
    public static SiteSectionDefinition? FindSection(string key) => Array.Find(SectionEntries, section => section.Key == key);

    /// <summary>Finds an image slot.</summary>
    /// <param name="slot">The slot name.</param>
    /// <returns>The definition, or null for an unknown slot.</returns>
    public static SiteImageSlotDefinition? FindImageSlot(string slot) => Array.Find(ImageSlotEntries, entry => entry.Slot == slot);

    // A nested type, so its fields initialise on first use - after every partial file's arrays.
    // Static initialisers across partial files run in no defined order.
    private static class Index
    {
        public static readonly FrozenDictionary<string, SiteTextEntry> Texts =
            TextEntries.ToFrozenDictionary(entry => entry.Key, StringComparer.Ordinal);

        public static readonly FrozenDictionary<string, SiteListDefinition> Lists =
            ListEntries.ToFrozenDictionary(entry => entry.Key, StringComparer.Ordinal);
    }
}

/// <summary>The template's contact details and page wording.</summary>
/// <param name="PhoneE164">The phone in international form.</param>
/// <param name="PhoneDisplay">The phone as written locally.</param>
/// <param name="PhoneDisplayIntl">The phone as written internationally.</param>
/// <param name="Email">The e-mail address (a placeholder in the template).</param>
/// <param name="FacebookUrl">The Facebook page.</param>
/// <param name="MetaTitle">The English page title.</param>
/// <param name="MetaTitleAr">The Arabic page title.</param>
/// <param name="MetaDescription">The English page description.</param>
/// <param name="MetaDescriptionAr">The Arabic page description.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteSettingsSeed(
    string PhoneE164, string PhoneDisplay, string PhoneDisplayIntl, string Email, string FacebookUrl,
    string MetaTitle, string MetaTitleAr, string MetaDescription, string MetaDescriptionAr);
