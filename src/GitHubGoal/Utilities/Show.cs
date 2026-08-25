using Windows.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace GitHubGoal.Utilities;

/// <summary>
/// Helpers for x:Bind function bindings.
///
/// Used instead of IValueConverter because the XAML root here is a Window: the
/// generated binding code calls SetConverterLookupRoot with the root object, which
/// only accepts a FrameworkElement, so any {StaticResource} converter on a Window
/// fails to compile. Static function bindings sidestep that entirely.
/// </summary>
public static class Show
{
    public static Visibility When(bool condition) =>
        condition ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility Unless(bool condition) =>
        condition ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Visible only when the string has content, so optional lines collapse.</summary>
    public static Visibility WhenPresent(string? value) =>
        string.IsNullOrWhiteSpace(value) ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>
    /// The avatar image, or null for a missing or malformed URL so the placeholder
    /// glyph shows through instead of the binding failing.
    /// </summary>
    public static ImageSource? Avatar(string? url) =>
        !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            ? new BitmapImage(uri)
            : null;

    /// <summary>
    /// The heatmap's 5-step scale. Levels 1-4 are GitHub's own dark-theme calendar
    /// greens (0e4429 / 006d32 / 26a641 / 39d353) — the same values already used for the
    /// app icon's contribution-graph motif — so the widget's calendar reads as the real
    /// thing rather than an approximation. Level 0 is a faint neutral square, matching
    /// how GitHub itself renders a day with no contributions as a visible light square
    /// rather than leaving it blank.
    ///
    /// Hardcoded rather than a ThemeResource: brushes nested inside a
    /// ResourceDictionary's ThemeDictionaries do not resolve through
    /// Application.Current.Resources' plain indexer from C#, only through
    /// {ThemeResource ...} in XAML.
    /// </summary>
    private static readonly Brush[] HeatmapLevelBrushes =
    [
        new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)),
        new SolidColorBrush(Color.FromArgb(0xFF, 0x0E, 0x44, 0x29)),
        new SolidColorBrush(Color.FromArgb(0xFF, 0x00, 0x6D, 0x32)),
        new SolidColorBrush(Color.FromArgb(0xFF, 0x26, 0xA6, 0x41)),
        new SolidColorBrush(Color.FromArgb(0xFF, 0x39, 0xD3, 0x53)),
    ];

    /// <summary>The fill for one heatmap square, from its 0-4 contribution level.</summary>
    public static Brush HeatmapBrush(int level) =>
        HeatmapLevelBrushes[Math.Clamp(level, 0, HeatmapLevelBrushes.Length - 1)];

    /// <summary>
    /// A future day within the current week has no Date at all (see HeatmapCell), and
    /// is rendered fully transparent rather than as an empty-level square, so it reads
    /// as "not yet" rather than "no contributions". Takes the two properties separately
    /// rather than the cell itself, since x:Bind function arguments are property paths.
    /// </summary>
    public static Brush HeatmapCellBrush(DateOnly? date, int level) =>
        date is null ? FutureDayBrush : HeatmapBrush(level);

    private static readonly Brush FutureDayBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
}
