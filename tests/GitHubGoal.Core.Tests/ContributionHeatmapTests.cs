using System.Linq;
using GitHubGoal.Core.Models;
using GitHubGoal.Core.Utilities;
using Xunit;

namespace GitHubGoal.Core.Tests;

public sealed partial class ContributionHeatmapTests
{
    // A Monday, chosen deliberately so "asOf" is not itself a week boundary.
    private static readonly DateOnly Today = new(2026, 8, 24);

    [Fact]
    public void Produces_the_requested_number_of_weekly_columns()
    {
        var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, weeks: 5);

        Assert.Equal(5, grid.Count);
        Assert.All(grid, column => Assert.Equal(7, column.Count));
    }

    [Fact]
    public void Every_column_starts_on_a_Sunday()
    {
        var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, weeks: 4);

        foreach (var column in grid)
        {
            var firstRealDate = column[0].Date;
            Assert.NotNull(firstRealDate);
            Assert.Equal(DayOfWeek.Sunday, firstRealDate!.Value.DayOfWeek);
        }
    }

    [Fact]
    public void The_last_column_contains_todays_date()
    {
        var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, weeks: 6);

        var lastColumn = grid[^1];
        Assert.Contains(lastColumn, cell => cell.Date == Today);
    }

    [Fact]
    public void Days_after_today_in_the_current_week_come_back_blank()
    {
        var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, weeks: 1);

        var lastColumn = grid[^1];

        // Today is a Monday, so Tuesday through Saturday have not happened yet.
        var future = lastColumn.Where(c => c.Date is null).ToList();
        Assert.Equal(5, future.Count);
    }

    [Fact]
    public void No_cell_ever_carries_a_date_after_asOf()
    {
        var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, weeks: 8);

        var latestRealDate = grid.SelectMany(c => c).Where(c => c.Date is not null).Max(c => c.Date);
        Assert.True(latestRealDate <= Today);
    }

    [Fact]
    public void An_empty_day_is_level_zero()
    {
        var calendar = new ContributionCalendar([new ContributionDay(Today, 0)], 0);

        var grid = ContributionHeatmap.Build(calendar, Today, weeks: 1);
        var cell = grid[^1].Single(c => c.Date == Today);

        Assert.Equal(0, cell.Level);
    }

    [Fact]
    public void The_busiest_day_in_the_window_is_level_four()
    {
        var calendar = new ContributionCalendar(
            [new ContributionDay(Today, 10), new ContributionDay(Today.AddDays(-1), 2)],
            12);

        var grid = ContributionHeatmap.Build(calendar, Today, weeks: 1);
        var busiest = grid[^1].Single(c => c.Date == Today);

        Assert.Equal(4, busiest.Level);
    }

    [Fact]
    public void Levels_scale_relative_to_this_windows_own_maximum_not_an_absolute_count()
    {
        // A count of 3 is the maximum in this narrow window, so it should bucket as the
        // heaviest level even though 3 contributions is unremarkable in absolute terms.
        var calendar = new ContributionCalendar(
            [new ContributionDay(Today, 3), new ContributionDay(Today.AddDays(-1), 1)],
            4);

        var grid = ContributionHeatmap.Build(calendar, Today, weeks: 1);
        var busiest = grid[^1].Single(c => c.Date == Today);

        Assert.Equal(4, busiest.Level);
    }
}

public sealed partial class ContributionHeatmapTests { [Fact] public void Zero_weeks_is_rejected() => Assert.Throws<ArgumentOutOfRangeException>(() => ContributionHeatmap.Build(ContributionCalendar.Empty, Today, 0)); }

public sealed partial class ContributionHeatmapTests { [Fact] public void Negative_weeks_is_rejected() => Assert.Throws<ArgumentOutOfRangeException>(() => ContributionHeatmap.Build(ContributionCalendar.Empty, Today, -1)); }

public sealed partial class ContributionHeatmapTests { [Fact] public void Default_window_contains_twelve_weeks() => Assert.Equal(ContributionHeatmap.DefaultWeeks, ContributionHeatmap.Build(ContributionCalendar.Empty, Today).Count); }

public sealed partial class ContributionHeatmapTests { [Fact] public void Adjacent_cells_are_consecutive_dates() { var dates = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, 2).SelectMany(c => c).Where(c => c.Date is not null).Select(c => c.Date!.Value).ToArray(); for (var i = 1; i < dates.Length; i++) Assert.Equal(dates[i - 1].AddDays(1), dates[i]); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Any_positive_count_gets_level_one_or_higher() { var calendar = new ContributionCalendar([new ContributionDay(Today, 8), new ContributionDay(Today.AddDays(-1), 1)], 9); var grid = ContributionHeatmap.Build(calendar, Today, 1); Assert.Equal(1, grid[^1].Single(c => c.Date == Today.AddDays(-1)).Level); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Quarter_of_peak_count_maps_to_level_two() { var calendar = new ContributionCalendar([new ContributionDay(Today, 8), new ContributionDay(Today.AddDays(-1), 2)], 10); var grid = ContributionHeatmap.Build(calendar, Today, 1); Assert.Equal(2, grid[^1].Single(c => c.Date == Today.AddDays(-1)).Level); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Half_of_peak_count_maps_to_level_three() { var calendar = new ContributionCalendar([new ContributionDay(Today, 8), new ContributionDay(Today.AddDays(-1), 4)], 12); var grid = ContributionHeatmap.Build(calendar, Today, 1); Assert.Equal(3, grid[^1].Single(c => c.Date == Today.AddDays(-1)).Level); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Three_quarters_of_peak_count_maps_to_level_four() { var calendar = new ContributionCalendar([new ContributionDay(Today, 8), new ContributionDay(Today.AddDays(-1), 6)], 14); var grid = ContributionHeatmap.Build(calendar, Today, 1); Assert.Equal(4, grid[^1].Single(c => c.Date == Today.AddDays(-1)).Level); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Missing_calendar_date_renders_as_zero_level() { var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, 1); Assert.Equal(0, grid[^1].Single(c => c.Date == Today).Level); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void All_zero_counts_produce_only_level_zero_cells() { var calendar = new ContributionCalendar([new ContributionDay(Today, 0)], 0); var cells = ContributionHeatmap.Build(calendar, Today, 1).SelectMany(c => c).Where(c => c.Date is not null); Assert.All(cells, c => Assert.Equal(0, c.Level)); } }

public sealed partial class ContributionHeatmapTests { [Fact] public void Heatmap_columns_are_oldest_to_newest() { var grid = ContributionHeatmap.Build(ContributionCalendar.Empty, Today, 3); Assert.True(grid[0][0].Date < grid[1][0].Date); Assert.True(grid[1][0].Date < grid[2][0].Date); } }
