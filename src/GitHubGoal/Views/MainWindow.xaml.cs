using System.ComponentModel;
using GitHubGoal.Core.Models;
using GitHubGoal.Core.Services;
using GitHubGoal.Core.Utilities;
using GitHubGoal.Interop;
using GitHubGoal.Utilities;
using GitHubGoal.ViewModels;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI.ViewManagement;

namespace GitHubGoal.Views;

/// <summary>
/// The floating glass widget: frameless, always on top by default, draggable
/// anywhere on its surface, and remembering where it was left.
/// </summary>
public sealed partial class MainWindow : Window
{
    private static readonly TimeSpan CountDuration = TimeSpan.FromMilliseconds(1100);

    /// <summary>
    /// The widget's corner radius. Applied twice over: as the window region that clips
    /// the silhouette, and as GlassCard's CornerRadius in XAML so the antialiased curve
    /// sits just inside that hard clip. The two must stay equal.
    /// </summary>
    private const int CardCornerRadius = 22;

    /// <summary>
    /// Floor for manual resizing, in logical pixels. Narrower than this and the sign-in
    /// button row ("Continue with GitHub" + "Settings") no longer both fit; shorter and
    /// the signed-in card's fixed row spacing starts overlapping.
    /// </summary>
    private const int MinWidth = 260;

    private const int MinHeight = 190;

    /// <summary>
    /// Extra logical height the streak line and the 7-row calendar need. Added to
    /// whatever the window's current height is (not to a hardcoded base), so a manual
    /// resize the user made is respected rather than reset.
    /// </summary>
    private const int PlusExtrasHeight = 75;

    private readonly ISettingsService _settings;
    private readonly UISettings _uiSettings = new();

    private OverlappedPresenter? _presenter;

    // Drag state, tracked in physical screen pixels.
    private bool _isDragging;
    private (int X, int Y) _dragOrigin;
    private PointInt32 _windowOrigin;

    // Count animation.
    private DispatcherTimer? _countTimer;
    private DateTimeOffset _countStartedAt;
    private double _countFrom;
    private double _countTo;
    private double _percentFrom;
    private double _percentTo;
    private double _ringFrom;
    private double _ringTo;
    private double _ringCurrent;

    private Storyboard? _spinner;

    /// <summary>Tracks whether the window has already been grown for the Plus section,
    /// so toggling it repeatedly (e.g. two refreshes in a row) does not keep adding to
    /// the height.</summary>
    private bool _plusExtrasSized;

    private bool _heatmapRevealed;

    public MainWindow(MainViewModel viewModel, ISettingsService settings)
    {
        ViewModel = viewModel;
        _settings = settings;

        InitializeComponent();
        RootGrid.Loaded += (_, _) => ApplyLocalization();

        ConfigureWindow();
        ApplyTheme();
        RestorePlacement();
        HookDragging();

        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.GoalJustCompleted += OnGoalJustCompleted;

        Activated += OnActivated;
        Closed += OnClosed;

        // Reflect whatever state the view model already holds.
        UpdateVisuals(animate: false);

        // The window is on screen but still black for the first few hundred milliseconds
        // while the backdrop and composition come up, so an entrance started at Loaded
        // plays largely unseen. Hide what will animate now and start after that settles.
        if (AnimationsEnabled)
        {
            foreach (var element in new UIElement[] { HeaderBar, RingHost, HeroText, FooterRow, SignedOutPanel })
            {
                element.Opacity = 0;
            }
        }

        RootGrid.Loaded += async (_, _) =>
        {
            // Give initial focus to the card itself, not the first button: a programmatic
            // focus on a button paints a square keyboard-focus rectangle over the header,
            // which looks like a glitch. Tab still moves focus onto the buttons, and then
            // their focus visuals appear as they should.
            RootGrid.Focus(FocusState.Pointer);

            await Task.Delay(AnimationsEnabled ? 420 : 0);
            _entranceReady = true;
            PlayEntrance();
        };
    }

    public MainViewModel ViewModel { get; }

    /// <summary>Raised when the user hides the widget; the host keeps the app in the tray.</summary>
    public event Action? HideRequested;

