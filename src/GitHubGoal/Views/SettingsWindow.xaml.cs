using GitHubGoal.Core.Models;
using GitHubGoal.Core.Utilities;
using GitHubGoal.Interop;
using GitHubGoal.ViewModels;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace GitHubGoal.Views;

public sealed partial class SettingsWindow : Window
{
    private const int MinWidth = 360;
    private const int MinHeight = 360;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;

        InitializeComponent();
        RootGrid.Loaded += (_, _) => LocalizationApplier.Apply(RootGrid, ViewModel.Language);
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.LanguageIndex))
                LocalizationApplier.Apply(RootGrid, ViewModel.Language);
        };

        Title = "GitHub Goal — Settings";

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);

        var presenter = OverlappedPresenter.Create();
        AppWindow.SetPresenter(presenter);

        // Configured after SetPresenter: a detached presenter silently ignores these.
        presenter.IsMaximizable = false;
        presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);

        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

        // Matches SettingsCard's CornerRadius in XAML. See NativeWindow.ApplyRoundedRegion
        // for why the shape comes from a region rather than from DWM.
        NativeWindow.ApplyRoundedRegion(hwnd, 12);

        // Below this width the NumberBox/ComboBox controls that sit at a fixed width next
        // to their labels leave the labels no room at all; the ScrollViewer already
        // absorbs vertical shrinkage, so the height floor only needs to keep the title
        // bar and a sliver of the first card visible.
        NativeWindow.EnforceMinimumSize(hwnd, MinWidth, MinHeight);

        if (MicaController.IsSupported())
        {
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
        }
        else if (DesktopAcrylicController.IsSupported())
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
        }

        CenterOnScreen(460, 660);
    }

    public SettingsViewModel ViewModel { get; }

    private void CenterOnScreen(int logicalWidth, int logicalHeight)
    {
        var scale = NativeWindow.ScaleFor(WinRT.Interop.WindowNative.GetWindowHandle(this));
        var width = (int)Math.Round(logicalWidth * scale);
        var height = (int)Math.Round(logicalHeight * scale);

        var work = NativeWindow.PrimaryWorkArea();

        // Clamp so the window still fits on a short screen.
        height = Math.Min(height, work.Height - 40);

        AppWindow.MoveAndResize(new RectInt32(
            work.Left + ((work.Width - width) / 2),
            work.Top + ((work.Height - height) / 2),
            width,
            height));
    }

    private void OnGoalPresetClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Content: int preset })
        {
            ViewModel.DailyGoal = preset;
        }
    }

    private void OnPositionClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse<ScreenPosition>(tag, out var position))
        {
            ViewModel.RequestMove(position);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
