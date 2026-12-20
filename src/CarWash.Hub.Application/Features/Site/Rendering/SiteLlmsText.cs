using System.Globalization;
using System.Text;
using CarWash.Hub.Application.Features.Site.Catalog;

namespace CarWash.Hub.Application.Features.Site.Rendering;

/// <summary>
/// The site as one plain markdown document (<c>/llms.txt</c>, after llmstxt.org): what the company
/// does, the WASH ME machine and its prices, every station with its directions link, the partnership,
/// the questions and answers and how to get in touch - in English, then in Arabic.
/// </summary>
/// <remarks>
/// Layer: Application. Pure, and built through <see cref="SitePageView"/> from the live version, so it
/// always says what the page says and never more. AI assistants read it as a clean digest of the page;
/// placeholders such as <c>[Location]</c> and the template's example e-mail address are left out.
/// </remarks>
public static class SiteLlmsText
{
    /// <summary>Builds the document.</summary>
    /// <param name="snapshot">The live content.</param>
    /// <param name="origin">The site's origin, for example <c>https://cloudroute-jo.com</c>.</param>
    /// <param name="publishedAt">When the live version was published, if known.</param>
    /// <returns>The markdown text.</returns>
    public static string Build(SiteContentSnapshot snapshot, string origin, DateTimeOffset? publishedAt)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(origin);
        origin = origin.TrimEnd('/');

        var english = new SitePageView(snapshot, SiteCatalog.English, id => "/media/" + id.ToString("D", CultureInfo.InvariantCulture));
        var arabic = new SitePageView(snapshot, SiteCatalog.Arabic, id => "/media/" + id.ToString("D", CultureInfo.InvariantCulture));
        var text = new StringBuilder();

        text.Append("# ").Append(english.TextIn("footer.name", arabic: false)).Append(" (").Append(english.TextIn("footer.name", arabic: true)).Append(")\n\n");
        text.Append("> ").Append(OneLine(english.MetaDescription)).Append("\n\n");
        text.Append(english.T("hero.sub")).Append("\n\n");
        text.Append("- Website, Arabic (default): ").Append(origin).Append("/\n");
        text.Append("- Website, English: ").Append(origin).Append("/en\n");
        if (publishedAt is { } when)
        {
            text.Append("- Last updated: ").Append(when.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\n');
        }

        text.Append('\n');
        Write(text, english, origin, Words.English);
        text.Append("---\n\n## بالعربية\n\n");
        text.Append("> ").Append(OneLine(arabic.MetaDescription)).Append("\n\n");
        Write(text, arabic, origin, Words.Arabic);
        return text.ToString();
    }

