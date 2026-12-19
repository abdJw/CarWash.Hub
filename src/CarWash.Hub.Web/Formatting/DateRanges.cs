using CarWash.Hub.Application.Features.Finance;

namespace CarWash.Hub.Web.Formatting;

/// <summary>The quick choices for a report's range of business days.</summary>
public enum RangePreset
{
    /// <summary>Today so far.</summary>
    Today,

    /// <summary>Yesterday.</summary>
    Yesterday,

    /// <summary>The week so far, from its first day.</summary>
    ThisWeek,

    /// <summary>The whole week before this one.</summary>
    LastWeek,

    /// <summary>The last seven days, today included.</summary>
    Last7Days,

    /// <summary>The month so far.</summary>
    ThisMonth,

    /// <summary>The whole month before this one.</summary>
    LastMonth,

    /// <summary>The last thirty days, today included.</summary>
    Last30Days,

    /// <summary>The last ninety days, today included.</summary>
    Last90Days,

    /// <summary>The year so far.</summary>
    ThisYear,

    /// <summary>The whole year before this one.</summary>
    LastYear,

    /// <summary>Any two days chosen by hand.</summary>
    Custom,
}

/// <summary>How a day looks in a range calendar.</summary>
public enum DayState
{
    /// <summary>Outside the range.</summary>
    None,

    /// <summary>The range's first day.</summary>
    Start,

    /// <summary>The range's last day.</summary>
    End,

    /// <summary>A one-day range, or the first click waiting for the second.</summary>
    Single,

    /// <summary>Between the first and the last day.</summary>
    InRange,
}

/// <summary>An inclusive range of business days.</summary>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
public readonly record struct DateSpan(DateOnly From, DateOnly To)
{
    /// <summary>Gets the number of days, both ends included.</summary>
    public int Days => To.DayNumber - From.DayNumber + 1;

    /// <summary>Tells whether a day is in the range.</summary>
    /// <param name="day">The day.</param>
    /// <returns>True from the first to the last day.</returns>
    public bool Contains(DateOnly day) => day >= From && day <= To;
}

/// <summary>A chosen range, and the preset it came from (or <see cref="RangePreset.Custom"/>).</summary>
/// <param name="Preset">The preset.</param>
/// <param name="Span">The days.</param>
public sealed record DateRangeChoice(RangePreset Preset, DateSpan Span);

/// <summary>
/// Report ranges: what each preset means on a given day, how a range steps backwards and forwards,
/// and the month grids a range calendar draws.
/// </summary>
/// <remarks>
/// Layer: Web. Pure: dates in, dates out, so the calendar's rules are tested without a browser.
/// Ranges never end after today, and are never longer than the report accepts.
/// </remarks>
public static class DateRanges
{
    /// <summary>Gets the presets in the order the picker lists them (not <see cref="RangePreset.Custom"/>).</summary>
    public static IReadOnlyList<RangePreset> Presets { get; } =
    [
        RangePreset.Today,
        RangePreset.Yesterday,
        RangePreset.ThisWeek,
        RangePreset.LastWeek,
        RangePreset.Last7Days,
        RangePreset.ThisMonth,
        RangePreset.LastMonth,
        RangePreset.Last30Days,
        RangePreset.Last90Days,
        RangePreset.ThisYear,
        RangePreset.LastYear,
    ];

    /// <summary>Returns the days a preset stands for, ending today at the latest.</summary>
    /// <param name="preset">The preset; <see cref="RangePreset.Custom"/> means this month.</param>
    /// <param name="today">Today, in the business time zone.</param>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <returns>The range.</returns>
    public static DateSpan Resolve(RangePreset preset, DateOnly today, DayOfWeek firstDayOfWeek)
    {
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var weekStart = FinancePeriods.StartOfWeek(today, firstDayOfWeek);
        return preset switch
        {
            RangePreset.Today => new(today, today),
            RangePreset.Yesterday => new(today.AddDays(-1), today.AddDays(-1)),
            RangePreset.ThisWeek => new(weekStart, today),
            RangePreset.LastWeek => new(weekStart.AddDays(-7), weekStart.AddDays(-1)),
            RangePreset.Last7Days => new(today.AddDays(-6), today),
            RangePreset.LastMonth => new(monthStart.AddMonths(-1), monthStart.AddDays(-1)),
            RangePreset.Last30Days => new(today.AddDays(-29), today),
            RangePreset.Last90Days => new(today.AddDays(-89), today),
            RangePreset.ThisYear => new(new DateOnly(today.Year, 1, 1), today),
            RangePreset.LastYear => new(new DateOnly(today.Year - 1, 1, 1), new DateOnly(today.Year - 1, 12, 31)),
            _ => new(monthStart, today),
        };
    }

    /// <summary>Returns the first preset that stands for exactly these days, or Custom.</summary>
    /// <param name="span">The range.</param>
    /// <param name="today">Today, in the business time zone.</param>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <returns>The matching preset.</returns>
    public static RangePreset Match(DateSpan span, DateOnly today, DayOfWeek firstDayOfWeek) =>
        Presets.Where(preset => Resolve(preset, today, firstDayOfWeek) == span).DefaultIfEmpty(RangePreset.Custom).First();

    /// <summary>
    /// Puts two days in order, keeps them on or before today, and shortens a range that is too long
    /// from its start, so its last day stays where it was chosen.
    /// </summary>
    /// <param name="first">One end.</param>
    /// <param name="second">The other end.</param>
    /// <param name="today">Today, in the business time zone.</param>
    /// <param name="maxSpanDays">The longest span accepted, in days between the ends.</param>
    /// <returns>The range.</returns>
    public static DateSpan Normalize(DateOnly first, DateOnly second, DateOnly today, int maxSpanDays)
    {
        var (from, to) = first <= second ? (first, second) : (second, first);
        if (to > today)
        {
            to = today;
        }

        if (from > to)
        {
            from = to;
        }

        if (to.DayNumber - from.DayNumber > maxSpanDays)
        {
            from = to.AddDays(-maxSpanDays);
        }

        return new(from, to);
    }

