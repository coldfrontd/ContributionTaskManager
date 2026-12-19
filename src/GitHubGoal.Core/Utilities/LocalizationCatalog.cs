namespace GitHubGoal.Core.Utilities;

/// <summary>Four-language UI copy. Language order: en, ru, es, zh-CN.</summary>
public static class LocalizationCatalog
{
    private static readonly IReadOnlyDictionary<string, string[]> Entries = new Dictionary<string, string[]>
    {
        ["app.title"] = ["GitHub Goal", "GitHub Цели", "Objetivo de GitHub", "GitHub 目标"],
        ["settings.title"] = ["Settings", "Настройки", "Configuración", "设置"],
        ["language.title"] = ["Language", "Язык", "Idioma", "语言"],
        ["language.english"] = ["English", "Английский", "Inglés", "英语"],
        ["language.russian"] = ["Russian", "Русский", "Ruso", "俄语"],
    };

    public static string Get(string key, string? language = null)
    {
        var index = language?.ToLowerInvariant() switch
        {
            "ru" => 1,
            "es" => 2,
            "zh-cn" or "zh" => 3,
            _ => 0,
        };
        return Entries.TryGetValue(key, out var values) && values.Length > index
            ? values[index]
            : Entries.TryGetValue(key, out values) ? values[0] : key;
    }

    public static IReadOnlyCollection<string> SupportedLanguages { get; } = ["en", "ru", "es", "zh-CN"];
}