    /// <summary>Raised when the settings button is pressed.</summary>
    public event Action? SettingsRequested;

    // ================= window chrome =================

    private void ConfigureWindow()
    {
        Title = "GitHub Goal";

        _presenter = OverlappedPresenter.Create();
        AppWindow.SetPresenter(_presenter);

        // Every presenter property is set *after* SetPresenter. Configuring a detached
        // presenter silently does nothing, and done the other way round the widget kept
        // its border and caption strip and never went always-on-top — which is what the
        // "frame around the card" turned out to be.
        //
        // hasBorder stays true only to keep WS_THICKFRAME, which is what lets Windows
        // start a resize from the edges EnableBorderlessResize reports. The frame draws
        // nothing: WM_NCCALCSIZE collapses it so the client covers the whole window.
        // hasTitleBar: false removes the caption and its buttons.
        _presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
        _presenter.IsMaximizable = false;
        _presenter.IsMinimizable = false;
        _presenter.IsResizable = true;
        _presenter.IsAlwaysOnTop = _settings.Current.AlwaysOnTop;

        ExtendsContentIntoTitleBar = true;

        // A widget should not compete for space in Alt+Tab or the taskbar; the tray
        // icon is how it gets recalled.
        AppWindow.IsShownInSwitchers = false;

        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

        NativeWindow.EnableBorderlessResize(hwnd);

        // Below this the header's three icon buttons and the sign-in button row no
        // longer fit; smaller than that and text would be squeezed out from under the
        // window's rounded clip rather than wrapping or eliding.
        NativeWindow.EnforceMinimumSize(hwnd, MinWidth, MinHeight);

        // The shape comes from a window region, not from DWM: this machine class runs
        // Windows 10, where DWMWA_WINDOW_CORNER_PREFERENCE does nothing at all.
        NativeWindow.ApplyRoundedRegion(hwnd, CardCornerRadius);

        TrySetBackdrop();
    }

    /// <summary>
    /// Prefers desktop acrylic (translucent, blurs the desktop behind) and falls back
    /// to Mica, then to the card tint alone on machines where neither is available.
    /// </summary>
    private void TrySetBackdrop()
    {
        try
        {
            if (DesktopAcrylicController.IsSupported())
            {
                SystemBackdrop = new DesktopAcrylicBackdrop();
                return;
            }

            if (MicaController.IsSupported())
            {
                SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
            }
        }
        catch (Exception)
        {
            // Leave SystemBackdrop null; GlassCard still renders a usable frosted card.
        }
    }

    public void ApplyLocalization() => LocalizationApplier.Apply(RootGrid, _settings.Current.Language);

    public void ApplyTheme()
    {
        RootGrid.RequestedTheme = _settings.Current.Theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };

