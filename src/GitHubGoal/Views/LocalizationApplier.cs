using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using GitHubGoal.Core.Utilities;

namespace GitHubGoal.Views;

/// <summary>Applies translated labels to the existing WinUI visual tree.</summary>
internal static class LocalizationApplier
{
    public static void Apply(DependencyObject root, string language)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            switch (child)
            {
                case TextBlock text when !string.IsNullOrWhiteSpace(text.Text):
                    text.Text = LocalizationCatalog.Translate(text.Text, language);
                    break;
                case Button button when button.Content is string content:
                    button.Content = LocalizationCatalog.Translate(content, language);
                    break;
                case ToggleSwitch toggle when toggle.Header is string header:
                    toggle.Header = LocalizationCatalog.Translate(header, language);
                    toggle.OnContent = LocalizationCatalog.Translate(toggle.OnContent?.ToString() ?? "On", language);
                    toggle.OffContent = LocalizationCatalog.Translate(toggle.OffContent?.ToString() ?? "Off", language);
                    break;
                case ComboBoxItem item when item.Content is string label:
                    item.Content = LocalizationCatalog.Translate(label, language);
                    break;
            }
            Apply(child, language);
        }
    }
}
