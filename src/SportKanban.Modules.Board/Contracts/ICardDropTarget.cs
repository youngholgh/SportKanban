using SportKanban.Modules.Board.ViewModels;

namespace SportKanban.Modules.Board.Contracts;

/// <summary>
/// Приёмник перетаскиваемой карточки. Реализуется моделью представления
/// колонки: поведение drag-and-drop не знает о внутреннем устройстве
/// модели представления и работает только через этот контракт.
/// </summary>
public interface ICardDropTarget
{
    /// <summary>
    /// Принять карточку в колонку на указанную позицию.
    /// </summary>
    /// <param name="card">Перетаскиваемая карточка.</param>
    /// <param name="insertIndex">Позиция вставки внутри колонки.</param>
    void AcceptCard(TrainingCardViewModel card, int insertIndex);
}
