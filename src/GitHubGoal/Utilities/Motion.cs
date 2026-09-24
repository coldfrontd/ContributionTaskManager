using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace GitHubGoal.Utilities;

/// <summary>
/// The widget's motion vocabulary, kept in one place so every transition uses the same
/// curves. Apple's motion is defined by its deceleration - things arrive fast and settle
/// softly - so everything here eases out on a cubic Bezier rather than a linear or
/// symmetric ease, and durations stay short.
///
/// Every helper takes an <c>enabled</c> flag and, when it is false, jumps straight to
/// the end state. That is how Reduce Motion and the system "Show animations" setting are
/// honoured without each call site having to branch.
/// </summary>
public static class Motion
{
    /// <summary>Fast start, long soft landing - the workhorse curve.</summary>
    public static KeySpline Settle => new()
    {
        ControlPoint1 = new Point(0.2, 0.8),
        ControlPoint2 = new Point(0.2, 1.0),
    };

    /// <summary>Overshoots slightly then returns - reserved for moments of delight.</summary>
    public static KeySpline Spring => new()
    {
        ControlPoint1 = new Point(0.34, 1.56),
        ControlPoint2 = new Point(0.64, 1.0),
    };

    public static SplineDoubleKeyFrame Key(double milliseconds, double value, KeySpline spline) => new()
    {
        KeyTime = TimeSpan.FromMilliseconds(milliseconds),
        Value = value,
        KeySpline = spline,
    };

    /// <summary>Animates one double property with a single spline segment.</summary>
    public static void Tween(
        DependencyObject target,
        string property,
        double to,
        double milliseconds,
        double delayMilliseconds = 0,
        KeySpline? spline = null,
        double? from = null)
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = TimeSpan.FromMilliseconds(delayMilliseconds),
            EnableDependentAnimation = true,
        };

        if (from is { } start)
        {
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = TimeSpan.Zero, Value = start });
        }

        animation.KeyFrames.Add(Key(milliseconds, to, spline ?? Settle));

        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    /// <summary>
    /// Fades an element in while it rises a few pixels into place. The offset is small on
    /// purpose: large travel reads as a slide, a few points reads as the element
    /// settling into the layout.
    /// </summary>
    public static void RiseIn(
        UIElement element, bool enabled, double delayMilliseconds = 0, double distance = 8, double milliseconds = 520)
    {
        var translate = EnsureTranslate(element);

        if (!enabled)
        {
            element.Opacity = 1;
            translate.Y = 0;
            return;
        }

        element.Opacity = 0;
        translate.Y = distance;

        Tween(element, "Opacity", 1, milliseconds * 0.7, delayMilliseconds);
        Tween(translate, "Y", 0, milliseconds, delayMilliseconds);
    }

    /// <summary>Fades out and drops slightly; the mirror of <see cref="RiseIn"/>.</summary>
    public static void SinkOut(UIElement element, bool enabled, double milliseconds = 220, double distance = 6)
    {
        var translate = EnsureTranslate(element);

        if (!enabled)
        {
            element.Opacity = 0;
            return;
        }

        Tween(element, "Opacity", 0, milliseconds);
        Tween(translate, "Y", distance, milliseconds);
    }

    private static TranslateTransform EnsureTranslate(UIElement element)
    {
        if (element.RenderTransform is TranslateTransform existing)
        {
            return existing;
        }

        var created = new TranslateTransform();
        element.RenderTransform = created;
        return created;
    }
}