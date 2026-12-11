using SportKanban.Core.Models;

namespace SportKanban.Core.Infrastructure;

/// <summary>
/// Единый источник названий и справочников предметной области.
/// Все подписи колонок, видов спорта и интенсивности хранятся здесь,
/// а не в XAML и не в моделях представления.
/// </summary>
public static class TrainingLookups
{
    private static readonly IReadOnlyDictionary<TrainingStatus, string> StatusTitles =
        new Dictionary<TrainingStatus, string>
        {
            [TrainingStatus.Backlog] = "Список тренировок",
            [TrainingStatus.Scheduled] = "Расписание",
            [TrainingStatus.Selected] = "Выбрано",
            [TrainingStatus.InProgress] = "В процессе",
            [TrainingStatus.Completed] = "Выполнено"
        };

    private static readonly IReadOnlyDictionary<SportKind, string> SportTitles =
        new Dictionary<SportKind, string>
        {
            [SportKind.Strength] = "Силовая",
            [SportKind.Cardio] = "Кардио",
            [SportKind.Functional] = "Функциональная",
            [SportKind.Stretching] = "Растяжка",
            [SportKind.Game] = "Игровая",
            [SportKind.Swimming] = "Плавание",
            [SportKind.MartialArts] = "Единоборства",
            [SportKind.Recovery] = "Восстановление"
        };

    private static readonly IReadOnlyDictionary<TrainingIntensity, string> IntensityTitles =
        new Dictionary<TrainingIntensity, string>
        {
            [TrainingIntensity.Recovery] = "Восстановительная",
            [TrainingIntensity.Low] = "Низкая",
            [TrainingIntensity.Medium] = "Средняя",
            [TrainingIntensity.High] = "Высокая",
            [TrainingIntensity.Max] = "Максимальная"
        };

    private static readonly IReadOnlyDictionary<TrainingPriority, string> PriorityTitles =
        new Dictionary<TrainingPriority, string>
        {
            [TrainingPriority.Low] = "Низкий",
            [TrainingPriority.Medium] = "Средний",
            [TrainingPriority.High] = "Высокий"
        };

    /// <summary>Название колонки для стадии.</summary>
    public static string TitleOf(TrainingStatus status) =>
        StatusTitles.TryGetValue(status, out var title) ? title : status.ToString();

    /// <summary>Название вида спорта.</summary>
    public static string TitleOf(SportKind sport) =>
        SportTitles.TryGetValue(sport, out var title) ? title : sport.ToString();

    /// <summary>Название интенсивности.</summary>
    public static string TitleOf(TrainingIntensity intensity) =>
        IntensityTitles.TryGetValue(intensity, out var title) ? title : intensity.ToString();

    /// <summary>Название приоритета.</summary>
    public static string TitleOf(TrainingPriority priority) =>
        PriorityTitles.TryGetValue(priority, out var title) ? title : priority.ToString();

    /// <summary>Колонки канбан-доски в порядке отображения.</summary>
    public static IReadOnlyList<TrainingStatus> StatusOrder { get; } = new[]
    {
        TrainingStatus.Backlog,
        TrainingStatus.Scheduled,
        TrainingStatus.Selected,
        TrainingStatus.InProgress,
        TrainingStatus.Completed
    };

    /// <summary>Справочник колонок для списков выбора.</summary>
    public static IReadOnlyList<LookupItem<TrainingStatus>> Statuses { get; } =
        StatusOrder.Select(status => new LookupItem<TrainingStatus>(status, TitleOf(status))).ToArray();

    /// <summary>Справочник видов спорта.</summary>
    public static IReadOnlyList<LookupItem<SportKind>> Sports { get; } =
        Enum.GetValues<SportKind>()
            .Select(sport => new LookupItem<SportKind>(sport, TitleOf(sport)))
            .ToArray();

    /// <summary>Справочник интенсивности.</summary>
    public static IReadOnlyList<LookupItem<TrainingIntensity>> Intensities { get; } =
        Enum.GetValues<TrainingIntensity>()
            .Select(intensity => new LookupItem<TrainingIntensity>(intensity, TitleOf(intensity)))
            .ToArray();

    /// <summary>Справочник приоритетов.</summary>
    public static IReadOnlyList<LookupItem<TrainingPriority>> Priorities { get; } =
        Enum.GetValues<TrainingPriority>()
            .Select(priority => new LookupItem<TrainingPriority>(priority, TitleOf(priority)))
            .ToArray();

    /// <summary>Справочник видов спорта с дополнительным пунктом «все виды» для фильтра.</summary>
    public static IReadOnlyList<LookupItem<SportKind?>> SportFilters { get; } =
        new[] { new LookupItem<SportKind?>(null, "Все виды спорта") }
            .Concat(Sports.Select(item => new LookupItem<SportKind?>(item.Value, item.Title)))
            .ToArray();

    /// <summary>Справочник интенсивности с дополнительным пунктом «любая» для фильтра.</summary>
    public static IReadOnlyList<LookupItem<TrainingIntensity?>> IntensityFilters { get; } =
        new[] { new LookupItem<TrainingIntensity?>(null, "Любая интенсивность") }
            .Concat(Intensities.Select(item => new LookupItem<TrainingIntensity?>(item.Value, item.Title)))
            .ToArray();

    /// <summary>Справочник приоритетов с дополнительным пунктом «любой» для фильтра.</summary>
    public static IReadOnlyList<LookupItem<TrainingPriority?>> PriorityFilters { get; } =
        new[] { new LookupItem<TrainingPriority?>(null, "Любой приоритет") }
            .Concat(Priorities.Select(item => new LookupItem<TrainingPriority?>(item.Value, item.Title)))
            .ToArray();

    /// <summary>Цвет колонки в виде строки HTML-цвета (используется при построении диаграмм).</summary>
    public static string ColorOf(TrainingStatus status) => Palette.StatusColor(status);
}
