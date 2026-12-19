using MudBlazor;

namespace CarWash.Hub.Web.Theming;

/// <summary>
/// The dashboard's MudBlazor theme, in the Cloud Route Tech colours: a navy shell around light
/// content, so the data stays the loudest thing on the page.
/// </summary>
/// <remarks>
/// Layer: Web.
/// <para>
/// The app bar and side menu are the brand's navy (<see cref="BrandColors"/>); the content sits on
/// cool white surfaces with a navy primary, or, in the dark theme, on the banner's night navy with a
/// sky-blue primary. The chart colours keep their contrast on both (the dark surface has about the
/// luminance of the earlier dark grey). The status colours are the reserved good / warning / critical
/// steps, used only for states and always with an icon and a label, never for a service.
/// </para>
/// <para>
/// One typeface for everything, Arabic included: Cairo, served from this site (the content-security
/// policy allows no font origin but our own), with the system sans as the fallback while it loads.
/// </para>
/// </remarks>
public static class DashboardTheme
{
    private static readonly string[] FontStack = ["Cairo", "system-ui", "-apple-system", "Segoe UI", "Roboto", "Noto Sans Arabic", "Tahoma", "sans-serif"];

    /// <summary>Gets the theme.</summary>
    public static MudTheme Theme { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = BrandColors.Navy,
            PrimaryContrastText = "#ffffff",
            Secondary = "#4a5b75",
            Tertiary = BrandColors.Sky,
            Background = "#f2f5fa",
            Surface = "#ffffff",
            AppbarBackground = BrandColors.Shell,
            AppbarText = "#ffffff",
            DrawerBackground = BrandColors.Shell,
            DrawerText = "#ffffffdb",
            DrawerIcon = "#ffffffa8",
            TextPrimary = "#0b1b33",
            TextSecondary = "#4a5b75",
            TextDisabled = "#94a3b8",
            ActionDefault = "#4a5b75",
            Divider = "#e1e7f0",
            DividerLight = "#e1e7f0",
            LinesDefault = "#e1e7f0",
            LinesInputs = "#c5d0df",
            TableLines = "#e1e7f0",
            Success = "#0ca30c",
            Warning = "#fab219",
            WarningContrastText = "#0b0b0b",
            Error = "#d03b3b",
            Info = "#0277b5",
        },
        PaletteDark = new PaletteDark
        {
            Primary = BrandColors.Sky,
            PrimaryContrastText = BrandColors.Night,
            Secondary = "#9fb2cf",
            Tertiary = "#4cc6f4",
            Background = "#06132e",
            Surface = "#0c1f45",
            AppbarBackground = BrandColors.ShellDark,
            AppbarText = "#ffffff",
            DrawerBackground = BrandColors.ShellDark,
            DrawerText = "#ffffffdb",
            DrawerIcon = "#ffffffa8",
            TextPrimary = "#eaf1fb",
            TextSecondary = "#9fb2cf",
            TextDisabled = "#5f7396",
            ActionDefault = "#9fb2cf",
            Divider = "#1b3264",
            DividerLight = "#1b3264",
            LinesDefault = "#1b3264",
            LinesInputs = "#2b4478",
            TableLines = "#1b3264",
            Success = "#0ca30c",
            Warning = "#fab219",
            WarningContrastText = "#0b0b0b",
            Error = "#d03b3b",
            Info = "#4cc6f4",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = FontStack },
            H1 = new H1Typography { FontFamily = FontStack },
            H2 = new H2Typography { FontFamily = FontStack },
            H3 = new H3Typography { FontFamily = FontStack },
            H4 = new H4Typography { FontFamily = FontStack },
            H5 = new H5Typography { FontFamily = FontStack },
            H6 = new H6Typography { FontFamily = FontStack },
            // Normal letter spacing: any tracking pulls joined Arabic letters apart.
            Button = new ButtonTypography { FontFamily = FontStack, TextTransform = "none", LetterSpacing = "normal", FontWeight = "600" },
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "12px",
            AppbarHeight = "60px",
        },
    };
}
