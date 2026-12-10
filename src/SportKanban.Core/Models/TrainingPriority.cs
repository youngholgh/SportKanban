namespace SportKanban.Core.Models;

/// <summary>
/// Приоритет тренировки в рамках тренировочного плана.
/// </summary>
public enum TrainingPriority
{
    /// <summary>Низкий приоритет — необязательное занятие.</summary>
    Low = 0,

    /// <summary>Средний приоритет — плановое занятие.</summary>
    Medium = 1,

    /// <summary>Высокий приоритет — ключевая тренировка недели.</summary>
    High = 2
}
