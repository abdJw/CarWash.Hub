namespace CarWash.Hub.Web.Theming;

/// <summary>
/// The Cloud Route Tech brand colours, sampled from the company logo and banner.
/// </summary>
/// <remarks>
/// Layer: Web. The same values are the <c>--brand-*</c> custom properties at the top of
/// <c>wwwroot/css/dashboard.css</c>; <c>BrandPaletteTests</c> keeps the two equal. Gold belongs to the
/// shell only (the current page in the navigation, the avatar ring): it is too close to the reserved
/// warning colour to appear on content.
/// </remarks>
public static class BrandColors
{
    /// <summary>The logo's navy ("ROUTE TECH"): the primary colour on light surfaces.</summary>
    public const string Navy = "#053372";

    /// <summary>The app bar and side menu in the light theme.</summary>
    public const string Shell = "#071A3D";

    /// <summary>The app bar and side menu in the dark theme.</summary>
    public const string ShellDark = "#030B1F";

    /// <summary>The banner's night sky: the deepest navy, behind the sign-in card.</summary>
    public const string Night = "#04122F";

    /// <summary>The logo's sky blue ("CLOUD", the water): the primary colour on dark surfaces.</summary>
    public const string Sky = "#06B3F0";

    /// <summary>The logo's golden yellow (the car): the current page in the navigation.</summary>
    public const string Gold = "#F8C30B";
}
