namespace GitHubGoal.Core.Utilities;

/// <summary>UI translations. Every row is ordered en, ru, es, zh-CN.</summary>
public static class LocalizationCatalog
{
    private static readonly IReadOnlyDictionary<string, string[]> Entries = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["Subscription"] = ["Subscription", "Подписка", "Suscripción", "订阅"],
        ["GitHub"] = ["GitHub", "GitHub", "GitHub", "GitHub"],
        ["Daily goal"] = ["Daily goal", "Дневная цель", "Objetivo diario", "每日目标"],
        ["Appearance"] = ["Appearance", "Внешний вид", "Apariencia", "外观"],
        ["Behaviour"] = ["Behaviour", "Поведение", "Comportamiento", "行为"],
        ["Behavior"] = ["Behavior", "Поведение", "Comportamiento", "行为"],
        ["Language"] = ["Language", "Язык", "Idioma", "语言"],
        ["Theme"] = ["Theme", "Тема", "Tema", "主题"],
        ["System"] = ["System", "Системная", "Sistema", "跟随系统"],
        ["Light"] = ["Light", "Светлая", "Claro", "浅色"],
        ["Dark"] = ["Dark", "Тёмная", "Oscuro", "深色"],
        ["Accent"] = ["Accent", "Акцент", "Acento", "强调色"],
        ["GitHub green"] = ["GitHub green", "Зелёный GitHub", "Verde de GitHub", "GitHub 绿色"],
        ["Custom"] = ["Custom", "Свой", "Personalizado", "自定义"],
        ["Glass intensity"] = ["Glass intensity", "Интенсивность стекла", "Intensidad del cristal", "玻璃效果强度"],
        ["Reduce motion"] = ["Reduce motion", "Уменьшить анимацию", "Reducir movimiento", "减少动画"],
        ["On"] = ["On", "Вкл.", "Activado", "开启"],
        ["Off"] = ["Off", "Выкл.", "Desactivado", "关闭"],
        ["Always on top"] = ["Always on top", "Поверх всех окон", "Siempre visible", "窗口置顶"],
        ["Launch at startup"] = ["Launch at startup", "Запускать при старте", "Iniciar al arrancar", "开机启动"],
        ["Automatic refresh"] = ["Automatic refresh", "Автообновление", "Actualización automática", "自动刷新"],
        ["Refresh interval"] = ["Refresh interval", "Интервал обновления", "Intervalo de actualización", "刷新间隔"],
        ["Disconnect"] = ["Disconnect", "Отключить", "Desconectar", "断开连接"],
        ["Not connected"] = ["Not connected", "Нет подключения", "No conectado", "未连接"],
        ["Close"] = ["Close", "Закрыть", "Cerrar", "关闭"],
        ["Remove"] = ["Remove", "Удалить", "Eliminar", "移除"],
        ["Activate"] = ["Activate", "Активировать", "Activar", "激活"],
        ["Licence key"] = ["Licence key", "Лицензионный ключ", "Clave de licencia", "许可证密钥"],
        ["License key"] = ["License key", "Лицензионный ключ", "Clave de licencia", "许可证密钥"],
        ["OAuth Client ID (optional)"] = ["OAuth Client ID (optional)", "OAuth Client ID (необязательно)", "ID de cliente OAuth (opcional)", "OAuth 客户端 ID（可选）"],
        ["Daily contribution goal"] = ["Daily contribution goal", "Дневная цель контрибуций", "Meta diaria de contribuciones", "每日贡献目标"],
        ["Pick a preset or type any number."] = ["Pick a preset or type any number.", "Выберите значение или введите число.", "Elige un valor o escribe cualquier número.", "选择预设值或输入任意数字。"],
        ["Connected as"] = ["Connected as", "Подключено как", "Conectado como", "已连接为"],
        ["Continue with GitHub"] = ["Continue with GitHub", "Продолжить с GitHub", "Continuar con GitHub", "使用 GitHub 继续"],
        ["Settings"] = ["Settings", "Настройки", "Configuración", "设置"],
        ["Save"] = ["Save", "Сохранить", "Guardar", "保存"],
        ["Cancel"] = ["Cancel", "Отмена", "Cancelar", "取消"],
        ["English"] = ["English", "Английский", "Inglés", "英语"],
        ["Russian"] = ["Russian", "Русский", "Ruso", "俄语"],
        ["Spanish"] = ["Spanish", "Испанский", "Español", "西班牙语"],
        ["Chinese (Simplified)"] = ["Chinese (Simplified)", "Китайский (упрощённый)", "Chino simplificado", "简体中文"],
        ["GitHub Goal"] = ["GitHub Goal", "GitHub Цели", "Objetivo de GitHub", "GitHub 目标"],
        ["Today"] = ["Today", "Сегодня", "Hoy", "今天"],
        ["Contributions today"] = ["Contributions today", "Контрибуции сегодня", "Contribuciones de hoy", "今日贡献"],
        ["Daily goal completed"] = ["Daily goal completed", "Дневная цель достигнута", "Objetivo diario completado", "每日目标已完成"],
        ["contributions to goal"] = ["contributions to goal", "до цели", "contribuciones para la meta", "次贡献即可达成目标"],
        ["Updated"] = ["Updated", "Обновлено", "Actualizado", "已更新"],
        ["Last updated"] = ["Last updated", "Последнее обновление", "Última actualización", "上次更新"],
        ["day streak"] = ["day streak", "дней подряд", "días seguidos", "连续天数"],
        ["No active streak"] = ["No active streak", "Нет активной серии", "Sin racha activa", "暂无连续记录"],
        ["Refresh"] = ["Refresh", "Обновить", "Actualizar", "刷新"],
        ["Hide to tray"] = ["Hide to tray", "Свернуть в трей", "Ocultar en la bandeja", "隐藏到托盘"],
        ["Open settings"] = ["Open settings", "Открыть настройки", "Abrir configuración", "打开设置"],
        ["Continue with GitHub"] = ["Continue with GitHub", "Продолжить с GitHub", "Continuar con GitHub", "使用 GitHub 继续"],
        ["Connect your GitHub account to track daily contributions."] = ["Connect your GitHub account to track daily contributions.", "Подключите GitHub, чтобы отслеживать ежедневные контрибуции.", "Conecta tu cuenta de GitHub para seguir tus contribuciones diarias.", "连接 GitHub 账户以跟踪每日贡献。"],
        ["Enter this code on GitHub"] = ["Enter this code on GitHub", "Введите этот код на GitHub", "Introduce este código en GitHub", "在 GitHub 输入此代码"],
        ["Contacting GitHub…"] = ["Contacting GitHub…", "Подключение к GitHub…", "Conectando con GitHub…", "正在连接 GitHub…"],
        ["Not connected"] = ["Not connected", "Нет подключения", "No conectado", "未连接"],
        ["Something went wrong"] = ["Something went wrong", "Что-то пошло не так", "Algo salió mal", "出了点问题"],
        ["Online"] = ["Online", "В сети", "En línea", "在线"],
        ["Offline"] = ["Offline", "Не в сети", "Sin conexión", "离线"],
        ["Subscription"] = ["Subscription", "Подписка", "Suscripción", "订阅"],
        ["Appearance"] = ["Appearance", "Внешний вид", "Apariencia", "外观"],
        ["Behavior"] = ["Behavior", "Поведение", "Comportamiento", "行为"],
        ["Daily goal"] = ["Daily goal", "Дневная цель", "Objetivo diario", "每日目标"],
        ["Theme"] = ["Theme", "Тема", "Tema", "主题"],
        ["System"] = ["System", "Системная", "Sistema", "跟随系统"],
        ["Light"] = ["Light", "Светлая", "Claro", "浅色"],
        ["Dark"] = ["Dark", "Тёмная", "Oscuro", "深色"],
        ["Accent"] = ["Accent", "Акцент", "Acento", "强调色"],
        ["GitHub green"] = ["GitHub green", "Зелёный GitHub", "Verde de GitHub", "GitHub 绿色"],
        ["Custom"] = ["Custom", "Свой", "Personalizado", "自定义"],
        ["Glass intensity"] = ["Glass intensity", "Интенсивность стекла", "Intensidad del cristal", "玻璃效果强度"],
        ["Reduce motion"] = ["Reduce motion", "Уменьшить анимацию", "Reducir movimiento", "减少动画"],
        ["Always on top"] = ["Always on top", "Поверх всех окон", "Siempre visible", "窗口置顶"],
        ["Launch at startup"] = ["Launch at startup", "Запускать при старте", "Iniciar al arrancar", "开机启动"],
        ["Automatic refresh"] = ["Automatic refresh", "Автообновление", "Actualización automática", "自动刷新"],
        ["Refresh interval"] = ["Refresh interval", "Интервал обновления", "Intervalo de actualización", "刷新间隔"],
        ["Connected as"] = ["Connected as", "Подключено как", "Conectado como", "已连接为"],
        ["Disconnect"] = ["Disconnect", "Отключить", "Desconectar", "断开连接"],
        ["Licence key"] = ["Licence key", "Лицензионный ключ", "Clave de licencia", "许可证密钥"],
        ["Activate"] = ["Activate", "Активировать", "Activar", "激活"],
        ["Remove"] = ["Remove", "Удалить", "Eliminar", "移除"],
    };

    public static IReadOnlyList<string> SupportedLanguages { get; } = ["en", "ru", "es", "zh-CN"];

    public static string Get(string key, string? language = null)
    {
        var index = language?.ToLowerInvariant() switch { "ru" => 1, "es" => 2, "zh-cn" or "zh" => 3, _ => 0 };
        return Entries.TryGetValue(key, out var values) ? values[index] : key;
    }

    /// <summary>Translates known UI copy regardless of its currently displayed language.</summary>
    public static string Translate(string text, string? language)
    {
        var target = language?.ToLowerInvariant() switch { "ru" => 1, "es" => 2, "zh-cn" or "zh" => 3, _ => 0 };
        foreach (var values in Entries.Values)
            if (values.Contains(text, StringComparer.OrdinalIgnoreCase)) return values[target];
        return text;
    }
}
