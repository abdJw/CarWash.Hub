using System.Reflection;
using System.Text.RegularExpressions;
using CarWash.Hub.Web;
using CarWash.Hub.Web.Theming;

namespace CarWash.Hub.UnitTests.Dashboard;

/// <summary>
/// The brand colours are written twice - <see cref="BrandColors"/> for the MudBlazor theme and the
/// <c>--brand-*</c> custom properties in <c>dashboard.css</c> - and the two must not drift apart.
/// </summary>
public partial class BrandPaletteTests
{
    [GeneratedRegex(@"--brand-(?<name>[a-z-]+)\s*:\s*(?<value>#[0-9a-fA-F]{6})\s*;")]
    private static partial Regex BrandProperty();

    private static string StyleSheet()
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(typeof(DashboardResource).Assembly.Location)!);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
        {
            directory = directory.Parent;
        }

        Assert.SkipWhen(directory is null, "Could not locate the repository root from the test output directory.");
        return File.ReadAllText(Path.Combine(directory!.FullName, "src", "CarWash.Hub.Web", "wwwroot", "css", "dashboard.css"));
    }

    [Fact]
    public void The_style_sheet_and_the_theme_use_the_same_brand_colours()
    {
        var css = BrandProperty().Matches(StyleSheet())
            .ToDictionary(match => match.Groups["name"].Value.Replace("-", string.Empty, StringComparison.Ordinal), match => match.Groups["value"].Value, StringComparer.OrdinalIgnoreCase);

        var constants = typeof(BrandColors)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!, StringComparer.OrdinalIgnoreCase);

        constants.Keys.Select(name => name.ToUpperInvariant()).Order(StringComparer.Ordinal)
            .ShouldBe(css.Keys.Select(name => name.ToUpperInvariant()).Order(StringComparer.Ordinal));
        foreach (var (name, value) in constants)
        {
            css[name].ToUpperInvariant().ShouldBe(value.ToUpperInvariant(), $"--brand-{name} in dashboard.css");
        }
    }
}