        // Glass intensity scales the card tint without touching the system backdrop.
        GlassCard.Opacity = 0.55 + (_settings.Current.GlassIntensity * 0.45);
    }

    public void ApplyAlwaysOnTop(bool alwaysOnTop)
    {
        if (_presenter is not null)
        {
            _presenter.IsAlwaysOnTop = alwaysOnTop;
        }
    }

    // ================= placement =================

    private void RestorePlacement()
    {
        var settings = _settings.Current;

        var width = (int)Math.Round(settings.WindowWidth);
        var height = (int)Math.Round(settings.WindowHeight);

        // Settings store logical pixels; AppWindow works in physical ones.
        var scale = GetScaleFactor();
        var physicalWidth = (int)Math.Round(width * scale);
        var physicalHeight = (int)Math.Round(height * scale);

        int x, y;

        if (settings.WindowX is { } savedX && settings.WindowY is { } savedY)
        {
            x = (int)Math.Round(savedX);
            y = (int)Math.Round(savedY);
        }
        else
        {
            // First run: tuck into the top-right of the primary work area.
            var work = NativeWindow.PrimaryWorkArea();
            x = work.Right - physicalWidth - 24;
            y = work.Top + 24;
        }

        (x, y) = ClampToVisibleArea(x, y, physicalWidth, physicalHeight);

        AppWindow.MoveAndResize(new RectInt32(x, y, physicalWidth, physicalHeight));
    }

    /// <summary>
    /// Keeps the widget reachable when the monitor it was on has been unplugged or the
    /// layout changed, by nudging it back inside the nearest monitor's work area.
    /// </summary>
    private static (int X, int Y) ClampToVisibleArea(int x, int y, int width, int height)
    {
        var work = NativeWindow.WorkAreaForPoint(x + (width / 2), y + (height / 2));

        // If the saved spot is wholly outside every monitor, WorkAreaForPoint returns the
        // nearest one, so clamping against it always lands somewhere visible.
        var clampedX = Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width));
        var clampedY = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height));

        return (clampedX, clampedY);
    }

    private double GetScaleFactor() =>
        NativeWindow.ScaleFor(WinRT.Interop.WindowNative.GetWindowHandle(this));

    /// <summary>
    /// Snaps the widget to one of the nine preset spots on whichever monitor it is
    /// currently on, and remembers the new spot the same way a manual drag would.
    /// </summary>
    public void MoveTo(ScreenPosition position)
    {
        var width = AppWindow.Size.Width;
        var height = AppWindow.Size.Height;

        // The monitor the window's centre is on, not always the primary one - matters
        // once the widget has been dragged onto a second display.
        var centerX = AppWindow.Position.X + (width / 2);
        var centerY = AppWindow.Position.Y + (height / 2);
        var work = NativeWindow.WorkAreaForPoint(centerX, centerY);

        var (x, y) = ScreenPositioning.Compute(
            position, work.Left, work.Top, work.Right, work.Bottom, width, height, margin: 24);

        AppWindow.Move(new PointInt32(x, y));
        SavePlacement();
    }

    private void SavePlacement()
    {
        var settings = _settings.Current;
        var scale = GetScaleFactor();

        settings.WindowX = AppWindow.Position.X;
        settings.WindowY = AppWindow.Position.Y;
        settings.WindowWidth = AppWindow.Size.Width / scale;

        // Always persist the Free-equivalent height, never the Plus-grown one. Saving
        // whatever height happens to be on screen is what let a Plus session's taller
        // window get restored as the base size on a later Free launch, leaving an empty
        // gap where the streak/calendar used to be — nothing after that point ever
        // shrank it back down, because the resize hook only fires on a live change.
        var height = AppWindow.Size.Height;
        if (ViewModel.ShowsPlusExtras)
        {
            height -= (int)Math.Round(PlusExtrasHeight * scale);
        }

        settings.WindowHeight = Math.Max(height, 1) / scale;

        _settings.Save(settings);
    }

    // ================= dragging =================

    private void HookDragging()
    {
        // Handled manually rather than via SetTitleBar: a WinUI title-bar region
        // swallows clicks on the buttons nested inside it, and we want the whole card
        // to be a drag surface anyway.
        RootGrid.PointerPressed += OnPointerPressed;
        RootGrid.PointerMoved += OnPointerMoved;
        RootGrid.PointerReleased += OnPointerReleased;
        RootGrid.PointerCaptureLost += OnPointerCaptureLost;
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(RootGrid);

        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isDragging = true;
        _dragOrigin = NativeWindow.CursorPosition();
        _windowOrigin = AppWindow.Position;

        RootGrid.CapturePointer(e.Pointer);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        var cursor = NativeWindow.CursorPosition();

        AppWindow.Move(new PointInt32(
            _windowOrigin.X + (cursor.X - _dragOrigin.X),
            _windowOrigin.Y + (cursor.Y - _dragOrigin.Y)));
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        EndDrag();
        RootGrid.ReleasePointerCapture(e.Pointer);
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e) => EndDrag();

    private void EndDrag()
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        SavePlacement();
    }

    // ================= entrance choreography =================

    private DateTimeOffset _lastEntrance = DateTimeOffset.MinValue;

    /// <summary>False until the launch entrance has run, so state changes during startup do not start a second, earlier one.</summary>
    private bool _entranceReady;

    /// <summary>
    /// The card assembles itself rather than appearing all at once: the header settles
    /// first, then the ring springs up and sweeps from empty to its real value while the
    /// text and footer follow a beat apart. Staggering by 80-100ms is what turns four
    /// simultaneous fades into a sequence the eye can follow.
    ///
    /// Also plays when the card swaps between signing in and the dashboard, so that swap
    /// is a transition instead of a cut. Debounced because launch and the first state
    /// change land within a few milliseconds of each other and would otherwise play twice.
    /// </summary>
    private async void PlayEntrance()
    {
        if (DateTimeOffset.UtcNow - _lastEntrance < TimeSpan.FromMilliseconds(500))
        {
            return;
        }

        _lastEntrance = DateTimeOffset.UtcNow;

        var enabled = AnimationsEnabled;
        Motion.RiseIn(HeaderBar, enabled, 0, 6, 480);

        if (!ViewModel.ShowsWidgetContent)
        {
            Motion.RiseIn(SignedOutPanel, enabled, 90, 10, 560);
            return;
        }

        Motion.RiseIn(RingHost, enabled, 80, 10, 600);
        Motion.RiseIn(HeroText, enabled, 200, 8, 560);
        Motion.RiseIn(FooterRow, enabled, 380, 4, 480);

        if (ViewModel.ShowsPlusExtras)
        {
            Motion.RiseIn(StreakRow, enabled, 300, 6, 520);
        }

        if (!enabled)
        {
            return;
        }

        // The ring springs up from slightly smaller while it fills.
        RingScale.ScaleX = 0.82;
        RingScale.ScaleY = 0.82;
        Motion.Tween(RingScale, "ScaleX", 1, 720, 80, Motion.Spring);
        Motion.Tween(RingScale, "ScaleY", 1, 720, 80, Motion.Spring);

        // Start the sweep from empty, then let it run to the real value.
        CountLabel.Text = "0";
        PercentLabel.Text = "0%";
        SetRing(0);

        await Task.Delay(260);
        UpdateVisuals(animate: true);
    }
    // ================= animation =================

    private bool AnimationsEnabled
    {
        get
        {
            if (_settings.Current.ReduceMotion)
            {
                return false;
            }

            // Lets motion be checked on a machine where Windows animations are switched
            // off, without touching that system setting. Never overrides Reduce Motion above.
            if (Environment.GetEnvironmentVariable("GITHUBGOAL_FORCE_MOTION") == "1")
            {
                return true;
            }

            try
            {
                // Honours the system-wide "Show animations in Windows" setting.
                return _uiSettings.AnimationsEnabled;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.Count):
            case nameof(MainViewModel.Goal):
                UpdateVisuals(animate: true);
                break;

            case nameof(MainViewModel.IsBusy):
                UpdateSpinner();
                break;

            case nameof(MainViewModel.ShowsPlusExtras):
                UpdateSizeForPlusExtras();
                break;

            case nameof(MainViewModel.ShowsWidgetContent):
                if (_entranceReady)
                {
                    PlayEntrance();
                }

                break;
        }
    }

    /// <summary>
    /// Grows or shrinks the window by exactly the streak/calendar section's height when
    /// it appears or disappears, so that content is never squeezed into — or leaves a
    /// gap in — a window sized for the plain Free layout.
    ///
    /// The card itself has no ScrollViewer and is clipped to the window's own rounded
    /// region, so unlike a normal resizable page, content that does not fit is not
    /// scrollable — it is simply cut off by the window edge. Resizing the window is the
    /// only way to make room for it.
    /// </summary>
    private void UpdateSizeForPlusExtras()
    {
        if (ViewModel.ShowsPlusExtras == _plusExtrasSized)
        {
            return;
        }

        var scale = GetScaleFactor();
        var deltaPhysical = (int)Math.Round(PlusExtrasHeight * scale);
        var size = AppWindow.Size;

        var newHeight = ViewModel.ShowsPlusExtras
            ? size.Height + deltaPhysical
            : Math.Max(size.Height - deltaPhysical, 1);

        AppWindow.Resize(new SizeInt32(size.Width, newHeight));
        _plusExtrasSized = ViewModel.ShowsPlusExtras;
        if (!ViewModel.ShowsPlusExtras)
        {
            _heatmapRevealed = false;
        }

        SavePlacement();
    }

    private void UpdateVisuals(bool animate)
    {
        var progress = ViewModel.Progress;

        AnimateHero(progress.Contributions, progress.Percent, progress.Fraction, animate);

        FadeCompletionGlow(progress.IsComplete ? 1 : 0, animate);
    }

    // ---- the ring ----------------------------------------------------------

    private const double RingCenter = 46;
    private const double RingRadius = 40.5;

    /// <summary>
    /// Points the arc at <paramref name="fraction"/> of a full turn, starting from 12
    /// o'clock. A closed arc has identical start and end points, which SVG-style arcs
    /// cannot express, so a full ring is drawn a hair short of complete.
    /// </summary>
    private void SetRing(double fraction)
    {
        _ringCurrent = fraction;

        var f = Math.Clamp(fraction, 0d, 0.9999d);

        // A zero-length arc with round caps would still paint a dot.
        RingProgress.Opacity = f < 0.004 ? 0 : 1;

        var angle = f * 2 * Math.PI;
        RingArc.Point = new Point(
            RingCenter + (RingRadius * Math.Sin(angle)),
            RingCenter - (RingRadius * Math.Cos(angle)));
        RingArc.IsLargeArc = f > 0.5;
    }

    /// <summary>
    /// Tweens the ring, the headline number and the percentage together from a single
    /// clock, so they always agree with each other mid-flight. The number is text, not
    /// an animatable property, which is why this is timer-driven rather than a storyboard.
    /// </summary>
    private void AnimateHero(int target, int targetPercent, double targetFraction, bool animate)
    {
        _countTimer?.Stop();

        if (!animate || !AnimationsEnabled)
        {
            CountLabel.Text = target.ToString();
            PercentLabel.Text = $"{targetPercent}%";
            SetRing(targetFraction);
            return;
        }

        _countFrom = double.TryParse(CountLabel.Text, out var current) ? current : 0;
        _countTo = target;
        _percentFrom = double.TryParse(PercentLabel.Text.TrimEnd('%'), out var currentPercent) ? currentPercent : 0;
        _percentTo = targetPercent;
        _ringFrom = _ringCurrent;
        _ringTo = targetFraction;

        if (Math.Abs(_countFrom - _countTo) < 0.5
            && Math.Abs(_percentFrom - _percentTo) < 0.5
            && Math.Abs(_ringFrom - _ringTo) < 0.001)
        {
            return;
        }

        _countStartedAt = DateTimeOffset.UtcNow;

        _countTimer ??= CreateCountTimer();
        _countTimer.Start();
    }

    private DispatcherTimer CreateCountTimer()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };

        timer.Tick += (_, _) =>
        {
            var elapsed = DateTimeOffset.UtcNow - _countStartedAt;
            var t = Math.Clamp(elapsed.TotalMilliseconds / CountDuration.TotalMilliseconds, 0d, 1d);

            // Quartic ease-out: most of the travel happens immediately and the last few
            // percent glide in, which is what makes a ring feel weighted rather than
            // mechanical.
            var eased = 1 - Math.Pow(1 - t, 4);

            CountLabel.Text = ((int)Math.Round(_countFrom + ((_countTo - _countFrom) * eased))).ToString();
            PercentLabel.Text = $"{(int)Math.Round(_percentFrom + ((_percentTo - _percentFrom) * eased))}%";
            SetRing(_ringFrom + ((_ringTo - _ringFrom) * eased));

            if (t >= 1d)
            {
                timer.Stop();
                CountLabel.Text = ((int)_countTo).ToString();
                PercentLabel.Text = $"{(int)_percentTo}%";
                SetRing(_ringTo);
            }
        };

        return timer;
    }
    private void FadeCompletionGlow(double opacity, bool animate)
    {
        if (Math.Abs(CompletionGlow.Opacity - opacity) < 0.01)
        {
            return;
        }

        if (!animate || !AnimationsEnabled)
        {
            CompletionGlow.Opacity = opacity;
            return;
        }

        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            To = opacity,
            Duration = new Duration(TimeSpan.FromMilliseconds(500)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true,
        };

        Storyboard.SetTarget(animation, CompletionGlow);
        Storyboard.SetTargetProperty(animation, "Opacity");
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void UpdateSpinner()
    {
        if (ViewModel.IsBusy && AnimationsEnabled)
        {
            _spinner ??= CreateSpinner();
            _spinner.Begin();
        }
        else
        {
            _spinner?.Stop();
            RefreshRotation.Angle = 0;
        }
    }

    private Storyboard CreateSpinner()
    {
        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = 0,
            To = 360,
            Duration = new Duration(TimeSpan.FromMilliseconds(900)),
            RepeatBehavior = RepeatBehavior.Forever,
            EnableDependentAnimation = true,
        };

        Storyboard.SetTarget(animation, RefreshRotation);
        Storyboard.SetTargetProperty(animation, "Angle");
        storyboard.Children.Add(animation);

        return storyboard;
    }

    private void OnGoalJustCompleted()
    {
        if (!AnimationsEnabled)
        {
            return;
        }

        // The ring itself gives a little jump as it closes - the moment an Activity ring
        // completing is famous for - layered over the card's own pulse below.
        Motion.Tween(RingScale, "ScaleX", 1, 700, 0, Motion.Spring, from: 1.14);
        Motion.Tween(RingScale, "ScaleY", 1, 700, 0, Motion.Spring, from: 1.14);

        // A single restrained pulse of the card — no confetti.
        var storyboard = new Storyboard();

        var pulse = new DoubleAnimationUsingKeyFrames();
        pulse.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = TimeSpan.Zero, Value = 1 });
        pulse.KeyFrames.Add(new EasingDoubleKeyFrame
        {
            KeyTime = TimeSpan.FromMilliseconds(180),
            Value = 1.02,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
        pulse.KeyFrames.Add(new EasingDoubleKeyFrame
        {
            KeyTime = TimeSpan.FromMilliseconds(520),
            Value = 1,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
        });

        GlassCard.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = new ScaleTransform();
        GlassCard.RenderTransform = scale;

        Storyboard.SetTarget(pulse, scale);
        Storyboard.SetTargetProperty(pulse, "ScaleX");
        storyboard.Children.Add(pulse);

        var pulseY = new DoubleAnimationUsingKeyFrames();
        foreach (var frame in pulse.KeyFrames)
        {
            pulseY.KeyFrames.Add(new EasingDoubleKeyFrame
            {
                KeyTime = frame.KeyTime,
                Value = ((EasingDoubleKeyFrame)frame).Value,
                EasingFunction = ((EasingDoubleKeyFrame)frame).EasingFunction,
            });
        }

        Storyboard.SetTarget(pulseY, scale);
        Storyboard.SetTargetProperty(pulseY, "ScaleY");
        storyboard.Children.Add(pulseY);

        storyboard.Begin();
    }

    // ================= events =================

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState != WindowActivationState.Deactivated)
        {
            ViewModel.OnActivated();
        }
    }

    /// <summary>
    /// Each week of the calendar rises into place a beat after the one before it, left to
    /// right, so the graph "writes itself" once. Refreshes replace the whole list every
    /// few minutes, so after the first reveal columns simply appear - replaying the
    /// entrance on every refresh would turn a nicety into a nuisance.
    /// </summary>
    private void OnHeatmapColumnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement column)
        {
            return;
        }

        var index = column.Tag is int i ? i : 0;

        if (_heatmapRevealed)
        {
            column.Opacity = 1;
            return;
        }

        Motion.RiseIn(column, AnimationsEnabled, delayMilliseconds: 180 + (index * 45), distance: 7, milliseconds: 600);

        var count = ViewModel.HeatmapColumns?.Count ?? 0;
        if (index >= count - 1)
        {
            _heatmapRevealed = true;
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();

    private void OnHideClick(object sender, RoutedEventArgs e) => HideRequested?.Invoke();

    private async void OnVerificationLinkClick(object sender, RoutedEventArgs e)
    {
        var target = ViewModel.VerificationUri ?? "https://github.com/login/device";

        if (Uri.TryCreate(target, UriKind.Absolute, out var uri))
        {
            await Windows.System.Launcher.LaunchUriAsync(uri);
        }
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        SavePlacement();

        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.GoalJustCompleted -= OnGoalJustCompleted;
        _countTimer?.Stop();
        _spinner?.Stop();
    }
}
