using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>
/// Открытие диалоговых окон тренировки. Интерфейс объявлен в ядре,
/// а реализация находится в модуле «Тренировки». Благодаря этому модуль
/// «Доска» не ссылается на представления другого модуля и работает
/// только с контрактом (принцип инверсии зависимостей).
/// </summary>
public interface ITrainingEditorService
{
    /// <summary>
    /// Открывает окно создания тренировки для указанной колонки.
    /// Возвращает null, если пользователь отказался от создания.
    /// </summary>
    Training Create(TrainingStatus status);

    /// <summary>
    /// Открывает создание новой тренировки с параметрами существующей.
    /// Возвращает null при отмене.
    /// </summary>
    Training CreateFrom(Training training);

    /// <summary>
    /// Открывает окно редактирования копии тренировки.
    /// Возвращает изменённую копию или null, если пользователь отказался.
    /// </summary>
    Training Edit(Training training);

    /// <summary>Открывает окно подробного просмотра тренировки.</summary>
    void ShowDetails(Training training);
}
