namespace SportKanban.Core.Constants;

/// <summary>
/// Имена регионов Prism. Строки хранятся в одном месте, чтобы модули
/// и оболочка не дублировали литералы (принцип DRY).
/// </summary>
public static class RegionNames
{
    /// <summary>Основная область, в которой отображается текущее представление.</summary>
    public const string MainRegion = "MainRegion";

    /// <summary>Область всплывающих уведомлений.</summary>
    public const string NotificationRegion = "NotificationRegion";
}
