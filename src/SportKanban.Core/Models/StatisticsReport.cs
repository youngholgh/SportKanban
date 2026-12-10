namespace SportKanban.Core.Models;

/// <summary>
/// Доля тренировок одного вида спорта в общем объёме плана.
/// </summary>
public sealed class SportShare
{
    /// <summary>Вид спорта.</summary>
    public SportKind Sport { get; init; }

    /// <summary>Название вида спорта.</summary>
    public string Title { get; init; }

    /// <summary>Количество тренировок данного вида.</summary>
    public int Count { get; init; }

    /// <summary>Доля в процентах от общего количества тренировок.</summary>
    public double Percent { get; init; }

    /// <summary>Ширина полосы диаграммы в условных единицах (для привязки в XAML).</summary>
    public double BarWidth => Math.Round(Percent * 3.2, 1);
}

/// <summary>
/// Доля тренировок с заданной интенсивностью.
/// </summary>
public sealed class IntensityShare
{
    /// <summary>Интенсивность.</summary>
    public TrainingIntensity Intensity { get; init; }

    /// <summary>Название интенсивности.</summary>
    public string Title { get; init; }

    /// <summary>Количество тренировок.</summary>
    public int Count { get; init; }

    /// <summary>Доля в процентах.</summary>
    public double Percent { get; init; }

    /// <summary>Ширина полосы диаграммы.</summary>
    public double BarWidth => Math.Round(Percent * 3.2, 1);
}

/// <summary>
/// Количество тренировок на каждой стадии канбан-доски.
/// </summary>
public sealed class StatusShare
{
    /// <summary>Стадия.</summary>
    public TrainingStatus Status { get; init; }

    /// <summary>Название колонки.</summary>
    public string Title { get; init; }

    /// <summary>Количество тренировок в колонке.</summary>
    public int Count { get; init; }

    /// <summary>Доля колонки в общем количестве тренировок, процентов.</summary>
    public double Percent { get; init; }

    /// <summary>Ширина полосы диаграммы.</summary>
    public double BarWidth => Math.Round(Percent * 3.2, 1);
}

/// <summary>
/// Сводный отчёт по тренировочному плану, который строит сервис статистики.
/// </summary>
public sealed class StatisticsReport
{
    /// <summary>Всего тренировок в плане.</summary>
    public int TotalCount { get; init; }

    /// <summary>Количество выполненных тренировок.</summary>
    public int CompletedCount { get; init; }

    /// <summary>Количество тренировок в работе.</summary>
    public int InProgressCount { get; init; }

    /// <summary>Количество запланированных тренировок.</summary>
    public int ScheduledCount { get; init; }

    /// <summary>Суммарная продолжительность всех тренировок, минут.</summary>
    public int TotalMinutes { get; init; }

    /// <summary>Суммарная продолжительность выполненных тренировок, минут.</summary>
    public int CompletedMinutes { get; init; }

    /// <summary>Средняя продолжительность тренировки, минут.</summary>
    public double AverageMinutes { get; init; }

    /// <summary>Количество силовых тренировок.</summary>
    public int StrengthCount { get; init; }

    /// <summary>Количество тренировок с высоким приоритетом.</summary>
    public int HighPriorityCount { get; init; }

    /// <summary>Процент выполнения плана.</summary>
    public double CompletionPercent { get; init; }

    /// <summary>Суммарный тоннаж силовых тренировок, килограммов.</summary>
    public double TotalTonnage { get; init; }

    /// <summary>Распределение тренировок по видам спорта.</summary>
    public IReadOnlyList<SportShare> BySport { get; init; } = Array.Empty<SportShare>();

    /// <summary>Распределение тренировок по интенсивности.</summary>
    public IReadOnlyList<IntensityShare> ByIntensity { get; init; } = Array.Empty<IntensityShare>();

    /// <summary>Распределение тренировок по колонкам доски.</summary>
    public IReadOnlyList<StatusShare> ByStatus { get; init; } = Array.Empty<StatusShare>();

    /// <summary>Пустой отчёт для случая, когда данных ещё нет.</summary>
    public static StatisticsReport Empty { get; } = new();
}
