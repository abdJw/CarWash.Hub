using System.Globalization;
using CarWash.Hub.Web.Formatting;

namespace CarWash.Hub.UnitTests.Dashboard;

/// <summary>
/// The report range picker's rules: what each quick range means, how a range steps back and
/// forward, the calendar's weeks, and how two clicks make a range.
/// </summary>
public class DateRangesTests
{
    // A Wednesday; with Saturday-first weeks, its week began on Saturday 12 December.
    private static readonly DateOnly Today = new(2026, 12, 16);
    private const DayOfWeek Saturday = DayOfWeek.Saturday;
    private const int MaxSpan = 1096;

    private static DateSpan Span(int fromYear, int fromMonth, int fromDay, int toYear, int toMonth, int toDay) =>
        new(new DateOnly(fromYear, fromMonth, fromDay), new DateOnly(toYear, toMonth, toDay));

    public static TheoryData<RangePreset, DateSpan> PresetRanges => new()
    {
        { RangePreset.Today, Span(2026, 12, 16, 2026, 12, 16) },
        { RangePreset.Yesterday, Span(2026, 12, 15, 2026, 12, 15) },
        { RangePreset.ThisWeek, Span(2026, 12, 12, 2026, 12, 16) },
        { RangePreset.LastWeek, Span(2026, 12, 5, 2026, 12, 11) },
        { RangePreset.Last7Days, Span(2026, 12, 10, 2026, 12, 16) },
        { RangePreset.ThisMonth, Span(2026, 12, 1, 2026, 12, 16) },
        { RangePreset.LastMonth, Span(2026, 11, 1, 2026, 11, 30) },
        { RangePreset.Last30Days, Span(2026, 11, 17, 2026, 12, 16) },
        { RangePreset.Last90Days, Span(2026, 9, 18, 2026, 12, 16) },
        { RangePreset.ThisYear, Span(2026, 1, 1, 2026, 12, 16) },
        { RangePreset.LastYear, Span(2025, 1, 1, 2025, 12, 31) },
    };

    [Theory]
    [MemberData(nameof(PresetRanges))]
    public void Each_quick_range_ends_today_at_the_latest(RangePreset preset, DateSpan expected)
    {
        DateRanges.Resolve(preset, Today, Saturday).ShouldBe(expected);
        DateRanges.Match(expected, Today, Saturday).ShouldBe(preset);
    }

    [Fact]
    public void Days_that_match_no_quick_range_are_custom() =>
        DateRanges.Match(Span(2026, 12, 2, 2026, 12, 4), Today, Saturday).ShouldBe(RangePreset.Custom);

