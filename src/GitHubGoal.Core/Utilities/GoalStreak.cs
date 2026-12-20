using GitHubGoal.Core.Models;

namespace GitHubGoal.Core.Utilities;

/// <summary>Computes the goal-met streak from a fetched contribution calendar.</summary>
public static class GoalStreak
{
    /// <summary>
    /// The number of consecutive days, walking back from <paramref name="asOf"/>, whose
    /// contribution count met or exceeded <paramref name="goal"/>.
    ///
    /// Stops at the first day that falls short, or at the edge of the data actually
    /// fetched — a day outside the calendar's range is treated as unknown rather than as
    /// a miss, so a streak longer than the fetch window is under-reported instead of
    /// being guessed at.
    /// </summary>
    public static int Compute(ContributionCalendar calendar, int goal, DateOnly asOf)
    {
        goal = Math.Max(GoalProgress.MinimumGoal, goal);

        if (calendar.Days.Count == 0)
        {
            return 0;
        }

        var earliest = calendar.Days[0].Date;
        foreach (var day in calendar.Days)
        {
            if (day.Date < earliest)
            {
                earliest = day.Date;
            }
        }

        var streak = 0;
        var date = asOf;

        while (date >= earliest)
        {
            if (calendar.CountFor(date) < goal)
            {
                break;
            }

            streak++;
            date = date.AddDays(-1);
        }

        return streak;
    }
}
