using GitHubGoal.Core.Models;

namespace GitHubGoal.Core.Utilities;

/// <summary>
/// Turns a <see cref="ScreenPosition"/> preset into a top-left coordinate.
///
/// Pure geometry, deliberately kept free of any Win32/WinUI dependency so the maths
/// behind "snap to a corner" can be unit tested without a window to move. The caller
/// supplies the work area (the monitor's usable rectangle, excluding the taskbar) and
/// gets back where the window's top-left corner should land inside it.
/// </summary>
public static class ScreenPositioning
{
    /// <param name="position">Which of the nine spots to compute.</param>
    /// <param name="workLeft">Left edge of the work area, in physical pixels.</param>
    /// <param name="workTop">Top edge of the work area.</param>
    /// <param name="workRight">Right edge of the work area.</param>
    /// <param name="workBottom">Bottom edge of the work area.</param>
    /// <param name="windowWidth">Width of the window being placed.</param>
    /// <param name="windowHeight">Height of the window being placed.</param>
    /// <param name="margin">Gap left from the work area's edges for the non-centered spots.</param>
    public static (int X, int Y) Compute(
        ScreenPosition position,
        int workLeft,
        int workTop,
        int workRight,
        int workBottom,
        int windowWidth,
        int windowHeight,
        int margin)
    {
        var left = workLeft + margin;
        var right = workRight - windowWidth - margin;
        var centerX = workLeft + ((workRight - workLeft - windowWidth) / 2);

        var top = workTop + margin;
        var bottom = workBottom - windowHeight - margin;
        var centerY = workTop + ((workBottom - workTop - windowHeight) / 2);

        var x = position switch
        {
            ScreenPosition.TopLeft or ScreenPosition.MiddleLeft or ScreenPosition.BottomLeft => left,
            ScreenPosition.TopCenter or ScreenPosition.Center or ScreenPosition.BottomCenter => centerX,
            _ => right,
        };

        var y = position switch
        {
            ScreenPosition.TopLeft or ScreenPosition.TopCenter or ScreenPosition.TopRight => top,
            ScreenPosition.MiddleLeft or ScreenPosition.Center or ScreenPosition.MiddleRight => centerY,
            _ => bottom,
        };

        return (x, y);
    }
}
