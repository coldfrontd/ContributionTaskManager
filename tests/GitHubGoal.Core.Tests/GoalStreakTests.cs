using System.Linq;
using GitHubGoal.Core.Models;
using GitHubGoal.Core.Utilities;
using Xunit;

namespace GitHubGoal.Core.Tests;

public sealed partial class GoalStreakTests
{
    private static readonly DateOnly Today = new(2026, 8, 24);

    private static ContributionCalendar Calendar(params (int daysAgo, int count)[] entries)
    {
        var days = entries
            .Select(e => new ContributionDay(Today.AddDays(-e.daysAgo), e.count))
            .ToArray();

        return new ContributionCalendar(days, days.Sum(d => d.Count));
    }

    [Fact]
    public void Empty_calendar_has_no_streak()
    {
        Assert.Equal(0, GoalStreak.Compute(ContributionCalendar.Empty, goal: 5, Today));
    }

    [Fact]
    public void A_single_day_meeting_goal_is_a_streak_of_one()
    {
        var calendar = Calendar((0, 5));

        Assert.Equal(1, GoalStreak.Compute(calendar, goal: 5, Today));
    }

    [Fact]
    public void Todays_shortfall_breaks_the_streak_immediately()
    {
        var calendar = Calendar((0, 2), (1, 10), (2, 10));

        Assert.Equal(0, GoalStreak.Compute(calendar, goal: 5, Today));
    }

    [Fact]
    public void Counts_consecutive_days_backward_until_a_miss()
    {
        // met, met, met, MISS, met — the streak stops at the miss and never sees the
        // day behind it, even though that day would also have counted on its own.
        var calendar = Calendar((0, 6), (1, 5), (2, 7), (3, 1), (4, 9));

        Assert.Equal(3, GoalStreak.Compute(calendar, goal: 5, Today));
    }

    [Fact]
    public void Exceeding_the_goal_still_counts()
    {
        var calendar = Calendar((0, 100), (1, 50));

        Assert.Equal(2, GoalStreak.Compute(calendar, goal: 5, Today));
    }

    [Fact]
    public void Does_not_assume_days_before_the_fetched_window_also_met_goal()
    {
        // Every day actually fetched meets the goal, but the window is only 3 days
        // wide, so the streak must not claim more than that.
        var calendar = Calendar((0, 10), (1, 10), (2, 10));

        Assert.Equal(3, GoalStreak.Compute(calendar, goal: 5, Today));
    }

    [Fact]
    public void A_day_missing_from_the_calendar_counts_as_zero()
    {
        // Day 1 has no entry at all - CountFor treats that as 0, which is a miss.
        var calendar = Calendar((0, 5), (2, 5));

        Assert.Equal(1, GoalStreak.Compute(calendar, goal: 5, Today));
    }
}

public sealed partial class GoalStreakTests { [Fact] public void Zero_goal_is_normalized_to_one() => Assert.Equal(0, GoalStreak.Compute(Calendar((0, 0), (1, 5)), 0, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Negative_goal_does_not_count_zero_days() => Assert.Equal(0, GoalStreak.Compute(Calendar((0, 0), (1, 0)), -3, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Missing_current_day_breaks_streak() => Assert.Equal(0, GoalStreak.Compute(Calendar((1, 10), (2, 10)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Entry_order_does_not_change_streak() => Assert.Equal(3, GoalStreak.Compute(Calendar((2, 5), (0, 5), (1, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Counts_equal_to_goal_are_successful() => Assert.Equal(3, GoalStreak.Compute(Calendar((0, 5), (1, 5), (2, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Zero_contribution_day_breaks_streak() => Assert.Equal(1, GoalStreak.Compute(Calendar((0, 5), (1, 0), (2, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Missing_intermediate_date_breaks_streak() => Assert.Equal(1, GoalStreak.Compute(Calendar((0, 5), (2, 5), (3, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Streak_can_reach_earliest_available_date() => Assert.Equal(3, GoalStreak.Compute(Calendar((0, 5), (1, 5), (2, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Streak_does_not_extend_beyond_fetched_window() => Assert.Equal(2, GoalStreak.Compute(Calendar((0, 5), (1, 5)), 5, Today)); }

public sealed partial class GoalStreakTests { [Fact] public void Empty_calendar_has_zero_streak_for_positive_goal() => Assert.Equal(0, GoalStreak.Compute(ContributionCalendar.Empty, 1, Today)); }