    /// <summary>
    /// Moves a range one step back or forward: whole years by years, whole months by months, whole
    /// weeks by weeks, anything else by its own length. A range that runs to today counts as whole
    /// ("this month" steps back to all of last month).
    /// </summary>
    /// <param name="span">The range on screen.</param>
    /// <param name="direction">-1 for back, +1 for forward.</param>
    /// <param name="today">Today, in the business time zone.</param>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <param name="maxSpanDays">The longest span accepted, in days between the ends.</param>
    /// <returns>The new range, or null when it would start after today.</returns>
    public static DateSpan? Step(DateSpan span, int direction, DateOnly today, DayOfWeek firstDayOfWeek, int maxSpanDays)
    {
        direction = Math.Sign(direction);
        if (direction == 0)
        {
            return span;
        }

        var runsToToday = span.To == today && span.Days > 1;
        DateOnly from, to;
        if (span.From is { Month: 1, Day: 1 } && (span.To is { Month: 12, Day: 31 } || (runsToToday && span.To.Month > 1)))
        {
            var years = span.To.Year - span.From.Year + 1;
            from = new DateOnly(span.From.Year + (direction * years), 1, 1);
            to = new DateOnly(from.Year + years - 1, 12, 31);
        }
        else if (span.From.Day == 1 && (span.To == EndOfMonth(span.To) || runsToToday))
        {
            var months = (span.To.Year * 12) + span.To.Month - ((span.From.Year * 12) + span.From.Month) + 1;
            from = span.From.AddMonths(direction * months);
            to = from.AddMonths(months).AddDays(-1);
        }
        else if (span.From == FinancePeriods.StartOfWeek(span.From, firstDayOfWeek) && (span.Days % 7 == 0 || (runsToToday && span.Days < 7)))
        {
            var weeks = (span.Days + 6) / 7;
            from = span.From.AddDays(direction * 7 * weeks);
            to = from.AddDays((7 * weeks) - 1);
        }
        else
        {
            from = span.From.AddDays(direction * span.Days);
            to = span.To.AddDays(direction * span.Days);
        }

        return from > today ? null : Normalize(from, to, today, maxSpanDays);
    }

    /// <summary>Returns the six weeks a month's calendar shows, from the week holding its first day.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <returns>42 days.</returns>
    public static IReadOnlyList<DateOnly> MonthGrid(int year, int month, DayOfWeek firstDayOfWeek)
    {
        var start = FinancePeriods.StartOfWeek(new DateOnly(year, month, 1), firstDayOfWeek);
        return [.. Enumerable.Range(0, 42).Select(start.AddDays)];
    }

    /// <summary>Returns the days of the week in calendar order.</summary>
    /// <param name="firstDayOfWeek">The day weeks start on.</param>
    /// <returns>Seven days.</returns>
    public static IReadOnlyList<DayOfWeek> WeekDays(DayOfWeek firstDayOfWeek) =>
        [.. Enumerable.Range(0, 7).Select(offset => (DayOfWeek)(((int)firstDayOfWeek + offset) % 7))];

    private static DateOnly EndOfMonth(DateOnly day) => new DateOnly(day.Year, day.Month, 1).AddMonths(1).AddDays(-1);
}

/// <summary>
/// The range being chosen in a range calendar: the first click marks a day, the second closes the
/// range on either side of it.
/// </summary>
/// <remarks>Layer: Web. Pure state, so the clicks are tested without a browser.</remarks>
public sealed class RangeSelection
{
    /// <summary>Initializes a new instance of the <see cref="RangeSelection"/> class.</summary>
    /// <param name="span">The range to start from.</param>
    public RangeSelection(DateSpan span) => Span = span;

    /// <summary>Gets the range as it stands.</summary>
    public DateSpan Span { get; private set; }

    /// <summary>Gets the first click, while it waits for the second.</summary>
    public DateOnly? Anchor { get; private set; }

    /// <summary>Gets a value indicating whether a first day is chosen and the last is not.</summary>
    public bool IsPending => Anchor is not null;

    /// <summary>Takes a click on a day.</summary>
    /// <param name="day">The day.</param>
    public void Click(DateOnly day)
    {
        if (Anchor is { } anchor)
        {
            Span = day < anchor ? new(day, anchor) : new(anchor, day);
            Anchor = null;
        }
        else
        {
            Anchor = day;
            Span = new(day, day);
        }
    }

    /// <summary>Replaces the range, ending any half-made choice.</summary>
    /// <param name="span">The range.</param>
    public void Set(DateSpan span)
    {
        Span = span;
        Anchor = null;
    }

    /// <summary>Returns how a day looks.</summary>
    /// <param name="day">The day.</param>
    /// <returns>Its place in the range.</returns>
    public DayState StateOf(DateOnly day) =>
        !Span.Contains(day) ? DayState.None
        : Span.From == Span.To ? DayState.Single
        : day == Span.From ? DayState.Start
        : day == Span.To ? DayState.End
        : DayState.InRange;

    /// <summary>Tells whether a day cannot be clicked: after today, or too far from the first click.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">Today, in the business time zone.</param>
    /// <param name="maxSpanDays">The longest span accepted, in days between the ends.</param>
    /// <returns>True when the day is unavailable.</returns>
    public bool IsDisabled(DateOnly day, DateOnly today, int maxSpanDays) =>
        day > today || (Anchor is { } anchor && Math.Abs(day.DayNumber - anchor.DayNumber) > maxSpanDays);
}
