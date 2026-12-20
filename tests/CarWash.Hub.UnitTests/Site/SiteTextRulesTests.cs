using CarWash.Hub.Application.Features.Site;

namespace CarWash.Hub.UnitTests.Site;

/// <summary>How visitor and admin text is cleaned, and how phone numbers are read.</summary>
public sealed class SiteTextRulesTests
{
    [Theory]
    [InlineData("079 038 3666", "962790383666")]
    [InlineData("+962 79 038 3666", "962790383666")]
    [InlineData("00962790383666", "962790383666")]
    [InlineData("٠٧٩٠٣٨٣٦٦٦", "962790383666")]
    public void A_phone_number_is_read_the_same_however_it_is_written(string typed, string digits) =>
        SiteTextRules.PhoneDigits(typed).ShouldBe(digits);

    [Theory]
    [InlineData("0790383666", true)]
    [InlineData("+962 (79) 038-3666", true)]
    [InlineData("12", false)]
    [InlineData("call me maybe", false)]
    [InlineData("0790383666<script>", false)]
    public void Only_plausible_phone_numbers_pass(string typed, bool valid) => SiteTextRules.IsPhone(typed).ShouldBe(valid);

    [Fact]
    public void Bidi_overrides_and_controls_are_removed_but_line_breaks_kept()
    {
        SiteTextRules.Clean(" سطر\u202E أول\r\nسطر\u0007 ثانٍ ").ShouldBe("سطر أول\nسطر ثانٍ");
        SiteTextRules.CleanVisitorText("اسم\u2066 مخفي\u2069\n", keepLineBreaks: false).ShouldBe("اسم مخفي");
        SiteTextRules.CleanOptional("   ").ShouldBeNull();
    }

    [Fact]
    public void Links_are_counted_and_only_https_counts_as_a_link_setting()
    {
        SiteTextRules.LinkCount("see http://a.example and www.b.example").ShouldBe(2);
        SiteTextRules.IsHttpsUrl("https://www.facebook.com/page").ShouldBeTrue();
        SiteTextRules.IsHttpsUrl("http://www.facebook.com/page").ShouldBeFalse();
        SiteTextRules.IsHttpsUrl("javascript:alert(1)").ShouldBeFalse();
        SiteTextRules.FileName(@"C:\fakepath\..\photo.jpg").ShouldBe("photo.jpg");
    }
}
