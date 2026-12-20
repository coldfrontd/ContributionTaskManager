using GitHubGoal.Core.Models;

namespace GitHubGoal.Core.Utilities;

/// <summary>
/// Lays a fetched contribution calendar out as a grid of complete Sunday-to-Saturday
/// weeks, the same shape GitHub's own profile calendar uses, sized to fit a small
/// widget rather than a full year.
/// </summary>
public static class ContributionHeatmap
{
    /// <summary>~12 weeks reads comfortably in the widget's width without crowding.</summary>
    public const int DefaultWeeks = 12;

    /// <summary>
    /// Builds the grid, one column per week, each with 7 day-cells (Sunday first).
    ///
    /// The last column always ends on the week containing <paramref name="asOf"/>; any
    /// cell after <paramref name="asOf"/> within that week is a future day and comes
    /// back with a null <see cref="HeatmapCell.Date"/> so the UI can render it blank
    /// rather than as a zero-contribution day that has not happened yet.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<HeatmapCell>> Build(
        ContributionCalendar calendar, DateOnly asOf, int weeks = DefaultWeeks)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(weeks, 1);

        var lastSunday = asOf.AddDays(-(int)asOf.DayOfWeek);
        var firstSunday = lastSunday.AddDays(-7 * (weeks - 1));
        var maxCount = MaxCount(calendar);

        var columns = new List<IReadOnlyList<HeatmapCell>>(weeks);

        for (var week = 0; week < weeks; week++)
        {
            var weekStart = firstSunday.AddDays(7 * week);
            var column = new HeatmapCell[7];

            for (var day = 0; day < 7; day++)
            {
                var date = weekStart.AddDays(day);
                column[day] = date > asOf
                    ? default
                    : new HeatmapCell(date, calendar.CountFor(date), LevelFor(calendar.CountFor(date), maxCount));
            }

            columns.Add(column);
        }

        return columns;
    }

    private static int MaxCount(ContributionCalendar calendar)
    {
        var max = 0;
        foreach (var day in calendar.Days)
        {
            if (day.Count > max)
            {
                max = day.Count;
            }
        }

        return max;
    }

    /// <summary>Five buckets, the top four sized relative to this window's busiest day.</summary>
    private static int LevelFor(int count, int maxCount)
    {
        if (count <= 0)
        {
            return 0;
        }

        if (maxCount <= 0)
        {
            // Only reachable if count > 0 while maxCount somehow is not - defensive.
            return 1;
        }

        var ratio = (double)count / maxCount;

        return ratio switch
        {
            >= 0.75 => 4,
            >= 0.5 => 3,
            >= 0.25 => 2,
            _ => 1,
        };
    }
}
