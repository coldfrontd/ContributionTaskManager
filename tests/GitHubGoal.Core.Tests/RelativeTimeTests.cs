using GitHubGoal.Core.Utilities;
using Xunit;

namespace GitHubGoal.Core.Tests;

public partial class RelativeTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(30, "just now")]
    [InlineData(59, "just now")]
    [InlineData(60, "1 min ago")]
    [InlineData(179, "2 min ago")]
    [InlineData(300, "5 min ago")]
    [InlineData(3600, "1 hour ago")]
    [InlineData(7200, "2 hours ago")]
    [InlineData(86400, "1 day ago")]
    [InlineData(172800, "2 days ago")]
    public void Describes_elapsed_time_in_plain_language(int secondsAgo, string expected)
    {
        Assert.Equal(expected, RelativeTime.Describe(Now.AddSeconds(-secondsAgo), Now));
    }

    [Fact]
    public void A_timestamp_slightly_in_the_future_reads_as_current()
    {
        // Clock adjustments should never produce "-1 min ago".
        Assert.Equal("just now", RelativeTime.Describe(Now.AddSeconds(5), Now));
    }
}

public partial class RelativeTimeTests { [Fact] public void Ninety_seconds_is_one_minute() => Assert.Equal("1 min ago", RelativeTime.Describe(Now.AddSeconds(-90), Now)); }

public partial class RelativeTimeTests { [Fact] public void Fifty_nine_minutes_uses_minute_unit() => Assert.Equal("59 min ago", RelativeTime.Describe(Now.AddMinutes(-59), Now)); }

public partial class RelativeTimeTests { [Fact] public void One_hour_minus_one_second_is_fifty_nine_minutes() => Assert.Equal("59 min ago", RelativeTime.Describe(Now.AddSeconds(-3599), Now)); }

public partial class RelativeTimeTests { [Fact] public void Twenty_three_hours_uses_hour_unit() => Assert.Equal("23 hours ago", RelativeTime.Describe(Now.AddHours(-23), Now)); }

public partial class RelativeTimeTests { [Fact] public void One_day_minus_one_second_is_twenty_three_hours() => Assert.Equal("23 hours ago", RelativeTime.Describe(Now.AddSeconds(-86399), Now)); }

public partial class RelativeTimeTests { [Fact] public void Seven_days_is_reported_as_seven_days() => Assert.Equal("7 days ago", RelativeTime.Describe(Now.AddDays(-7), Now)); }

public partial class RelativeTimeTests { [Fact] public void Future_timestamp_with_different_offset_is_current() { var future = Now.ToOffset(TimeSpan.FromHours(3)).AddSeconds(10); Assert.Equal("just now", RelativeTime.Describe(future, Now)); } }

public partial class RelativeTimeTests { [Fact] public void Equivalent_instants_with_different_offsets_are_current() => Assert.Equal("just now", RelativeTime.Describe(Now.ToOffset(TimeSpan.FromHours(5)), Now)); }

public partial class RelativeTimeTests { [Fact] public void Exact_minute_boundary_is_not_rounded_down() => Assert.Equal("1 min ago", RelativeTime.Describe(Now.AddSeconds(-60), Now)); }

public partial class RelativeTimeTests { [Fact] public void Exact_hour_boundary_uses_hour_unit() => Assert.Equal("1 hour ago", RelativeTime.Describe(Now.AddSeconds(-3600), Now)); }
