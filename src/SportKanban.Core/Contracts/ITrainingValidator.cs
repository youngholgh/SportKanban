using SportKanban.Core.Models;

namespace SportKanban.Core.Contracts;

/// <summary>
/// Проверка корректности данных тренировки перед сохранением.
/// Выделена в отдельный сервис, чтобы одну и ту же проверку использовали
/// и диалог редактирования, и прикладной сервис.
/// </summary>
public interface ITrainingValidator
{
    /// <summary>Проверяет тренировку и возвращает список замечаний.</summary>
    ValidationResult Validate(Training training);
}
