namespace SportKanban.Core.Models;

/// <summary>
/// Вид спорта (тип тренировки). Используется для цветовой маркировки карточки
/// и для фильтрации канбан-доски.
/// </summary>
public enum SportKind
{
    /// <summary>Силовая тренировка (подходы, повторения, рабочий вес).</summary>
    Strength = 0,

    /// <summary>Кардиотренировка (бег, велосипед, эллипс).</summary>
    Cardio = 1,

    /// <summary>Функциональная тренировка и кроссфит.</summary>
    Functional = 2,

    /// <summary>Растяжка и мобильность.</summary>
    Stretching = 3,

    /// <summary>Игровой вид спорта.</summary>
    Game = 4,

    /// <summary>Плавание.</summary>
    Swimming = 5,

    /// <summary>Единоборства.</summary>
    MartialArts = 6,

    /// <summary>Восстановительные процедуры и лёгкая активность.</summary>
    Recovery = 7
}