    private static void Write(StringBuilder text, SitePageView page, string origin, Words words)
    {
        var home = origin + (page.IsArabic ? "/" : "/en");
        var level = page.IsArabic ? "###" : "##";

        if (page.Shows("about"))
        {
            text.Append(level).Append(' ').Append(page.T("about.kicker")).Append("\n\n");
            text.Append(page.T("about.body")).Append("\n\n");
            text.Append("- ").Append(page.T("about.visionTitle")).Append(": ").Append(OneLine(page.T("about.vision"))).Append('\n');
            text.Append("- ").Append(page.T("about.missionTitle")).Append(": ").Append(OneLine(page.T("about.mission"))).Append('\n');
            text.Append("- ").Append(page.T("about.valuesTitle")).Append(": ").Append(string.Join(words.ListSeparator, page.List("about.values").Select(v => v.Title))).Append("\n\n");
        }

        if (page.Shows("washme"))
        {
            text.Append(level).Append(' ').Append(page.T("washme.titleLatin")).Append(" · ").Append(page.T("washme.title")).Append(" — ").Append(words.Machine).Append("\n\n");
            text.Append(page.T("washme.desc")).Append("\n\n");
            Bullets(text, words.Features, page.List("washme.features").Select(f => f.Title));
            text.Append(page.T("washme.stepsTitle")).Append(":\n");
            var number = 1;
            foreach (var step in page.Steps)
            {
                text.Append(number++.ToString(CultureInfo.InvariantCulture)).Append(". ").Append(step.Label);
                if (!string.IsNullOrWhiteSpace(step.Description))
                {
                    text.Append(" — ").Append(step.Description);
                }

                text.Append('\n');
            }

            text.Append('\n');
            Bullets(text, page.T("washme.pricesTitle"), page.List("washme.prices")
                .Where(p => !string.IsNullOrWhiteSpace(p.Value))
                .Select(p => $"{p.Title}: {p.Value} {page.T("washme.currency")}"));
        }

        if (page.Shows("system"))
        {
            text.Append(level).Append(' ').Append(page.T("system.kicker")).Append("\n\n");
            text.Append(page.T("system.body")).Append("\n\n");
            Bullets(text, null, page.List("system.items").Select(i => i.Title));
        }

        if (page.Shows("stations"))
        {
            text.Append(level).Append(' ').Append(page.T("stations.kicker")).Append("\n\n");
            text.Append(page.T("stations.sub")).Append("\n\n");
            foreach (var station in page.Locations.Where(l => !SiteStructuredData.IsPlaceholder(l.Name)))
            {
                text.Append("- ").Append(station.Name);
                var place = string.Join(words.ListSeparator, new[] { station.Area, station.CityName }.Where(p => !SiteStructuredData.IsPlaceholder(p)));
                if (place.Length > 0)
                {
                    text.Append(" — ").Append(place);
                }

                text.Append(" — ").Append(station.StatusLabel);
                if (!station.IsSoon)
                {
                    text.Append(" — ").Append(station.Info).Append(" — [").Append(page.T("stations.directions")).Append("](").Append(station.Href).Append(')');
                }

                text.Append('\n');
            }

            text.Append('\n');
        }

        if (page.Shows("partners"))
        {
            text.Append(level).Append(' ').Append(page.T("partners.kicker")).Append("\n\n");
            text.Append(page.T("partners.title")).Append(' ').Append(page.T("partners.body")).Append("\n\n");
            Bullets(text, page.T("partners.sectorsTitle"), page.List("partners.sectors").Select(s => s.Title));
            Bullets(text, page.T("partners.providesTitle"), page.List("partners.provides").Select(s => s.Title));
            Bullets(text, page.T("partners.requiresTitle"), page.List("partners.requires").Select(s => s.Title));
            text.Append(page.T("partners.optionsTitle")).Append(":\n");
            foreach (var option in page.Options)
            {
                text.Append("- ").Append(option.Title).Append(" (").Append(option.Ratio).Append("): ").Append(string.Join(' ', option.Points)).Append('\n');
            }

            text.Append('\n').Append(OneLine(page.T("partners.exampleNote"))).Append("\n\n");
        }

        if (page.Shows(SiteCatalog.FaqSection))
        {
            text.Append(level).Append(' ').Append(page.T("faq.kicker")).Append("\n\n");
            foreach (var item in page.Faq)
            {
                text.Append(level).Append("# ").Append(OneLine(item.Question)).Append("\n\n").Append(item.Answer).Append("\n\n");
            }
        }

        text.Append(level).Append(' ').Append(page.T("contact.kicker")).Append("\n\n");
        text.Append(page.T("contact.body")).Append("\n\n");
        text.Append("- ").Append(words.Phone).Append(": ").Append(page.Settings.PhoneDisplayIntl).Append('\n');
        if (!SiteStructuredData.IsPlaceholderEmail(page.Settings.Email))
        {
            text.Append("- ").Append(words.Email).Append(": ").Append(page.Settings.Email).Append('\n');
        }

        if (!string.IsNullOrWhiteSpace(page.Settings.FacebookUrl))
        {
            text.Append("- Facebook: ").Append(page.Settings.FacebookUrl).Append('\n');
        }

        text.Append("- ").Append(words.Form).Append(": ").Append(home).Append("#contact\n\n");
    }

    private static void Bullets(StringBuilder text, string? title, IEnumerable<string> items)
    {
        var list = items.Where(i => !string.IsNullOrWhiteSpace(i)).ToList();
        if (list.Count == 0)
        {
            return;
        }

        if (title is not null)
        {
            text.Append(title).Append(":\n");
        }

        foreach (var item in list)
        {
            text.Append("- ").Append(item).Append('\n');
        }

        text.Append('\n');
    }

    private static string OneLine(string value) => string.Join(' ', value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>The few labels the page itself has no text for.</summary>
    private sealed record Words(string Machine, string Features, string Phone, string Email, string Form, string ListSeparator)
    {
        public static readonly Words English = new("self-service car wash machine", "Features", "Phone", "E-mail", "Contact form", ", ");

        public static readonly Words Arabic = new("ماكينة غسيل سيارات ذاتية الخدمة", "المزايا", "الهاتف", "البريد الإلكتروني", "نموذج التواصل", "، ");
    }
}
