using GitHubGoal.Core.Models;
using GitHubGoal.Core.Utilities;
using Xunit;

namespace GitHubGoal.Core.Tests;

public sealed class ScreenPositioningTests
{
    // A 1920x1080 work area, a 320x196 window, an 24px margin - the widget's own defaults.
    private const int WorkLeft = 0;
    private const int WorkTop = 0;
    private const int WorkRight = 1920;
    private const int WorkBottom = 1080;
    private const int WindowWidth = 320;
    private const int WindowHeight = 196;
    private const int Margin = 24;

    [Theory]
    [InlineData(ScreenPosition.TopLeft, 24, 24)]
    [InlineData(ScreenPosition.TopRight, 1920 - 320 - 24, 24)]
    [InlineData(ScreenPosition.BottomLeft, 24, 1080 - 196 - 24)]
    [InlineData(ScreenPosition.BottomRight, 1920 - 320 - 24, 1080 - 196 - 24)]
    public void Corners_sit_margin_pixels_inside_the_work_area(ScreenPosition position, int expectedX, int expectedY)
    {
        var (x, y) = Compute(position);

        Assert.Equal(expectedX, x);
        Assert.Equal(expectedY, y);
    }

    [Fact]
    public void Center_splits_the_leftover_space_evenly()
    {
        var (x, y) = Compute(ScreenPosition.Center);

        Assert.Equal((1920 - 320) / 2, x);
        Assert.Equal((1080 - 196) / 2, y);
    }

    [Theory]
    [InlineData(ScreenPosition.TopCenter)]
    [InlineData(ScreenPosition.BottomCenter)]
    public void Top_and_bottom_center_share_the_same_horizontal_position_as_Center(ScreenPosition position)
    {
        var (centerX, _) = Compute(ScreenPosition.Center);
        var (x, _) = Compute(position);

        Assert.Equal(centerX, x);
    }

    [Theory]
    [InlineData(ScreenPosition.MiddleLeft)]
    [InlineData(ScreenPosition.MiddleRight)]
    public void Middle_left_and_right_share_the_same_vertical_position_as_Center(ScreenPosition position)
    {
        var (_, centerY) = Compute(ScreenPosition.Center);
        var (_, y) = Compute(position);

        Assert.Equal(centerY, y);
    }

    [Fact]
    public void Every_spot_keeps_the_window_fully_inside_the_work_area()
    {
        foreach (ScreenPosition position in Enum.GetValues<ScreenPosition>())
        {
            var (x, y) = Compute(position);

            Assert.True(x >= WorkLeft, $"{position}: x={x} left of the work area");
            Assert.True(y >= WorkTop, $"{position}: y={y} above the work area");
            Assert.True(x + WindowWidth <= WorkRight, $"{position}: right edge past the work area");
            Assert.True(y + WindowHeight <= WorkBottom, $"{position}: bottom edge past the work area");
        }
    }

    [Fact]
    public void All_nine_spots_are_distinct()
    {
        var points = Enum.GetValues<ScreenPosition>()
            .Select(Compute)
            .Distinct()
            .Count();

        Assert.Equal(9, points);
    }

    private static (int X, int Y) Compute(ScreenPosition position) =>
        ScreenPositioning.Compute(position, WorkLeft, WorkTop, WorkRight, WorkBottom, WindowWidth, WindowHeight, Margin);
}
