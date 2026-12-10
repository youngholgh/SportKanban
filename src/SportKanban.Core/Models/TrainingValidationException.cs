using System.Text.Json.Serialization;

namespace SportKanban.Core.Models;

/// <summary>
/// Версия исключения при нарушении правил проверки данных тренировки.
/// Позволяет вызывающему коду получить полный список замечаний.
/// </summary>
public sealed class TrainingValidationException : Exception
{
    /// <summary>Создание исключения по результату проверки.</summary>
    public TrainingValidationException(ValidationResult result)
        : base(result?.Message ?? string.Empty)
    {
        Result = result ?? ValidationResult.Valid();
    }

    /// <summary>Результат проверки, из-за которого операция не выполнена.</summary>
    public ValidationResult Result { get; }
}
