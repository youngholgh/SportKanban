namespace SportKanban.Core.Contracts;

/// <summary>
/// Подтверждение опасных действий пользователя (например, удаления записи).
/// Вынесено в сервис, чтобы модели представления не вызывали MessageBox напрямую.
/// </summary>
public interface IConfirmationService
{
    /// <summary>Показывает вопрос с кнопками «Да» и «Нет». Возвращает true при подтверждении.</summary>
    bool Confirm(string title, string message);
}
