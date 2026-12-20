using CarWash.Hub.Site.Hosting;

namespace CarWash.Hub.Site.IntegrationTests;

/// <summary>Which spellings of the home page move to its one address (no database needed).</summary>
public sealed class SiteCanonicalPathRuleTests
{
    [Theory]
    [InlineData("/index", "/")]
    [InlineData("/Index", "/")]
    [InlineData("/INDEX/", "/")]
    [InlineData("//", "/")]
    [InlineData("/en/", "/en")]
    [InlineData("/EN", "/en")]
    [InlineData("/En/", "/en")]
    [InlineData("/en/index", "/en")]
    [InlineData("/en/Index/", "/en")]
    public void A_duplicate_moves_home(string path, string target) => SiteCanonicalPathRule.Target(path).ShouldBe(target);

    [Theory]
    [InlineData("/")]
    [InlineData("/en")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("/contact")]
    [InlineData("/en/contact")]
    [InlineData("/en/preview/abc")]
    [InlineData("/preview/abc")]
    [InlineData("/media/0b5c5a8e-0000-0000-0000-000000000000")]
    [InlineData("/indexes")]
    [InlineData("/english")]
    [InlineData("/llms.txt")]
    public void Everything_else_stays(string? path) => SiteCanonicalPathRule.Target(path).ShouldBeNull();
}
