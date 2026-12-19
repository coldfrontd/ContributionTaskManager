using GitHubGoal.Core.Utilities;
using Xunit;

namespace GitHubGoal.Core.Tests;

public sealed class LocalizationCatalogTests
{
    [Theory]
    [InlineData("en", "Settings")]
    [InlineData("ru", "Настройки")]
    [InlineData("es", "Configuración")]
    [InlineData("zh-CN", "设置")]
    public void Translate_returns_the_requested_language(string language, string expected)
    {
        Assert.Equal(expected, LocalizationCatalog.Translate("Settings", language));
    }

    [Fact]
    public void Translate_accepts_text_already_in_another_language()
    {
        Assert.Equal("设置", LocalizationCatalog.Translate("Настройки", "zh-CN"));
    }

    [Fact]
    public void Translate_leaves_unknown_copy_unchanged()
    {
        const string customText = "A user-defined label";
        Assert.Equal(customText, LocalizationCatalog.Translate(customText, "ru"));
    }

    [Fact]
    public void Supported_languages_are_stable_and_complete()
    {
        Assert.Equal(new[] { "en", "ru", "es", "zh-CN" }, LocalizationCatalog.SupportedLanguages);
    }
}