    [Fact]
    public void Two_days_are_put_in_order_kept_to_today_and_cut_to_the_longest_span()
    {
        DateRanges.Normalize(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 2), Today, MaxSpan).ShouldBe(Span(2026, 12, 2, 2026, 12, 10));
        DateRanges.Normalize(new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 5), Today, MaxSpan).ShouldBe(Span(2026, 12, 10, 2026, 12, 16));
        DateRanges.Normalize(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 5), Today, MaxSpan).ShouldBe(Span(2026, 12, 16, 2026, 12, 16));

        var cut = DateRanges.Normalize(new DateOnly(2020, 1, 1), new DateOnly(2026, 12, 1), Today, MaxSpan);
        cut.To.ShouldBe(new DateOnly(2026, 12, 1));
        cut.Days.ShouldBe(MaxSpan + 1);
    }

    public static TheoryData<DateSpan, int, DateSpan?> Steps => new()
    {
        // The month so far steps back to the whole month before, and forward again to today.
        { Span(2026, 12, 1, 2026, 12, 16), -1, Span(2026, 11, 1, 2026, 11, 30) },
        { Span(2026, 11, 1, 2026, 11, 30), 1, Span(2026, 12, 1, 2026, 12, 16) },
        { Span(2026, 12, 1, 2026, 12, 16), 1, null },
        { Span(2026, 1, 1, 2026, 2, 28), -1, Span(2025, 11, 1, 2025, 12, 31) },
        // Whole weeks by weeks, the week so far included.
        { Span(2026, 12, 5, 2026, 12, 11), -1, Span(2026, 11, 28, 2026, 12, 4) },
        { Span(2026, 12, 5, 2026, 12, 11), 1, Span(2026, 12, 12, 2026, 12, 16) },
        { Span(2026, 12, 12, 2026, 12, 16), -1, Span(2026, 12, 5, 2026, 12, 11) },
        // Whole years by years, the year so far included.
        { Span(2026, 1, 1, 2026, 12, 16), -1, Span(2025, 1, 1, 2025, 12, 31) },
        { Span(2025, 1, 1, 2025, 12, 31), 1, Span(2026, 1, 1, 2026, 12, 16) },
        // Anything else by its own length.
        { Span(2026, 12, 2, 2026, 12, 4), -1, Span(2026, 11, 29, 2026, 12, 1) },
        { Span(2026, 12, 16, 2026, 12, 16), -1, Span(2026, 12, 15, 2026, 12, 15) },
        { Span(2026, 11, 17, 2026, 12, 16), -1, Span(2026, 10, 18, 2026, 11, 16) },
    };

    [Theory]
    [MemberData(nameof(Steps))]
    public void A_range_steps_by_its_own_kind_of_period(DateSpan span, int direction, DateSpan? expected) =>
        DateRanges.Step(span, direction, Today, Saturday, MaxSpan).ShouldBe(expected);

    [Fact]
    public void A_month_is_drawn_as_six_weeks_from_the_first_day_of_the_week()
    {
        var grid = DateRanges.MonthGrid(2026, 12, Saturday);

        // 1 December 2026 is a Tuesday: the grid opens on Saturday 28 November.
        grid.Count.ShouldBe(42);
        grid[0].ShouldBe(new DateOnly(2026, 11, 28));
        grid[^1].ShouldBe(new DateOnly(2027, 1, 8));
        grid.Zip(grid.Skip(1)).ShouldAllBe(pair => pair.Second.DayNumber == pair.First.DayNumber + 1);
        DateRanges.WeekDays(Saturday).ShouldBe([DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday]);
    }

    [Fact]
    public void Two_clicks_make_a_range_whichever_comes_first()
    {
        var selection = new RangeSelection(Span(2026, 12, 1, 2026, 12, 16));

        selection.Click(new DateOnly(2026, 12, 10));
        selection.IsPending.ShouldBeTrue();
        selection.StateOf(new DateOnly(2026, 12, 10)).ShouldBe(DayState.Single);

        selection.Click(new DateOnly(2026, 12, 5));
        selection.IsPending.ShouldBeFalse();
        selection.Span.ShouldBe(Span(2026, 12, 5, 2026, 12, 10));
        selection.StateOf(new DateOnly(2026, 12, 5)).ShouldBe(DayState.Start);
        selection.StateOf(new DateOnly(2026, 12, 7)).ShouldBe(DayState.InRange);
        selection.StateOf(new DateOnly(2026, 12, 10)).ShouldBe(DayState.End);
        selection.StateOf(new DateOnly(2026, 12, 11)).ShouldBe(DayState.None);
    }

    [Fact]
    public void Days_after_today_or_too_far_from_the_first_click_cannot_be_chosen()
    {
        var selection = new RangeSelection(Span(2026, 12, 1, 2026, 12, 16));
        selection.IsDisabled(new DateOnly(2026, 12, 17), Today, MaxSpan).ShouldBeTrue();
        selection.IsDisabled(new DateOnly(2020, 1, 1), Today, MaxSpan).ShouldBeFalse();

        selection.Click(new DateOnly(2026, 12, 10));
        selection.IsDisabled(new DateOnly(2026, 12, 10).AddDays(-MaxSpan), Today, MaxSpan).ShouldBeFalse();
        selection.IsDisabled(new DateOnly(2026, 12, 10).AddDays(-MaxSpan - 1), Today, MaxSpan).ShouldBeTrue();
    }

    [Theory]
    [InlineData(2026, 12, 19, 2026, 12, 19, "19 Dec 2026")]
    [InlineData(2026, 12, 1, 2026, 12, 19, "1–19 Dec 2026")]
    [InlineData(2026, 11, 1, 2026, 12, 19, "1 Nov – 19 Dec 2026")]
    [InlineData(2025, 12, 1, 2026, 12, 19, "1 Dec 2025 – 19 Dec 2026")]
    public void A_range_is_labelled_as_compactly_as_reads_clearly(int fy, int fm, int fd, int ty, int tm, int td, string expected)
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        try
        {
            DashboardFormat.DateRange(new DateOnly(fy, fm, fd), new DateOnly(ty, tm, td)).ShouldBe(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
