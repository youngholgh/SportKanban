namespace SportKanban.Core.Models;

/// <summary>
/// Интенсивность тренировочной нагрузки. Служит для визуального выделения
/// карточки и для контроля чередования тяжёлых и лёгких занятий.
/// </summary>
public enum TrainingIntensity
{
    /// <summary>Восстановительная нагрузка.</summary>
    Recovery = 0,

    /// <summary>Низкая нагрузка.</summary>
    Low = 1,

    /// <summary>Средняя нагрузка.</summary>
    Medium = 2,

    /// <summary>Высокая нагрузка.</summary>
    High = 3,

    /// <summary>Максимальная нагрузка.</summary>
    Max = 4
}
