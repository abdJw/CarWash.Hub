using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;
using CarWash.Hub.Application.Features.Site.Catalog;

namespace CarWash.Hub.Application.Features.Site.Rendering;

/// <summary>
/// The home page's schema.org description (JSON-LD), for search engines and AI assistants: the
/// company, the site, the page, the WASH ME service with its prices, every open station as a car
/// wash with its place, and the questions and answers.
/// </summary>
/// <remarks>
/// Layer: Application. Pure: built from the same <see cref="SitePageView"/> the page renders, so it
/// never says anything the page does not. Text is in the page's language; the company and site
/// names are the same on both pages (English name, Arabic as the alternate), so both pages describe
/// one company. The JSON is written for a <c>&lt;script type="application/ld+json"&gt;</c> block:
/// Arabic stays readable, while <c>&lt;</c>, <c>&gt;</c> and <c>&amp;</c> are escaped, so no text can
/// close the block early.
/// </remarks>
public static class SiteStructuredData
{
    /// <summary>The square logo for search engines: the app icon (the CMS logo is white, for a dark header).</summary>
    public const string LogoPath = "/icon-512.png";

    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = false,
    };

    /// <summary>Builds the JSON-LD for the home page.</summary>
    /// <param name="page">The page, in its language.</param>
    /// <param name="origin">The site's origin, for example <c>https://cloudroute-jo.com</c>.</param>
    /// <param name="canonicalUrl">The page's canonical address.</param>
    /// <param name="modified">When the live version was published, if known.</param>
    /// <returns>The JSON text.</returns>
    public static string Build(SitePageView page, string origin, string canonicalUrl, DateTimeOffset? modified)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentException.ThrowIfNullOrWhiteSpace(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalUrl);

        origin = origin.TrimEnd('/');
        var ids = new Ids(origin, canonicalUrl);
        var graph = new JsonArray
        {
            Organization(page, origin, ids),
            WebSite(page, origin, ids),
            WebPage(page, origin, canonicalUrl, modified, ids),
            Service(page, origin, ids),
        };

        foreach (var station in Stations(page, origin, ids))
        {
            graph.Add(station);
        }

        if (page.Shows(SiteCatalog.FaqSection))
        {
            graph.Add(FaqPage(page, ids));
        }

        var document = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = graph,
        };

        return document.ToJsonString(Options);
    }

    /// <summary>Whether an e-mail address is the template's placeholder, which must never be published as fact.</summary>
    /// <param name="email">The address.</param>
    /// <returns>True for an empty or example address.</returns>
    public static bool IsPlaceholderEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) || email.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a text is still a template placeholder such as <c>[Location]</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True for empty or bracketed text.</returns>
    public static bool IsPlaceholder(string? text) =>
        string.IsNullOrWhiteSpace(text) || text.TrimStart().StartsWith('[');

    private static JsonObject Organization(SitePageView page, string origin, Ids ids)
    {
        var settings = page.Settings;
        var organization = new JsonObject
        {
            ["@type"] = "Organization",
            ["@id"] = ids.Organization,
            ["name"] = page.TextIn("footer.name", arabic: false),
            ["alternateName"] = page.TextIn("footer.name", arabic: true),
            ["url"] = origin + "/",
            ["logo"] = new JsonObject
            {
                ["@type"] = "ImageObject",
                ["url"] = origin + LogoPath,
                ["width"] = 512,
                ["height"] = 512,
            },
            ["description"] = page.T("hero.sub"),
            ["telephone"] = settings.PhoneE164,
            ["address"] = new JsonObject { ["@type"] = "PostalAddress", ["addressCountry"] = "JO" },
            ["areaServed"] = Jordan(page),
            ["brand"] = Brand(page),
        };

        var image = page.ShareImage;
        if (image is not null)
        {
            organization["image"] = origin + image.Url;
        }

        if (!IsPlaceholderEmail(settings.Email))
        {
            organization["email"] = settings.Email;
        }

        if (!string.IsNullOrWhiteSpace(settings.FacebookUrl))
        {
            organization["sameAs"] = new JsonArray { settings.FacebookUrl };
        }

        var contact = new JsonObject
        {
            ["@type"] = "ContactPoint",
            ["contactType"] = "customer service",
            ["telephone"] = settings.PhoneE164,
            ["areaServed"] = "JO",
            ["availableLanguage"] = new JsonArray { "ar", "en" },
        };
        if (!IsPlaceholderEmail(settings.Email))
        {
            contact["email"] = settings.Email;
        }

        organization["contactPoint"] = new JsonArray { contact };
        return organization;
    }

    private static JsonObject WebSite(SitePageView page, string origin, Ids ids) => new()
    {
        ["@type"] = "WebSite",
        ["@id"] = ids.WebSite,
        ["url"] = origin + "/",
        ["name"] = page.TextIn("footer.name", arabic: false),
        ["alternateName"] = page.TextIn("footer.name", arabic: true),
        ["inLanguage"] = new JsonArray { SiteCatalog.Arabic, SiteCatalog.English },
        ["publisher"] = Ref(ids.Organization),
    };

    private static JsonObject WebPage(SitePageView page, string origin, string canonicalUrl, DateTimeOffset? modified, Ids ids)
    {
        var webPage = new JsonObject
        {
            ["@type"] = "WebPage",
            ["@id"] = ids.WebPage,
            ["url"] = canonicalUrl,
            ["name"] = page.MetaTitle,
            ["description"] = page.MetaDescription,
            ["inLanguage"] = page.Lang,
            ["isPartOf"] = Ref(ids.WebSite),
            ["about"] = Ref(ids.Organization),
        };

        var image = page.ShareImage;
        if (image is not null)
        {
            webPage["primaryImageOfPage"] = new JsonObject
            {
                ["@type"] = "ImageObject",
                ["url"] = origin + image.Url,
                ["width"] = image.Width,
                ["height"] = image.Height,
            };
        }

        if (modified is { } when)
        {
            webPage["dateModified"] = when.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        return webPage;
    }

    private static JsonObject Service(SitePageView page, string origin, Ids ids)
    {
        var service = new JsonObject
        {
            ["@type"] = "Service",
            ["@id"] = ids.Service,
            ["name"] = $"{page.TextIn("washme.titleLatin", arabic: false)} · {page.TextIn("washme.title", arabic: true)}",
            ["serviceType"] = page.IsArabic ? "غسيل سيارات ذاتي الخدمة" : "Self-service car wash",
            ["description"] = page.T("washme.desc"),
            ["provider"] = Ref(ids.Organization),
            ["brand"] = Brand(page),
            ["areaServed"] = Jordan(page),
        };

        var machine = page.Image("machine");
        if (machine is not null)
        {
            service["image"] = origin + machine.Url;
        }

        var offers = new JsonArray();
        foreach (var (name, price) in Prices(page))
        {
            offers.Add(new JsonObject
            {
                ["@type"] = "Offer",
                ["name"] = name,
                ["price"] = SitePageView.Inv(price),
                ["priceCurrency"] = "JOD",
            });
        }

        if (offers.Count > 0)
        {
            service["offers"] = offers;
        }

        return service;
    }

    private static IEnumerable<JsonObject> Stations(SitePageView page, string origin, Ids ids)
    {
        var brand = page.IsArabic ? page.TextIn("washme.title", arabic: true) : page.TextIn("washme.titleLatin", arabic: false);
        var byId = page.Snapshot.Locations.ToDictionary(l => l.Id);
        var prices = Prices(page).Select(p => p.Price).ToList();
        var machine = page.Image("machine");

        foreach (var view in page.Locations.Where(l => !l.IsSoon && !IsPlaceholder(l.Name)))
        {
            var location = byId[view.Id];
            var address = new JsonObject { ["@type"] = "PostalAddress", ["addressCountry"] = "JO" };
            if (!IsPlaceholder(view.Area))
            {
                address["streetAddress"] = view.Area;
            }

            if (location.GovernorateId is not null && !IsPlaceholder(view.CityName))
            {
                address["addressLocality"] = view.CityName;
                address["addressRegion"] = view.CityName;
            }

            var station = new JsonObject
            {
                ["@type"] = "AutoWash",
                ["@id"] = ids.Station(view.Id),
                ["name"] = $"{brand} – {view.Name}",
                ["address"] = address,
                ["hasMap"] = view.Href,
                ["telephone"] = page.Settings.PhoneE164,
                ["brand"] = Brand(page),
                ["parentOrganization"] = Ref(ids.Organization),
            };

            if (location.Latitude is { } latitude && location.Longitude is { } longitude)
            {
                station["geo"] = new JsonObject
                {
                    ["@type"] = "GeoCoordinates",
                    ["latitude"] = latitude,
                    ["longitude"] = longitude,
                };
            }

            // No hours of its own means the default: open around the clock.
            var hours = page.IsArabic ? location.HoursAr : location.Hours;
            if (string.IsNullOrWhiteSpace(hours))
            {
                station["openingHours"] = "Mo-Su 00:00-23:59";
            }
            else
            {
                station["description"] = $"{page.T("stations.hours")}: {hours}";
            }

            if (prices.Count > 0)
            {
                var low = SitePageView.Inv(prices.Min());
                var high = SitePageView.Inv(prices.Max());
                station["priceRange"] = low == high ? $"{low} JOD" : $"{low}–{high} JOD";
            }

            if (machine is not null)
            {
                station["image"] = origin + machine.Url;
            }

            yield return station;
        }
    }

    private static JsonObject FaqPage(SitePageView page, Ids ids)
    {
        var questions = new JsonArray();
        foreach (var item in page.Faq)
        {
            questions.Add(new JsonObject
            {
                ["@type"] = "Question",
                ["name"] = item.Question,
                ["acceptedAnswer"] = new JsonObject { ["@type"] = "Answer", ["text"] = item.Answer },
            });
        }

        return new JsonObject
        {
            ["@type"] = "FAQPage",
            ["@id"] = ids.Faq,
            ["inLanguage"] = page.Lang,
            ["isPartOf"] = Ref(ids.WebPage),
            ["mainEntity"] = questions,
        };
    }

    /// <summary>The price list's entries whose price reads as a number.</summary>
    private static IEnumerable<(string Name, decimal Price)> Prices(SitePageView page) =>
        page.List("washme.prices")
            .Select(item => (item.Title, Ok: decimal.TryParse(item.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var price), Price: price))
            .Where(entry => entry.Ok && entry.Price >= 0)
            .Select(entry => (entry.Title, entry.Price));

    private static JsonObject Brand(SitePageView page) => new()
    {
        ["@type"] = "Brand",
        ["name"] = page.TextIn("washme.titleLatin", arabic: false),
        ["alternateName"] = page.TextIn("washme.title", arabic: true),
    };

    private static JsonObject Jordan(SitePageView page) => new()
    {
        ["@type"] = "Country",
        ["name"] = page.IsArabic ? "الأردن" : "Jordan",
    };

    private static JsonObject Ref(string id) => new() { ["@id"] = id };

    /// <summary>The graph's node identifiers: stable, so both pages point at the same company and site.</summary>
    private sealed record Ids(string Origin, string CanonicalUrl)
    {
        public string Organization => Origin + "/#organization";

        public string WebSite => Origin + "/#website";

        public string Service => Origin + "/#washme";

        public string WebPage => CanonicalUrl + "#webpage";

        public string Faq => CanonicalUrl + "#faq";

        public string Station(Guid id) => Origin + "/#station-" + id.ToString("N", CultureInfo.InvariantCulture);
    }
}
